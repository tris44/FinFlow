using PersonalFinance.Domain.Entities;

namespace PersonalFinance.Domain.Security;

/// <summary>
/// Tạo sổ mới cho người vừa đăng ký. Bản SQL Server tạo một CSDL riêng cho sổ;
/// bản chạy thử tạo một bộ kho riêng trong bộ nhớ. Service không cần biết là cách nào.
/// </summary>
public interface ILedgerProvisioner
{
    /// <summary>
    /// Tạo sổ trống mang mã <paramref name="ledgerId"/>, ghi sẵn chủ sổ và các danh mục cho trước.
    /// Ném ngoại lệ nếu không tạo được (khi đó không để lại người dùng nào trong sổ).
    /// </summary>
    void Create(Guid ledgerId, User owner, IReadOnlyList<Category> categories);

    /// <summary>Dọn sổ khi đăng ký hỏng giữa chừng. Không có sổ này thì bỏ qua.</summary>
    void Delete(Guid ledgerId);
}
