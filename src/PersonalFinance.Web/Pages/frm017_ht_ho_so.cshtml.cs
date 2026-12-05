using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>
/// frm017_ht_ho_so: hồ sơ của người đang đăng nhập. Ai cũng dùng được (kể cả người xem):
/// đổi tên hiển thị, đổi mật khẩu (phải nhập đúng mật khẩu hiện tại).
/// </summary>
public class Frm017HtHoSoModel : PageBase
{
    public Frm017HtHoSoModel(AppServices app)
        : base(app)
    {
    }

    [BindProperty]
    public string? DisplayName { get; set; }

    [BindProperty]
    public string? CurrentPassword { get; set; }

    [BindProperty]
    public string? NewPassword { get; set; }

    [BindProperty]
    public string? ConfirmPassword { get; set; }

    public void OnGet()
    {
        DisplayName = App.Session.CurrentUser?.DisplayName;
    }

    public IActionResult OnPostName()
    {
        if (Run(() => App.Auth.UpdateDisplayName(DisplayName), "Đã đổi tên hiển thị."))
        {
            return RedirectToPage();
        }

        return Page();
    }

    public IActionResult OnPostPassword()
    {
        if (string.IsNullOrEmpty(CurrentPassword))
        {
            FieldError(nameof(CurrentPassword), "Hãy nhập mật khẩu hiện tại.");
        }

        if (string.IsNullOrEmpty(NewPassword))
        {
            FieldError(nameof(NewPassword), "Hãy nhập mật khẩu mới.");
        }
        else if (NewPassword != ConfirmPassword)
        {
            FieldError(nameof(ConfirmPassword), "Hai lần nhập mật khẩu mới chưa khớp.");
        }

        if (ModelState.IsValid && Run(() => App.Auth.ChangePassword(CurrentPassword!, NewPassword!), "Đã đổi mật khẩu. Lần đăng nhập sau dùng mật khẩu mới."))
        {
            return RedirectToPage();
        }

        DisplayName = App.Session.CurrentUser?.DisplayName;
        return Page();
    }
}
