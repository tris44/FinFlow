namespace PersonalFinance.Domain.Entities;

/// <summary>Mọi đối tượng cần lưu trữ đều có một mã định danh duy nhất.</summary>
public interface IEntity
{
    Guid Id { get; }
}
