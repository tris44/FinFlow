# Kịch bản demo trên lớp (3 phút)

## Chuẩn bị trước giờ thuyết trình

- Chạy web, ghim ngày về 28/11/2026 để dữ liệu mẫu (tháng 9 đến 11/2026) hiện như "hôm nay":

  ```
  dotnet run --project src/PersonalFinance.Web -- --DemoToday=2026-11-28
  ```

  Mở <http://localhost:5000>. Nếu được hỏi vì sao ngày là 28/11: cấu hình `DemoToday` ghim đồng hồ của chương trình để buổi demo luôn giống kịch bản; bỏ tham số thì chạy theo ngày thật.
- Máy không có LocalDB hoặc CSDL đang lỗi: thêm `--UseInMemoryDemo=true` (dữ liệu mẫu trong bộ nhớ, tắt web là mất).
- Mở sẵn 2 cửa sổ trình duyệt: một cửa sổ thường (đăng nhập `owner`), một cửa sổ ẩn danh (để đăng nhập `khach` ở bước 7).
- Tài khoản: `owner` / `Owner@123` (chủ sổ), `thanhvien` / `ThanhVien@123` (thành viên), `khach` / `Khach@123` (người xem). Trang đăng nhập có mục "Tài khoản dùng thử".

## Các bước (khoảng 3 phút)

| # | Thao tác | Nói gì | Chức năng (BFD) |
|---|---|---|---|
| 1 | Đăng nhập `owner` | Mật khẩu được băm PBKDF2, sai tên hay sai mật khẩu đều cùng một câu báo lỗi | F1.1.1 |
| 2 | Trang Tổng quan | 4 ô số liệu, biểu đồ chi tiêu cộng dồn tháng này so với tháng trước, tài khoản theo loại, hóa đơn sắp đến hạn, mục tiêu. Bấm con mắt: mọi số tiền bị làm mờ | F1.5.1 |
| 3 | Nút **Thêm ghi chép** → Chi 150.000, chạm thẻ "Mua sắm", tài khoản Ví MoMo → Lưu | Hộp này mở được ở mọi trang. Lưu xong có dòng vàng "Cảnh báo ngân sách: Mua sắm đã VƯỢT": đó là mẫu Observer | F1.3.1, F1.3.6 |
| 4 | Thêm ghi chép → thẻ **Điều chỉnh số dư** → Ví tiền mặt, nhập số tiền thực có | Chương trình tự ghi phần chênh lệch, không tính vào thu chi | F1.3.10 |
| 5 | Menu **Hóa đơn định kỳ** → "Tiền điện" (quá hạn) → Thanh toán → Xác nhận | Trạng thái đổi sang Đã thanh toán, tự tạo kỳ tháng sau, chuông bớt 1: mẫu State và Unit of Work | F1.3.8 |
| 6 | Menu **Mục tiêu tiết kiệm** → "Quỹ khẩn cấp 6 tháng" → Góp thêm 1.000.000 | Tiến độ tăng, số "nên để dành mỗi tháng" giảm theo | F1.3.11 |
| 7 | Menu **Đầu tư** → Cách tính giá vốn chọn FIFO → Bán 10 FPT giá 120.000 | Thông báo lãi theo FIFO; chọn Bình quân thì lãi khác: mẫu Strategy, đổi lúc chạy | F1.4.2, F1.4.3 |
| 8 | Menu **Thành viên** | Bảng quyền 3 vai trò; nút đổi vai trò, đặt lại mật khẩu; không có nút với chính mình | F1.1.3, F1.1.5 |
| 9 | Cửa sổ ẩn danh, đăng nhập `khach`, gõ thẳng `/nhat-ky` | Không có nút Thêm ghi chép, menu không có Nhật ký; gõ thẳng địa chỉ vẫn bị Service chặn: phân quyền 2 lớp | F1.1.3, F1.1.4 |

Còn thời gian thì mở thêm: **Báo cáo** (dự báo số dư 30 ngày, quỹ khẩn cấp, nút Xuất Excel; F1.5.2 đến F1.5.7) và **Nhật ký thao tác** bằng `owner` (các dòng vừa làm ở bước 3 đến 7; F1.1.4).

## Chức năng nào nằm ở đâu trên web

| Mã | Chức năng | Chỗ trên web |
|---|---|---|
| F1.1.1, F1.1.2 | Đăng nhập, đăng xuất | `/dang-nhap`; đăng xuất ở menu tài khoản (chân thanh menu trái) |
| F1.1.3 | Phân quyền 3 vai trò | Mọi trang: nút ẩn theo vai trò; bảng quyền ở trang Thành viên |
| F1.1.4 | Xem nhật ký thao tác | Menu Báo cáo → Nhật ký thao tác (chỉ chủ sổ) |
| F1.1.5 | Quản lý thành viên | Menu Hệ thống → Thành viên (chỉ chủ sổ) |
| F1.1.6 | Đổi mật khẩu, tên hiển thị | Menu tài khoản → Hồ sơ và mật khẩu |
| F1.2.1, F1.2.2 | Tài khoản, hạng mục thu chi | Menu Danh mục |
| F1.2.3, F1.2.4 | Thêm tài sản, cập nhật giá | Trang Đầu tư (nút Thêm mã, bút sửa giá) |
| F1.3.1, F1.3.2 | Ghi thu, chi, chuyển khoản | Nút Thêm ghi chép (mọi trang) hoặc trang Thu chi |
| F1.3.3, F1.3.4 | Xoá, tìm và lọc giao dịch | Trang Thu chi (bộ lọc, nút thùng rác) |
| F1.3.5, F1.3.6 | Ngân sách và cảnh báo | Trang Ngân sách; cảnh báo hiện ngay sau khi ghi chi |
| F1.3.7 đến F1.3.9 | Hóa đơn định kỳ: lập, trả, hủy | Trang Hóa đơn định kỳ |
| F1.3.10 | Điều chỉnh số dư | Thêm ghi chép → thẻ Điều chỉnh số dư |
| F1.3.11 | Mục tiêu tiết kiệm | Trang Mục tiêu tiết kiệm |
| F1.4.1 đến F1.4.4 | Mua, bán, cách tính giá vốn, lịch sử lệnh | Trang Đầu tư |
| F1.5.1 | Tổng quan | Trang chủ `/` |
| F1.5.2 đến F1.5.7 | Báo cáo tháng, tài sản ròng, lãi/lỗ, dự báo, quỹ khẩn cấp, Excel | Trang Báo cáo |

## Nếu được hỏi thêm

- **Nhiều người dùng cùng lúc thế nào?** Mỗi người một tài khoản đăng nhập trong cùng một sổ. Cookie chỉ chứa mã người dùng; mỗi lần bấm, chương trình đọc lại người dùng và vai trò từ CSDL, nên đổi vai trò hay xoá người có hiệu lực ngay.
- **Khác gì phân quyền ở phòng gym hay nhà thuốc?** Ở đó vai trò gắn với nghiệp vụ của cửa hàng (lễ tân, dược sĩ, quản lý). Ở đây là sổ của một gia đình: chủ sổ, người cùng ghi chép, người chỉ xem. Cách làm giống nhau: ma trận vai trò và quyền trong `User.Has`, kiểm tra ở cả giao diện lẫn Service.
- **Rẽ nhánh, lặp lại ở đâu?** Rẽ nhánh: không đủ tiền thì báo lỗi; chi từ 80% hạn mức thì cảnh báo. Lặp: hóa đơn trả xong tự tạo kỳ sau.
- **Master-detail là gì?** Một bản ghi chính kèm danh sách chi tiết của nó, ví dụ chọn một tài khoản thì hiện các giao dịch của tài khoản đó (trang Tài khoản).
- **Thêm cách tính giá vốn LIFO?** Tạo lớp `LifoCostStrategy` cài `ICostBasisStrategy`, thêm vào danh sách trong `AppServices.Create`. Không sửa `Holding` hay `PortfolioService`.
- **Chạy kiểm thử:** `dotnet test` (252 unit test, 8 test tích hợp LocalDB). Bấm thử giao diện: `$env:FINFLOW_UI = "1"; dotnet test tests/PersonalFinance.UiTests` (65 bước, mở Edge).
