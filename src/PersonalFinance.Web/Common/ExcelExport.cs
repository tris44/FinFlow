using PersonalFinance.Domain.Entities;

namespace PersonalFinance.Web.Common;

/// <summary>Dựng các trang tính Excel dùng chung cho trang Thu chi và trang Báo cáo.</summary>
public static class ExcelExport
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>Thêm trang "Giao dịch": mỗi dòng một giao dịch, số tiền âm là chi, dương là thu, chuyển khoản không dấu.</summary>
    public static XlsxWriter AddTransactions(this XlsxWriter writer, string sheetName, IEnumerable<Transaction> transactions)
    {
        IEnumerable<object?[]> rows = transactions.Select(t => new object?[]
        {
            t.Date,
            Format.Of(t.Kind),
            t.MainAccount.Name,
            t.CounterpartyName,
            t.Note ?? string.Empty,
            t.Kind is TransactionKind.Expense or TransactionKind.AdjustDown ? -t.Amount : t.Amount,
        });
        return writer.AddSheet(
            sheetName,
            ["Ngày", "Loại", "Tài khoản", "Hạng mục / Tài khoản đến", "Ghi chú", $"Số tiền ({Format.CurrencyCode})"],
            rows,
            [12, 14, 24, 26, 34, 18]);
    }
}
