"""Kiểm thử giao diện web tự động bằng Playwright. Chạy web ở chế độ dữ liệu mẫu (UseInMemoryDemo = true),
mỗi lần chạy script khởi động lại web để dữ liệu mẫu sạch. Xem tests/ui/README.md."""
import asyncio, io, zipfile
from playwright.async_api import async_playwright
import os
BASE = os.environ.get("BASE_URL", "http://localhost:5000")
CHROME = os.environ.get("CHROME_PATH")  # để trống: dùng Chromium của Playwright
results = []
def check(name, ok, info=""):
    results.append((name, ok)); print(("PASS " if ok else "FAIL ") + name + (f"  [{info}]" if info else ""))

async def login(pg, user, pw):
    await pg.goto(BASE + "/dang-nhap")
    await pg.fill("#Username", user); await pg.fill("#Password", pw)
    await pg.click("button[type=submit]"); await pg.wait_for_load_state("networkidle")

async def alert(pg, kind):
    loc = pg.locator(f".pf-alert.{kind}")
    return (await loc.first.inner_text()) if await loc.count() else ""

async def main():
    async with async_playwright() as p:
        b = await p.chromium.launch(executable_path=CHROME) if CHROME else await p.chromium.launch()
        ctx = await b.new_context(viewport={"width": 1366, "height": 900}, locale="vi-VN", accept_downloads=True)
        pg = await ctx.new_page()
        pg.on("dialog", lambda d: asyncio.ensure_future(d.accept()))
        await login(pg, "owner", "Owner@123")

        # ---- Ngân sách ----
        await pg.goto(BASE + "/ngan-sach")
        await pg.click("button:has-text('Lập ngân sách')"); await pg.wait_for_load_state("networkidle")
        errs = await pg.locator(".field-error:not(:empty)").all_inner_texts()
        check("ngân sách: bỏ trống báo lỗi tại ô", len(errs) == 2, "; ".join(errs))
        await pg.select_option("#CategoryId", label="Nhà ở"); await pg.fill("#Limit", "5000000")
        await pg.click("button:has-text('Lập ngân sách')"); await pg.wait_for_load_state("networkidle")
        check("ngân sách: lập mới", "Đã lập" in await alert(pg, "good"))
        row = pg.locator("[data-budget]", has_text="Nhà ở")
        await row.locator("[data-start]").click(); await row.locator("input[name=NewLimit]").fill("4000000")
        await row.locator("button:has-text('Lưu')").click(); await pg.wait_for_load_state("networkidle")
        check("ngân sách: đổi hạn mức → vượt (4,5tr/4tr)", "Vượt" in await pg.locator("[data-budget]", has_text="Nhà ở").inner_text())
        await pg.locator("[data-budget]", has_text="Nhà ở").locator("button[aria-label^='Xoá']").click(); await pg.wait_for_load_state("networkidle")
        check("ngân sách: xoá", await pg.locator("[data-budget]", has_text="Nhà ở").count() == 0)
        await pg.goto(BASE + "/ngan-sach?thang=2026-12")
        check("ngân sách: xem tháng sau (12/2026)", "12/2026" in await pg.inner_text("h1"))

        # ---- Hóa đơn ----
        await pg.goto(BASE + "/hoa-don")
        # Dữ liệu mẫu có ngày cố định nên số hóa đơn quá hạn tăng dần theo lịch thật:
        # so sánh trước/sau thay vì đòi về 0.
        overdue_before = await pg.locator(".pf-item.overdue").count()
        bell = pg.locator(".pf-bell .count")
        bell_before = int(await bell.inner_text()) if await bell.count() else 0
        item = pg.locator(".pf-item.overdue").first
        name = await item.locator(".pf-tx-title").inner_text()
        await item.locator("[data-start]").click()
        await item.locator("button:has-text('Xác nhận trả')").click(); await pg.wait_for_load_state("networkidle")
        check("hóa đơn: trả hóa đơn quá hạn", "tạo hóa đơn kỳ sau" in await alert(pg, "good"), name)
        bell_after = int(await bell.inner_text()) if await bell.count() else 0
        check("hóa đơn: bớt một hóa đơn quá hạn, chuông giảm 1",
              await pg.locator(".pf-item.overdue").count() == overdue_before - 1 and bell_after == bell_before - 1,
              f"{bell_before} → {bell_after}")
        pending_before = await pg.locator(".pf-item:has(.pf-badge.warn)").count()
        await pg.locator(".pf-item:has(.pf-badge.warn)").last.locator("button:has-text('Hủy')").click(); await pg.wait_for_load_state("networkidle")
        check("hóa đơn: hủy", "Đã hủy" in await alert(pg, "good") and await pg.locator(".pf-item:has(.pf-badge.warn)").count() == pending_before - 1)
        await pg.click("button:has-text('Thêm hóa đơn')"); await pg.wait_for_load_state("networkidle")
        check("hóa đơn: thêm thiếu dữ liệu báo lỗi", await pg.locator(".field-error:not(:empty)").count() >= 4)
        await pg.fill("#Input_Name", "Học phí tiếng Anh"); await pg.fill("#Input_Amount", "9000000")
        await pg.select_option("#Input_CategoryId", label="Chi phí khác"); await pg.select_option("#Input_AccountId", label="Ví MoMo")
        await pg.click("button:has-text('Thêm hóa đơn')"); await pg.wait_for_load_state("networkidle")
        check("hóa đơn: thêm mới", "Học phí tiếng Anh" in await pg.inner_text("main"))
        check("dự báo: cảnh báo ví MoMo thiếu tiền", "Ví MoMo không đủ tiền" in await pg.inner_text("main"))

        # ---- Đầu tư: đổi Strategy, bán ----
        await pg.goto(BASE + "/dau-tu")
        await pg.select_option("#costBasis", "FifoCostStrategy"); await pg.wait_for_load_state("networkidle")
        check("đầu tư: đổi sang FIFO (nhớ bằng cookie)", "FIFO" in await alert(pg, "good") and await pg.locator("#costBasis").input_value() == "FifoCostStrategy")
        await pg.click("label[for=side-sell]")
        await pg.select_option("#Order_HoldingId", index=1)
        await pg.fill("#Order_Quantity", "10"); await pg.fill("#Order_UnitPrice", "120000")
        await pg.select_option("#Order_AccountId", label="Tài khoản chứng khoán (10.787.500 đ)")
        await pg.click("button:has-text('Đặt lệnh')"); await pg.wait_for_load_state("networkidle")
        msg = await alert(pg, "good")
        check("đầu tư: bán theo FIFO ghi lãi", "Lãi/lỗ đã thực hiện" in msg and "FIFO" in msg, msg)
        await pg.click("label[for=side-sell]")
        await pg.select_option("#Order_HoldingId", index=1); await pg.fill("#Order_Quantity", "99999"); await pg.fill("#Order_UnitPrice", "1000")
        await pg.select_option("#Order_AccountId", index=1)
        await pg.click("button:has-text('Đặt lệnh')"); await pg.wait_for_load_state("networkidle")
        check("đầu tư: bán quá số lượng bị chặn", len(await alert(pg, "bad")) > 0, await alert(pg, "bad"))
        await pg.locator("tr[data-editable]").first.locator("[data-start]").click()
        await pg.locator("tr[data-editable]").first.locator("input[name=NewPrice]").fill("130000")
        await pg.locator("tr[data-editable]").first.locator("button:has-text('Lưu')").click(); await pg.wait_for_load_state("networkidle")
        check("đầu tư: cập nhật giá", "Đã cập nhật giá" in await alert(pg, "good"))

        # ---- Báo cáo + Excel ----
        await pg.goto(BASE + "/bao-cao")
        check("báo cáo: có dự báo và quỹ khẩn cấp", await pg.locator("#du-bao").count() == 1 and await pg.locator("#quy-khan-cap").count() == 1)
        async with pg.expect_download() as dl:
            await pg.click("a:has-text('Xuất Excel')")
        d = await dl.value
        path = await d.path(); data = open(path, "rb").read()
        names = zipfile.ZipFile(io.BytesIO(data)).namelist()
        check("báo cáo: tải Excel", d.suggested_filename.startswith("bao-cao-") and "xl/worksheets/sheet3.xml" in names, d.suggested_filename)
        await pg.goto(BASE + "/giao-dich?Keyword=ch%E1%BB%A3")
        async with pg.expect_download() as dl2:
            await pg.click("a:has-text('Xuất Excel')")
        d2 = await dl2.value
        check("thu chi: xuất Excel theo bộ lọc", d2.suggested_filename.startswith("giao-dich-"))

        # ---- Nhật ký ----
        await pg.goto(BASE + "/nhat-ky")
        rows = await pg.locator("tbody tr").count()
        check("nhật ký: chủ sở hữu thấy các thao tác vừa làm", rows >= 8, f"{rows} dòng")
        await pg.goto(BASE + "/nhat-ky?thaoTac=Remove")
        badges = await pg.locator("tbody .pf-badge").all_inner_texts()
        check("nhật ký: lọc theo thao tác Xoá", len(badges) > 0 and all(x == "Xoá" for x in badges), str(len(badges)))

        # ---- Khách ----
        await pg.click("button[aria-label='Đăng xuất']"); await pg.wait_for_load_state("networkidle")
        await login(pg, "khach", "Khach@123")
        check("khách: menu không có Nhật ký", await pg.locator(".pf-nav a:has-text('Nhật ký')").count() == 0)
        await pg.goto(BASE + "/nhat-ky")
        check("khách: gõ thẳng /nhat-ky bị chặn ở Service", "quyền" in (await alert(pg, "bad")).lower() and await pg.locator("tbody tr").count() == 0, await alert(pg, "bad"))
        for path in ["/ngan-sach", "/hoa-don", "/dau-tu"]:
            await pg.goto(BASE + path)
        check("khách: không có biểu mẫu ghi ở 3 trang mới", await pg.locator("button:has-text('Đặt lệnh'), button:has-text('Thêm mã')").count() == 0)
        await b.close()
    print(f"\n{sum(ok for _, ok in results)}/{len(results)} PASS")
asyncio.run(main())
