using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Views;

/// <summary>
/// Khung chung cho các tab dạng danh sách: hàng nút phía trên, bảng dữ liệu chỉ đọc phía dưới.
/// </summary>
internal abstract class EntityListView : UserControl, IRefreshableView
{
    private readonly FlowLayoutPanel _toolbar;

    protected EntityListView()
    {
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
    }

    protected DataGridView Grid { get; }

    public abstract void Reload();

    protected void AddButton(string text, Action onClick)
    {
        var button = new Button { Text = text, AutoSize = true };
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
