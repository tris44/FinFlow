using Microsoft.Data.SqlClient;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Repositories;

namespace PersonalFinance.Infrastructure.Persistence.SqlServer;

/// <summary>
/// Nơi duy nhất mở kết nối và gửi câu lệnh tới SQL Server. Mọi repository đi qua lớp này.
/// - Bình thường: mỗi câu lệnh mở một kết nối riêng rồi đóng ngay.
/// - Bên trong <see cref="InTransaction"/>: mọi câu lệnh dùng chung một kết nối và một giao dịch CSDL,
///   nên hoặc tất cả được ghi (Commit), hoặc không câu nào được ghi (Rollback).
/// Mọi câu lệnh đều truyền dữ liệu qua tham số (@Ten), không bao giờ ghép chuỗi: chống SQL Injection.
/// </summary>
internal sealed class SqlServerSession
{
    private readonly string _connectionString;
    private SqlConnection? _connection;
    private SqlTransaction? _transaction;

    public SqlServerSession(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    /// <summary>Chạy câu SELECT, đọc từng dòng kết quả thành một đối tượng.</summary>
    public List<TRow> Query<TRow>(string sql, Action<SqlParameterCollection>? bind, Func<SqlDataReader, TRow> readRow)
    {
        return Run(sql, bind, command =>
        {
            var rows = new List<TRow>();
            using SqlDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                try
                {
                    rows.Add(readRow(reader));
                }
                catch (DomainException ex)
                {
                    // Dữ liệu trong CSDL vi phạm quy tắc nghiệp vụ: đây là lỗi dữ liệu, không phải lỗi người dùng.
                    throw new RepositoryException($"Dữ liệu trong cơ sở dữ liệu không hợp lệ: {ex.Message}", ex);
                }
            }

            return rows;
        });
    }

    /// <summary>Chạy câu INSERT / UPDATE / DELETE, trả về số dòng bị ảnh hưởng.</summary>
    public int NonQuery(string sql, Action<SqlParameterCollection>? bind = null)
    {
        return Run(sql, bind, command => command.ExecuteNonQuery());
    }

    /// <summary>
    /// Chạy <paramref name="work"/> trong một giao dịch CSDL. Nếu đã đang ở trong một giao dịch
    /// thì tham gia giao dịch đó (không mở giao dịch lồng).
    /// </summary>
    public void InTransaction(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);

        if (_transaction is not null)
        {
            work();
            return;
        }

        using SqlConnection connection = OpenConnection();
        using SqlTransaction transaction = BeginTransaction(connection);
        _connection = connection;
        _transaction = transaction;

        try
        {
            work();
            transaction.Commit();
        }
        catch (Exception ex)
        {
            RollbackKeepingOriginalError(transaction, ex);

            if (ex is SqlException sqlException)
            {
                throw Translate(sqlException);
            }

            throw;
        }
        finally
        {
            _transaction = null;
            _connection = null;
        }
    }

    private T Run<T>(string sql, Action<SqlParameterCollection>? bind, Func<SqlCommand, T> execute)
    {
        try
        {
            if (_connection is not null && _transaction is not null)
            {
                using var commandInTransaction = new SqlCommand(sql, _connection, _transaction);
                bind?.Invoke(commandInTransaction.Parameters);
                return execute(commandInTransaction);
            }

            using SqlConnection connection = OpenConnection();
            using var command = new SqlCommand(sql, connection);
            bind?.Invoke(command.Parameters);
            return execute(command);
        }
        catch (SqlException ex)
        {
            throw Translate(ex);
        }
    }

    private SqlConnection OpenConnection()
    {
        var connection = new SqlConnection(_connectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch (SqlException ex)
        {
            connection.Dispose();
            throw new RepositoryException(
                "Không kết nối được SQL Server. Hãy kiểm tra LocalDB đã được cài (lệnh: sqllocaldb info) "
                + $"và chuỗi kết nối trong appsettings.json. Chi tiết: {ex.Message}",
                ex);
        }
    }

    private static SqlTransaction BeginTransaction(SqlConnection connection)
    {
        try
        {
            return connection.BeginTransaction();
        }
        catch (SqlException ex)
        {
            throw Translate(ex);
        }
    }

    /// <summary>
    /// Huỷ giao dịch. Nếu chính lệnh huỷ cũng lỗi (ví dụ server đã tự huỷ vì mất kết nối)
    /// thì ghi kèm lỗi đó vào ngoại lệ gốc, để lỗi gốc vẫn là thứ được báo lên.
    /// </summary>
    private static void RollbackKeepingOriginalError(SqlTransaction transaction, Exception originalError)
    {
        try
        {
            transaction.Rollback();
        }
        catch (Exception rollbackError) when (rollbackError is SqlException or InvalidOperationException)
        {
            originalError.Data["RollbackError"] = rollbackError.Message;
        }
    }

    /// <summary>Đổi lỗi kỹ thuật của SQL Server thành ngoại lệ của chương trình, kèm lời giải thích dễ hiểu.</summary>
    private static RepositoryException Translate(SqlException ex)
    {
        string meaning = ex.Number switch
        {
            547 => "Thao tác vi phạm ràng buộc dữ liệu (khoá ngoại hoặc điều kiện CHECK)",
            2601 or 2627 => "Dữ liệu bị trùng với một bản ghi đã có",
            1205 => "Cơ sở dữ liệu đang bận, hãy thử lại",
            _ => "Lỗi cơ sở dữ liệu",
        };

        return new RepositoryException($"{meaning} (mã {ex.Number}): {ex.Message}", ex);
    }
}
