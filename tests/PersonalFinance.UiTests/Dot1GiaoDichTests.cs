using System.Text.RegularExpressions;

namespace PersonalFinance.UiTests;

/// <summary>
/// Đợt 1 (18 bước): đăng nhập, ghi nhớ đăng nhập, đổi tháng, báo lỗi tại ô, ghi chi và cảnh báo ngân sách,
/// chặn chi quá số dư, chuyển khoản, lọc, phân trang, xoá, tài khoản, hạng mục, phân quyền người xem (kể cả gửi POST giả).
/// </summary>
[Trait("Category", "UI")]
public class Dot1GiaoDichTests : IClassFixture<WebAppServer>
{
    private readonly WebAppServer _server;
    private readonly ITestOutputHelper _output;

    public Dot1GiaoDichTests(WebAppServer server, ITestOutputHelper output)
    {
        _server = server;
        _output = output;
    }

    [UiFact]
    public async Task DangNhap_ThuChi_TaiKhoan_HangMuc_PhanQuyen()
    {
        await using UiSession ui = await UiSession.StartAsync(_server.BaseUrl, _output);
        IPage pg = ui.Page;

        // 1 sai mật khẩu
        await ui.LoginAsync("owner", "sai");
        string bad = await ui.AlertAsync("bad");
        ui.Check("sai mật khẩu báo lỗi", bad.Contains("Sai", StringComparison.OrdinalIgnoreCase) || bad.Contains("không đúng"), bad);

        // 2 đăng nhập có ghi nhớ
        await ui.LoginAsync("owner", "Owner@123", remember: true);
        var cookie = (await ui.Context.CookiesAsync()).Single(c => c.Name == "pf.auth");
        ui.Check("ghi nhớ đăng nhập: cookie có hạn", cookie.Expires > 0, cookie.Expires.ToString());
        ui.Check("vào tổng quan, chào theo tên", (await pg.InnerTextAsync(".pf-hello")).Contains("Minh Trí"));

        // 3 đổi tháng
        await pg.SelectOptionAsync("select[name=thang]", "2026-10"); // chọn xong tự gửi biểu mẫu
        await pg.WaitForURLAsync(new Regex("thang=2026-10"));
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ui.Check("đổi tháng 10", (await pg.InnerTextAsync(".pf-hello-sub")).Contains("tháng 10/2026"));

        // 4 bỏ trống ô bắt buộc
        await ui.GoAsync("/giao-dich#them");
        await ui.ClickAndWaitAsync("button:has-text('Lưu giao dịch')");
        var errors = await pg.Locator(".field-error:not(:empty)").AllInnerTextsAsync();
        ui.Check("báo lỗi từng ô, tiếng Việt", errors.Count >= 3 && !errors.Any(e => e.Contains("invalid")), string.Join("; ", errors));

        // 5 ghi chi Mua sắm -> cảnh báo ngân sách (Observer)
        await pg.FillAsync("#Input_Amount", "100000");
        await pg.SelectOptionAsync("#Input_CategoryId", new SelectOptionValue { Label = "Mua sắm" });
        await pg.SelectOptionAsync("#Input_AccountId", new SelectOptionValue { Index = 1 });
        await pg.FillAsync("#Input_Note", "Kiểm thử giao diện");
        await ui.ClickAndWaitAsync("button:has-text('Lưu giao dịch')");
        ui.Check("ghi chi thành công", await ui.CountAsync(".pf-alert.good") == 1, await ui.AlertAsync("good"));
        ui.Check("cảnh báo ngân sách", await ui.CountAsync(".pf-alert.warn") >= 1, await ui.AlertAsync("warn"));

        // 6 chi quá số dư
        await pg.FillAsync("#Input_Amount", "999000000");
        await pg.SelectOptionAsync("#Input_CategoryId", new SelectOptionValue { Label = "Ăn uống" });
        await pg.SelectOptionAsync("#Input_AccountId", new SelectOptionValue { Index = 1 });
        await ui.ClickAndWaitAsync("button:has-text('Lưu giao dịch')");
        ui.Check("chặn chi quá số dư", await ui.CountAsync(".pf-alert.bad") == 1, await ui.AlertAsync("bad"));

        // 7 chuyển khoản cùng tài khoản
        await pg.ClickAsync("label[for=kind-Transfer]");
        ui.Check("chuyển khoản ẩn ô hạng mục", !await pg.Locator("#Input_CategoryId").IsVisibleAsync());
        await pg.FillAsync("#Input_Amount", "50000");
        await pg.SelectOptionAsync("#Input_AccountId", new SelectOptionValue { Index = 1 });
        await pg.SelectOptionAsync("#Input_ToAccountId", new SelectOptionValue { Index = 1 });
        await ui.ClickAndWaitAsync("button:has-text('Lưu giao dịch')");
        ui.Check("chuyển cùng tài khoản bị chặn", (await pg.InnerTextAsync("[data-valmsg-for='Input.ToAccountId']")).Contains("khác"));

        // 8 lọc + phân trang + xoá giữ nguyên trang
        await ui.GoAsync("/giao-dich?Keyword=ch%E1%BB%A3");
        string sub = await pg.Locator(".pf-card-sub").First.InnerTextAsync();
        ui.Check("lọc từ khoá 'chợ'", sub.Contains("9 giao dịch"), sub);
        await ui.GoAsync("/giao-dich?trang=2");
        string foot = await pg.InnerTextAsync(@"text=/Hiển thị \d+–\d+/");
        ui.Check("phân trang trang 2", foot.StartsWith("Hiển thị 16–30"), foot);
        await pg.Locator("button[aria-label='Xoá giao dịch']").First.ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ui.Check("xoá xong vẫn ở trang 2", pg.Url.Contains("trang=2") && await ui.CountAsync(".pf-alert.good") == 1, pg.Url);

        // 9 thẻ tín dụng thiếu hạn mức
        await ui.GoAsync("/tai-khoan");
        await pg.SelectOptionAsync("#accountKind", "Credit");
        await pg.FillAsync("#Input_Name", "Thẻ thử");
        await ui.ClickAndWaitAsync("button:has-text('Thêm tài khoản')");
        ui.Check("thẻ thiếu hạn mức báo lỗi tại ô", (await pg.InnerTextAsync("[data-valmsg-for='Input.CreditLimit']")).Trim().Length > 0);

        // 10 xoá tài khoản có giao dịch
        await ui.GoAsync("/tai-khoan");
        await ui.ClickAndWaitAsync("button:has-text('Xoá')");
        ui.Check("không xoá được tài khoản có giao dịch", await ui.CountAsync(".pf-alert.bad") == 1, await ui.AlertAsync("bad"));

        // 11 đổi tên hạng mục bằng nút bút
        await ui.GoAsync("/danh-muc");
        ILocator row = pg.Locator("[data-row]", new PageLocatorOptions { HasText = "Giải trí" }).First;
        await row.Locator("[data-start]").ClickAsync();
        await row.Locator("[data-edit] input[name=NewName]").FillAsync("Giải trí & phim");
        await row.Locator("[data-edit] button:has-text('Lưu')").ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ui.Check("đổi tên hạng mục", (await pg.InnerTextAsync("main")).Contains("Giải trí & phim") && await ui.CountAsync(".pf-alert.good") == 1);

        // 12 người xem: không có nút ghi, POST giả bị chặn ở tầng Service
        await ui.LogoutAsync();
        await ui.LoginAsync("khach", "Khach@123");
        await ui.GoAsync("/giao-dich");
        ui.Check("người xem không thấy biểu mẫu",
            await ui.CountAsync("button:has-text('Lưu giao dịch')") == 0 && await ui.CountAsync("text=Thêm ghi chép") == 0);
        string response = await pg.EvaluateAsync<string>("""
            async () => {
                const token = document.querySelector('input[name=__RequestVerificationToken]').value;
                const body = new URLSearchParams({ '__RequestVerificationToken': token, 'Input.Kind': 'Income', 'Input.Amount': '1000',
                    'Input.Date': '2026-11-01', 'Input.AccountId': '00000000-0000-0000-0000-000000000001', 'Input.CategoryId': '00000000-0000-0000-0000-000000000002' });
                const r = await fetch('/giao-dich?handler=Add', { method: 'POST', body });
                return await r.text();
            }
            """);
        ui.Check("POST giả của người xem bị chặn", response.Contains("quyền", StringComparison.OrdinalIgnoreCase));

        ui.AssertAllPassed();
    }
}
