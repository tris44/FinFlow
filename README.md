# Quản lý tài chính cá nhân và danh mục đầu tư

Bài tập cuối kỳ. Ứng dụng desktop C# WinForms, kiến trúc 4 tầng, lưu dữ liệu bằng SQL Server (mặc định SQL Server Express LocalDB).

## Chức năng

| # | Use case | Màn hình |
|---|---|---|
| 1 | Quản lý tài khoản: tiền mặt, ngân hàng, thẻ tín dụng, ví điện tử | Tab Tài khoản |
| 2 | Ghi thu, chi, chuyển khoản; xoá giao dịch có hoàn lại số dư | Tab Giao dịch |
| 3 | Lập ngân sách tháng theo danh mục, cảnh báo khi dùng từ 80% và khi vượt | Tab Ngân sách |
| 4 | Mua, bán tài sản đầu tư: cổ phiếu, chứng chỉ quỹ, vàng | Tab Đầu tư |
| 5 | Cập nhật giá, xem lãi/lỗ; chọn cách tính giá vốn (bình quân hoặc FIFO) | Tab Đầu tư, Lịch sử đầu tư |
| 6 | Báo cáo thu chi tháng và tài sản ròng | Tab Báo cáo |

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
dotnet run --project src/PersonalFinance.WinForms
```

## Đóng gói và chạy trên máy khác

```
publish.cmd
```

Lệnh này tạo thư mục `publish` chứa `PersonalFinance.WinForms.exe`, `appsettings.json` và thư mục `Database` (script tạo bảng và dữ liệu mẫu).
Chép cả thư mục `publish` sang máy khác rồi chạy file `.exe`. Lần đóng gói đầu tiên cần mạng để tải bộ thư viện chạy của .NET.

## Cấu hình

File `appsettings.json` nằm cạnh file `.exe`. Sửa bằng Notepad, không cần build lại.

| Khoá | Ý nghĩa | Mặc định |
|---|---|---|
| `ConnectionString` | Chuỗi kết nối SQL Server; đổi máy chủ CSDL chỉ cần sửa dòng này | LocalDB, CSDL `PersonalFinance` |
| `SeedSampleData` | Nạp dữ liệu mẫu khi CSDL còn trống | `true` |
| `CurrencyCode` | Mã tiền tệ hiển thị | `VND` |
| `BudgetWarningThreshold` | Tỉ lệ ngân sách đã dùng thì cảnh báo, trong (0, 1] | `0.8` |
| `CostBasisMethod` | Cách tính giá vốn mặc định: `Average` hoặc `Fifo` | `Average` |

## Cơ sở dữ liệu và dữ liệu mẫu

Lần chạy đầu, chương trình tự:

1. tạo CSDL (tên lấy từ `Database=` trong chuỗi kết nối) nếu chưa có;
2. chạy `Database/01_schema.sql` để tạo 8 bảng: `Accounts`, `Categories`, `Transactions`, `Budgets`, `Holdings`, `Lots`, `Trades`, `Users`;
3. nếu CSDL còn trống và `SeedSampleData` là `true`, chạy `Database/02_seed.sql` để nạp 73 bản ghi mẫu
   (5 tài khoản, 9 danh mục, 38 giao dịch tháng 9–11/2026, 8 ngân sách, 3 tài sản, 4 lô, 6 lệnh mua bán);
4. nếu bảng `Users` còn trống, chạy `Database/03_default_users.sql` để tạo 2 tài khoản đăng nhập ở trên.

Muốn bắt đầu lại từ dữ liệu mẫu: đổi tên CSDL trong chuỗi kết nối, hoặc xoá CSDL bằng
SQL Server Object Explorer trong Visual Studio rồi chạy lại chương trình.

## Cấu trúc mã nguồn

| Project | Tầng | Được phép phụ thuộc vào |
|---|---|---|
| `src/PersonalFinance.Domain` | Nghiệp vụ: thực thể, quy tắc, interface, Factory, Strategy | không project nào |
| `src/PersonalFinance.Services` | Use case: điều phối các thực thể; Observer cảnh báo ngân sách | Domain |
| `src/PersonalFinance.Infrastructure` | Lưu trữ SQL Server (ADO.NET, câu lệnh có tham số), cấu hình | Domain |
| `src/PersonalFinance.WinForms` | Giao diện và composition root (`Program.cs`) | Domain, Services, Infrastructure |
| `tests/PersonalFinance.Tests` | Kiểm thử (xUnit) | Domain, Services, Infrastructure |


## Mẫu thiết kế

| Mẫu | Vai trò | Lớp |
|---|---|---|
| Strategy | Cách tính giá vốn khi bán, đổi được lúc chạy | `ICostBasisStrategy`, `AverageCostStrategy`, `FifoCostStrategy`; dùng bởi `Holding.Sell` |
| Observer | Phát cảnh báo ngân sách tới các bên đã đăng ký | `BudgetMonitor` (chủ thể), `IBudgetObserver`, `MainForm` (người quan sát) |
| Simple Factory | Tạo đúng lớp con theo loại | `AccountFactory`, `TransactionFactory`, `AssetFactory` |

## Tài liệu kèm theo

- `docs/TEST-CASES.md`: bảng ca kiểm thử chính và trường hợp biên
- `docs/DEMO-SCRIPT.md`: kịch bản demo

## Giới hạn đã biết

- Một người dùng, một loại tiền, không kết nối ngân hàng hay nguồn giá tự động; giá tài sản nhập tay.
- Mỗi loại dữ liệu ghi vào một file riêng, không có cơ chế giao dịch nguyên tử trên nhiều file.
- Lệnh đầu tư được ghi ở tab Lịch sử đầu tư, không xuất hiện ở tab Giao dịch.
- Giao diện kiểm thử bằng tay theo kịch bản demo; kiểm thử tự động chỉ phủ ba tầng dưới.
