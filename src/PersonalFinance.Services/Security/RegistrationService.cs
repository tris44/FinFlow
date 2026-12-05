using PersonalFinance.Domain.Entities;
using PersonalFinance.Domain.Exceptions;
using PersonalFinance.Domain.Security;

namespace PersonalFinance.Services.Security;

/// <summary>Kết quả đăng ký: sổ mới và chủ sổ của nó.</summary>
public sealed record Registration(Guid LedgerId, User Owner);

/// <summary>
/// Use case "Đăng ký tài khoản": người mới tự tạo tài khoản và nhận một sổ riêng, trống, do mình làm chủ sổ.
/// Quy tắc:
/// 1) phải đồng ý điều khoản sử dụng; 2) có tên hiển thị;
/// 3) tên đăng nhập đúng quy tắc của <see cref="User"/> và chưa ai dùng trên toàn hệ thống;
/// 4) mật khẩu theo <see cref="PasswordPolicy"/>, nhập lại phải khớp;
/// 5) sổ mới có sẵn bộ danh mục mặc định, chưa có tài khoản tiền hay giao dịch nào;
/// 6) hỏng giữa chừng thì không để lại gì: tên đăng nhập được trả lại, sổ dở dang bị dọn.
/// Không cần đăng nhập trước, nên không kiểm tra quyền.
/// </summary>
public sealed class RegistrationService
{
    private readonly ILedgerDirectory _directory;
    private readonly ILedgerProvisioner _ledgers;
    private readonly IPasswordHasher _hasher;

    public RegistrationService(ILedgerDirectory directory, ILedgerProvisioner ledgers, IPasswordHasher hasher)
    {
        _directory = directory;
        _ledgers = ledgers;
        _hasher = hasher;
    }

    public Registration Register(
        string? displayName, string username, string password, string confirmPassword, bool acceptedTerms)
    {
        if (!acceptedTerms)
        {
            throw new DomainException("Bạn cần đồng ý với Điều khoản sử dụng và Chính sách bảo mật.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException("Hãy nhập tên của bạn.");
        }

        PasswordPolicy.Validate(password);
        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
        {
            throw new DomainException("Hai lần nhập mật khẩu không khớp.");
        }

        // Tạo đối tượng trước: lớp User tự kiểm tra tên đăng nhập và tên hiển thị.
        var owner = new User(Guid.NewGuid(), username, _hasher.Hash(password), UserRole.Owner, displayName);
        Guid ledgerId = Guid.NewGuid();

        // Giữ chỗ tên đăng nhập trước khi tạo sổ: hai người cùng đăng ký một tên thì chỉ một người được.
        if (!_directory.TryRegister(owner.Username, ledgerId))
        {
            throw new DomainException($"Tên đăng nhập '{owner.Username}' đã có người dùng. Hãy chọn tên khác.");
        }

        try
        {
            List<Category> categories = CategoryService.Defaults
                .Select(item => new Category(Guid.NewGuid(), item.Name, item.Kind))
                .ToList();
            _ledgers.Create(ledgerId, owner, categories);
        }
        catch
        {
            _directory.Unregister(owner.Username);
            TryDelete(ledgerId);
            throw;
        }

        return new Registration(ledgerId, owner);
    }

    private void TryDelete(Guid ledgerId)
    {
        try
        {
            _ledgers.Delete(ledgerId);
        }
        catch (AppException)
        {
            // Dọn dẹp hỏng thì bỏ qua: lỗi gốc mới là thứ cần báo cho người dùng.
        }
    }
}
