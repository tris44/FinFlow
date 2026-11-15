using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.Json;

/// <summary>
/// Kho lưu một loại đối tượng vào một file JSON.
/// Đọc toàn bộ file một lần khi mở; mỗi lần thêm/sửa/xoá thì ghi lại toàn bộ file.
/// </summary>
internal sealed class JsonRepository<TEntity, TRecord> : IRepository<TEntity>
    where TEntity : class, IEntity
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string _filePath;
    private readonly IEntityMapper<TEntity, TRecord> _mapper;
    private readonly List<TEntity> _items;

    public JsonRepository(string filePath, IEntityMapper<TEntity, TRecord> mapper)
    {
        _filePath = filePath;
        _mapper = mapper;
        _items = Load();
    }

    public IReadOnlyList<TEntity> GetAll()
    {
        return _items.ToList();
    }

    public TEntity? FindById(Guid id)
    {
        return _items.Find(item => item.Id == id);
    }

    public void Add(TEntity item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (FindById(item.Id) is not null)
        {
            throw new InvalidOperationException($"Đã tồn tại đối tượng có mã {item.Id}.");
        }

        _items.Add(item);
        Save();
    }

    public void Update(TEntity item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int index = _items.FindIndex(existing => existing.Id == item.Id);
        if (index < 0)
        {
            throw new InvalidOperationException($"Không tìm thấy đối tượng có mã {item.Id} để cập nhật.");
        }

        _items[index] = item;
        Save();
    }

    public void Remove(Guid id)
    {
        if (_items.RemoveAll(item => item.Id == id) > 0)
        {
            Save();
        }
    }

    private List<TEntity> Load()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        try
        {
            string json = File.ReadAllText(_filePath);
            List<TRecord> records = JsonSerializer.Deserialize<List<TRecord>>(json, JsonOptions) ?? [];
            return records.Select(_mapper.ToEntity).ToList();
        }
        catch (JsonException ex)
        {
            throw new RepositoryException($"File dữ liệu '{_filePath}' sai định dạng JSON: {ex.Message}", ex);
        }
        catch (DomainException ex)
        {
            throw new RepositoryException($"File dữ liệu '{_filePath}' chứa dữ liệu không hợp lệ: {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new RepositoryException($"Không đọc được file dữ liệu '{_filePath}': {ex.Message}", ex);
        }
    }

    private void Save()
    {
        try
        {
            List<TRecord> records = _items.Select(_mapper.ToRecord).ToList();
            string json = JsonSerializer.Serialize(records, JsonOptions);

            // Ghi ra file tạm rồi mới đổi tên đè lên file thật:
            // nếu mất điện giữa chừng thì file thật vẫn còn nguyên bản cũ.
            string tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, json);
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new RepositoryException($"Không ghi được file dữ liệu '{_filePath}': {ex.Message}", ex);
        }
    }
}
