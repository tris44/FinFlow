namespace PersonalFinance.UiTests;

/// <summary>
/// Đợt 3 (24 bước), các chức năng mới: tổng quan dạng thẻ, hộp "Thêm ghi chép" ở mọi trang, điều chỉnh số dư,
/// ẩn số dư, tùy chỉnh Tổng quan, mục tiêu tiết kiệm, thành viên 3 vai trò (chủ sổ, thành viên, người xem), hồ sơ và đổi mật khẩu.
/// </summary>
[Trait("Category", "UI")]
public class Dot3HoGiaDinhMucTieuTests : IClassFixture<WebAppServer>
{
    private readonly WebAppServer _server;
    private readonly ITestOutputHelper _output;

    public Dot3HoGiaDinhMucTieuTests(WebAppServer server, ITestOutputHelper output)
    {
        _server = server;
        _output = output;
    }

    [UiFact]
    public async Task ThemGhiChep_DieuChinhSoDu_MucTieu_ThanhVien_HoSo()
    {
        await using UiSession ui = await UiSession.StartAsync(_server.BaseUrl, _output);
        IPage pg = ui.Page;
        await ui.LoginAsync("owner", "Owner@123");

        // 1 tổng quan mới
        ui.Check("tổng quan: biểu đồ chi tiêu cộng dồn và tài khoản theo loại",
            await ui.CountAsync("path.pf-svg-now") == 1 && await ui.CountAsync(".pf-group-head") >= 3);

        // 2 thêm ghi chép từ hộp nhanh trên trang tổng quan
        int before = await TransactionCountAsync(ui);
        await ui.GoAsync("/");
        await OpenQuickAddAsync(pg, "Expense");
        await pg.Locator("#pf-quick-add .pf-chips button", new PageLocatorOptions { HasText = "Ăn uống" }).First.ClickAsync();
        await pg.FillAsync("#q-amount", "85000");
        await ui.ClickAndWaitAsync("#pf-quick-add button.btn-primary[type=submit]");
        string saved = await ui.AlertAsync("good");
        ui.Check("thêm ghi chép: ghi chi từ hộp nhanh, quay lại đúng trang", saved.Contains("Đã ghi khoản chi 85.000") && pg.Url.TrimEnd('/') == ui.BaseUrl, saved);
        int after = await TransactionCountAsync(ui);
        ui.Check("thêm ghi chép: số giao dịch tăng 1", after == before + 1, $"{before} → {after}");

        // 3 chuyển cùng tài khoản: hộp tự mở lại kèm lỗi, giữ đúng thẻ
        await OpenQuickAddAsync(pg, "Transfer");
        await pg.FillAsync("#q-amount", "50000");
        await pg.SelectOptionAsync("#q-account", new SelectOptionValue { Label = "Ví tiền mặt" });
        await pg.SelectOptionAsync("#q-to", new SelectOptionValue { Label = "Ví tiền mặt" });
        await ui.ClickAndWaitAsync("#pf-quick-add button.btn-primary[type=submit]");
        await pg.Locator("#pf-quick-add.show").WaitForAsync();
        string error = await pg.Locator("#pf-quick-add .pf-alert.bad").InnerTextAsync();
        ui.Check("thêm ghi chép: lỗi hiện ngay trong hộp, giữ thẻ Chuyển khoản", error.Contains("khác") && await pg.Locator("#q-Transfer").IsCheckedAsync(), error);
        await pg.Keyboard.PressAsync("Escape");

        // 4 điều chỉnh số dư
        await OpenQuickAddAsync(pg, "Adjust");
        await pg.SelectOptionAsync("#q-account", new SelectOptionValue { Label = "Ví MoMo" });
        await pg.FillAsync("#q-actual", "1000000");
        await ui.ClickAndWaitAsync("#pf-quick-add button.btn-primary[type=submit]");
        ui.Check("điều chỉnh số dư: ghi phần chênh lệch", (await ui.AlertAsync("good")).Contains("về 1.000.000"), await ui.AlertAsync("good"));
        await ui.GoAsync("/tai-khoan");
        string momo = await pg.Locator(".pf-list a", new PageLocatorOptions { HasText = "Ví MoMo" }).InnerTextAsync();
        ui.Check("điều chỉnh số dư: Ví MoMo còn 1.000.000 đ", momo.Contains("1.000.000"), momo.Replace('\n', ' '));
        await ui.GoAsync("/giao-dich?FilterKind=AdjustDown");
        ui.Check("điều chỉnh số dư: có một dòng điều chỉnh giảm, không tính vào chi",
            (await pg.Locator(".pf-card-sub").First.InnerTextAsync()).Contains("1 giao dịch") && (await pg.InnerTextAsync("main")).Contains("Chi −0"));
        await OpenQuickAddAsync(pg, "Adjust");
        await pg.SelectOptionAsync("#q-account", new SelectOptionValue { Label = "Ví MoMo" });
        await pg.FillAsync("#q-actual", "1000000");
        await ui.ClickAndWaitAsync("#pf-quick-add button.btn-primary[type=submit]");
        await pg.Locator("#pf-quick-add.show").WaitForAsync();
        ui.Check("điều chỉnh số dư: số đã khớp thì báo lỗi", (await pg.Locator("#pf-quick-add .pf-alert.bad").InnerTextAsync()).Contains("khớp"));
        await pg.Keyboard.PressAsync("Escape");

        // 5 ẩn số dư (con mắt cạnh tổng số dư), nhớ sau khi tải lại; chỉ làm mờ số dư
        await ui.GoAsync("/tai-khoan");
        const string hiddenJs = "document.documentElement.hasAttribute('data-hide-money')";
        const string blurJs = "getComputedStyle(document.querySelector('.pf-bal')).filter";
        await pg.ClickAsync("[data-money-toggle]");
        await pg.ReloadAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        bool hidden = await pg.EvaluateAsync<bool>(hiddenJs) && (await pg.EvaluateAsync<string>(blurJs)).Contains("blur");
        await pg.ClickAsync("[data-money-toggle]");
        bool shown = !await pg.EvaluateAsync<bool>(hiddenJs);
        ui.Check("ẩn số dư: bật, giữ sau khi tải lại, tắt được", hidden && shown);

        // 5b tùy chỉnh Tổng quan: tắt/bật khối, nhớ theo người dùng, về mặc định
        await ui.GoAsync("/");
        await pg.ClickAsync("button[data-bs-target='#pf-dash-custom']");
        await pg.Locator("#pf-dash-custom.show").WaitForAsync();
        await pg.UncheckAsync("#w-tai-khoan");
        await pg.CheckAsync("#w-dau-tu");
        await ui.ClickAndWaitAsync("#pf-dash-custom button.btn-primary[type=submit]");
        var titles = await pg.Locator(".pf-card-title").AllInnerTextsAsync();
        bool custom = !titles.Contains("Tài khoản") && titles.Contains("Danh mục đầu tư");
        await pg.ClickAsync("button[data-bs-target='#pf-dash-custom']");
        await pg.Locator("#pf-dash-custom.show").WaitForAsync();
        await ui.ClickAndWaitAsync("#pf-dash-custom button[name=reset]");
        titles = await pg.Locator(".pf-card-title").AllInnerTextsAsync();
        bool reset = titles.Contains("Tài khoản") && !titles.Contains("Danh mục đầu tư");
        ui.Check("tùy chỉnh tổng quan: ẩn/hiện khối, về mặc định", custom && reset, string.Join(" | ", titles));

        // 6 mục tiêu tiết kiệm
        await ui.GoAsync("/muc-tieu");
        await pg.ClickAsync("button:has-text('Mục tiêu mới')");
        await pg.Locator("#goal-new.show").WaitForAsync();
        await ui.ClickAndWaitAsync("#goal-new button:has-text('Tạo mục tiêu')");
        await pg.Locator("#goal-new.show").WaitForAsync();
        var errors = await pg.Locator("#goal-new .field-error:not(:empty)").AllInnerTextsAsync();
        ui.Check("mục tiêu: bỏ trống báo lỗi tại ô, hộp tự mở lại", errors.Count == 2, string.Join("; ", errors));
        await pg.FillAsync("#Input_Name", "Mua xe máy");
        await pg.FillAsync("#Input_Target", "30000000");
        await pg.FillAsync("#Input_Date", "2027-06-30");
        await ui.ClickAndWaitAsync("#goal-new button:has-text('Tạo mục tiêu')");
        ILocator card = pg.Locator(".pf-goal", new PageLocatorOptions { HasText = "Mua xe máy" });
        ui.Check("mục tiêu: tạo mới, có số tiền cần để dành mỗi tháng", await card.CountAsync() == 1 && (await card.InnerTextAsync()).Contains("/tháng"));
        await card.Locator("summary").ClickAsync();
        await card.Locator("input[name=amount]").FillAsync("5000000");
        await card.Locator("button:has-text('Góp')").ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        card = pg.Locator(".pf-goal", new PageLocatorOptions { HasText = "Mua xe máy" });
        ui.Check("mục tiêu: góp thêm, tiến độ 16,7%", (await card.InnerTextAsync()).Contains("16,7%"), await ui.AlertAsync("good"));
        await card.Locator("summary").ClickAsync();
        await card.Locator("input[name=amount]").FillAsync("9999999");
        await card.Locator("button:has-text('Rút')").ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ui.Check("mục tiêu: rút quá số đã góp bị chặn", (await ui.AlertAsync("bad")).Length > 0, await ui.AlertAsync("bad"));

        // 7 thành viên (chỉ chủ sổ)
        await ui.GoAsync("/thanh-vien");
        ui.Check("thành viên: bảng quyền 4 quyền × 3 vai trò", await ui.CountAsync(".pf-perm tbody tr") == 4);
        await pg.FillAsync("#Input_Username", "lanchi");
        await pg.FillAsync("#Input_DisplayName", "Lan Chi");
        await pg.FillAsync("#Input_Password", "abc");
        await ui.ClickAndWaitAsync("button:has-text('Thêm vào sổ')");
        ui.Check("thành viên: mật khẩu yếu bị từ chối", (await ui.AlertAsync("bad")).Length > 0, await ui.AlertAsync("bad"));
        await pg.FillAsync("#Input_Username", "lanchi");
        await pg.FillAsync("#Input_DisplayName", "Lan Chi");
        await pg.FillAsync("#Input_Password", "LanChi2026");
        await ui.ClickAndWaitAsync("button:has-text('Thêm vào sổ')");
        ILocator member = pg.Locator(".pf-member", new PageLocatorOptions { HasText = "Lan Chi" });
        ui.Check("thành viên: thêm với vai trò Thành viên", await member.CountAsync() == 1 && (await member.InnerTextAsync()).Contains("Thành viên"));
        await member.Locator("button:has-text('Đổi vai trò')").ClickAsync();
        await member.Locator("button.dropdown-item:has-text('Người xem')").ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        member = pg.Locator(".pf-member", new PageLocatorOptions { HasText = "Lan Chi" });
        ui.Check("thành viên: đổi vai trò sang Người xem", (await member.InnerTextAsync()).Contains("Người xem"));
        await member.Locator("button:has-text('Đổi vai trò')").ClickAsync();
        await member.Locator("button.dropdown-item:has-text('Thành viên')").ClickAsync();
        await pg.WaitForLoadStateAsync(LoadState.NetworkIdle);
        ILocator me = pg.Locator(".pf-member", new PageLocatorOptions { HasText = "Minh Trí" });
        ui.Check("thành viên: không có nút đổi vai trò của chính mình", await me.Locator("button:has-text('Đổi vai trò')").CountAsync() == 0);

        // 8 thành viên đăng nhập: ghi được, không quản lý được
        await ui.LogoutAsync();
        await ui.LoginAsync("lanchi", "LanChi2026");
        string nav = await pg.InnerTextAsync(".pf-nav");
        ui.Check("vai trò Thành viên: ghi được, không thấy Nhật ký và Thành viên",
            await ui.CountAsync(".pf-quick") == 1 && !nav.Contains("Nhật ký") && !nav.Contains("Thành viên"));
        await ui.GoAsync("/thanh-vien");
        string fake = await pg.EvaluateAsync<string>("""
            async () => {
                const token = document.querySelector('input[name=__RequestVerificationToken]').value;
                const body = new URLSearchParams({ '__RequestVerificationToken': token, 'Input.Username': 'hacker', 'Input.Role': 'Owner', 'Input.Password': 'Hacker2026' });
                const r = await fetch('/thanh-vien?handler=Add', { method: 'POST', body });
                return await r.text();
            }
            """);
        ui.Check("vai trò Thành viên: POST giả thêm chủ sổ bị chặn ở Service", fake.Contains("quyền", StringComparison.OrdinalIgnoreCase));

        // 9 hồ sơ: đổi mật khẩu
        await ui.GoAsync("/ho-so");
        await pg.FillAsync("#CurrentPassword", "sai-mat-khau1");
        await pg.FillAsync("#NewPassword", "LanChi2027");
        await pg.FillAsync("#ConfirmPassword", "LanChi2027");
        await ui.ClickAndWaitAsync("button:has-text('Đổi mật khẩu')");
        ui.Check("hồ sơ: sai mật khẩu hiện tại bị từ chối", (await ui.AlertAsync("bad")).Contains("không đúng"));
        await pg.FillAsync("#CurrentPassword", "LanChi2026");
        await pg.FillAsync("#NewPassword", "LanChi2027");
        await pg.FillAsync("#ConfirmPassword", "LanChi2027");
        await ui.ClickAndWaitAsync("button:has-text('Đổi mật khẩu')");
        await ui.LogoutAsync();
        await ui.LoginAsync("lanchi", "LanChi2027");
        ui.Check("hồ sơ: đổi mật khẩu rồi đăng nhập bằng mật khẩu mới", (await pg.InnerTextAsync(".pf-hello")).Contains("Lan Chi"));

        // 10 người xem: không ghi được kể cả gửi POST giả vào hộp Thêm ghi chép
        await ui.LogoutAsync();
        await ui.LoginAsync("khach", "Khach@123");
        await ui.GoAsync("/tai-khoan");
        string accountId = (await pg.Locator(".pf-list a").First.GetAttributeAsync("href"))!.Split("id=")[1];
        before = await TransactionCountAsync(ui);
        await pg.EvaluateAsync("""
            async (accountId) => {
                const token = document.querySelector('input[name=__RequestVerificationToken]').value;
                const body = new URLSearchParams({ '__RequestVerificationToken': token, 'QuickKind': 'Adjust', 'Amount': '99999999', 'AccountId': accountId, 'Date': '2026-11-20' });
                await fetch('/giao-dich?handler=Quick', { method: 'POST', body });
            }
            """, accountId);
        after = await TransactionCountAsync(ui);
        ui.Check("người xem: không có nút Thêm ghi chép, POST giả không ghi được",
            await ui.CountAsync(".pf-quick, .pf-top-add") == 0 && before == after, $"{before} / {after}");
        await ui.GoAsync("/muc-tieu");
        ui.Check("người xem: trang mục tiêu không có nút sửa", await ui.CountAsync("button:has-text('Mục tiêu mới'), button:has-text('Góp')") == 0);

        ui.AssertAllPassed();
    }

    private static async Task OpenQuickAddAsync(IPage page, string kind)
    {
        if (kind == "Expense")
        {
            await page.Locator(".pf-quick .btn-primary").First.ClickAsync();
        }
        else
        {
            await page.ClickAsync(".pf-quick .dropdown-toggle");
            await page.ClickAsync($".pf-quick .dropdown-item[data-quick-kind={kind}]");
        }

        await page.Locator("#pf-quick-add.show").WaitForAsync();
    }

    /// <summary>Tổng số giao dịch trên trang Thu chi (dòng "N giao dịch").</summary>
    private static async Task<int> TransactionCountAsync(UiSession ui)
    {
        await ui.GoAsync("/giao-dich");
        string text = await ui.Page.Locator(".pf-card-sub").First.InnerTextAsync();
        return int.Parse(text.Split(' ')[0]);
    }
}
