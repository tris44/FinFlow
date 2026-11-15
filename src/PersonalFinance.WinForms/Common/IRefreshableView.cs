namespace PersonalFinance.WinForms.Common;

/// <summary>Màn hình con có thể nạp lại dữ liệu khi người dùng chuyển sang tab của nó.</summary>
internal interface IRefreshableView
{
    void Reload();
}
