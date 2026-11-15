namespace PersonalFinance.Infrastructure.Persistence.Json;

/// <summary>
/// Chuyển qua lại giữa đối tượng nghiệp vụ (có hành vi, có liên kết tới đối tượng khác)
/// và bản ghi phẳng (chỉ gồm dữ liệu thô và mã định danh) để ghi xuống file.
/// </summary>
internal interface IEntityMapper<TEntity, TRecord>
{
    TRecord ToRecord(TEntity entity);

    TEntity ToEntity(TRecord record);
}
