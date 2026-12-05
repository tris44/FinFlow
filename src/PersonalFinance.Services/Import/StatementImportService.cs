using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;
using PersonalFinance.Domain.Rules;
using PersonalFinance.Domain.Security;
using PersonalFinance.Domain.Time;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Services.Import;

/// <summary>Một dòng ở bước xem trước: dòng sao kê, hạng mục gợi ý theo quy tắc, và có thể đã ghi rồi hay không.</summary>
public sealed record ImportPreviewRow(StatementLine Line, Category? SuggestedCategory, bool LikelyDuplicate);

/// <summary>Một dòng người dùng đã xác nhận để ghi.</summary>
public sealed record ImportItem(DateOnly Date, decimal Amount, TransactionKind Kind, string Description, Guid CategoryId);

/// <summary>
/// Use case "Nhập sao kê": thay cho kết nối ngân hàng tự động (cần dịch vụ trả phí, chưa hỗ trợ ngân hàng Việt Nam).
/// Hai bước: xem trước (đọc file, gợi ý hạng mục theo quy tắc, đánh dấu dòng có thể đã ghi) rồi xác nhận ghi.
/// Quy tắc khi ghi:
/// 1) chỉ ghi khoản thu và khoản chi vào MỘT tài khoản người dùng chọn;
/// 2) ngày không ở tương lai, hạng mục đúng loại thu hoặc chi;
/// 3) ghi trọn gói: kiểm tra trước tổng chi không vượt số tiền tài khoản được chi (cộng cả các khoản thu trong file),
///    rồi ghi khoản thu trước, khoản chi sau, trong một giao dịch CSDL; lỗi ở dòng nào thì không dòng nào được ghi.
/// Mỗi dòng đi qua <see cref="TransactionService"/> như một lần ghi tay, nên số dư, ngân sách, nhật ký đều cập nhật như thường.
/// </summary>
public class StatementImportService
{
    private readonly IRepository<Account> _accounts;
    private readonly IRepository<Transaction> _transactions;
    private readonly CategoryRuleService _rules;
    private readonly TransactionService _transactionService;
    private readonly IClock _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserSession _session;

    public StatementImportService(
        IRepository<Account> accounts,
        IRepository<Transaction> transactions,
        CategoryRuleService rules,
        TransactionService transactionService,
        IClock clock,
        IUnitOfWork unitOfWork,
        UserSession session)
    {
        _accounts = accounts;
        _transactions = transactions;
        _rules = rules;
        _transactionService = transactionService;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _session = session;
    }

    /// <summary>Đọc file và chuẩn bị bảng xem trước; chưa ghi gì.</summary>
    public (IReadOnlyList<ImportPreviewRow> Rows, IReadOnlyList<string> Skipped) Preview(Guid accountId, string csvText)
    {
        _session.Require(Permission.ModifyData);
        Account account = _accounts.Require(accountId, "tài khoản");
        StatementParseResult parsed = StatementParser.Parse(csvText);
        IReadOnlyList<CategoryRule> rules = _rules.GetAll();

        // Khoản thu chi đã có trên tài khoản này: cùng ngày, cùng số tiền, cùng chiều thì có thể là dòng đã nhập rồi.
        var existing = _transactions.GetAll()
            .Where(t => t.MainAccount.Id == account.Id && t.Kind is TransactionKind.Income or TransactionKind.Expense)
            .Select(t => (t.Date, t.Amount, t.Kind))
            .ToHashSet();

        List<ImportPreviewRow> rows = parsed.Lines
            .OrderBy(line => line.Date)
            .ThenBy(line => line.LineNumber)
            .Select(line => new ImportPreviewRow(
                line,
                CategoryRuleService.Pick(rules, line.Description, ToCategoryKind(line.Kind)),
                existing.Contains((line.Date, line.Amount, line.Kind))))
            .ToList();
        return (rows, parsed.Skipped);
    }

    /// <summary>Ghi các dòng đã xác nhận. Trả về số giao dịch đã ghi.</summary>
    public int Import(Guid accountId, IReadOnlyList<ImportItem> items)
    {
        _session.Require(Permission.ModifyData);
        ArgumentNullException.ThrowIfNull(items);
        Account account = _accounts.Require(accountId, "tài khoản");
        if (items.Count == 0)
        {
            throw new DomainException("Chưa chọn dòng nào để nhập.");
        }

        if (items.Count > StatementParser.MaxLines)
        {
            throw new DomainException($"Mỗi lần nhập tối đa {StatementParser.MaxLines} dòng.");
        }

        foreach (ImportItem item in items)
        {
            if (item.Kind is not (TransactionKind.Income or TransactionKind.Expense))
            {
                throw new DomainException("Sao kê chỉ nhập khoản thu và khoản chi.");
            }

            _clock.EnsureNotInFuture(item.Date, $"Ngày {item.Date:dd/MM/yyyy}");
        }

        decimal income = items.Where(i => i.Kind == TransactionKind.Income).Sum(i => i.Amount);
        decimal expense = items.Where(i => i.Kind == TransactionKind.Expense).Sum(i => i.Amount);
        if (expense > account.AvailableToSpend + income)
        {
            throw new DomainException(
                $"Tổng chi trong file ({AuditDescriptionsMoney(expense)}) lớn hơn số tiền tài khoản '{account.Name}' được chi "
                + $"({AuditDescriptionsMoney(account.AvailableToSpend)} cộng {AuditDescriptionsMoney(income)} thu trong file). "
                + "Hãy kiểm tra lại số dư đầu kỳ, hoặc điều chỉnh số dư trước khi nhập.");
        }

        // Khoản thu trước, khoản chi sau: số dư không bao giờ xuống dưới mức cho phép giữa chừng.
        IEnumerable<ImportItem> ordered = items
            .OrderBy(i => i.Kind == TransactionKind.Income ? 0 : 1)
            .ThenBy(i => i.Date);

        _unitOfWork.Execute(() =>
        {
            foreach (ImportItem item in ordered)
            {
                if (item.Kind == TransactionKind.Income)
                {
                    _transactionService.AddIncome(item.Date, item.Amount, accountId, item.CategoryId, item.Description);
                }
                else
                {
                    _transactionService.AddExpense(item.Date, item.Amount, accountId, item.CategoryId, item.Description);
                }
            }
        });

        return items.Count;
    }

    private static CategoryKind ToCategoryKind(TransactionKind kind)
    {
        return kind == TransactionKind.Income ? CategoryKind.Income : CategoryKind.Expense;
    }

    private static string AuditDescriptionsMoney(decimal amount)
    {
        return Auditing.AuditDescriptions.Money(amount) + " đ";
    }
}
