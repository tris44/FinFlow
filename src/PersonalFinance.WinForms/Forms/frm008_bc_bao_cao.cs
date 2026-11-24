using PersonalFinance.Services;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Forms;

/// <summary>Form "Báo cáo": thu chi của một tháng và tài sản ròng hiện tại.</summary>
internal sealed class frm008_bc_bao_cao : ListFormBase
{
    private readonly ReportService _reportService;
    private readonly NumericUpDown _month = new() { Minimum = 1, Maximum = 12, Width = 50 };
    private readonly NumericUpDown _year = new() { Minimum = 2000, Maximum = 2100, Width = 70 };

    public frm008_bc_bao_cao(ReportService reportService, bool canModify)
        : base("Báo cáo thu chi và tài sản ròng", canModify)
    {
        _reportService = reportService;

        _month.Value = DateTime.Today.Month;
        _year.Value = DateTime.Today.Year;

        AddToolbarControl(new Label { Text = "Tháng", AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
        AddToolbarControl(_month);
        AddToolbarControl(new Label { Text = "Năm", AutoSize = true, Margin = new Padding(3, 8, 3, 3) });
        AddToolbarControl(_year);

        AddColumn("Chỉ tiêu");
        AddColumn("Giá trị", alignRight: true);

        _month.ValueChanged += (_, _) => Reload();
        _year.ValueChanged += (_, _) => Reload();

        Reload();
    }

    public override void Reload()
    {
        Grid.Rows.Clear();

        int month = (int)_month.Value;
        int year = (int)_year.Value;
        MonthlySummary monthly = _reportService.GetMonthlySummary(year, month);
        NetWorthSummary netWorth = _reportService.GetNetWorth();

        AddHeading($"THU CHI THÁNG {month}/{year}");
        AddLine("Tổng thu", monthly.TotalIncome);
        AddLine("Tổng chi", monthly.TotalExpense);
        AddLine("Chênh lệch (thu trừ chi)", monthly.Net);

        foreach (CategoryTotal category in monthly.ExpensesByCategory)
        {
            AddLine($"    Chi cho: {category.CategoryName}", category.Amount);
        }

        AddHeading("TÀI SẢN RÒNG HIỆN TẠI");
        AddLine("Tiền trong các tài khoản", netWorth.CashTotal);
        AddLine("Giá trị danh mục đầu tư", netWorth.InvestmentValue);
        AddLine("Tài sản ròng", netWorth.NetWorth);
        AddLine("Lãi/lỗ chưa thực hiện", netWorth.UnrealizedProfit);
        AddLine("Lãi/lỗ đã thực hiện", netWorth.RealizedProfit);
    }

    private void AddHeading(string text)
    {
        DataGridViewRow row = AddRow(Guid.Empty, text, string.Empty);
        row.DefaultCellStyle.BackColor = Color.Gainsboro;
    }

    private void AddLine(string label, decimal amount)
    {
        AddRow(Guid.Empty, label, DisplayText.Money(amount));
    }
}
