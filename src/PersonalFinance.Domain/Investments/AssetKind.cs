namespace PersonalFinance.Domain.Investments;

/// <summary>Loại tài sản đầu tư, dùng khi lưu xuống file và khi tạo lại đối tượng từ file.</summary>
public enum AssetKind
{
    Stock,
    Fund,
    Gold,
}
