# Quản lý tài chính cá nhân và danh mục đầu tư

Bài tập cuối kỳ. Ứng dụng desktop C# WinForms, kiến trúc 4 tầng, lưu dữ liệu bằng file JSON.

## Chức năng

| # | Use case | Màn hình |
|---|---|---|
| 1 | Quản lý tài khoản: tiền mặt, ngân hàng, thẻ tín dụng, ví điện tử | Tab Tài khoản |
| 2 | Ghi thu, chi, chuyển khoản; xoá giao dịch có hoàn lại số dư | Tab Giao dịch |
| 3 | Lập ngân sách tháng theo danh mục, cảnh báo khi dùng từ 80% và khi vượt | Tab Ngân sách |
| 4 | Mua, bán tài sản đầu tư: cổ phiếu, chứng chỉ quỹ, vàng | Tab Đầu tư |
| 5 | Cập nhật giá, xem lãi/lỗ; chọn cách tính giá vốn (bình quân hoặc FIFO) | Tab Đầu tư, Lịch sử đầu tư |
| 6 | Báo cáo thu chi tháng và tài sản ròng | Tab Báo cáo |

## Yêu cầu

- Windows 10 trở lên (64-bit)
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

Lệnh này tạo thư mục `publish` chứa `PersonalFinance.WinForms.exe`, `appsettings.json` và thư mục `sample-data`.
Chép cả thư mục `publish` sang máy khác rồi chạy file `.exe`. Lần đóng gói đầu tiên cần mạng để tải bộ thư viện chạy của .NET.

## Cấu hình

File `appsettings.json` nằm cạnh file `.exe`. Sửa bằng Notepad, không cần build lại.

| Khoá | Ý nghĩa | Mặc định |
|---|---|---|
| `DataDirectory` | Thư mục dữ liệu. Tương đối thì tính từ thư mục chứa `.exe`; cho phép biến môi trường như `%LOCALAPPDATA%\PersonalFinance` | `data` |
| `CurrencyCode` | Mã tiền tệ hiển thị | `VND` |
| `BudgetWarningThreshold` | Tỉ lệ ngân sách đã dùng thì cảnh báo, trong (0, 1] | `0.8` |
| `CostBasisMethod` | Cách tính giá vốn mặc định: `Average` hoặc `Fifo` | `Average` |

## Dữ liệu mẫu

Thư mục `sample-data` có sẵn 5 tài khoản, 22 giao dịch của tháng 10 và 11/2026, 4 ngân sách tháng 11/2026,
3 tài sản đầu tư và 5 lệnh mua bán. Để dùng, sửa `appsettings.json`:

```
"DataDirectory": "sample-data"
```

Để quay về dữ liệu trống, đổi lại thành `"data"`.

## Cấu trúc mã nguồn

| Project | Tầng | Được phép phụ thuộc vào |
|---|---|---|
| `src/PersonalFinance.Domain` | Nghiệp vụ: thực thể, quy tắc, interface, Factory, Strategy | không project nào |
| `src/PersonalFinance.Services` | Use case: điều phối các thực thể; Observer cảnh báo ngân sách | Domain |
| `src/PersonalFinance.Infrastructure` | Lưu trữ JSON, cấu hình | Domain |
| `src/PersonalFinance.WinForms` | Giao diện và composition root (`Program.cs`) | Domain, Services, Infrastructure |
| `tests/PersonalFinance.Tests` | Kiểm thử (xUnit) | Domain, Services, Infrastructure |

Dữ liệu được lưu thành 6 file trong thư mục dữ liệu: `accounts.json`, `categories.json`, `transactions.json`,
`budgets.json`, `holdings.json`, `trades.json`.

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
