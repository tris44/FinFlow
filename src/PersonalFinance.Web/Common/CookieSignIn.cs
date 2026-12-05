using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using PersonalFinance.Domain.Security;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Common;

/// <summary>Ghi cookie đăng nhập, dùng chung cho trang đăng nhập và trang đăng ký.</summary>
public static class CookieSignIn
{
    /// <summary>
    /// Cookie chỉ chứa mã người dùng và mã sổ. Mỗi lượt sau, SessionLoader nạp lại người dùng từ đúng sổ đó.
    /// </summary>
    /// <param name="remember">Ghi nhớ 7 ngày; không chọn thì tắt trình duyệt là phải đăng nhập lại.</param>
    public static Task SignInAsync(HttpContext context, User user, Guid ledgerId, bool remember)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(CurrentLedger.ClaimType, ledgerId.ToString()),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);
        var properties = new AuthenticationProperties
        {
            IsPersistent = remember,
            ExpiresUtc = remember ? DateTimeOffset.UtcNow.AddDays(7) : null,
        };
        return context.SignInAsync(new ClaimsPrincipal(identity), properties);
    }
}
