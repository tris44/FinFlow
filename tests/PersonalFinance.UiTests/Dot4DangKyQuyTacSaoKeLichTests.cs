using System.Text.RegularExpressions;

namespace PersonalFinance.UiTests;

/// <summary>
/// Đợt 4 (18 bước): trang giới thiệu và đăng nhập gọn lại; đăng ký tài khoản (mỗi người một sổ riêng, dữ liệu tách hẳn);
/// quy tắc tự phân loại; nhập sao kê CSV (xem trước, bỏ chọn, chặn trùng); lịch chi tiêu; người xem không ghi được.
/// </summary>
[Trait("Category", "UI")]
public partial class Dot4DangKyQuyTacSaoKeLichTests : IClassFixture<WebAppServer>
{
    private readonly WebAppServer _server;
    private readonly ITestOutputHelper _output;

    public Dot4DangKyQuyTacSaoKeLichTests(WebAppServer server, ITestOutputHelper output)
    {
        _server = server;
        _output = output;
    }

    [UiFact]
    public async Task DangKy_SoRieng_QuyTac_NhapSaoKe_Lich()
    {
        await using UiSession ui = await UiSession.StartAsync(_server.BaseUrl, _output);
        IPage pg = ui.Page;
        string sample = Path.Combine(_server.WebDirectory, "wwwroot", "files", "mau-sao-ke.csv");

        // 1 trang giới thiệu
        await ui.GoAsync("/gioi-thieu");
        ui.Check("giới thiệu: đầu trang và phần cuối có nút Tạo tài khoản, không còn danh sách tính năng",
            await ui.CountAsync(".lp-top a[href='/dang-ky']") == 1 && await ui.CountAsync(".lp-end-actions a") == 2
            && await ui.CountAsync(".lp-facts") == 0 && await ui.CountAsync(".lp-end p") == 0);

        // 2 trang đăng nhập
        await ui.GoAsync("/dang-nhap");
        bool hiddenBefore = !await pg.Locator("#forgotHelp").IsVisibleAsync();
        await pg.ClickAsync("#forgotToggle");
        ui.Check("đăng nhập: bỏ khung dùng thử, có Quên mật khẩu và liên kết Tạo tài khoản",
            await ui.CountAsync(".pf-demo") == 0 && hiddenBefore && await pg.Locator("#forgotHelp").IsVisibleAsync()
            && await ui.CountAsync(".pf-auth-switch a[href='/dang-ky']") == 1);

        // 3–5 đăng ký sai
        await RegisterAsync(ui, "Lan Anh", "lananh", "matkhau123", terms: false);
        ui.Check("đăng ký: chưa đồng ý điều khoản thì báo lỗi", (await ui.AlertAsync("bad")).Contains("Điều khoản"), await ui.AlertAsync("bad"));
        await RegisterAsync(ui, "Lan Anh", "lananh", "matkhau123", confirm: "matkhau124");
        ui.Check("đăng ký: nhập lại mật khẩu không khớp", (await ui.AlertAsync("bad")).Contains("không khớp"), await ui.AlertAsync("bad"));
        await RegisterAsync(ui, "X", "OWNER", "matkhau123");
        ui.Check("đăng ký: tên đăng nhập đã có (OWNER) bị từ chối", (await ui.AlertAsync("bad")).Contains("đã có người dùng"), await ui.AlertAsync("bad"));

        // 6 đăng ký thành công
        await RegisterAsync(ui, "Lan Anh", "lananh", "matkhau123");
        string start = await ui.CountAsync(".pf-start") > 0 ? await pg.Locator(".pf-start").InnerTextAsync() : string.Empty;
        ui.Check("đăng ký: vào Tổng quan, sổ trống hiện phần Bắt đầu 0/3, chưa có ô số liệu",
            start.Contains("Sổ của bạn đã sẵn sàng") && start.Contains("0/3") && await ui.CountAsync(".pf-stat") == 0
            && (await pg.Locator(".pf-hello").InnerTextAsync()).Contains("Lan Anh"));

        // 7 sổ riêng
        await ui.GoAsync("/giao-dich");
        bool noTransactions = (await pg.Locator(".pf-card-sub").First.InnerTextAsync()).Contains("0 giao dịch") || await ui.CountAsync(".pf-empty") > 0;
        await ui.GoAsync("/danh-muc");
        int categories = await ui.CountAsync(".pf-list-item");
        await ui.GoAsync("/thanh-vien");
        int members = await ui.CountAsync(".pf-member");
        ui.Check("sổ riêng: không có giao dịch của sổ mẫu, có 9 hạng mục mặc định, chỉ một thành viên",
            noTransactions && categories == 9 && members == 1, $"cats={categories} members={members}");

        // 8 thêm tài khoản đầu tiên
        await ui.GoAsync("/tai-khoan");
        await pg.SelectOptionAsync("#accountKind", "Cash");
        await pg.FillAsync("#Input_Name", "Ví tiền mặt");
        await pg.FillAsync("#Input_OpeningBalance", "500000");
        await ui.ClickAndWaitAsync("form[action*='Create'] button[type=submit]");
        await ui.GoAsync("/");
        start = await pg.Locator(".pf-start").InnerTextAsync();
        ui.Check("bắt đầu: thêm tài khoản xong thì Tổng quan hiện số liệu và tiến độ 1/3", start.Contains("1/3") && await ui.CountAsync(".pf-stat") >= 4);
        await ui.LogoutAsync();

        // 9–10 sổ mẫu không bị ảnh hưởng; tên đăng nhập duy nhất trên toàn hệ thống
        await ui.LoginAsync("owner", "Owner@123");
        await ui.GoAsync("/tai-khoan");
        int accounts = await ui.CountAsync(".pf-list a");
        await ui.GoAsync("/thanh-vien");
        ui.Check("sổ mẫu: vẫn 5 tài khoản, không thấy người dùng lananh", accounts == 5 && !(await pg.InnerTextAsync("main")).Contains("lananh"), $"acc={accounts}");
        await pg.FillAsync("#Input_Username", "LanAnh");
        await pg.FillAsync("#Input_Password", "matkhau123");
        await ui.ClickAndWaitAsync("form[action*='handler=Add'] button.btn-primary");
        ui.Check("thành viên: tên đã có ở sổ khác thì không thêm được", (await ui.AlertAsync("bad")).Contains("đã có người dùng"), await ui.AlertAsync("bad"));

        // 11–12 quy tắc
        await ui.GoAsync("/quy-tac?thu=GRAB%20FOOD%20COM%20TAM");
        string tried = await pg.Locator(".pf-try").InnerTextAsync();
        ui.Check("quy tắc: 7 quy tắc mẫu; 'GRAB FOOD COM TAM' xếp vào Ăn uống (từ khóa dài thắng)",
            await ui.CountAsync(".pf-keyword") == 7 && tried.Contains("Ăn uống"), tried.Replace('\n', ' '));
        await pg.FillAsync("#Keyword", "bhd");
        await pg.SelectOptionAsync("#CategoryId", new SelectOptionValue { Label = "Giải trí" });
        await ui.ClickAndWaitAsync("form[action*='Create'] button");
        bool added = (await ui.AlertAsync("good")).Contains("Đã thêm quy tắc");
        await pg.FillAsync("#Keyword", "BHD");
        await pg.SelectOptionAsync("#CategoryId", new SelectOptionValue { Label = "Mua sắm" });
        await ui.ClickAndWaitAsync("form[action*='Create'] button");
        ui.Check("quy tắc: thêm 'bhd' được, thêm 'BHD' lần nữa bị chặn", added && (await ui.AlertAsync("bad")).Contains("Đã có quy tắc"), await ui.AlertAsync("bad"));

        // 13 xem trước sao kê
        await PreviewAsync(ui, sample, "Ví MoMo");
        ILocator rows = pg.Locator("table.pf-import tbody tr");
        int n = await rows.CountAsync();
        var chosen = new List<string>();
        for (int i = 0; i < n; i++)
        {
            chosen.Add(await rows.Nth(i).Locator("select").EvaluateAsync<string>("s => s.options[s.selectedIndex].text"));
        }

        ui.Check("nhập sao kê: xem trước 7 dòng, 6 dòng có hạng mục theo quy tắc, dòng còn lại tạm 'Chi phí khác'",
            n == 7 && await ui.CountAsync(".pf-rule-mark") == 6 && chosen.Count(c => c == "Chi phí khác") == 1 && chosen[3] == "Ăn uống",
            string.Join(", ", chosen));

        // 14 bỏ chọn một dòng rồi nhập
        await rows.Nth(5).Locator("[data-pick]").UncheckAsync();
        string label = await pg.Locator("#pick-count").InnerTextAsync();
        await ui.ClickAndWaitAsync("#import-btn");
        string message = await ui.AlertAsync("good");
        ui.Check("nhập sao kê: bỏ chọn một dòng, nhập 6 giao dịch, quay về trang Thu chi",
            label == "6" && message.Contains("Đã nhập 6 giao dịch") && pg.Url.EndsWith("/giao-dich", StringComparison.Ordinal), message);

        // 15 nhập lại cùng file
        await PreviewAsync(ui, sample, "Ví MoMo");
        int duplicates = await ui.CountAsync("table.pf-import .pf-badge.warn");
        ui.Check("nhập sao kê: nhập lại cùng file thì 6 dòng bị đánh dấu có thể đã ghi",
            duplicates == 6 && await pg.Locator("#pick-count").InnerTextAsync() == "1", $"dup={duplicates}");

        // 16 lịch chi tiêu
        await ui.GoAsync("/lich-chi-tieu?thang=2026-11&ngay=2026-11-18");
        int cells = await ui.CountAsync(".pf-cal td:not(.out)");
        string day = await pg.Locator(".pf-day-list").InnerTextAsync();
        string calendarTotal = await pg.Locator(".pf-cal-stats strong").First.InnerTextAsync();
        await ui.GoAsync("/?thang=2026-11");
        string dashboardTotal = await pg.Locator(".pf-stat-value").Nth(2).InnerTextAsync();
        ui.Check("lịch chi tiêu: 30 ô ngày, ngày 18 có BHD STAR CINEMA, tổng chi khớp Tổng quan",
            cells == 30 && day.Contains("BHD STAR CINEMA") && Digits(calendarTotal) == Digits(dashboardTotal), $"{calendarTotal} / {dashboardTotal}");
        await ui.LogoutAsync();

        // 17 người xem
        await ui.LoginAsync("khach", "Khach@123");
        await ui.GoAsync("/nhap-sao-ke");
        bool viewerImport = (await ui.AlertAsync("warn")).Contains("người xem");
        await ui.GoAsync("/quy-tac");
        ui.Check("người xem: trang nhập sao kê chỉ báo không có quyền, trang quy tắc không có ô thêm",
            viewerImport && await ui.CountAsync("#Keyword") == 0 && await ui.CountAsync(".pf-keyword") == 8);
        await ui.LogoutAsync();

        // 18 đăng nhập lại người dùng mới, tên viết hoa
        await ui.LoginAsync("LANANH", "matkhau123");
        await ui.GoAsync("/tai-khoan");
        ui.Check("đăng nhập lại (tên viết hoa): vào đúng sổ riêng, có 1 tài khoản vừa tạo", await ui.CountAsync(".pf-list a") == 1);

        ui.AssertAllPassed();
    }

    private static async Task RegisterAsync(UiSession ui, string name, string username, string password, string? confirm = null, bool terms = true)
    {
        await ui.GoAsync("/dang-ky");
        await ui.Page.FillAsync("#DisplayName", name);
        await ui.Page.FillAsync("#Username", username);
        await ui.Page.FillAsync("#Password", password);
        await ui.Page.FillAsync("#ConfirmPassword", confirm ?? password);
        if (terms)
        {
            await ui.Page.CheckAsync("#AcceptTerms");
        }

        await ui.ClickAndWaitAsync("button[type=submit]");
    }

    private static async Task PreviewAsync(UiSession ui, string file, string account)
    {
        await ui.GoAsync("/nhap-sao-ke");
        await ui.Page.SelectOptionAsync("#AccountId", new SelectOptionValue { Label = account });
        await ui.Page.SetInputFilesAsync("#Upload", file);
        await ui.ClickAndWaitAsync("form button.btn-primary");
    }

    private static string Digits(string text) => NonDigits().Replace(text, string.Empty);

    [GeneratedRegex(@"\D")]
    private static partial Regex NonDigits();
}
