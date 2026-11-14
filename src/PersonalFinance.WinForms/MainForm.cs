namespace PersonalFinance.WinForms;

/// <summary>Cửa sổ chính. Chỉ hiển thị và nhận thao tác, không chứa quy tắc nghiệp vụ.</summary>
public partial class MainForm : Form
{
    public MainForm(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);

        InitializeComponent();
        dataDirectoryStatusLabel.Text = $"Dữ liệu: {dataDirectory}";
    }
}
