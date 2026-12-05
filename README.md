# FinFlow

**Quản lý tài chính cá nhân và danh mục đầu tư**

Ứng dụng web giúp theo dõi tiền của bạn, hoặc của cả nhà, ở một chỗ: thu chi trên nhiều tài khoản, ngân sách, hóa đơn định kỳ, mục tiêu tiết kiệm, đầu tư và báo cáo.

[![Kiểm thử](https://github.com/tris44/FinFlow/actions/workflows/kiem-thu.yml/badge.svg)](https://github.com/tris44/FinFlow/actions/workflows/kiem-thu.yml) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![ASP.NET Core Razor Pages](https://img.shields.io/badge/ASP.NET_Core-Razor_Pages-0f2a59) ![SQL Server](https://img.shields.io/badge/SQL_Server-LocalDB-CC2927) ![xUnit + Playwright](https://img.shields.io/badge/tests-xUnit_%2B_Playwright-006c49)

![Trang tổng quan](docs/images/tong-quan.png)

## Tính năng

- **Thu chi:** nhiều loại tài khoản (tiền mặt, ngân hàng, thẻ tín dụng, ví điện tử); nút **Thêm ghi chép** ở mọi trang (chi, thu, chuyển khoản, điều chỉnh số dư); lịch sử xếp theo ngày kèm tổng thu chi từng ngày; lọc, phân trang, xuất Excel.
- **Điều chỉnh số dư:** nhập số tiền thực có, FinFlow tự ghi phần chênh lệch và không tính vào thu chi.
- **Ngân sách:** hạn mức tháng theo hạng mục, cảnh báo khi chạm 80% hoặc vượt.
- **Hóa đơn định kỳ:** tự đánh dấu quá hạn; thanh toán xong tự ghi khoản chi và tạo hóa đơn kỳ sau.
- **Mục tiêu tiết kiệm:** số tiền cần có và hạn, góp hoặc rút dần, tiến độ và số nên để dành mỗi tháng.
- **Đầu tư:** mua bán cổ phiếu, chứng chỉ quỹ, vàng theo lô; giá vốn bình quân hoặc FIFO; lãi/lỗ.
- **Báo cáo:** tài sản ròng, chi tiêu tháng này so với tháng trước, tỷ lệ tiết kiệm, dự báo số dư 30 ngày, đánh giá quỹ khẩn cấp.
- **Dùng chung trong gia đình:** mỗi người một tài khoản đăng nhập với một trong 3 vai trò: chủ sổ, thành viên, người xem. Chủ sổ thêm người, đổi vai trò, đặt lại mật khẩu; ai cũng tự đổi được mật khẩu.
- **Bảo mật:** mật khẩu băm PBKDF2; kiểm tra quyền ở cả giao diện lẫn tầng xử lý; nhật ký thao tác; nút con mắt ẩn mọi số tiền khi cho người khác xem màn hình.

| Thêm ghi chép | Mục tiêu tiết kiệm |
|---|---|
| ![Thêm ghi chép](docs/images/them-ghi-chep.png) | ![Mục tiêu](docs/images/muc-tieu.png) |
| **Thành viên và vai trò** | **Trên điện thoại** |
| ![Thành viên](docs/images/thanh-vien.png) | ![Điện thoại](docs/images/dien-thoai.png) |

## Chạy thử

Cần Windows, [.NET SDK 10](https://dotnet.microsoft.com/download) và SQL Server Express LocalDB (cài kèm Visual Studio).

```
git clone https://github.com/tris44/FinFlow.git
cd FinFlow
dotnet run --project src/PersonalFinance.Web
```

Mở http://localhost:5000. Lần chạy đầu, chương trình tự tạo CSDL và nạp dữ liệu mẫu.

| Tài khoản | Mật khẩu | Vai trò |
|---|---|---|
| `owner` | `Owner@123` | Chủ sổ |
| `thanhvien` | `ThanhVien@123` | Thành viên |
| `khach` | `Khach@123` | Người xem |

Cấu hình nằm trong `src/PersonalFinance.Web/appsettings.json`. Máy không có SQL Server thì chạy bằng dữ liệu mẫu trong bộ nhớ:

```
dotnet run --project src/PersonalFinance.Web -- --UseInMemoryDemo=true
```

Đóng gói thành một file `.exe` chạy được trên máy không cài .NET: `publish.cmd`.

## Công nghệ

| Phần | Dùng gì |
|---|---|
| Ngôn ngữ | C# (.NET 10) cho toàn bộ xử lý và kiểm thử |
| Giao diện (frontend) | ASP.NET Core Razor Pages: trang HTML sinh ở máy chủ; CSS tự viết trên nền Bootstrap 5; một ít JavaScript thuần cho hộp thoại, chế độ tối, ẩn số tiền; biểu đồ vẽ bằng SVG ở máy chủ |
| Xử lý (backend) | ASP.NET Core, tầng Services và Domain viết bằng C# thuần |
| Dữ liệu | SQL Server LocalDB qua ADO.NET (`Microsoft.Data.SqlClient`), câu lệnh có tham số; script tạo bảng bằng T-SQL |
| Kiểm thử | xUnit, Playwright cho .NET, GitHub Actions |

Thanh ngôn ngữ của GitHub đếm theo loại file: C# là phần chính; HTML, CSS, JavaScript là giao diện của các trang Razor; T-SQL là script tạo CSDL.

## Kiến trúc

4 tầng: **Web** (Razor Pages) → **Services** (nghiệp vụ) → **Domain** (thực thể, quy tắc) ← **Infrastructure** (SQL Server qua ADO.NET). Quy tắc nghiệp vụ nằm ở Domain, không phụ thuộc giao diện hay CSDL.

Mẫu thiết kế: Strategy (giá vốn), Observer (cảnh báo ngân sách), State (trạng thái hóa đơn), Decorator (nhật ký thao tác), Simple Factory.

## Kiểm thử

```
dotnet test
```

252 unit test, 8 test tích hợp trên SQL Server LocalDB và 65 bước bấm thử giao diện tự động bằng Playwright (bật bằng `FINFLOW_UI=1`, xem [`tests/PersonalFinance.UiTests`](tests/PersonalFinance.UiTests/README.md)). Chi tiết: [`docs/TEST-CASES.md`](docs/TEST-CASES.md), [`docs/MA-TRAN-TRUY-VET.md`](docs/MA-TRAN-TRUY-VET.md).

## Tác giả

Nhóm 24, Đại học Bách khoa Hà Nội.
