using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace PersonalFinance.UiTests;

/// <summary>
/// Chạy bản web FinFlow thật (Kestrel) ở một cổng trống, dữ liệu mẫu trong bộ nhớ, ngày ghim 20/11/2026.
/// Mỗi lớp kiểm thử có một máy chủ riêng nên dữ liệu luôn sạch, không ảnh hưởng nhau và không đụng CSDL thật.
/// Không sửa appsettings.json: bật dữ liệu mẫu bằng biến môi trường UseInMemoryDemo, DemoToday.
/// </summary>
public sealed class WebAppServer : IAsyncLifetime
{
    public const string PinnedToday = "2026-11-20";

    private Process? _process;

    public string BaseUrl { get; private set; } = string.Empty;

    /// <summary>Thư mục dự án web (src/PersonalFinance.Web), để lấy file mẫu như wwwroot/files/mau-sao-ke.csv.</summary>
    public string WebDirectory { get; } = Path.Combine(RepoRoot(), "src", "PersonalFinance.Web");

    public async Task InitializeAsync()
    {
        if (!UiFactAttribute.Enabled)
        {
            return; // test bị bỏ qua thì không cần chạy web
        }

        string webDir = WebDirectory;
        string dll = Path.Combine(webDir, "bin", Configuration(), "net10.0", "PersonalFinance.Web.dll");
        if (!File.Exists(dll))
        {
            throw new InvalidOperationException($"Chưa có bản build của web: {dll}. Chạy 'dotnet build' trước.");
        }

        int port = FreePort();
        BaseUrl = $"http://127.0.0.1:{port}";
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = webDir, // thư mục gốc nội dung: có wwwroot và appsettings.json
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.ArgumentList.Add(dll);
        start.ArgumentList.Add("--urls");
        start.ArgumentList.Add(BaseUrl);
        start.Environment["UseInMemoryDemo"] = "true";
        start.Environment["DemoToday"] = PinnedToday;
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        _process = Process.Start(start) ?? throw new InvalidOperationException("Không chạy được web.");
        _process.OutputDataReceived += (_, _) => { };
        _process.ErrorDataReceived += (_, _) => { };
        _process.BeginOutputReadLine();
        _process.BeginErrorReadLine();

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        for (int attempt = 0; attempt < 120; attempt++)
        {
            if (_process.HasExited)
            {
                throw new InvalidOperationException($"Web dừng ngay khi khởi động (mã {_process.ExitCode}).");
            }

            try
            {
                HttpResponseMessage response = await http.GetAsync(BaseUrl + "/dang-nhap");
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
            }
            catch (TaskCanceledException)
            {
            }

            await Task.Delay(500);
        }

        throw new TimeoutException("Web không sẵn sàng sau 60 giây.");
    }

    public Task DisposeAsync()
    {
        if (_process is { HasExited: false })
        {
            _process.Kill(entireProcessTree: true);
            _process.WaitForExit(5000);
        }

        _process?.Dispose();
        return Task.CompletedTask;
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    /// <summary>Thư mục gốc của repo: đi ngược lên tới chỗ có PersonalFinance.slnx.</summary>
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PersonalFinance.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Không tìm thấy PersonalFinance.slnx.");
    }

    /// <summary>Debug hoặc Release, đọc từ đường dẫn bin/&lt;cấu hình&gt;/net10.0 của chính bộ kiểm thử.</summary>
    private static string Configuration()
    {
        return new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)).Parent!.Name;
    }
}
