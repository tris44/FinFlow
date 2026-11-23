namespace PersonalFinance.Domain.Repositories;

/// <summary>
/// Hợp đồng "làm trọn gói": mọi lệnh ghi bên trong <see cref="Execute"/> được lưu cùng nhau,
/// hoặc nếu có một lệnh hỏng thì không lệnh nào được lưu (giao dịch CSDL, tính chất ACID).
/// Services dùng interface này khi một thao tác phải ghi nhiều bảng, ví dụ ghi giao dịch và số dư mới.
/// </summary>
public interface IUnitOfWork
{
    void Execute(Action work);
}
