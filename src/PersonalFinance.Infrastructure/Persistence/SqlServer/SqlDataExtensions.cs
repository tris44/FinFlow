using System.Data;
using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>Các hàm tiện ích để thêm tham số vào câu lệnh và đọc giá trị từ kết quả truy vấn.</summary>
internal static class SqlDataExtensions
{
    // ---------- Thêm tham số ----------

    public static void AddGuid(this SqlParameterCollection parameters, string name, Guid? value)
    {
        parameters.Add(name, SqlDbType.UniqueIdentifier).Value = value.HasValue ? value.Value : DBNull.Value;
    }

    public static void AddText(this SqlParameterCollection parameters, string name, string? value, int size)
    {
        parameters.Add(name, SqlDbType.NVarChar, size).Value = (object?)value ?? DBNull.Value;
    }

    public static void AddDecimal(this SqlParameterCollection parameters, string name, decimal? value)
    {
        SqlParameter parameter = parameters.Add(name, SqlDbType.Decimal);
        parameter.Precision = 28;
        parameter.Scale = 10;
        parameter.Value = value.HasValue ? value.Value : DBNull.Value;
    }

    public static void AddInt(this SqlParameterCollection parameters, string name, int value)
    {
        parameters.Add(name, SqlDbType.Int).Value = value;
    }

    public static void AddDate(this SqlParameterCollection parameters, string name, DateOnly value)
    {
        parameters.Add(name, SqlDbType.Date).Value = value.ToDateTime(TimeOnly.MinValue);
    }

    public static void AddNullableDate(this SqlParameterCollection parameters, string name, DateOnly? value)
    {
        parameters.Add(name, SqlDbType.Date).Value = value.HasValue ? value.Value.ToDateTime(TimeOnly.MinValue) : DBNull.Value;
    }

    // ---------- Đọc giá trị theo tên cột ----------

    public static Guid ReadGuid(this SqlDataReader reader, string column)
    {
        return reader.GetGuid(reader.GetOrdinal(column));
    }

    public static Guid? ReadNullableGuid(this SqlDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetGuid(ordinal);
    }

    public static string ReadString(this SqlDataReader reader, string column)
    {
        return reader.GetString(reader.GetOrdinal(column));
    }

    public static string? ReadNullableString(this SqlDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    public static decimal ReadDecimal(this SqlDataReader reader, string column)
    {
        return reader.GetDecimal(reader.GetOrdinal(column));
    }

    public static decimal? ReadNullableDecimal(this SqlDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetDecimal(ordinal);
    }

    public static int ReadInt(this SqlDataReader reader, string column)
    {
        return reader.GetInt32(reader.GetOrdinal(column));
    }

    public static DateOnly ReadDate(this SqlDataReader reader, string column)
    {
        return DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal(column)));
    }

    public static DateOnly? ReadNullableDate(this SqlDataReader reader, string column)
    {
        int ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : DateOnly.FromDateTime(reader.GetDateTime(ordinal));
    }

    /// <summary>Đọc một cột chữ (ví dụ "Cash") thành giá trị enum tương ứng.</summary>
    public static TEnum ReadEnum<TEnum>(this SqlDataReader reader, string column)
        where TEnum : struct, Enum
    {
        string text = reader.ReadString(column);
        if (!Enum.TryParse(text, ignoreCase: false, out TEnum value) || !Enum.IsDefined(value))
        {
            throw new RepositoryException($"Giá trị '{text}' ở cột {column} không hợp lệ.");
        }

        return value;
    }
}
