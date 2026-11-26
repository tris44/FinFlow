# Quản lý tài chính cá nhân và danh mục đầu tư

Bài tập cuối kỳ. Ứng dụng web C# ASP.NET Core Razor Pages (dùng được trên máy tính và điện thoại), kiến trúc 4 tầng, lưu dữ liệu bằng SQL Server (mặc định SQL Server Express LocalDB).

## Chức năng

| # | Use case | Màn hình |
|---|---|---|
| 1 | Quản lý tài khoản: tiền mặt, ngân hàng, thẻ tín dụng, ví điện tử | `frm002_dm_tai_khoan` |
| 2 | Ghi thu, chi, chuyển khoản; xoá giao dịch có hoàn lại số dư | `frm004_nv_giao_dich` |
| 3 | Lập ngân sách tháng theo danh mục, cảnh báo khi dùng từ 80% và khi vượt | `frm005_nv_ngan_sach` |
| 4 | Mua, bán tài sản đầu tư: cổ phiếu, chứng chỉ quỹ, vàng | `frm006_nv_dau_tu` |
| 5 | Cập nhật giá, xem lãi/lỗ; chọn cách tính giá vốn (bình quân hoặc FIFO) | `frm006_nv_dau_tu`, `frm007_nv_lich_su_lenh` |
| 6 | Báo cáo thu chi tháng và tài sản ròng | `frm008_bc_bao_cao` |
| 7 | Hóa đơn định kỳ: lập, thanh toán (tự ghi khoản chi và sinh kỳ sau), hủy; tự đánh dấu quá hạn | `frm009_nv_hoa_don` |
| 8 | Nhật ký thao tác: ai thêm/sửa/xoá gì, lúc nào (chỉ Chủ sở hữu xem) | `frm010_ht_nhat_ky` |

## Đăng nhập và phân quyền

| Tên đăng nhập | Mật khẩu | Vai trò | Được làm gì |
|---|---|---|---|
| `owner` | `Owner@123` | Chủ sở hữu | Xem và thay đổi mọi dữ liệu |
| `khach` | `Khach@123` | Khách / kiểm toán | Chỉ xem; mọi nút thay đổi dữ liệu bị khoá |

Mật khẩu chỉ được lưu dưới dạng mã băm PBKDF2-SHA256 có muối (bảng `Users`). Quyền được kiểm tra hai lớp:
giao diện khoá nút, và mọi phương thức thay đổi dữ liệu trong tầng Services gọi `UserSession.Require(Permission.ModifyData)`.

## Yêu cầu

- Windows 10 trở lên (64-bit)
- SQL Server Express LocalDB (cài kèm Visual Studio, thành phần "SQL Server Express LocalDB"); kiểm tra bằng lệnh `sqllocaldb info`
- Để build từ mã nguồn: .NET SDK 10.0
- Để chạy bản đóng gói: không cần cài thêm gì

## Chạy từ mã nguồn

```
dotnet build
dotnet test
dotnet run --project src/PersonalFinance.Web
```

Mở trình duyệt vào **http://localhost:5000** rồi đăng nhập.
Không có SQL Server? Đặt `"UseInMemoryDemo": true` trong `src/PersonalFinance.Web/appsettings.json` để chạy thử với dữ liệu mẫu trong bộ nhớ.

## Đóng gói và chạy trên máy khác

```
publish.cmd
```

Lệnh này tạo thư mục `publish` chứa `PersonalFinance.Web.exe`, `appsettings.json` và thư mục `Database` (script tạo bảng và dữ liệu mẫu).
Chép cả thư mục `publish` sang máy khác, chạy file `.exe`, rồi mở trình duyệt vào http://localhost:5000. Lần đóng gói đầu tiên cần mạng để tải bộ thư viện chạy của .NET.

## Cấu hình

File `appsettings.json` nằm cạnh file `.exe`. Sửa bằng Notepad, không cần build lại.

| Khoá | Ý nghĩa | Mặc định |
|---|---|---|
| `ConnectionString` | Chuỗi kết nối SQL Server; đổi máy chủ CSDL chỉ cần sửa dòng này | LocalDB, CSDL `PersonalFinance` |
| `SeedSampleData` | Nạp dữ liệu mẫu khi CSDL còn trống | `true` |
| `UseInMemoryDemo` | Chạy thử với dữ liệu trong bộ nhớ, không cần SQL Server | `false` |
| `CurrencyCode` | Mã tiền tệ hiển thị | `VND` |
| `BudgetWarningThreshold` | Tỉ lệ ngân sách đã dùng thì cảnh báo, trong (0, 1] | `0.8` |
| `CostBasisMethod` | Cách tính giá vốn mặc định: `Average` hoặc `Fifo` | `Average` |

## Cơ sở dữ liệu và dữ liệu mẫu

Lần chạy đầu, chương trình tự:

1. tạo CSDL (tên lấy từ `Database=` trong chuỗi kết nối) nếu chưa có;
2. chạy `Database/01_schema.sql` để tạo 10 bảng: `Accounts`, `Categories`, `Transactions`, `Budgets`, `Holdings`, `Lots`, `Trades`, `Users`, `Bills`, `AuditLogs`;
3. nếu CSDL còn trống và `SeedSampleData` là `true`, chạy `Database/02_seed.sql` để nạp 73 bản ghi mẫu
   (5 tài khoản, 9 danh mục, 38 giao dịch tháng 9–11/2026, 8 ngân sách, 3 tài sản, 4 lô, 6 lệnh mua bán);
4. nếu bảng `Users` còn trống, chạy `Database/03_default_users.sql` để tạo 2 tài khoản đăng nhập ở trên;
5. nếu bảng `Bills` vừa được tạo và `SeedSampleData` là `true`, chạy `Database/04_sample_bills.sql`
   để nạp 6 hóa đơn mẫu đủ 4 trạng thái (chỉ khi CSDL có dữ liệu mẫu ở bước 3; không đổi số dư nào).

Muốn bắt đầu lại từ dữ liệu mẫu: đổi tên CSDL trong chuỗi kết nối, hoặc xoá CSDL bằng
SQL Server Object Explorer trong Visual Studio rồi chạy lại chương trình.

## Giao diện

Bố cục và bảng màu phỏng theo bản thiết kế làm bằng Google Stitch, viết lại bằng CSS thường (`wwwroot/css/site.css`) trên nền Bootstrap 5.3. Mọi tài nguyên đều nằm trong `wwwroot`, nên web chạy được khi không có mạng:

- Font Inter và Plus Jakarta Sans (bộ chữ Latin và tiếng Việt), lấy từ Fontsource, giấy phép SIL OFL 1.1 (`wwwroot/fonts/LICENSE-*.txt`).
- Biểu tượng Material Symbols Outlined của Google, giấy phép Apache 2.0, gom vào một tệp `wwwroot/img/icons.svg`. Trong trang dùng `@Ui.Icon("tên")`.
- Biểu đồ tròn ở trang Tổng quan được vẽ sẵn bằng SVG trên máy chủ, không cần thư viện biểu đồ.

Những thứ có trong bản thiết kế nhưng hệ thống không làm (đăng nhập Google/Apple/VNeID, Face ID, quên mật khẩu, nhập sao kê) đã bỏ, để không có nút bấm vào mà không chạy.

## Cấu trúc mã nguồn

| Project | Tầng | Được phép phụ thuộc vào |
|---|---|---|
| `src/PersonalFinance.Domain` | Nghiệp vụ: thực thể, quy tắc, interface, Factory, Strategy | không project nào |
| `src/PersonalFinance.Services` | Use case: điều phối các thực thể; Observer cảnh báo ngân sách | Domain |
| `src/PersonalFinance.Infrastructure` | Lưu trữ SQL Server (ADO.NET, câu lệnh có tham số), cấu hình | Domain |
| `src/PersonalFinance.Web` | Giao diện web (Razor Pages) và composition root (`Program.cs`, `Composition/AppServices.cs`) | Domain, Services, Infrastructure |
| `tests/PersonalFinance.Tests` | Kiểm thử (xUnit) | Domain, Services, Infrastructure |


## Mẫu thiết kế

| Mẫu | Vai trò | Lớp |
|---|---|---|
| Strategy | Cách tính giá vốn khi bán, đổi được lúc chạy | `ICostBasisStrategy`, `AverageCostStrategy`, `FifoCostStrategy`; dùng bởi `Holding.Sell` |
| Observer | Phát cảnh báo ngân sách tới các bên đã đăng ký | `BudgetMonitor` (chủ thể), `IBudgetObserver`, `BudgetAlertCollector` (người quan sát của bản web) |
| State | Máy trạng thái hóa đơn: mỗi trạng thái tự quyết được làm gì, chuyển sang đâu | `BillState` và 4 lớp con `PendingBillState`, `OverdueBillState`, `PaidBillState`, `CancelledBillState`; dùng bởi `Bill` |
| Decorator | Bọc kho dữ liệu để ghi nhật ký mọi thao tác ghi, không sửa kho hay service | `AuditingRepository<T>` bọc 7 kho trong `Program.cs`; ghi vào `IAuditLog` |
| Simple Factory | Tạo đúng lớp con theo loại | `AccountFactory`, `TransactionFactory`, `AssetFactory` |

## Tài liệu kèm theo

- `docs/TEST-CASES.md`: bảng ca kiểm thử chính và trường hợp biên
- `docs/DEMO-SCRIPT.md`: kịch bản demo

## Giới hạn đã biết

- Một người dùng, một loại tiền, không kết nối ngân hàng hay nguồn giá tự động; giá tài sản nhập tay.
- Mỗi loại dữ liệu ghi vào một file riêng, không có cơ chế giao dịch nguyên tử trên nhiều file.
- Lệnh đầu tư được ghi ở tab Lịch sử đầu tư, không xuất hiện ở tab Giao dịch.
- Giao diện kiểm thử bằng tay theo kịch bản demo; kiểm thử tự động chỉ phủ ba tầng dưới.
