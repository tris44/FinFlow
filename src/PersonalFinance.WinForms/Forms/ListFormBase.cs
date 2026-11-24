using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Forms;

/// <summary>
/// Lớp cha chung của các form dạng danh sách: hàng nút phía trên, bảng dữ liệu chỉ đọc phía dưới.
/// Form tự nạp lại dữ liệu mỗi khi được chọn (Activated). Các nút thay đổi dữ liệu bị khoá
/// nếu người dùng chỉ có quyền xem: đây là lớp chặn thứ nhất (giao diện); lớp chặn thứ hai nằm ở Service.
/// </summary>
internal abstract class ListFormBase : Form
{
    private readonly FlowLayoutPanel _toolbar;

    protected ListFormBase(string title, bool canModify)
    {
        Text = title;
        CanModify = canModify;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(960, 560);

        if (!canModify)
        {
            Text += " (chỉ xem)";
        }

        Grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            MultiSelect = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        };

        _toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(4),
        };

        // Bảng thêm trước, thanh nút thêm sau: thanh nút chiếm phía trên, bảng lấp phần còn lại.
        Controls.Add(Grid);
        Controls.Add(_toolbar);

        Activated += (_, _) => Reload();
    }

    protected DataGridView Grid { get; }

    /// <summary>Người dùng hiện tại có được thay đổi dữ liệu không.</summary>
    protected bool CanModify { get; }

    public abstract void Reload();

    /// <param name="modifiesData">Nút này có thay đổi dữ liệu không; nếu có và người dùng chỉ được xem thì nút bị khoá.</param>
    protected void AddButton(string text, Action onClick, bool modifiesData = true)
    {
        var button = new Button { Text = text, AutoSize = true, Enabled = CanModify || !modifiesData };
        button.Click += (_, _) => onClick();
        _toolbar.Controls.Add(button);
    }

    protected void AddToolbarControl(Control control)
    {
        _toolbar.Controls.Add(control);
    }

    protected void AddColumn(string header, bool alignRight = false)
    {
        int index = Grid.Columns.Add($"column{Grid.Columns.Count}", header);
        if (alignRight)
        {
            Grid.Columns[index].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
    }

    protected DataGridViewRow AddRow(Guid id, params object[] values)
    {
        int index = Grid.Rows.Add(values);
        DataGridViewRow row = Grid.Rows[index];
        row.Tag = id;
        return row;
    }

    /// <summary>Lấy mã của dòng đang chọn; chưa chọn dòng nào thì nhắc người dùng.</summary>
    protected bool TryGetSelectedId(out Guid id)
    {
        if (Grid.CurrentRow?.Tag is Guid selected)
        {
            id = selected;
            return true;
        }

        id = Guid.Empty;
        UiActions.Inform(this, "Hãy chọn một dòng trong bảng trước.");
        return false;
    }
}
