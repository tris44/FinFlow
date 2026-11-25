using PersonalFinance.Domain.Auditing;
using PersonalFinance.Services.Auditing;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Forms;

/// <summary>
/// Form "Nhật ký thao tác": ai đã thêm/sửa/xoá gì, lúc nào. Chỉ xem, không có nút ghi.
/// Dữ liệu do <see cref="AuditingRepository{T}"/> (mẫu Decorator) ghi ra.
/// </summary>
internal sealed class frm010_ht_nhat_ky : ListFormBase
{
    private readonly AuditService _auditService;

    public frm010_ht_nhat_ky(AuditService auditService)
        : base("Nhật ký thao tác", canModify: false)
    {
        _auditService = auditService;

        AddButton("Tải lại", Reload, modifiesData: false);

        AddColumn("Thời điểm");
        AddColumn("Người dùng");
        AddColumn("Thao tác");
        AddColumn("Đối tượng");
        AddColumn("Mô tả");

        Reload();
    }

    public override void Reload()
    {
        Grid.Rows.Clear();

        UiActions.Run(this, () =>
        {
            foreach (AuditEntry entry in _auditService.GetRecent())
            {
                AddRow(
                    entry.EntityId,
                    entry.Timestamp.ToString("dd/MM/yyyy HH:mm:ss"),
                    entry.Username,
                    DisplayText.Of(entry.Action),
                    entry.EntityType,
                    entry.Description);
            }
        });
    }
}
