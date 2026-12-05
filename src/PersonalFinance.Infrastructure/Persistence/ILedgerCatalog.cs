using PersonalFinance.Domain.Security;

namespace PersonalFinance.Infrastructure.Persistence;

/// <summary>
/// Các sổ của hệ thống. Mỗi người tự đăng ký có một sổ riêng; dữ liệu của sổ này không bao giờ lẫn sang sổ khác
/// vì mỗi sổ là một bộ kho riêng (một CSDL riêng với SQL Server).
/// </summary>
public interface ILedgerCatalog
{
    /// <summary>Danh bạ đăng nhập: tên đăng nhập nào thuộc sổ nào.</summary>
    ILedgerDirectory Directory { get; }

    /// <summary>Tạo sổ mới cho người đăng ký.</summary>
    ILedgerProvisioner Provisioner { get; }

    /// <summary>Mở bộ kho của một sổ; null nếu không có sổ này (VD bản chạy thử vừa khởi động lại).</summary>
    IDataStore? Open(Guid ledgerId);
}

/// <summary>Mã các sổ đặc biệt.</summary>
public static class LedgerIds
{
    /// <summary>Sổ có sẵn từ trước khi có chức năng đăng ký: CSDL trong chuỗi kết nối, hoặc bộ dữ liệu mẫu.</summary>
    public static readonly Guid Default = new("00000000-0000-0000-0000-000000000001");
}
