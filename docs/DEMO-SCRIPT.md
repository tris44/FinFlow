# Kịch bản demo bản web (khoảng 7 phút)

**Chuẩn bị**

- Máy có SQL Server Express LocalDB. Chạy `dotnet run --project src/PersonalFinance.Web`, mở <http://localhost:5000>. Lần chạy đầu, chương trình tự tạo CSDL và nạp dữ liệu mẫu.
- Không có LocalDB thì đặt `"UseInMemoryDemo": true` trong `src/PersonalFinance.Web/appsettings.json`: dữ liệu mẫu nằm trong bộ nhớ, tắt web là mất.
- Dữ liệu mẫu thuộc tháng 9 đến 11/2026. Ngày demo khác thì số "quá hạn", "còn N ngày" sẽ khác.
- Tài khoản: `owner` / `Owner@123` (chủ sở hữu), `khach` / `Khach@123` (chỉ xem).
- Nên demo trên dữ liệu sạch: xoá CSDL cũ hoặc đổi tên CSDL trong chuỗi kết nối để chương trình tạo lại.

| # | Thao tác | Điều cần chỉ ra | Kỹ thuật |
|---|---|---|---|
| 1 | Đăng nhập `owner`. Xem Tổng quan | 4 chỉ số; ngân sách xanh/vàng/đỏ; biểu đồ tròn cơ cấu chi; hóa đơn cần chú ý; chuông đỏ đếm hóa đơn quá hạn | Trang chỉ gọi Service |
| 2 | Nút "Thêm giao dịch" → bấm "Lưu giao dịch" khi để trống | Lỗi hiện ngay tại từng ô, bằng tiếng Việt | Báo lỗi tại ô (như ErrorProvider) |
| 3 | Ghi Chi 150.000, hạng mục Mua sắm, từ Ví MoMo | Thành công, kèm dòng vàng "Cảnh báo ngân sách: Mua sắm đã VƯỢT hạn mức" | Observer: `BudgetMonitor` → `BudgetAlertCollector` |
| 4 | Ghi Chi 5.000.000, Ăn uống, từ Ví tiền mặt | Bị từ chối "không đủ tiền", số dư giữ nguyên | Quy tắc ở `Account.Withdraw`, không ở trang |
| 5 | Ô từ khoá gõ "chợ", bấm Lọc, rồi "Xuất Excel" | 9 giao dịch; mở tệp Excel: ngày dạng dd/mm/yyyy, số có dấu chấm | `XlsxWriter` tự viết, không thư viện ngoài |
| 6 | Menu Hóa đơn định kỳ → "Tiền điện" (quá hạn) → Thanh toán → Xác nhận | Hóa đơn thành "Đã thanh toán", xuất hiện kỳ tháng 12, chuông hết số; nút Thanh toán của hóa đơn đã trả biến mất | State; Unit of Work (4 thay đổi cùng thành công) |
| 7 | Menu Đầu tư → "Cách tính giá vốn" chọn FIFO → đặt lệnh Bán 10 FPT giá 120.000 từ Tài khoản chứng khoán | Thông báo lãi 250.000 (lấy lô cũ giá 95.000). Nếu chọn Bình quân gia quyền thì lãi 150.000 (giá vốn TB 105.000) | Strategy: đổi cách tính lúc chạy, `Holding` không sửa |
| 8 | Menu Báo cáo | Biểu đồ cột 6 tháng; tài sản ròng; **Dự báo số dư 30 ngày**; **Quỹ khẩn cấp**; bảng chi theo hạng mục so với ngân sách; nút Xuất Excel (3 trang tính) | Hai chức năng nâng cao lấy từ phản hồi người dùng MISA (`PlanningService`) |
| 9 | Menu Nhật ký thao tác | Các dòng vừa làm ở bước 3, 6, 7: ai, lúc nào, thêm/sửa gì | Decorator: `AuditingRepository` |
| 10 | Đăng xuất, đăng nhập `khach` | Không có nút "Thêm giao dịch", không có biểu mẫu ghi; menu không có Nhật ký | Phân quyền lớp 1 (giao diện) |
| 11 | Gõ thẳng địa chỉ `/nhat-ky` | Báo "Không có quyền", không hiện dòng nào | Phân quyền lớp 2 (Service gọi `Require`) |
| 12 | (Tuỳ chọn) Mở trên điện thoại cùng mạng Wi-Fi | Menu thu vào nút ☰, bảng gọn cột | Giao diện tự co giãn |

## Nếu được hỏi thêm

- **Chạy test:** `dotnet test` (223 unit test). Bấm thử giao diện tự động: xem `tests/ui/README.md` (41 bước).
- **Thêm cách tính giá vốn LIFO:** tạo lớp `LifoCostStrategy` cài `ICostBasisStrategy`, thêm vào mảng `strategies` trong `AppServices.Create`. Không sửa `Holding` hay `PortfolioService`.
- **Đổi CSDL:** sửa `ConnectionString` trong `appsettings.json`, chạy lại; chương trình tự tạo bảng và dữ liệu mẫu.
