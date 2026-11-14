namespace PersonalFinance.Domain.Entities;

/// <summary>Loại giao dịch, dùng khi lưu xuống file và khi tạo lại đối tượng từ file.</summary>
public enum TransactionKind
{
    Income,
    Expense,
    Transfer,
}
