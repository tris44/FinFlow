using PersonalFinance.Infrastructure.Configuration;

namespace PersonalFinance.WinForms;

/// <summary>
/// Composition root: nơi duy nhất khởi tạo và ghép các tầng lại với nhau.
/// Chỉ file này được phép biết tới tầng Infrastructure; các Form thì không.
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowUnexpectedError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowUnexpectedError(e.ExceptionObject as Exception);

        ApplicationConfiguration.Initialize();

        AppConfig config;
        try
        {
            config = AppConfigLoader.Load(AppContext.BaseDirectory);
            Directory.CreateDirectory(config.DataDirectory);
        }
        catch (Exception ex) when (ex is AppConfigException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(
                $"Không khởi động được chương trình.\n\n{ex.Message}",
                "Lỗi cấu hình",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        Application.Run(new MainForm(config.DataDirectory));
    }

    private static void ShowUnexpectedError(Exception? exception)
    {
        MessageBox.Show(
            $"Đã xảy ra lỗi ngoài dự kiến.\n\n{exception?.Message ?? "Không rõ nguyên nhân."}",
            "Lỗi",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
