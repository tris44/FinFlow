using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Infrastructure.Security;

/// <summary>
/// Băm mật khẩu bằng PBKDF2-SHA256 (có sẵn trong .NET), kèm "muối" ngẫu nhiên cho từng mật khẩu.
/// Kết quả lưu dạng: PBKDF2-SHA256$số_vòng$muối_base64$mã_băm_base64
/// - Muối: hai người cùng mật khẩu vẫn ra hai mã băm khác nhau.
/// - Lặp 100.000 vòng: làm chậm việc đoán thử hàng loạt mật khẩu.
/// </summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const string Algorithm = "PBKDF2-SHA256";
    private const int Iterations = 100_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string Hash(string password)
    {
        ArgumentNullException.ThrowIfNull(password);

        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Derive(password, salt, Iterations);

        return string.Join(
            '$',
            Algorithm,
            Iterations.ToString(CultureInfo.InvariantCulture),
            Convert.ToBase64String(salt),
            Convert.ToBase64String(hash));
    }

    public bool Verify(string password, string passwordHash)
    {
        if (password is null || string.IsNullOrWhiteSpace(passwordHash))
        {
            return false;
        }

        string[] parts = passwordHash.Split('$');
        if (parts.Length != 4
            || parts[0] != Algorithm
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int iterations)
            || iterations <= 0)
        {
            return false;
        }

        byte[] salt;
        byte[] expected;
        try
        {
            salt = Convert.FromBase64String(parts[2]);
            expected = Convert.FromBase64String(parts[3]);
        }
        catch (FormatException)
        {
            // Mã băm hỏng định dạng: coi như mật khẩu sai, không làm chương trình dừng.
            return false;
        }

        byte[] actual = Derive(password, salt, iterations, expected.Length);

        // So sánh thời gian cố định: không để lộ "đúng được bao nhiêu byte đầu" qua thời gian chạy.
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static byte[] Derive(string password, byte[] salt, int iterations, int size = HashSize)
    {
        return Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA256, size);
    }
}
