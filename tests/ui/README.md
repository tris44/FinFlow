# Kiểm thử giao diện web tự động

Hai kịch bản Playwright (Python) bấm thử trên trình duyệt thật như người dùng:

- `kiem_thu_web_dot1.py` (18 bước): đăng nhập, ghi nhớ đăng nhập, đổi tháng, báo lỗi tại ô, ghi chi và cảnh báo ngân sách, chặn chi quá số dư, chuyển khoản, lọc, phân trang, xoá, tài khoản, hạng mục, phân quyền khách (kể cả gửi POST giả).
- `kiem_thu_web_dot2.py` (23 bước): ngân sách, hóa đơn (trả, hủy, thêm), dự báo thiếu tiền, đầu tư (đổi cách tính giá vốn, bán, chặn bán quá số lượng, cập nhật giá), báo cáo và xuất Excel, nhật ký thao tác, khách bị chặn xem nhật ký.

## Cách chạy

1. Cài một lần: `pip install playwright` rồi `playwright install chromium`.
2. Đặt `"UseInMemoryDemo": true` trong `src/PersonalFinance.Web/appsettings.json` để dùng dữ liệu mẫu trong bộ nhớ, rồi chạy web: `dotnet run --project src/PersonalFinance.Web`.
3. Chạy `python tests/ui/kiem_thu_web_dot1.py`. Kịch bản có ghi dữ liệu, nên **tắt web, chạy lại web** rồi mới chạy `kiem_thu_web_dot2.py`.
4. Xong thì đặt lại `"UseInMemoryDemo": false`.

Biến môi trường tuỳ chọn: `BASE_URL` (mặc định `http://localhost:5000`), `CHROME_PATH` (dùng Chrome đã cài thay cho Chromium của Playwright).
