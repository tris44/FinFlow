# Kịch bản demo (khoảng 7 phút)

Chuẩn bị: máy đã có SQL Server Express LocalDB; chạy bản đóng gói trong thư mục `publish`. Lần chạy đầu chương trình tự tạo CSDL và nạp dữ liệu mẫu.
Dữ liệu mẫu thuộc tháng 9–11/2026; ở form Ngân sách và Báo cáo chọn tháng 11, năm 2026.

| # | Thao tác | Điều cần chỉ ra | Tiêu chí |
|---|---|---|---|
| 0 | Đăng nhập `khach` / `Khach@123`, mở Danh mục → Tài khoản: nút Thêm/Xoá bị khoá; Hệ thống → Đăng xuất | Phân quyền 2 lớp: giao diện khoá nút, Service chặn (có test gọi thẳng Service) | 1.1, 3.3 |
| 1 | Đăng nhập `owner` / `Owner@123`, mở Danh mục → Tài khoản | 4 loại tài khoản; thẻ Visa có số dư âm và cột "Còn được chi" | 2, 14 |
| 2 | Nghiệp vụ → Ghi thu chi: ghi khoản Chi 5.000.000 từ "Ví tiền mặt", danh mục Ăn uống | Bị từ chối "không đủ tiền". Quy tắc nằm ở `Account.Withdraw`, không nằm ở Form | 3, 4, 13 |
| 3 | Ghi lại khoản Chi đó với số tiền 600.000 | Thành công, kèm cảnh báo ngân sách Ăn uống VƯỢT hạn mức (2.470.000 + 600.000 trên 3.000.000) | 10, 11 (Observer) |
| 4 | Nghiệp vụ → Ngân sách tháng, tháng 11/2026 | Màu dòng theo tình trạng: Ăn uống và Mua sắm đã vượt | 1 |
| 5 | Nghiệp vụ → Ghi thu chi: chọn khoản chi vừa ghi, bấm Xoá | Số dư ví được hoàn lại (`Transaction.Revert`) | 14 |
| 6 | Nghiệp vụ → Danh mục đầu tư: chọn FPT, bấm Mua 1,5 cổ phiếu | Bị từ chối: cổ phiếu phải là số nguyên (`Stock` ghi đè quy định của `Asset`) | 14 |
| 7 | Chọn FPT, bấm Bán 1000 cổ phiếu | Bị từ chối: chỉ đang nắm giữ 150 | 3 |
| 8 | Ô "Giá vốn" chọn FIFO, bán 50 FPT giá 120.000; xem Nghiệp vụ → Lịch sử lệnh mua bán | Lãi 1.250.000 theo FIFO (lô cũ nhất giá 95.000). Nếu chọn bình quân thì lãi là 750.000. Đổi cách tính lúc chạy mà không sửa `Holding` | 9, 11 (Strategy) |
| 8b | Thanh trạng thái báo "Có N hóa đơn quá hạn" (ngày 29/11 sẽ là 2: Tiền điện và Internet). Mở Nghiệp vụ → Hóa đơn định kỳ | Dòng "Tiền điện" màu hồng (Quá hạn) đứng đầu; đủ 4 trạng thái | 11 (State) |
| 8c | Chọn "Tiền điện", bấm Thanh toán, trả từ "Tài khoản lương" | Hóa đơn thành Đã thanh toán, xuất hiện kỳ tháng 12; mở Ghi thu chi thấy khoản chi mới; số dư giảm 850.000 | 3, 11 |
| 8d | Chọn lại "Tiền điện" đã trả, bấm Thanh toán lần nữa; chọn "Gói xem phim" (Đã hủy), bấm Thanh toán | Cả hai bị từ chối: trạng thái tự quyết, Form không có `if` theo trạng thái | 11 (State) |
| 8e | Hệ thống → Nhật ký thao tác | Thấy các dòng vừa làm ở bước 8c: "Thêm giao dịch", "Sửa tài khoản", "Sửa hóa đơn", "Thêm hóa đơn", người dùng owner | 11 (Decorator) |
| 9 | Báo cáo → Thu chi và tài sản ròng, tháng 11/2026 | Tổng thu, tổng chi, chi theo danh mục, tài sản ròng | 1 |
| 10 | Đóng chương trình, mở lại | Dữ liệu còn nguyên (SQL Server) | 16 |
| 11 | Mở `appsettings.json` bằng Notepad, đổi `Database=PersonalFinance` thành `Database=PersonalFinanceDemo`, mở lại | Chương trình tự tạo CSDL mới và nạp dữ liệu mẫu, không build lại | 17, 19 |
| 12 | (Nếu được hỏi) Sửa chuỗi kết nối thành tên máy chủ không tồn tại, mở chương trình | Hộp thoại báo không kết nối được SQL Server kèm hướng dẫn, chương trình thoát êm | 19 |
| 13 | Chạy `dotnet test` trong thư mục mã nguồn | toàn bộ test đều qua | 18 |
| 14 | Chạy `git log --oneline` | Lịch sử commit theo từng milestone, có tag v1.0 và v1.1 | 20 |

## Mở rộng trực tiếp trên code (tiêu chí 12)

Đã thực hành: thêm loại tài khoản "Ví điện tử" bằng 3 bước.

1. Thêm `EWallet` vào `AccountKind.cs`.
2. Tạo `EWalletAccount.cs` kế thừa `Account`.
3. Thêm một nhánh `case` vào `AccountFactory.cs`.

Nếu được yêu cầu mở rộng tại chỗ, làm đúng 3 bước này cho một loại mới
(ví dụ loại tài sản "Trái phiếu": `AssetKind.cs`, `Bond.cs` kế thừa `Asset`, `AssetFactory.cs`),
rồi thêm một dòng chữ hiển thị trong `DisplayText.cs`.
