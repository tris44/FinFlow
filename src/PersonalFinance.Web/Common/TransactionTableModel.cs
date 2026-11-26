using Microsoft.AspNetCore.Html;
using PersonalFinance.Domain.Entities;

namespace PersonalFinance.Web.Common;

/// <summary>Dữ liệu cho bảng giao dịch dùng chung (_TransactionTable). DeleteForm có thì hiện thêm cột nút xoá.</summary>
public sealed record TransactionTableModel(
    IReadOnlyList<Transaction> Rows,
    string EmptyText = "Không có giao dịch nào.",
    Func<Transaction, IHtmlContent>? DeleteForm = null);
