using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Common;

/// <summary>
/// Lớp cha của mọi trang. Giữ bộ service của lượt yêu cầu này và cung cấp <see cref="Run"/>:
/// chạy một thao tác, bắt lỗi nghiệp vụ và đổi thành thông báo tiếng Việt (giống UiActions bản WinForms).
/// </summary>
public abstract class PageBase : PageModel
{
    protected PageBase(AppServices app)
    {
        App = app;
    }

    public AppServices App { get; }

    /// <summary>Thông báo hiển thị ở lượt sau (sau khi chuyển trang).</summary>
    [TempData]
    public string? Success { get; set; }

    [TempData]
    public string? Alerts { get; set; }

    /// <summary>
    /// Chạy một thao tác ghi. Thành công: lưu thông báo và cảnh báo ngân sách (nếu có), trả về true.
    /// Lỗi nghiệp vụ hoặc không có quyền: thêm lỗi vào ModelState để trang hiển thị lại, trả về false.
    /// </summary>
    protected bool Run(Action action, string successMessage)
    {
        try
        {
            action();
            Success = successMessage;
            if (App.BudgetAlerts.Messages.Count > 0)
            {
                Alerts = string.Join("\n", App.BudgetAlerts.Messages);
            }

            return true;
        }
        catch (PermissionDeniedException ex)
        {
            ModelState.AddModelError(string.Empty, "Không có quyền: " + ex.Message);
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch (AppException ex)
        {
            ModelState.AddModelError(string.Empty, "Lỗi hệ thống: " + ex.Message);
        }

        return false;
    }

    /// <summary>Lỗi gắn vào đúng ô nhập (giống ErrorProvider của WinForms).</summary>
    protected void FieldError(string field, string message)
    {
        ModelState.AddModelError(field, message);
    }

    protected IActionResult BackToSelf(object? routeValues = null)
    {
        return RedirectToPage(routeValues);
    }
}
