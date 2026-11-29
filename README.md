# FinFlow

**Quản lý tài chính cá nhân và danh mục đầu tư**

Ứng dụng web giúp theo dõi toàn bộ tiền của một người ở một chỗ: thu chi trên nhiều tài khoản, ngân sách, hóa đơn định kỳ, đầu tư và báo cáo.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![ASP.NET Core Razor Pages](https://img.shields.io/badge/ASP.NET_Core-Razor_Pages-0f2a59) ![SQL Server](https://img.shields.io/badge/SQL_Server-LocalDB-CC2927) ![xUnit](https://img.shields.io/badge/tests-xUnit_%2B_Playwright-006c49)

![Trang tổng quan](docs/images/tong-quan.png)

## Tính năng

- **Thu chi:** nhiều loại tài khoản (tiền mặt, ngân hàng, thẻ tín dụng, ví điện tử); ghi thu, chi, chuyển khoản; lọc, phân trang, xuất Excel.
- **Ngân sách:** hạn mức tháng theo hạng mục, cảnh báo khi chạm 80% hoặc vượt.
- **Hóa đơn định kỳ:** tự đánh dấu quá hạn; thanh toán xong tự ghi khoản chi và tạo hóa đơn kỳ sau.
- **Đầu tư:** mua bán cổ phiếu, chứng chỉ quỹ, vàng theo lô; giá vốn bình quân hoặc FIFO; lãi/lỗ.
- **Báo cáo:** tổng quan tài sản ròng, báo cáo tháng, dự báo số dư 30 ngày, đánh giá quỹ khẩn cấp.
- **Bảo mật:** đăng nhập, mật khẩu băm PBKDF2; vai trò chủ sở hữu và khách (chỉ xem); nhật ký thao tác.

| Thu chi | Hóa đơn định kỳ |
|---|---|
| ![Thu chi](docs/images/canh-bao-ngan-sach.png) | ![Hóa đơn](docs/images/hoa-don.png) |
| **Đầu tư** | **Trên điện thoại** |
| ![Đầu tư](docs/images/dau-tu.png) | ![Điện thoại](docs/images/dien-thoai.png) |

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
| `owner` | `Owner@123` | Chủ sở hữu |
| `khach` | `Khach@123` | Khách (chỉ xem) |

Cấu hình nằm trong `src/PersonalFinance.Web/appsettings.json`. Không có SQL Server thì đặt `"UseInMemoryDemo": true`.

Đóng gói thành một file `.exe` chạy được trên máy không cài .NET: `publish.cmd`.

## Kiến trúc

4 tầng: **Web** (Razor Pages) → **Services** (nghiệp vụ) → **Domain** (thực thể, quy tắc) ← **Infrastructure** (SQL Server qua ADO.NET). Quy tắc nghiệp vụ nằm ở Domain, không phụ thuộc giao diện hay CSDL.

Mẫu thiết kế: Strategy (giá vốn), Observer (cảnh báo ngân sách), State (trạng thái hóa đơn), Decorator (nhật ký thao tác), Simple Factory.

## Kiểm thử

```
dotnet test
```

223 unit test, 7 test tích hợp trên SQL Server LocalDB và 41 bước bấm thử giao diện tự động (Playwright). Chi tiết: [`docs/TEST-CASES.md`](docs/TEST-CASES.md), [`docs/MA-TRAN-TRUY-VET.md`](docs/MA-TRAN-TRUY-VET.md).

## Tác giả

Nhóm 24, Đại học Bách khoa Hà Nội.
