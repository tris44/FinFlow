using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Services;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>
/// frm002_dm_tai_khoan: danh mục tài khoản dạng Master–Detail.
/// Bên trái là danh sách tài khoản (master); chọn một tài khoản thì bên phải hiện chi tiết và giao dịch của nó (detail).
/// </summary>
public class Frm002DmTaiKhoanModel : PageBase
{
    public Frm002DmTaiKhoanModel(AppServices app)
        : base(app)
    {
    }

    [BindProperty(SupportsGet = true)]
    public Guid? Id { get; set; }

    [BindProperty]
    public NewAccountInput Input { get; set; } = new();

    [BindProperty]
    public string? NewName { get; set; }

    public IReadOnlyList<Account> Accounts { get; private set; } = [];

    public Account? Selected { get; private set; }

    public IReadOnlyList<Transaction> SelectedTransactions { get; private set; } = [];

    public void OnGet()
    {
        Load();
    }

    public IActionResult OnPostCreate()
    {
        // Báo lỗi ngay tại ô nhập (giống ErrorProvider của WinForms) trước khi gọi Service.
        if (string.IsNullOrWhiteSpace(Input.Name))
        {
            FieldError("Input.Name", "Hãy nhập tên tài khoản.");
        }

        if (Input.Kind == AccountKind.Bank && string.IsNullOrWhiteSpace(Input.BankName))
        {
            FieldError("Input.BankName", "Tài khoản ngân hàng cần tên ngân hàng.");
        }

        if (Input.Kind == AccountKind.Credit && (Input.CreditLimit is null || Input.CreditLimit <= 0))
        {
            FieldError("Input.CreditLimit", "Thẻ tín dụng cần hạn mức lớn hơn 0.");
        }

        Account? created = null;
        if (ModelState.IsValid && Run(
                () => created = App.Accounts.Create(
                    Input.Kind,
                    Input.Name,
                    Input.OpeningBalance,
                    Input.Kind == AccountKind.Bank ? Input.BankName : null,
                    Input.Kind == AccountKind.Credit ? Input.CreditLimit : null),
                $"Đã thêm tài khoản '{Input.Name}'."))
        {
            return RedirectToPage(new { id = created!.Id });
        }

        Load();
        return Page();
    }

    public IActionResult OnPostRename(Guid id)
    {
        if (Run(() => App.Accounts.Rename(id, NewName ?? string.Empty), "Đã đổi tên tài khoản."))
        {
            return RedirectToPage(new { id });
        }

        Id = id;
        Load();
        return Page();
    }

    public IActionResult OnPostDelete(Guid id)
    {
        if (Run(() => App.Accounts.Delete(id), "Đã xoá tài khoản."))
        {
            return RedirectToPage();
        }

        Id = id;
        Load();
        return Page();
    }

    private void Load()
    {
        Accounts = App.Accounts.GetAll();
        Selected = Accounts.FirstOrDefault(a => a.Id == Id) ?? Accounts.FirstOrDefault();
        if (Selected is not null)
        {
            SelectedTransactions = App.Transactions.Search(new TransactionFilter(AccountId: Selected.Id));
        }
    }

    public sealed class NewAccountInput
    {
        public AccountKind Kind { get; set; } = AccountKind.Cash;

        public string Name { get; set; } = string.Empty;

        public decimal OpeningBalance { get; set; }

        public string? BankName { get; set; }

        public decimal? CreditLimit { get; set; }
    }
}
