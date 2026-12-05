using Microsoft.AspNetCore.Html;
using PersonalFinance.Domain.Entities;

namespace PersonalFinance.Web.Common;

/// <summary>
/// Dữ liệu cho bảng giao dịch dùng chung (_TransactionTable). Bảng xếp theo ngày, mỗi ngày có dòng tổng thu, tổng chi.
/// DeleteForm có thì hiện thêm cột nút xoá. DayTotalsFrom: danh sách dùng để cộng tổng mỗi ngày
/// (VD toàn bộ kết quả lọc, không chỉ trang đang xem); bỏ trống thì cộng trên chính Rows.
/// </summary>
public sealed record TransactionTableModel(
    IReadOnlyList<Transaction> Rows,
    string EmptyText = "Không có giao dịch nào.",
    Func<Transaction, IHtmlContent>? DeleteForm = null,
    IReadOnlyList<Transaction>? DayTotalsFrom = null);
