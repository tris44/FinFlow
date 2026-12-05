# Kiểm thử giao diện tự động (Playwright cho .NET)

Bốn kịch bản bấm thử trên trình duyệt thật như người dùng, tổng 84 bước:

| Lớp | Số bước | Nội dung |
|---|---|---|
| `Dot1GiaoDichTests` | 18 | Đăng nhập, ghi nhớ đăng nhập, đổi tháng, báo lỗi tại ô, ghi chi và cảnh báo ngân sách, chặn chi quá số dư, chuyển khoản, lọc, phân trang, xoá, tài khoản, hạng mục, người xem gửi POST giả |
| `Dot2NganSachHoaDonDauTuTests` | 23 | Ngân sách, hóa đơn (trả, hủy, thêm), dự báo thiếu tiền, đầu tư (FIFO, bán, cập nhật giá), báo cáo và xuất Excel, nhật ký, người xem bị chặn |
| `Dot3HoGiaDinhMucTieuTests` | 25 | Hộp Thêm ghi chép, điều chỉnh số dư, ẩn số dư, tùy chỉnh Tổng quan, mục tiêu tiết kiệm, thành viên 3 vai trò, đổi mật khẩu, người xem gửi POST giả |
| `Dot4DangKyQuyTacSaoKeLichTests` | 18 | Trang giới thiệu và đăng nhập gọn lại, đăng ký (mỗi người một sổ riêng, tên đăng nhập duy nhất), sổ trống có phần Bắt đầu, quy tắc phân loại, nhập sao kê CSV (xem trước, bỏ chọn, chặn trùng), lịch chi tiêu, người xem không ghi được |

Mỗi kịch bản tự chạy một bản web riêng (dữ liệu mẫu trong bộ nhớ, ngày ghim 20/11/2026) ở một cổng trống, nên không đụng CSDL thật và không cần sửa `appsettings.json`.

## Cách chạy

Kiểm thử giao diện mở trình duyệt nên mặc định được bỏ qua. Muốn chạy thì bật biến `FINFLOW_UI`:

```powershell
$env:FINFLOW_UI = "1"
dotnet test tests/PersonalFinance.UiTests --logger "console;verbosity=detailed"
```

Trình duyệt: Microsoft Edge trên Windows, Google Chrome trên Linux/macOS (dùng bản đã cài sẵn, không tải thêm).
Muốn chỉ định trình duyệt khác thì đặt `CHROME_PATH` là đường dẫn tới file chạy của trình duyệt.

Trên GitHub, workflow `.github/workflows/kiem-thu.yml` chạy cả kiểm thử đơn vị và bốn kịch bản này sau mỗi lần push.
