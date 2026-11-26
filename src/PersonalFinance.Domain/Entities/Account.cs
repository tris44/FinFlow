using PersonalFinance.Domain.Exceptions;

namespace PersonalFinance.Domain.Entities;

/// <summary>
/// Tài khoản tiền nói chung. Lớp trừu tượng: không tạo trực tiếp được,
/// chỉ tạo được loại cụ thể (tiền mặt, ngân hàng, tín dụng).
/// </summary>
public abstract class Account : IEntity
{
    /// <summary>In số tiền trong câu báo lỗi theo kiểu Việt Nam (1.000.000), không phụ thuộc cài đặt máy.</summary>
    private static readonly System.Globalization.CultureInfo VietnameseNumbers = System.Globalization.CultureInfo.GetCultureInfo("vi-VN");

    protected Account(Guid id, string name, decimal balance)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Mã tài khoản không hợp lệ.");
        }

        Id = id;
        Name = NormalizeName(name);
        Balance = balance;
    }

    /// <summary>Mã định danh duy nhất, không đổi suốt vòng đời tài khoản.</summary>
    public Guid Id { get; }

    /// <summary>Tên hiển thị do người dùng đặt.</summary>
    public string Name { get; private set; }

    /// <summary>Số dư hiện tại. Bên ngoài chỉ đọc được; muốn đổi phải qua Deposit/Withdraw.</summary>
    public decimal Balance { get; private set; }

    /// <summary>Loại tài khoản. Mỗi lớp con bắt buộc phải tự trả lời.</summary>
    public abstract AccountKind Kind { get; }

    /// <summary>
    /// Số tiền tối đa được chi lúc này. Mặc định bằng số dư;
    /// lớp con có thể ghi đè (tài khoản tín dụng cộng thêm hạn mức).
    /// </summary>
    public virtual decimal AvailableToSpend => Balance;

    /// <summary>Thông tin riêng của từng loại tài khoản để hiển thị. Mặc định rỗng.</summary>
    public virtual string DetailText => string.Empty;

    public void Rename(string newName)
    {
        Name = NormalizeName(newName);
    }

    /// <summary>Nạp tiền vào tài khoản.</summary>
    public void Deposit(decimal amount)
    {
        EnsurePositive(amount);
        Balance += amount;
    }

    /// <summary>
    /// Rút/chi tiền. Quy tắc nghiệp vụ: không được chi quá <see cref="AvailableToSpend"/>.
    /// Nếu vi phạm thì ném ngoại lệ và số dư giữ nguyên.
    /// </summary>
    public void Withdraw(decimal amount)
    {
        EnsurePositive(amount);

        if (amount > AvailableToSpend)
        {
            throw new DomainException(
                string.Create(VietnameseNumbers, $"Tài khoản '{Name}' không đủ tiền: cần {amount:N0}, chỉ được chi tối đa {AvailableToSpend:N0}."));
        }

        Balance -= amount;
    }

    /// <summary>Dùng cho lớp con có quy định số dư ban đầu không được âm.</summary>
    protected static void EnsureNotNegative(decimal balance)
    {
        if (balance < 0m)
        {
            throw new DomainException("Số dư ban đầu không được âm.");
        }
    }

    private static void EnsurePositive(decimal amount)
    {
        if (amount <= 0m)
        {
            throw new DomainException("Số tiền phải lớn hơn 0.");
        }
    }

    private static string NormalizeName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Tên tài khoản không được để trống.");
        }

        return name.Trim();
    }
}
