using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.WinForms.Common;

/// <summary>
/// Nơi duy nhất tầng giao diện bắt lỗi nghiệp vụ và lỗi lưu trữ rồi đổi thành hộp thoại thông báo.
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
        catch (RepositoryException ex)
        {
            MessageBox.Show(owner, ex.Message, "Lỗi lưu dữ liệu", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
