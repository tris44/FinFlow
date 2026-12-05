namespace PersonalFinance.Domain.Security;

/// <summary>
/// Danh bạ đăng nhập của cả hệ thống: tên đăng nhập nào thuộc sổ nào.
/// Mỗi người tự đăng ký có một sổ riêng, dữ liệu tách hẳn với sổ khác; thành viên do chủ sổ thêm thì thuộc sổ của chủ sổ.
/// Tên đăng nhập là duy nhất trên toàn hệ thống, không phân biệt hoa thường.
/// </summary>
public interface ILedgerDirectory
{
    /// <summary>Mã sổ chứa tên đăng nhập này; null nếu chưa ai dùng tên này.</summary>
    Guid? FindLedger(string username);

    /// <summary>
    /// Ghi tên đăng nhập vào sổ <paramref name="ledgerId"/>.
    /// Trả về false (không ghi gì) nếu tên đã có người dùng, kể cả ở sổ khác.
    /// </summary>
    bool TryRegister(string username, Guid ledgerId);

    /// <summary>Xoá tên đăng nhập khỏi danh bạ (khi xoá thành viên). Tên không có thì bỏ qua.</summary>
    void Unregister(string username);
}
