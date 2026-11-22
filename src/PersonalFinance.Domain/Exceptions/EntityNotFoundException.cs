namespace PersonalFinance.Domain.Exceptions;

/// <summary>Ném ra khi không tìm thấy đối tượng theo mã (ví dụ: tài khoản đã bị xoá).</summary>
public class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string entityLabel, Guid id)
        : base($"Không tìm thấy {entityLabel} đã chọn.")
    {
        EntityLabel = entityLabel;
        Id = id;
    }

    public string EntityLabel { get; }

    public Guid Id { get; }
}
