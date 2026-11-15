using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Factories;
using PersonalFinance.Domain.Investments;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.Json;

internal sealed class AccountMapper : IEntityMapper<Account, AccountRecord>
{
    public AccountRecord ToRecord(Account entity)
    {
        return new AccountRecord
        {
            Id = entity.Id,
            Kind = entity.Kind,
            Name = entity.Name,
            Balance = entity.Balance,
            BankName = (entity as BankAccount)?.BankName,
            CreditLimit = (entity as CreditAccount)?.CreditLimit,
        };
    }

    public Account ToEntity(AccountRecord record)
    {
        return AccountFactory.Create(
            record.Kind, record.Id, record.Name, record.Balance, record.BankName, record.CreditLimit);
    }
}

internal sealed class CategoryMapper : IEntityMapper<Category, CategoryRecord>
{
    public CategoryRecord ToRecord(Category entity)
    {
        return new CategoryRecord { Id = entity.Id, Name = entity.Name, Kind = entity.Kind };
    }

    public Category ToEntity(CategoryRecord record)
    {
        return new Category(record.Id, record.Name, record.Kind);
    }
}

/// <summary>
/// Giao dịch chỉ lưu mã tài khoản/danh mục. Khi đọc lại, mapper tra mã trong các kho tương ứng
/// để giao dịch trỏ tới đúng đối tượng tài khoản đang được dùng trong chương trình.
/// </summary>
internal sealed class TransactionMapper : IEntityMapper<Transaction, TransactionRecord>
{
    private readonly IRepository<Account> _accounts;
    private readonly IRepository<Category> _categories;

    public TransactionMapper(IRepository<Account> accounts, IRepository<Category> categories)
    {
        _accounts = accounts;
        _categories = categories;
    }

    public TransactionRecord ToRecord(Transaction entity)
    {
        Guid accountId;
        Guid? categoryId = null;
        Guid? toAccountId = null;

        switch (entity)
        {
            case IncomeTransaction income:
                accountId = income.Account.Id;
                categoryId = income.Category.Id;
                break;

            case ExpenseTransaction expense:
                accountId = expense.Account.Id;
                categoryId = expense.Category.Id;
                break;

            case TransferTransaction transfer:
                accountId = transfer.FromAccount.Id;
                toAccountId = transfer.ToAccount.Id;
                break;

            default:
                throw new RepositoryException($"Chưa hỗ trợ lưu loại giao dịch '{entity.GetType().Name}'.");
        }

        return new TransactionRecord
        {
            Id = entity.Id,
            Kind = entity.Kind,
            Date = entity.Date,
            Amount = entity.Amount,
            AccountId = accountId,
            CategoryId = categoryId,
            ToAccountId = toAccountId,
            Note = entity.Note,
        };
    }

    public Transaction ToEntity(TransactionRecord record)
    {
        Account account = FindAccount(record.AccountId, record.Id);
        Account? toAccount = record.ToAccountId is Guid toId ? FindAccount(toId, record.Id) : null;
        Category? category = record.CategoryId is Guid categoryId ? FindCategory(categoryId, record.Id) : null;

        return TransactionFactory.Create(
            record.Kind, record.Id, record.Date, record.Amount, account, category, toAccount, record.Note);
    }

    private Account FindAccount(Guid accountId, Guid transactionId)
    {
        return _accounts.FindById(accountId)
            ?? throw new RepositoryException(
                $"Giao dịch {transactionId} tham chiếu tới tài khoản {accountId} không tồn tại.");
    }

    private Category FindCategory(Guid categoryId, Guid transactionId)
    {
        return _categories.FindById(categoryId)
            ?? throw new RepositoryException(
                $"Giao dịch {transactionId} tham chiếu tới danh mục {categoryId} không tồn tại.");
    }
}

internal sealed class BudgetMapper : IEntityMapper<Budget, BudgetRecord>
{
    private readonly IRepository<Category> _categories;

    public BudgetMapper(IRepository<Category> categories)
    {
        _categories = categories;
    }

    public BudgetRecord ToRecord(Budget entity)
    {
        return new BudgetRecord
        {
            Id = entity.Id,
            CategoryId = entity.Category.Id,
            Year = entity.Year,
            Month = entity.Month,
            Limit = entity.Limit,
            WarningThreshold = entity.WarningThreshold,
        };
    }

    public Budget ToEntity(BudgetRecord record)
    {
        Category category = _categories.FindById(record.CategoryId)
            ?? throw new RepositoryException(
                $"Ngân sách {record.Id} tham chiếu tới danh mục {record.CategoryId} không tồn tại.");

        return new Budget(record.Id, category, record.Year, record.Month, record.Limit, record.WarningThreshold);
    }
}

/// <summary>Vị thế được lưu kèm thông tin tài sản và các lô của nó trong cùng một bản ghi.</summary>
internal sealed class HoldingMapper : IEntityMapper<Holding, HoldingRecord>
{
    public HoldingRecord ToRecord(Holding entity)
    {
        return new HoldingRecord
        {
            Id = entity.Id,
            Kind = entity.Asset.Kind,
            Symbol = entity.Asset.Symbol,
            Name = entity.Asset.Name,
            CurrentPrice = entity.Asset.CurrentPrice,
            Lots = entity.Lots
                .Select(lot => new LotRecord { Date = lot.Date, Quantity = lot.Quantity, UnitCost = lot.UnitCost })
                .ToList(),
        };
    }

    public Holding ToEntity(HoldingRecord record)
    {
        Asset asset = AssetFactory.Create(record.Kind, record.Symbol, record.Name, record.CurrentPrice);
        IEnumerable<Lot> lots = record.Lots.Select(lot => new Lot(lot.Date, lot.Quantity, lot.UnitCost));

        return new Holding(record.Id, asset, lots);
    }
}

internal sealed class TradeMapper : IEntityMapper<Trade, TradeRecord>
{
    private readonly IRepository<Holding> _holdings;
    private readonly IRepository<Account> _accounts;

    public TradeMapper(IRepository<Holding> holdings, IRepository<Account> accounts)
    {
        _holdings = holdings;
        _accounts = accounts;
    }

    public TradeRecord ToRecord(Trade entity)
    {
        return new TradeRecord
        {
            Id = entity.Id,
            Date = entity.Date,
            Side = entity.Side,
            HoldingId = entity.Holding.Id,
            AccountId = entity.Account.Id,
            Quantity = entity.Quantity,
            UnitPrice = entity.UnitPrice,
            RealizedProfit = entity.RealizedProfit,
        };
    }

    public Trade ToEntity(TradeRecord record)
    {
        Holding holding = _holdings.FindById(record.HoldingId)
            ?? throw new RepositoryException(
                $"Lệnh {record.Id} tham chiếu tới vị thế {record.HoldingId} không tồn tại.");

        Account account = _accounts.FindById(record.AccountId)
            ?? throw new RepositoryException(
                $"Lệnh {record.Id} tham chiếu tới tài khoản {record.AccountId} không tồn tại.");

        return new Trade(
            record.Id, record.Date, record.Side, holding, account,
            record.Quantity, record.UnitPrice, record.RealizedProfit);
    }
}
