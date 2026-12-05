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

    /// <summary>Ghi nhớ đăng nhập: cookie còn sau khi tắt trình duyệt (7 ngày). Không chọn thì tắt trình duyệt là phải đăng nhập lại.</summary>
    [BindProperty]
    public bool RememberMe { get; set; }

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

        Success = null; // trang Tổng quan đã chào theo tên hiển thị, không cần thêm thông báo

        // Ghi cookie đăng nhập: chỉ chứa mã người dùng. Mỗi lượt sau, SessionLoader nạp lại người dùng từ CSDL.
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user!.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);
        var properties = new AuthenticationProperties
        {
            IsPersistent = RememberMe,
            ExpiresUtc = RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : null,
        };
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity), properties);

        return Url.IsLocalUrl(ReturnUrl) ? LocalRedirect(ReturnUrl) : RedirectToPage("/frm001_tong_quan");
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        App.Auth.Logout();
        await HttpContext.SignOutAsync();
        return RedirectToPage();
    }
}
