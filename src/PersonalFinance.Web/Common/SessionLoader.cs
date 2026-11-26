using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using PersonalFinance.Domain.Security;
using PersonalFinance.Infrastructure.Persistence;
using PersonalFinance.Services.Security;

namespace PersonalFinance.Web.Common;

/// <summary>
/// Chạy ở đầu mỗi lượt yêu cầu: đọc cookie đăng nhập, nạp người dùng từ CSDL rồi đưa vào
/// <see cref="UserSession"/> của lượt này. Nhờ vậy các Service vẫn kiểm tra quyền y như bản WinForms.
/// Nạp lại từ CSDL (không tin vai trò ghi trong cookie) để đổi vai trò có hiệu lực ngay.
/// </summary>
public sealed class SessionLoader
{
    private readonly RequestDelegate _next;

    public SessionLoader(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IDataStore store, UserSession session)
    {
        string? id = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id is not null)
        {
            User? user = Guid.TryParse(id, out Guid userId) ? store.Users.FindById(userId) : null;
            if (user is null)
            {
                await context.SignOutAsync();
                context.Response.Redirect("/dang-nhap");
                return;
            }

            session.SignIn(user);
        }

        await _next(context);
    }
}
