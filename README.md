# FinFlow

**Quản lý tài chính cá nhân và danh mục đầu tư**

Ứng dụng web giúp theo dõi tiền của bạn ở một chỗ: thu chi trên nhiều tài khoản, ngân sách, hóa đơn định kỳ, mục tiêu tiết kiệm, đầu tư và báo cáo. Mỗi người đăng ký có một sổ riêng; muốn thì mời người thân vào cùng ghi hoặc cùng xem.

[![Kiểm thử](https://github.com/tris44/FinFlow/actions/workflows/kiem-thu.yml/badge.svg)](https://github.com/tris44/FinFlow/actions/workflows/kiem-thu.yml) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![ASP.NET Core Razor Pages](https://img.shields.io/badge/ASP.NET_Core-Razor_Pages-0f2a59) ![SQL Server](https://img.shields.io/badge/SQL_Server-LocalDB-CC2927) ![xUnit + Playwright](https://img.shields.io/badge/tests-xUnit_%2B_Playwright-006c49)

![Trang tổng quan](docs/images/tong-quan.png)

## Tính năng

- **Đăng ký tài khoản:** ai cũng tự tạo được tài khoản và nhận một sổ riêng, trống, có sẵn hạng mục thu chi thông dụng; Tổng quan hướng dẫn ba bước bắt đầu. Dữ liệu các sổ tách hẳn nhau (mỗi sổ một CSDL).
- **Tổng quan tùy chỉnh:** mặc định 6 khối quan trọng; nút **Tùy chỉnh** bật/tắt từng khối (thêm Tiền đi đâu, Mục tiêu, Đầu tư), mỗi người dùng nhớ lựa chọn riêng.
- **Thu chi:** nhiều loại tài khoản (tiền mặt, ngân hàng, thẻ tín dụng, ví điện tử); nút **Thêm ghi chép** ở mọi trang (chi, thu, chuyển khoản, điều chỉnh số dư); lịch sử xếp theo ngày kèm tổng thu chi từng ngày; lọc, phân trang, xuất Excel.
- **Nhập sao kê:** tải file CSV của ngân hàng hoặc ví điện tử, xem trước rồi ghi một lần; dòng có thể đã ghi được bỏ chọn sẵn.
- **Quy tắc phân loại:** nội dung chứa từ khóa thì tự xếp vào hạng mục (VD "grab" → Đi lại), không phân biệt hoa thường hay dấu; từ khóa dài hơn được ưu tiên.
- **Lịch chi tiêu:** mỗi ngày trong tháng là một ô, màu đậm nhạt theo mức chi; bấm ngày để xem các khoản thu chi của ngày đó.
- **Điều chỉnh số dư:** nhập số tiền thực có, FinFlow tự ghi phần chênh lệch và không tính vào thu chi.
- **Ngân sách:** hạn mức tháng theo hạng mục, cảnh báo khi chạm 80% hoặc vượt.
- **Hóa đơn định kỳ:** tự đánh dấu quá hạn; thanh toán xong tự ghi khoản chi và tạo hóa đơn kỳ sau.
- **Mục tiêu tiết kiệm:** số tiền cần có và hạn, góp hoặc rút dần, tiến độ và số nên để dành mỗi tháng.
- **Đầu tư:** mua bán cổ phiếu, chứng chỉ quỹ, vàng theo lô; giá vốn bình quân hoặc FIFO; lãi/lỗ.
- **Báo cáo:** tài sản ròng, chi tiêu tháng này so với tháng trước, tỷ lệ tiết kiệm, dự báo số dư 30 ngày, đánh giá quỹ khẩn cấp.
- **Mời người thân:** chủ sổ thêm người vào sổ của mình với một trong 3 vai trò: chủ sổ, thành viên, người xem; đổi vai trò, đặt lại mật khẩu. Tên đăng nhập là duy nhất trên toàn hệ thống; ai cũng tự đổi được mật khẩu.
- **Bảo mật:** mật khẩu băm PBKDF2; kiểm tra quyền ở cả giao diện lẫn tầng xử lý; nhật ký thao tác; nút con mắt cạnh tổng số dư làm mờ các số dư khi cho người khác xem màn hình.

| Thêm ghi chép | Nhập sao kê |
|---|---|
| ![Thêm ghi chép](docs/images/them-ghi-chep.png) | ![Nhập sao kê](docs/images/nhap-sao-ke.png) |
| **Lịch chi tiêu** | **Tạo tài khoản** |
| ![Lịch chi tiêu](docs/images/lich-chi-tieu.png) | ![Tạo tài khoản](docs/images/dang-ky.png) |
| **Mục tiêu tiết kiệm** | **Thành viên và vai trò** |
| ![Mục tiêu](docs/images/muc-tieu.png) | ![Thành viên](docs/images/thanh-vien.png) |
| **Tùy chỉnh Tổng quan** | **Báo cáo và phân tích** |
| ![Tùy chỉnh Tổng quan](docs/images/tuy-chinh-tong-quan.png) | ![Báo cáo](docs/images/bao-cao-phan-tich.png) |

## Chạy thử

Cần Windows, [.NET SDK 10](https://dotnet.microsoft.com/download) và SQL Server Express LocalDB (cài kèm Visual Studio).

```
git clone https://github.com/tris44/FinFlow.git
cd FinFlow
dotnet run --project src/PersonalFinance.Web
```

Mở http://localhost:5000 và bấm **Tạo tài khoản** để có sổ riêng. Lần chạy đầu, chương trình tự tạo CSDL; sổ gốc có sẵn dữ liệu mẫu 3 tháng, đăng nhập bằng một trong các tài khoản sau:

| Tài khoản | Mật khẩu | Vai trò |
|---|---|---|
| `owner` | `Owner@123` | Chủ sổ |
| `thanhvien` | `ThanhVien@123` | Thành viên |
| `khach` | `Khach@123` | Người xem |

Cấu hình nằm trong `src/PersonalFinance.Web/appsettings.json`. Máy không có SQL Server thì chạy bằng dữ liệu mẫu trong bộ nhớ:

```
dotnet run --project src/PersonalFinance.Web -- --UseInMemoryDemo=true
```

File sao kê mẫu để thử chức năng nhập: `src/PersonalFinance.Web/wwwroot/files/mau-sao-ke.csv` (cũng tải được ngay trên trang Nhập sao kê).

Đóng gói thành một file `.exe` chạy được trên máy không cài .NET: `publish.cmd`.

## Công nghệ

| Phần | Dùng gì |
|---|---|
| Ngôn ngữ | C# (.NET 10) cho toàn bộ xử lý và kiểm thử |
| Giao diện (frontend) | ASP.NET Core Razor Pages: trang HTML sinh ở máy chủ; CSS tự viết trên nền Bootstrap 5; một ít JavaScript thuần cho hộp thoại, chế độ tối, ẩn số dư; biểu đồ vẽ bằng SVG ở máy chủ |
| Xử lý (backend) | ASP.NET Core, tầng Services và Domain viết bằng C# thuần |
| Dữ liệu | SQL Server LocalDB qua ADO.NET (`Microsoft.Data.SqlClient`), câu lệnh có tham số; script tạo bảng bằng T-SQL |
| Kiểm thử | xUnit, Playwright cho .NET, GitHub Actions |

Thanh ngôn ngữ của GitHub đếm theo loại file: C# là phần chính; HTML, CSS, JavaScript là giao diện của các trang Razor; T-SQL là script tạo CSDL.

## Kiến trúc

4 tầng: **Web** (Razor Pages) → **Services** (nghiệp vụ) → **Domain** (thực thể, quy tắc) ← **Infrastructure** (SQL Server qua ADO.NET). Quy tắc nghiệp vụ nằm ở Domain, không phụ thuộc giao diện hay CSDL.

Mỗi sổ là một CSDL riêng cùng một bộ bảng; bảng `LedgerLogins` ở CSDL gốc cho biết tên đăng nhập thuộc sổ nào. Mỗi lượt yêu cầu web mở kho dữ liệu trên đúng sổ ghi trong cookie đăng nhập, nên tầng Services và Domain không phải biết có nhiều sổ.

Mẫu thiết kế: Strategy (giá vốn), Observer (cảnh báo ngân sách), State (trạng thái hóa đơn), Decorator (nhật ký thao tác), Simple Factory.

## Kiểm thử

```
dotnet test
```

316 unit test, 10 test tích hợp trên SQL Server LocalDB và 84 bước bấm thử giao diện tự động bằng Playwright (bật bằng `FINFLOW_UI=1`, xem [`tests/PersonalFinance.UiTests`](tests/PersonalFinance.UiTests/README.md)). Chi tiết: [`docs/TEST-CASES.md`](docs/TEST-CASES.md), [`docs/MA-TRAN-TRUY-VET.md`](docs/MA-TRAN-TRUY-VET.md).

## Tác giả

Nhóm 24, Đại học Bách khoa Hà Nội.
