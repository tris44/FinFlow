using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Services.Security;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>frm018_dang_ky: người mới tự tạo tài khoản và nhận một sổ riêng, rồi vào thẳng ứng dụng.</summary>
public class Frm018DangKyModel : PageBase
{
    public Frm018DangKyModel(AppServices app)
        : base(app)
    {
    }

    [BindProperty]
    public string? DisplayName { get; set; }

    [BindProperty]
    public string Username { get; set; } = string.Empty;

    [BindProperty]
    public string Password { get; set; } = string.Empty;

    [BindProperty]
    public string ConfirmPassword { get; set; } = string.Empty;

    [BindProperty]
    public bool AcceptTerms { get; set; }

    public IActionResult OnGet()
    {
        return App.Session.IsSignedIn ? RedirectToPage("/frm001_tong_quan") : Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        Registration? registration = null;
        if (!Run(
                () => registration = App.Registration.Register(DisplayName, Username, Password, ConfirmPassword, AcceptTerms),
                string.Empty))
        {
            Password = string.Empty;
            ConfirmPassword = string.Empty;
            return Page();
        }

        Success = null;
        await CookieSignIn.SignInAsync(HttpContext, registration!.Owner, registration.LedgerId, remember: false);
        return RedirectToPage("/frm001_tong_quan", new { moi = 1 });
    }
}
