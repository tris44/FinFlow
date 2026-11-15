using PersonalFinance.Domain.Entities;

namespace PersonalFinance.Services.Alerts;

/// <summary>Nội dung một lần cảnh báo ngân sách gửi tới các bên đăng ký.</summary>
/// <param name="Budget">Ngân sách bị chạm ngưỡng.</param>
/// <param name="Spent">Tổng đã chi trong tháng của ngân sách đó.</param>
/// <param name="Status">Warning (chạm ngưỡng) hoặc Exceeded (vượt hạn mức).</param>
public sealed record BudgetAlert(Budget Budget, decimal Spent, BudgetStatus Status);
