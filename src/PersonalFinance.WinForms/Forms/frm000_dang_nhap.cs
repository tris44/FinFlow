using PersonalFinance.Services.Security;
using PersonalFinance.WinForms.Common;

namespace PersonalFinance.WinForms.Forms;

/// <summary>
/// Màn hình đăng nhập. Chỉ thu thập tên và mật khẩu rồi nhờ <see cref="AuthService"/> kiểm tra;
/// việc so khớp mật khẩu (băm) nằm ở tầng Services/Infrastructure, không nằm ở đây.
/// </summary>
internal sealed class frm000_dang_nhap : Form
{
    private readonly AuthService _authService;
    private readonly TextBox _username = new() { Width = 220 };
    private readonly TextBox _password = new() { Width = 220, UseSystemPasswordChar = true };

    public frm000_dang_nhap(AuthService authService)
    {
        _authService = authService;

        Text = "Đăng nhập";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Padding = new Padding(16);

        var loginButton = new Button { Text = "Đăng nhập", AutoSize = true };
        loginButton.Click += (_, _) => TryLogin();
        var exitButton = new Button { Text = "Thoát", AutoSize = true, DialogResult = DialogResult.Cancel };

        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.Add(exitButton);
        buttons.Controls.Add(loginButton);

        var layout = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Location = new Point(16, 16) };
        layout.Controls.Add(new Label { Text = "Tên đăng nhập", AutoSize = true, Margin = new Padding(3, 7, 12, 3) }, 0, 0);
        layout.Controls.Add(_username, 1, 0);
        layout.Controls.Add(new Label { Text = "Mật khẩu", AutoSize = true, Margin = new Padding(3, 7, 12, 3) }, 0, 1);
        layout.Controls.Add(_password, 1, 1);
        layout.Controls.Add(buttons, 0, 2);
        layout.SetColumnSpan(buttons, 2);

        Controls.Add(layout);
        AcceptButton = loginButton;
        CancelButton = exitButton;
    }

    private void TryLogin()
    {
        if (UiActions.Run(this, () => _authService.Login(_username.Text, _password.Text)))
        {
            DialogResult = DialogResult.OK;
        }
        else
        {
            _password.Clear();
            _password.Focus();
        }
    }
}
