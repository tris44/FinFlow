namespace PersonalFinance.Domain.Entities;

/// <summary>Loại tài khoản, dùng khi lưu xuống file và khi tạo lại đối tượng từ file.</summary>
public enum AccountKind
{
    Cash,
    Bank,
    Credit,
    EWallet,
}
