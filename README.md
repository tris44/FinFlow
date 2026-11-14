# Quản lý tài chính cá nhân và danh mục đầu tư

Bài tập cuối kỳ. Ứng dụng desktop C# WinForms, kiến trúc 4 tầng, lưu dữ liệu bằng file JSON.

## Yêu cầu

- Windows 10 trở lên
- .NET SDK 10.0

## Chạy thử

```
dotnet build
dotnet test
dotnet run --project src/PersonalFinance.WinForms
```

## Cấu trúc

| Project | Tầng | Được phép phụ thuộc vào |
|---|---|---|
| `src/PersonalFinance.Domain` | Nghiệp vụ: thực thể, quy tắc, interface | không project nào |
| `src/PersonalFinance.Services` | Use case: điều phối các thực thể | Domain |
| `src/PersonalFinance.Infrastructure` | Lưu trữ, cấu hình | Domain |
| `src/PersonalFinance.WinForms` | Giao diện và composition root | Domain, Services, Infrastructure |
| `tests/PersonalFinance.Tests` | Kiểm thử (xUnit) | Domain, Services, Infrastructure |

## Cấu hình

File `appsettings.json` nằm cạnh file `.exe`:

| Khoá | Ý nghĩa | Mặc định |
|---|---|---|
| `DataDirectory` | Thư mục dữ liệu; tương đối thì tính từ thư mục chứa `.exe`, cho phép biến môi trường | `data` |
| `CurrencyCode` | Mã tiền tệ hiển thị | `VND` |
| `BudgetWarningThreshold` | Tỉ lệ ngân sách đã dùng thì cảnh báo, trong (0, 1] | `0.8` |
