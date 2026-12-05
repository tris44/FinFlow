using System.Security.Claims;
using PersonalFinance.Infrastructure.Persistence;

namespace PersonalFinance.Web.Composition;

/// <summary>
/// Sổ của lượt yêu cầu này, đọc từ cookie đăng nhập. Chưa đăng nhập (trang đăng nhập, đăng ký) thì là sổ gốc.
/// Mọi kho dữ liệu của lượt yêu cầu đều mở trên sổ này, nên người dùng không bao giờ thấy dữ liệu của sổ khác.
/// </summary>
public sealed record CurrentLedger(Guid Id, IDataStore Store)
{
    /// <summary>Tên claim trong cookie đăng nhập giữ mã sổ.</summary>
    public const string ClaimType = "pf:ledger";

    public static CurrentLedger From(ClaimsPrincipal? user, ILedgerCatalog ledgers)
    {
        string? claim = user?.FindFirstValue(ClaimType);
        Guid id = Guid.TryParse(claim, out Guid parsed) ? parsed : LedgerIds.Default;

        // Sổ không còn (bản chạy thử vừa khởi động lại): dùng sổ gốc; SessionLoader không tìm thấy
        // người dùng trong sổ gốc nên sẽ đăng xuất và đưa về trang đăng nhập.
        IDataStore? store = ledgers.Open(id);
        return store is not null
            ? new CurrentLedger(id, store)
            : new CurrentLedger(LedgerIds.Default, ledgers.Open(LedgerIds.Default)!);
    }
}
