using System.Text;

namespace PersonalFinance.UiTests;

/// <summary>
/// Một phiên trình duyệt cho một kịch bản: mở trình duyệt, đăng nhập, và ghi kết quả từng bước.
/// Mỗi bước ghi "ĐẠT/TRƯỢT tên bước [chi tiết]" ra cửa sổ kết quả; kịch bản chạy hết rồi mới báo các bước trượt,
/// giống bản kịch bản Python trước đây.
/// </summary>
public sealed class UiSession : IAsyncDisposable
{
    private readonly ITestOutputHelper _output;
    private readonly List<(string Name, bool Ok, string Info)> _results = [];
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    private UiSession(string baseUrl, ITestOutputHelper output)
    {
        BaseUrl = baseUrl;
        _output = output;
    }

    public string BaseUrl { get; }

    public IBrowserContext Context { get; private set; } = null!;

    public IPage Page { get; private set; } = null!;

    public static async Task<UiSession> StartAsync(string baseUrl, ITestOutputHelper output)
    {
        var session = new UiSession(baseUrl, output);
        session._playwright = await Playwright.CreateAsync();
        session._browser = await session._playwright.Chromium.LaunchAsync(LaunchOptions());
        session.Context = await session._browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1366, Height = 900 },
            Locale = "vi-VN",
            AcceptDownloads = true,
        });
        session.Page = await session.Context.NewPageAsync();
        // Các nút xoá, hủy có hộp "Bạn chắc chứ?": luôn bấm Đồng ý.
        session.Page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
        return session;
    }

    private static BrowserTypeLaunchOptions LaunchOptions()
    {
        string? path = Environment.GetEnvironmentVariable("CHROME_PATH");
        if (!string.IsNullOrWhiteSpace(path))
        {
            return new BrowserTypeLaunchOptions { ExecutablePath = path };
        }

        return new BrowserTypeLaunchOptions { Channel = OperatingSystem.IsWindows() ? "msedge" : "chrome" };
    }

    public void Check(string name, bool ok, string info = "")
    {
        _results.Add((name, ok, info));
        _output.WriteLine((ok ? "ĐẠT   " : "TRƯỢT ") + name + (info.Length > 0 ? $"  [{info}]" : string.Empty));
    }

    /// <summary>Gọi ở cuối kịch bản: in tổng kết và báo trượt nếu có bước trượt.</summary>
    public void AssertAllPassed()
    {
        int passed = _results.Count(r => r.Ok);
        _output.WriteLine($"{passed}/{_results.Count} bước đạt");
        var failed = new StringBuilder();
        foreach (var (name, _, info) in _results.Where(r => !r.Ok))
        {
            failed.AppendLine($"- {name} {info}");
        }

        Assert.True(failed.Length == 0, "Các bước trượt:\n" + failed);
    }

    public async Task GoAsync(string path)
    {
        await Page.GotoAsync(BaseUrl + path);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task ClickAndWaitAsync(string selector)
    {
        await Page.ClickAsync(selector);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    public async Task LoginAsync(string username, string password, bool remember = false)
    {
        await GoAsync("/dang-nhap");
        await Page.FillAsync("#Username", username);
        await Page.FillAsync("#Password", password);
        if (remember)
        {
            await Page.CheckAsync("#RememberMe");
        }

        await ClickAndWaitAsync("button[type=submit]");
    }

    /// <summary>Đăng xuất qua menu tài khoản ở chân thanh menu.</summary>
    public async Task LogoutAsync()
    {
        await Page.ClickAsync(".pf-user");
        await ClickAndWaitAsync("button.dropdown-item:has-text('Đăng xuất')");
    }

    /// <summary>Nội dung thông báo đầu tiên loại good / warn / bad, rỗng nếu không có.</summary>
    public async Task<string> AlertAsync(string kind)
    {
        ILocator alert = Page.Locator($".pf-alert.{kind}");
        return await alert.CountAsync() > 0 ? await alert.First.InnerTextAsync() : string.Empty;
    }

    public async Task<int> CountAsync(string selector) => await Page.Locator(selector).CountAsync();

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.CloseAsync();
        }

        _playwright?.Dispose();
    }
}
