using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Security;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>frm000_dang_nhap: đăng nhập và đăng xuất.</summary>
public class Frm000DangNhapModel : PageBase
{
    public Frm000DangNhapModel(AppServices app)
        : base(app)
    {
    }

    [BindProperty]
    public string Username { get; set; } = string.Empty;

    [BindProperty]
    public string Password { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public IActionResult OnGet()
    {
        return App.Session.IsSignedIn ? RedirectToPage("/frm001_tong_quan") : Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        User? user = null;
        // AuthService kiểm tra mật khẩu đã băm; sai tên hay sai mật khẩu đều cùng một câu báo lỗi.
        if (!Run(() => user = App.Auth.Login(Username, Password), $"Xin chào {Username}!"))
        {
            Password = string.Empty;
            return Page();
        }

        // Ghi cookie đăng nhập: chỉ chứa mã người dùng. Mỗi lượt sau, SessionLoader nạp lại người dùng từ CSDL.
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user!.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));

        return Url.IsLocalUrl(ReturnUrl) ? LocalRedirect(ReturnUrl) : RedirectToPage("/frm001_tong_quan");
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        App.Auth.Logout();
        await HttpContext.SignOutAsync();
        return RedirectToPage();
    }
}
