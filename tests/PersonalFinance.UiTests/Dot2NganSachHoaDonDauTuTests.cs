using System.IO.Compression;

namespace PersonalFinance.UiTests;

/// <summary>
/// Đợt 2 (23 bước): ngân sách, hóa đơn (trả, hủy, thêm), dự báo thiếu tiền, đầu tư (đổi cách tính giá vốn, bán,
/// chặn bán quá số lượng, cập nhật giá), báo cáo và xuất Excel, nhật ký thao tác, người xem bị chặn xem nhật ký.
/// </summary>
[Trait("Category", "UI")]
public class Dot2NganSachHoaDonDauTuTests : IClassFixture<WebAppServer>
{
    private readonly WebAppServer _server;
    private readonly ITestOutputHelper _output;

    public Dot2NganSachHoaDonDauTuTests(WebAppServer server, ITestOutputHelper output)
    {
        _server = server;
        _output = output;
    }

    [UiFact]
    public async Task NganSach_HoaDon_DauTu_BaoCao_NhatKy()
    {
        await using UiSession ui = await UiSession.StartAsync(_server.BaseUrl, _output);
        IPage pg = ui.Page;
        await ui.LoginAsync("owner", "Owner@123");

        // ---- Ngân sách ----
        await ui.GoAsync("/ngan-sach");
        await ui.ClickAndWaitAsync("button:has-text('Lập ngân sách')");
        var errors = await pg.Locator(".field-error:not(:empty)").AllInnerTextsAsync();
        ui.Check("ngân sách: bỏ trống báo lỗi tại ô", errors.Count == 2, string.Join("; ", errors));
        await pg.SelectOptionAsync("#CategoryId", new SelectOptionValue { Label = "Nhà ở" });
        await pg.FillAsync("#Limit", "5000000");
        await ui.ClickAndWaitAsync("button:has-text('Lập ngân sách')");
        ui.Check("ngân sách: lập mới", (await ui.AlertAsync("good")).Contains("Đã lập"));
        ILocator row = pg.Locator("[data-budget]", new PageLocatorOptions { HasText = "Nhà ở" });
        await row.Locator("[data-start]").ClickAsync();
        await row.Locator("input[name=NewLimit]").FillAsync("4000000");
        await row.Locator("button:has-text('Lưu')").ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        row = pg.Locator("[data-budget]", new PageLocatorOptions { HasText = "Nhà ở" });
        ui.Check("ngân sách: đổi hạn mức → vượt (4,5tr/4tr)", (await row.InnerTextAsync()).Contains("Vượt"));
        await row.Locator("button[aria-label^='Xoá']").ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ui.Check("ngân sách: xoá", await pg.Locator("[data-budget]", new PageLocatorOptions { HasText = "Nhà ở" }).CountAsync() == 0);
        await ui.GoAsync("/ngan-sach?thang=2026-12");
        ui.Check("ngân sách: xem tháng sau (12/2026)", (await pg.InnerTextAsync("h1")).Contains("12/2026"));

        // ---- Hóa đơn ----
        await ui.GoAsync("/hoa-don");
        int overdueBefore = await ui.CountAsync(".pf-item.overdue");
        int bellBefore = await BellAsync(pg);
        ILocator item = pg.Locator(".pf-item.overdue").First;
        string name = await item.Locator(".pf-tx-title").InnerTextAsync();
        await item.Locator("[data-start]").ClickAsync();
        await item.Locator("button:has-text('Xác nhận trả')").ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ui.Check("hóa đơn: trả hóa đơn quá hạn", (await ui.AlertAsync("good")).Contains("tạo hóa đơn kỳ sau"), name);
        int bellAfter = await BellAsync(pg);
        ui.Check("hóa đơn: bớt một hóa đơn quá hạn, chuông giảm 1",
            await ui.CountAsync(".pf-item.overdue") == overdueBefore - 1 && bellAfter == bellBefore - 1, $"{bellBefore} → {bellAfter}");
        int pendingBefore = await ui.CountAsync(".pf-item:has(.pf-badge.warn)");
        await pg.Locator(".pf-item:has(.pf-badge.warn)").Last.Locator("button:has-text('Hủy')").ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ui.Check("hóa đơn: hủy", (await ui.AlertAsync("good")).Contains("Đã hủy") && await ui.CountAsync(".pf-item:has(.pf-badge.warn)") == pendingBefore - 1);
        await ui.ClickAndWaitAsync("button:has-text('Thêm hóa đơn')");
        ui.Check("hóa đơn: thêm thiếu dữ liệu báo lỗi", await ui.CountAsync(".field-error:not(:empty)") >= 4);
        await pg.FillAsync("#Input_Name", "Học phí tiếng Anh");
        await pg.FillAsync("#Input_Amount", "9000000");
        await pg.SelectOptionAsync("#Input_CategoryId", new SelectOptionValue { Label = "Chi phí khác" });
        await pg.SelectOptionAsync("#Input_AccountId", new SelectOptionValue { Label = "Ví MoMo" });
        await ui.ClickAndWaitAsync("button:has-text('Thêm hóa đơn')");
        string main = await pg.InnerTextAsync("main");
        ui.Check("hóa đơn: thêm mới", main.Contains("Học phí tiếng Anh"));
        ui.Check("dự báo: cảnh báo ví MoMo thiếu tiền", main.Contains("Ví MoMo không đủ tiền"));

        // ---- Đầu tư: đổi cách tính giá vốn (Strategy), bán ----
        await ui.GoAsync("/dau-tu");
        // Đổi lựa chọn là trang tự gửi biểu mẫu: chờ hẳn lượt chuyển trang, không chỉ chờ mạng rảnh
        // (mạng có thể đang rảnh ngay trước khi chuyển trang bắt đầu, khiến bước sau đọc trang cũ).
        await pg.RunAndWaitForNavigationAsync(() => pg.SelectOptionAsync("#costBasis", "FifoCostStrategy"));
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ui.Check("đầu tư: đổi sang FIFO (nhớ bằng cookie)",
            (await ui.AlertAsync("good")).Contains("FIFO") && await pg.Locator("#costBasis").InputValueAsync() == "FifoCostStrategy");
        await pg.ClickAsync("label[for=side-sell]");
        await pg.SelectOptionAsync("#Order_HoldingId", new SelectOptionValue { Index = 1 });
        await pg.FillAsync("#Order_Quantity", "10");
        await pg.FillAsync("#Order_UnitPrice", "120000");
        await pg.SelectOptionAsync("#Order_AccountId", new SelectOptionValue { Label = "Tài khoản chứng khoán (10.787.500 đ)" });
        await ui.ClickAndWaitAsync("button:has-text('Đặt lệnh')");
        string sold = await ui.AlertAsync("good");
        ui.Check("đầu tư: bán theo FIFO ghi lãi", sold.Contains("Lãi/lỗ đã thực hiện") && sold.Contains("FIFO"), sold);
        await pg.ClickAsync("label[for=side-sell]");
        await pg.SelectOptionAsync("#Order_HoldingId", new SelectOptionValue { Index = 1 });
        await pg.FillAsync("#Order_Quantity", "99999");
        await pg.FillAsync("#Order_UnitPrice", "1000");
        await pg.SelectOptionAsync("#Order_AccountId", new SelectOptionValue { Index = 1 });
        await ui.ClickAndWaitAsync("button:has-text('Đặt lệnh')");
        ui.Check("đầu tư: bán quá số lượng bị chặn", (await ui.AlertAsync("bad")).Length > 0, await ui.AlertAsync("bad"));
        ILocator holding = pg.Locator("tr[data-editable]").First;
        await holding.Locator("[data-start]").ClickAsync();
        await holding.Locator("input[name=NewPrice]").FillAsync("130000");
        await holding.Locator("button:has-text('Lưu')").ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ui.Check("đầu tư: cập nhật giá", (await ui.AlertAsync("good")).Contains("Đã cập nhật giá"));

        // ---- Báo cáo + Excel ----
        await ui.GoAsync("/bao-cao");
        ui.Check("báo cáo: có dự báo và quỹ khẩn cấp", await ui.CountAsync("#du-bao") == 1 && await ui.CountAsync("#quy-khan-cap") == 1);
        IDownload report = await pg.RunAndWaitForDownloadAsync(async () => await pg.ClickAsync("a:has-text('Xuất Excel')"));
        string? file = await report.PathAsync();
        using (ZipArchive zip = ZipFile.OpenRead(file!))
        {
            ui.Check("báo cáo: tải Excel",
                report.SuggestedFilename.StartsWith("bao-cao-") && zip.Entries.Any(e => e.FullName == "xl/worksheets/sheet3.xml"),
                report.SuggestedFilename);
        }

        await ui.GoAsync("/giao-dich?Keyword=ch%E1%BB%A3");
        IDownload transactions = await pg.RunAndWaitForDownloadAsync(async () => await pg.ClickAsync("a:has-text('Xuất Excel')"));
        ui.Check("thu chi: xuất Excel theo bộ lọc", transactions.SuggestedFilename.StartsWith("giao-dich-"));

        // ---- Nhật ký ----
        await ui.GoAsync("/nhat-ky");
        int rows = await ui.CountAsync("tbody tr");
        ui.Check("nhật ký: chủ sổ thấy các thao tác vừa làm", rows >= 8, $"{rows} dòng");
        await ui.GoAsync("/nhat-ky?thaoTac=Remove");
        var badges = await pg.Locator("tbody .pf-badge").AllInnerTextsAsync();
        ui.Check("nhật ký: lọc theo thao tác Xoá", badges.Count > 0 && badges.All(b => b == "Xoá"), badges.Count.ToString());

        // ---- Người xem ----
        await ui.LogoutAsync();
        await ui.LoginAsync("khach", "Khach@123");
        ui.Check("người xem: menu không có Nhật ký", await ui.CountAsync(".pf-nav a:has-text('Nhật ký')") == 0);
        await ui.GoAsync("/nhat-ky");
        string denied = await ui.AlertAsync("bad");
        ui.Check("người xem: gõ thẳng /nhat-ky bị chặn ở Service",
            denied.Contains("quyền", StringComparison.OrdinalIgnoreCase) && await ui.CountAsync("tbody tr") == 0, denied);
        int forms = 0;
        foreach (string path in new[] { "/ngan-sach", "/hoa-don", "/dau-tu" })
        {
            await ui.GoAsync(path);
            forms += await ui.CountAsync("button:has-text('Đặt lệnh'), button:has-text('Thêm mã'), button:has-text('Lập ngân sách'), button:has-text('Thêm hóa đơn')");
        }

        ui.Check("người xem: không có biểu mẫu ghi ở ngân sách, hóa đơn, đầu tư", forms == 0);

        ui.AssertAllPassed();
    }

    private static async Task<int> BellAsync(IPage page)
    {
        ILocator bell = page.Locator(".pf-bell .count");
        return await bell.CountAsync() > 0 ? int.Parse(await bell.InnerTextAsync()) : 0;
    }
}
