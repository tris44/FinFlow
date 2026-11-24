using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.WinForms.Common;

/// <summary>
/// Nơi duy nhất tầng giao diện bắt các ngoại lệ thuộc cây AppException rồi đổi thành hộp thoại thông báo.
/// </summary>
internal static class UiActions
{
    /// <summary>Chạy một thao tác; trả về false nếu thao tác bị từ chối hoặc lưu thất bại.</summary>
    public static bool Run(IWin32Window? owner, Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (DomainException ex)
        {
            MessageBox.Show(owner, ex.Message, "Không thực hiện được", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        catch (PermissionDeniedException ex)
        {
            MessageBox.Show(owner, ex.Message, "Không có quyền", MessageBoxButtons.OK, MessageBoxIcon.Stop);
            return false;
        }
        catch (AppException ex)
        {
            // Các lỗi còn lại trong cây ngoại lệ của chương trình: lỗi đọc/ghi dữ liệu, cấu hình...
            MessageBox.Show(owner, ex.Message, "Lỗi dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    public static bool Confirm(IWin32Window? owner, string question)
    {
        DialogResult answer = MessageBox.Show(
            owner, question, "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        return answer == DialogResult.Yes;
    }

    public static void Inform(IWin32Window? owner, string message)
    {
        MessageBox.Show(owner, message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
