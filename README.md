# FinFlow

**Quản lý tài chính cá nhân và danh mục đầu tư**

Ứng dụng web giúp một người theo dõi toàn bộ tiền của mình ở một chỗ: thu chi trên nhiều tài khoản, ngân sách theo hạng mục, hóa đơn định kỳ, danh mục đầu tư (cổ phiếu, chứng chỉ quỹ, vàng) và báo cáo.

*A personal finance and investment portfolio web app built with C#, ASP.NET Core Razor Pages and SQL Server, using a 4-layer architecture and GoF design patterns.*

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![ASP.NET Core Razor Pages](https://img.shields.io/badge/ASP.NET_Core-Razor_Pages-0f2a59) ![SQL Server](https://img.shields.io/badge/SQL_Server-LocalDB-CC2927) ![xUnit](https://img.shields.io/badge/tests-xUnit_%2B_Playwright-006c49)

![Trang tổng quan](docs/images/tong-quan.png)

## Tính năng

**Ghi chép hằng ngày**
- Nhiều loại tài khoản: tiền mặt, ngân hàng, thẻ tín dụng (có hạn mức), ví điện tử.
- Ghi thu, chi, chuyển khoản giữa các tài khoản; số dư tự cập nhật; chặn chi quá số tiền được phép.
- Tìm và lọc giao dịch theo ngày, loại, tài khoản, hạng mục, từ khoá; phân trang; xuất Excel đúng theo bộ lọc.

**Kiểm soát chi tiêu**
- Ngân sách tháng cho từng hạng mục; cảnh báo ngay khi ghi một khoản chi làm hạng mục chạm 80% hoặc vượt hạn mức.
- Hóa đơn định kỳ (tháng, quý, năm): tự đánh dấu quá hạn; thanh toán xong tự ghi khoản chi và tạo hóa đơn kỳ sau.

**Đầu tư**
- Mua, bán cổ phiếu, chứng chỉ quỹ, vàng; cập nhật giá; xem lãi/lỗ chưa thực hiện và đã thực hiện.
- Chọn cách tính giá vốn khi bán một phần: **bình quân gia quyền** hoặc **FIFO** (lô mua trước bán trước).

**Báo cáo và phân tích**
- Tổng quan: tài sản ròng, dòng tiền tháng, tiến độ ngân sách, biểu đồ tròn cơ cấu chi, hóa đơn cần chú ý.
- Báo cáo tháng: biểu đồ thu/chi 6 tháng, chi theo hạng mục so với ngân sách, xuất Excel (3 trang tính).
- **Dự báo số dư 30 ngày:** trừ dần các hóa đơn chưa trả theo ngày đến hạn và cảnh báo trước nếu tài khoản trả không đủ tiền, kể cả khi tổng số dư vẫn dương.
- **Đánh giá quỹ khẩn cấp:** tiền sẵn có đủ cho bao nhiêu tháng chi tiêu (dưới 3 tháng: thấp; 3–6: trung bình; từ 6: tốt).

**Trang giới thiệu**
- Khách chưa đăng nhập mở `/` sẽ thấy trang giới thiệu các tính năng, kèm trang chính sách bảo mật, điều khoản và liên hệ.
- Tuỳ chỉnh giao diện: chế độ sáng/tối, bốn kiểu thanh bên; lựa chọn được nhớ trên trình duyệt.

**Bảo mật**
- Đăng nhập; mật khẩu băm PBKDF2-SHA256 có muối. Hai vai trò: **chủ sở hữu** (toàn quyền) và **khách** (chỉ xem).
- Phân quyền hai lớp: giao diện ẩn biểu mẫu ghi, và tầng nghiệp vụ vẫn chặn nếu ai đó gửi thẳng yêu cầu.
- Nhật ký thao tác: ghi tự động ai thêm, sửa, xoá gì, lúc nào (chỉ chủ sở hữu xem).

## Ảnh chụp màn hình

| Thu chi: biểu mẫu và bộ lọc | Cảnh báo vượt ngân sách |
|---|---|
| ![Thu chi](docs/images/thu-chi.png) | ![Cảnh báo ngân sách](docs/images/canh-bao-ngan-sach.png) |
| **Hóa đơn định kỳ** | **Danh mục đầu tư** |
| ![Hóa đơn](docs/images/hoa-don.png) | ![Đầu tư](docs/images/dau-tu.png) |
| **Dự báo số dư và quỹ khẩn cấp** | **Trên điện thoại** |
| ![Phân tích](docs/images/bao-cao-phan-tich.png) | ![Điện thoại](docs/images/dien-thoai.png) |
| **Trang giới thiệu** | |
| ![Giới thiệu](docs/images/gioi-thieu.png) | |

## Chạy thử

**Cần:** Windows 10 trở lên, [.NET SDK 10](https://dotnet.microsoft.com/download) và SQL Server Express LocalDB (cài kèm Visual Studio; kiểm tra bằng `sqllocaldb info`).

```
git clone https://github.com/tris44/FinFlow.git
cd FinFlow
dotnet run --project src/PersonalFinance.Web
```

Mở **http://localhost:5000**. Lần chạy đầu, chương trình tự tạo CSDL và nạp dữ liệu mẫu (tháng 9–11/2026).

| Tên đăng nhập | Mật khẩu | Vai trò |
|---|---|---|
| `owner` | `Owner@123` | Chủ sở hữu: xem và thay đổi mọi dữ liệu |
| `khach` | `Khach@123` | Khách: chỉ xem |

Không có SQL Server? Đặt `"UseInMemoryDemo": true` trong `src/PersonalFinance.Web/appsettings.json`: dữ liệu mẫu nằm trong bộ nhớ, tắt web là mất.

Muốn tự demo từng bước: xem [`docs/DEMO-SCRIPT.md`](docs/DEMO-SCRIPT.md).

## Kiến trúc

```mermaid
flowchart TB
    Web["<b>Web</b> · ASP.NET Core Razor Pages<br/>trang, biểu mẫu, lắp ráp các tầng"]
    Services["<b>Services</b> · use case<br/>giao dịch, ngân sách, hóa đơn, đầu tư, báo cáo, dự báo"]
    Domain["<b>Domain</b> · thực thể và quy tắc nghiệp vụ<br/>không phụ thuộc gì"]
    Infra["<b>Infrastructure</b> · SQL Server qua ADO.NET<br/>câu lệnh có tham số, Unit of Work"]
    Web --> Services --> Domain
    Web --> Infra --> Domain
```

Quy tắc nghiệp vụ (ví dụ "không được chi quá số dư") nằm ở tầng Domain, không nằm trong trang web. Nhờ vậy ứng dụng đã chuyển giao diện từ WinForms sang web mà không phải sửa tầng Domain.

| Project | Tầng | Phụ thuộc vào |
|---|---|---|
| `src/PersonalFinance.Domain` | Thực thể, quy tắc, interface, Factory, Strategy, State | không project nào |
| `src/PersonalFinance.Services` | Use case, Observer cảnh báo ngân sách, Decorator ghi nhật ký, dự báo | Domain |
| `src/PersonalFinance.Infrastructure` | Lưu trữ SQL Server, khởi tạo CSDL, cấu hình | Domain |
| `src/PersonalFinance.Web` | Giao diện Razor Pages, composition root (`Composition/AppServices.cs`) | Domain, Services, Infrastructure |
| `tests/PersonalFinance.Tests` | Unit test và test tích hợp (xUnit) | Domain, Services, Infrastructure |
| `tests/ui` | Kịch bản bấm thử giao diện (Playwright, Python) | chạy trên web đang mở |

### Mẫu thiết kế

| Mẫu | Bài toán | Lớp chính |
|---|---|---|
| Strategy | Bán một phần tài sản: tính giá vốn bình quân hay FIFO, đổi được lúc chạy | `ICostBasisStrategy`, `AverageCostStrategy`, `FifoCostStrategy` |
| Observer | Khoản chi mới làm ngân sách chạm ngưỡng: báo cho các bên đã đăng ký | `BudgetMonitor`, `IBudgetObserver`, `BudgetAlertCollector` |
| State | Hóa đơn: chờ trả, quá hạn, đã trả, đã hủy; mỗi trạng thái cho phép thao tác khác nhau | `BillState` và 4 lớp trạng thái |
| Decorator | Ghi nhật ký mọi lần thêm, sửa, xoá mà không sửa kho dữ liệu hay service nào | `AuditingRepository<T>` bọc `IRepository<T>` |
| Simple Factory | Tạo đúng lớp con theo loại | `AccountFactory`, `TransactionFactory`, `AssetFactory` |

## Kiểm thử

```
dotnet test
```

**223 unit test (xUnit), đều đạt:**
- quy tắc nghiệp vụ ở Domain;
- use case, Observer, dự báo và quỹ khẩn cấp;
- bảo mật: băm mật khẩu, phân quyền;
- lưu trữ SQL;
- nhật ký thao tác;
- trường hợp biên.

**7 test tích hợp trên SQL Server LocalDB thật:** mỗi test tạo một CSDL riêng rồi xoá khi xong, kiểm tra:
- tạo bảng và nạp dữ liệu mẫu đúng một lần;
- lưu giao dịch qua service, huỷ toàn bộ khi lỗi giữa chừng (rollback);
- ràng buộc CHECK và khoá ngoại chặn dữ liệu sai ngay cả khi bỏ qua tầng Domain;
- chống SQL injection;
- ghi nhật ký thao tác vào bảng.

Máy không có LocalDB thì nhóm này tự bỏ qua. Chỉ chạy nhóm này: `dotnet test --filter Category=Integration`.

Danh sách ca kiểm thử: [`docs/TEST-CASES.md`](docs/TEST-CASES.md). Ma trận truy vết từ chức năng đến trang, phương thức và test: [`docs/MA-TRAN-TRUY-VET.md`](docs/MA-TRAN-TRUY-VET.md).

**41 bước bấm thử giao diện tự động** (Playwright) chạy trên trình duyệt thật, gồm:
- báo lỗi tại ô nhập, cảnh báo ngân sách, chặn chi quá số dư;
- phân trang, xuất Excel;
- trả hóa đơn, đổi cách tính giá vốn;
- khách bị chặn khi gửi yêu cầu giả.

Cách chạy: [`tests/ui/README.md`](tests/ui/README.md).

## Cấu hình

`src/PersonalFinance.Web/appsettings.json` (bản đóng gói: nằm cạnh file `.exe`, sửa bằng Notepad, không cần build lại).

| Khoá | Ý nghĩa | Mặc định |
|---|---|---|
| `ConnectionString` | Chuỗi kết nối SQL Server; đổi máy chủ CSDL chỉ cần sửa dòng này | LocalDB, CSDL `PersonalFinance` |
| `SeedSampleData` | Nạp dữ liệu mẫu khi CSDL còn trống | `true` |
| `UseInMemoryDemo` | Chạy thử với dữ liệu trong bộ nhớ, không cần SQL Server | `false` |
| `CurrencyCode` | Đơn vị tiền tệ (`VND` hiển thị thành "đ") | `VND` |
| `BudgetWarningThreshold` | Tỉ lệ ngân sách đã dùng thì cảnh báo, trong (0, 1] | `0.8` |
| `CostBasisMethod` | Cách tính giá vốn mặc định: `Average` hoặc `Fifo` | `Average` |
| `DemoToday` | Cố định "hôm nay" (dạng `yyyy-MM-dd`) để demo đúng với dữ liệu mẫu; để trống thì dùng ngày thật | trống |

## Cơ sở dữ liệu

Lần chạy đầu, chương trình tự làm các bước sau:

1. Tạo CSDL nếu chưa có. Tên CSDL lấy từ `Database=` trong chuỗi kết nối.
2. Chạy `Database/01_schema.sql` để tạo 10 bảng: `Accounts`, `Categories`, `Transactions`, `Budgets`, `Holdings`, `Lots`, `Trades`, `Users`, `Bills`, `AuditLogs`.
3. Nếu CSDL còn trống, nạp dữ liệu mẫu bằng các script trong `Database/`:
   - `02_seed.sql`: 5 tài khoản, 9 hạng mục, 38 giao dịch, 8 ngân sách, 3 tài sản, 6 lệnh mua bán;
   - `03_default_users.sql`: 2 người dùng;
   - `04_sample_bills.sql`: 6 hóa đơn đủ 4 trạng thái.

Mọi câu lệnh SQL đều dùng tham số, nên chống được SQL injection. Muốn làm lại từ đầu với dữ liệu mẫu: đổi tên CSDL trong chuỗi kết nối, hoặc xoá CSDL rồi chạy lại.

## Đóng gói

```
publish.cmd
```

Lệnh tạo thư mục `publish` chứa `PersonalFinance.Web.exe`, `appsettings.json` và các script CSDL. Chép thư mục này sang máy Windows khác (có LocalDB), chạy file `.exe` rồi mở http://localhost:5000. Máy đó không cần cài .NET.

## Giới hạn

- Nhập tay, chưa kết nối ngân hàng hay sàn chứng khoán; giá tài sản do người dùng cập nhật.
- Một đơn vị tiền tệ.
- Chạy trên máy cá nhân (localhost), chưa triển khai lên Internet.
- Lệnh mua bán tài sản nằm ở trang Đầu tư, không hiện trong danh sách thu chi.

## Ghi công

- Font Inter, Be Vietnam Pro và JetBrains Mono (SIL OFL 1.1); biểu tượng Material Symbols (Apache 2.0). Giấy phép kèm trong `wwwroot/fonts` và `wwwroot/img`.

## Tác giả

Nhóm 24, Đại học Bách khoa Hà Nội.
