"""Kiểm thử giao diện web tự động bằng Playwright. Chạy web ở chế độ dữ liệu mẫu (UseInMemoryDemo = true),
mỗi lần chạy script khởi động lại web để dữ liệu mẫu sạch. Xem tests/ui/README.md."""
import asyncio, re
from playwright.async_api import async_playwright
import os
BASE = os.environ.get("BASE_URL", "http://localhost:5000")
CHROME = os.environ.get("CHROME_PATH")  # để trống: dùng Chromium của Playwright
results = []
def check(name, ok, info=""):
    results.append((name, ok)); print(("PASS " if ok else "FAIL ") + name + (f"  [{info}]" if info else ""))

async def login(pg, user, pw, remember=False):
    await pg.goto(BASE + "/dang-nhap")
    await pg.fill("#Username", user); await pg.fill("#Password", pw)
    if remember: await pg.check("#RememberMe")
    await pg.click("button[type=submit]"); await pg.wait_for_load_state("networkidle")

async def main():
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path=CHROME) if CHROME else await p.chromium.launch()
        ctx = await b.new_context(viewport={"width": 1366, "height": 900}, locale="vi-VN")
        pg = await ctx.new_page()
        # 1 sai mật khẩu
        await login(pg, "owner", "sai")
        check("sai mật khẩu báo lỗi", "không đúng" in (await pg.inner_text(".pf-alert.bad")).lower() or "sai" in (await pg.inner_text(".pf-alert.bad")).lower(), await pg.inner_text(".pf-alert.bad"))
        # 2 đăng nhập có ghi nhớ
        await login(pg, "owner", "Owner@123", remember=True)
        cookie = [c for c in await ctx.cookies() if c["name"] == "pf.auth"][0]
        check("ghi nhớ đăng nhập: cookie có hạn", cookie["expires"] > 0, str(cookie["expires"]))
        check("vào tổng quan", "Tổng quan tài chính" in await pg.inner_text("h1"))
        # 3 đổi tháng
        async with pg.expect_navigation():
            await pg.select_option("select[name=thang]", "2026-10")
        check("đổi tháng 10", "tháng 10/2026" in await pg.inner_text(".pf-subtitle"))
        # 4 bỏ trống ô bắt buộc
        await pg.goto(BASE + "/giao-dich#them")
        await pg.click("button:has-text('Lưu giao dịch')"); await pg.wait_for_load_state("networkidle")
        errs = await pg.locator(".field-error:not(:empty)").all_inner_texts()
        check("báo lỗi từng ô, tiếng Việt", len(errs) >= 3 and not any("invalid" in e for e in errs), "; ".join(errs))
        # 5 ghi chi Mua sắm -> cảnh báo ngân sách (Observer)
        await pg.fill("#Input_Amount", "100000")
        await pg.select_option("#Input_CategoryId", label="Mua sắm")
        await pg.select_option("#Input_AccountId", index=1)
        await pg.fill("#Input_Note", "Kiểm thử giao diện")
        await pg.click("button:has-text('Lưu giao dịch')"); await pg.wait_for_load_state("networkidle")
        check("ghi chi thành công", await pg.locator(".pf-alert.good").count() == 1, await pg.inner_text(".pf-alert.good"))
        check("cảnh báo ngân sách", await pg.locator(".pf-alert.warn").count() >= 1, (await pg.locator(".pf-alert.warn").all_inner_texts())[:1])
        # 6 chi quá số dư
        await pg.fill("#Input_Amount", "999000000")
        await pg.select_option("#Input_CategoryId", label="Ăn uống")
        await pg.select_option("#Input_AccountId", index=1)
        await pg.click("button:has-text('Lưu giao dịch')"); await pg.wait_for_load_state("networkidle")
        check("chặn chi quá số dư", await pg.locator(".pf-alert.bad").count() == 1, await pg.inner_text(".pf-alert.bad"))
        # 7 chuyển khoản cùng tài khoản
        await pg.click("label[for=kind-Transfer]")
        check("chuyển khoản ẩn ô hạng mục", not await pg.locator("#Input_CategoryId").is_visible())
        await pg.fill("#Input_Amount", "50000")
        await pg.select_option("#Input_AccountId", index=1); await pg.select_option("#Input_ToAccountId", index=1)
        await pg.click("button:has-text('Lưu giao dịch')"); await pg.wait_for_load_state("networkidle")
        check("chuyển cùng tài khoản bị chặn", "khác" in await pg.inner_text("[data-valmsg-for='Input.ToAccountId']"))
        # 8 lọc + phân trang + xoá giữ nguyên trang
        await pg.goto(BASE + "/giao-dich?Keyword=ch%E1%BB%A3")
        check("lọc từ khoá 'chợ'", "9 giao dịch" in await pg.inner_text(".pf-card-sub"), await pg.inner_text(".pf-card-sub"))
        await pg.goto(BASE + "/giao-dich?trang=2");
        foot = await pg.inner_text("text=/Hiển thị \\d+–\\d+/")
        check("phân trang trang 2", foot.startswith("Hiển thị 16–30"), foot)
        pg.once("dialog", lambda d: asyncio.ensure_future(d.accept()))
        await pg.locator("button[aria-label='Xoá giao dịch']").first.click(); await pg.wait_for_load_state("networkidle")
        check("xoá xong vẫn ở trang 2", "trang=2" in pg.url and await pg.locator(".pf-alert.good").count() == 1, pg.url)
        # 9 thẻ tín dụng thiếu hạn mức
        await pg.goto(BASE + "/tai-khoan")
        await pg.select_option("#accountKind", "Credit"); await pg.fill("#Input_Name", "Thẻ thử")
        await pg.click("button:has-text('Thêm tài khoản')"); await pg.wait_for_load_state("networkidle")
        check("thẻ thiếu hạn mức báo lỗi tại ô", len((await pg.inner_text("[data-valmsg-for='Input.CreditLimit']")).strip()) > 0)
        # 10 xoá tài khoản có giao dịch
        await pg.goto(BASE + "/tai-khoan")
        pg.once("dialog", lambda d: asyncio.ensure_future(d.accept()))
        await pg.click("button:has-text('Xoá')"); await pg.wait_for_load_state("networkidle")
        check("không xoá được tài khoản có giao dịch", await pg.locator(".pf-alert.bad").count() == 1, await pg.inner_text(".pf-alert.bad"))
        # 11 đổi tên hạng mục bằng nút bút
        await pg.goto(BASE + "/danh-muc")
        row = pg.locator("[data-row]", has_text="Giải trí").first
        await row.locator("[data-start]").click()
        await row.locator("[data-edit] input[name=NewName]").fill("Giải trí & phim")
        await row.locator("[data-edit] button:has-text('Lưu')").click(); await pg.wait_for_load_state("networkidle")
        check("đổi tên hạng mục", "Giải trí & phim" in await pg.inner_text("main") and await pg.locator(".pf-alert.good").count() == 1)
        # 12 người xem: không có nút ghi, POST giả bị chặn ở tầng Service
        await pg.click("button[aria-label='Đăng xuất']"); await pg.wait_for_load_state("networkidle")
        await login(pg, "khach", "Khach@123")
        await pg.goto(BASE + "/giao-dich")
        check("người xem không thấy biểu mẫu", await pg.locator("button:has-text('Lưu giao dịch')").count() == 0 and await pg.locator("text=Thêm giao dịch").count() == 0)
        status = await pg.evaluate("""async () => {
            const token = document.querySelector('input[name=__RequestVerificationToken]').value;
            const body = new URLSearchParams({ '__RequestVerificationToken': token, 'Input.Kind': 'Income', 'Input.Amount': '1000',
                'Input.Date': '2026-11-01', 'Input.AccountId': '00000000-0000-0000-0000-000000000001', 'Input.CategoryId': '00000000-0000-0000-0000-000000000002' });
            const r = await fetch('/giao-dich?handler=Add', { method: 'POST', body });
            return await r.text(); }""")
        check("POST giả của người xem bị chặn", "quyền" in status.lower())
        await b.close()
    print(f"\n{sum(ok for _, ok in results)}/{len(results)} PASS")
asyncio.run(main())
