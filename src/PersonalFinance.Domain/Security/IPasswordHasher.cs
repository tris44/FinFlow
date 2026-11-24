namespace PersonalFinance.Domain.Security;

/// <summary>
/// Hợp đồng băm mật khẩu. Băm là biến đổi MỘT CHIỀU: từ mật khẩu tính ra được mã băm,
/// nhưng từ mã băm không suy ngược ra mật khẩu. Kiểm tra mật khẩu = băm lại rồi so sánh.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string passwordHash);
}
