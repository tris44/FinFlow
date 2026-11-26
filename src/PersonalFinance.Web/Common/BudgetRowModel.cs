using PersonalFinance.Services;

namespace PersonalFinance.Web.Common;

/// <summary>Dữ liệu cho một dòng ngân sách (_BudgetRow). MonthValue để giữ tháng đang xem sau khi sửa, xoá.</summary>
public sealed record BudgetRowModel(BudgetSummary Summary, bool ShowActions = false, string? MonthValue = null);
