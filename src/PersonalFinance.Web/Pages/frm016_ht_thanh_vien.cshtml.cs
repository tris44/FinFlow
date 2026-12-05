using Microsoft.AspNetCore.Mvc;
using PersonalFinance.Domain.Security;
using PersonalFinance.Web.Common;
using PersonalFinance.Web.Composition;

namespace PersonalFinance.Web.Pages;

/// <summary>
/// frm016_ht_thanh_vien: thành viên dùng chung sổ (chỉ chủ sổ). Thêm người với vai trò Chủ sổ / Thành viên / Người xem,
/// đổi vai trò, đặt lại mật khẩu, xoá. Quy tắc nằm ở MemberService: không tự đổi hay tự xoá mình,
/// hộ luôn còn ít nhất một chủ sổ, mọi thay đổi ghi vào nhật ký.
/// </summary>
public class Frm016HtThanhVienModel : PageBase
{
    public Frm016HtThanhVienModel(AppServices app)
        : base(app)
    {
    }

    [BindProperty]
    public MemberInput Input { get; set; } = new();

    public IReadOnlyList<User> Members { get; private set; } = [];

    public Guid CurrentUserId => App.Session.CurrentUser?.Id ?? Guid.Empty;

    public static readonly UserRole[] Roles = [UserRole.Owner, UserRole.Member, UserRole.Viewer];

    public void OnGet()
    {
        if (App.CanManageMembers)
        {
            Members = App.Members.GetAll();
        }
    }

    public IActionResult OnPostAdd()
    {
        if (string.IsNullOrWhiteSpace(Input.Username))
        {
            FieldError("Input.Username", "Hãy nhập tên đăng nhập.");
        }

        if (string.IsNullOrEmpty(Input.Password))
        {
            FieldError("Input.Password", "Hãy đặt mật khẩu ban đầu.");
        }

        if (ModelState.IsValid
            && Run(() => App.Members.Add(Input.Username!, Input.DisplayName, Input.Role, Input.Password!),
                $"Đã thêm {Input.Username!.Trim()} với vai trò {PersonalFinance.Services.Security.MemberService.RoleName(Input.Role).ToLowerInvariant()}."))
        {
            return RedirectToPage();
        }

        OnGet();
        return Page();
    }

    public IActionResult OnPostRole(Guid id, UserRole role)
    {
        return Act(() => App.Members.ChangeRole(id, role), "Đã đổi vai trò. Người đó thấy quyền mới ngay ở lần bấm tiếp theo.");
    }

    public IActionResult OnPostReset(Guid id, string? newPassword)
    {
        return Act(() => App.Members.ResetPassword(id, newPassword ?? string.Empty), "Đã đặt lại mật khẩu. Hãy báo mật khẩu mới cho người đó.");
    }

    public IActionResult OnPostRemove(Guid id)
    {
        return Act(() => App.Members.Remove(id), "Đã xoá thành viên khỏi sổ.");
    }

    private IActionResult Act(Action action, string message)
    {
        if (Run(action, message))
        {
            return RedirectToPage();
        }

        OnGet();
        return Page();
    }

    public sealed class MemberInput
    {
        public string? Username { get; set; }

        public string? DisplayName { get; set; }

        public UserRole Role { get; set; } = UserRole.Member;

        public string? Password { get; set; }
    }
}
