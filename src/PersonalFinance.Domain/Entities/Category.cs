using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Entities;

/// <summary>Danh mục thu/chi do người dùng đặt, ví dụ "Lương", "Ăn uống".</summary>
public class Category : IEntity
{
    public Category(Guid id, string name, CategoryKind kind)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Mã danh mục không hợp lệ.");
        }

        Id = id;
        Name = NormalizeName(name);
        Kind = kind;
    }

    public Guid Id { get; }

    public string Name { get; private set; }

    /// <summary>Thu hay chi. Không đổi được sau khi tạo để các giao dịch cũ không bị sai nghĩa.</summary>
    public CategoryKind Kind { get; }

    public void Rename(string newName)
    {
        Name = NormalizeName(newName);
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Tên danh mục không được để trống.");
        }

        return name.Trim();
    }
}
