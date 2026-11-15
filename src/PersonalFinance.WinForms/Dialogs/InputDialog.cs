using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Dialogs;

/// <summary>
/// Khung chung cho các hộp thoại nhập liệu: mỗi dòng gồm nhãn và ô nhập, bên dưới là nút Lưu / Huỷ.
/// Lớp con chỉ khai báo các ô nhập và viết <see cref="TryCommit"/>.
/// </summary>
internal abstract class InputDialog : Form
{
    private readonly TableLayoutPanel _table;
    private readonly FlowLayoutPanel _buttons;
    private int _rowCount;

    protected InputDialog(string title)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(12);

        _table = new TableLayoutPanel
        {
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Location = new Point(12, 12),
        };
        _table.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280F));

        var saveButton = new Button { Text = "Lưu", AutoSize = true };
        saveButton.Click += (_, _) =>
        {
            if (TryCommit())
            {
                DialogResult = DialogResult.OK;
            }
        };

        var cancelButton = new Button { Text = "Huỷ", AutoSize = true, DialogResult = DialogResult.Cancel };

        _buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(3, 12, 3, 3),
        };
        _buttons.Controls.Add(cancelButton);
        _buttons.Controls.Add(saveButton);

        Controls.Add(_table);
        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    /// <summary>Kiểm tra dữ liệu nhập và gọi Service. Trả về true thì hộp thoại đóng lại.</summary>
    protected abstract bool TryCommit();

    protected override void OnLoad(EventArgs e)
    {
        // Thêm hàng nút sau cùng, khi lớp con đã khai báo xong các ô nhập.
        _table.Controls.Add(_buttons, 0, _rowCount);
        _table.SetColumnSpan(_buttons, 2);
        base.OnLoad(e);
    }

    protected void AddRow(string label, Control control)
    {
        var caption = new Label
        {
            Text = label,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 6, 12, 6),
        };

        control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        control.Margin = new Padding(3, 4, 3, 4);

        _table.Controls.Add(caption, 0, _rowCount);
        _table.Controls.Add(control, 1, _rowCount);
        _rowCount++;
    }

    protected bool Warn(string message)
    {
        UiActions.Inform(this, message);
        return false;
    }

    protected static ComboBox CreateCombo()
    {
        return new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
    }

    protected static NumericUpDown CreateAmountBox(decimal minimum = 0m)
    {
        return new NumericUpDown
        {
            Minimum = minimum,
            Maximum = 999_999_999_999m,
            Increment = 10_000m,
            ThousandsSeparator = true,
            TextAlign = HorizontalAlignment.Right,
        };
    }

    protected static NumericUpDown CreateQuantityBox()
    {
        return new NumericUpDown
        {
            Minimum = 0m,
            Maximum = 999_999_999m,
            DecimalPlaces = 2,
            ThousandsSeparator = true,
            TextAlign = HorizontalAlignment.Right,
        };
    }

    protected static void Fill<T>(ComboBox combo, IEnumerable<ComboItem<T>> items)
    {
        combo.Items.Clear();
        foreach (ComboItem<T> item in items)
        {
            combo.Items.Add(item);
        }

        if (combo.Items.Count > 0)
        {
            combo.SelectedIndex = 0;
        }
    }

    protected static bool TryGetSelected<T>(ComboBox combo, out T value)
    {
        if (combo.SelectedItem is ComboItem<T> item)
        {
            value = item.Value;
            return true;
        }

        value = default!;
        return false;
    }
}
