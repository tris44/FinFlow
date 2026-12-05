# Kịch bản demo trên lớp (3 phút)

## Chuẩn bị trước giờ thuyết trình

- Chạy web, ghim ngày về 28/11/2026 để dữ liệu mẫu (tháng 9 đến 11/2026) hiện như "hôm nay":

  ```
  dotnet run --project src/PersonalFinance.Web -- --DemoToday=2026-11-28
  ```

  Mở <http://localhost:5000>. Nếu được hỏi vì sao ngày là 28/11: cấu hình `DemoToday` ghim đồng hồ của chương trình để buổi demo luôn giống kịch bản; bỏ tham số thì chạy theo ngày thật.
- Máy không có LocalDB hoặc CSDL đang lỗi: thêm `--UseInMemoryDemo=true` (dữ liệu mẫu trong bộ nhớ, tắt web là mất).
- Mở sẵn 2 cửa sổ trình duyệt: một cửa sổ thường (mở trang giới thiệu `/gioi-thieu`), một cửa sổ ẩn danh (để đăng nhập `khach` ở bước 8).
- Tài khoản của sổ mẫu: `owner` / `Owner@123` (chủ sổ), `thanhvien` / `ThanhVien@123` (thành viên), `khach` / `Khach@123` (người xem). Trang đăng nhập không ghi sẵn các tài khoản này, nên ghi ra giấy.
- File sao kê mẫu: `src/PersonalFinance.Web/wwwroot/files/mau-sao-ke.csv` (hoặc bấm "Tải file mẫu" ngay trên trang Nhập sao kê). Để sẵn trong thư mục Tải về.
- Mỗi lần demo dùng một tên đăng ký mới (VD `demo1`, `demo2`): tên đã đăng ký thì không đăng ký lại được.

## Các bước (khoảng 3 phút)

| # | Thao tác | Nói gì | Chức năng (BFD) |
|---|---|---|---|
| 1 | Trang giới thiệu → **Tạo tài khoản** → điền tên, `demo1`, mật khẩu, đồng ý điều khoản | Vào thẳng một sổ riêng, trống, có sẵn 9 hạng mục và phần "Bắt đầu" 3 bước. Mỗi sổ là một CSDL riêng, nên người này không thấy dữ liệu của ai | F1.1.7 |
| 2 | Đăng xuất, đăng nhập `owner` | Danh bạ đăng nhập cho biết tên thuộc sổ nào; mật khẩu băm PBKDF2; sai tên hay sai mật khẩu đều cùng một câu báo lỗi | F1.1.1 |
| 3 | Trang Tổng quan | 4 ô số liệu, biểu đồ chi tiêu cộng dồn tháng này so với tháng trước, tài khoản theo loại, hóa đơn sắp đến hạn. Bấm con mắt cạnh Tài sản ròng: các số dư bị làm mờ. Bấm **Tùy chỉnh**: bật Danh mục đầu tư, Lưu, khối mới hiện ra (mỗi người dùng nhớ riêng) | F1.5.1 |
| 4 | Nút **Thêm ghi chép** → Chi 150.000, chạm thẻ "Mua sắm", Ví MoMo → Lưu | Hộp này mở được ở mọi trang. Lưu xong có dòng vàng "Mua sắm đã VƯỢT hạn mức": mẫu Observer | F1.3.1, F1.3.6 |
| 5 | Mũi tên cạnh Thêm ghi chép → **Nhập sao kê từ file** → Ví MoMo, chọn `mau-sao-ke.csv` → Đọc file | Bảng xem trước: 6/7 dòng tự có hạng mục theo **quy tắc phân loại**; "GRAB FOOD" vào Ăn uống chứ không vào Đi lại vì từ khóa dài hơn thắng. Bấm Nhập: ghi trọn gói, lỗi một dòng thì không dòng nào được ghi | F1.3.12, F1.2.5 |
| 6 | Menu **Lịch chi tiêu** → bấm ngày 18 | Ô càng đậm là chi càng nhiều; bên phải là các khoản của ngày 18 vừa nhập | F1.5.8 |
| 7 | Menu **Đầu tư** → Cách tính giá vốn chọn FIFO → Bán 10 FPT giá 120.000 | Thông báo lãi theo FIFO; chọn Bình quân thì lãi khác: mẫu Strategy, đổi lúc chạy | F1.4.2, F1.4.3 |
| 8 | Cửa sổ ẩn danh, đăng nhập `khach`, gõ thẳng `/nhat-ky` | Không có nút Thêm ghi chép, menu không có Nhật ký; gõ thẳng địa chỉ vẫn bị Service chặn: phân quyền 2 lớp | F1.1.3, F1.1.4 |

Còn thời gian thì mở thêm: **Hóa đơn định kỳ** (trả "Tiền điện" quá hạn: mẫu State, tự tạo kỳ sau; F1.3.8), **Mục tiêu tiết kiệm** (góp thêm; F1.3.11), **Thành viên** (bảng quyền 3 vai trò; F1.1.5), **Báo cáo** (dự báo 30 ngày, quỹ khẩn cấp, Xuất Excel; F1.5.2 đến F1.5.7), **Nhật ký thao tác** bằng `owner` (các dòng vừa làm; F1.1.4).

## Chức năng nào nằm ở đâu trên web

| Mã | Chức năng | Chỗ trên web |
|---|---|---|
| F1.1.1, F1.1.2 | Đăng nhập, đăng xuất | `/dang-nhap`; đăng xuất ở menu tài khoản (chân thanh menu trái) |
| F1.1.3 | Phân quyền 3 vai trò | Mọi trang: nút ẩn theo vai trò; bảng quyền ở trang Thành viên |
| F1.1.4 | Xem nhật ký thao tác | Menu Báo cáo → Nhật ký thao tác (chỉ chủ sổ) |
| F1.1.5 | Quản lý thành viên | Menu Hệ thống → Thành viên (chỉ chủ sổ) |
| F1.1.6 | Đổi mật khẩu, tên hiển thị | Menu tài khoản → Hồ sơ và mật khẩu |
| F1.1.7 | Đăng ký tài khoản | `/dang-ky` (nút Tạo tài khoản ở trang giới thiệu và trang đăng nhập) |
| F1.2.1, F1.2.2 | Tài khoản, hạng mục thu chi | Menu Danh mục |
| F1.2.3, F1.2.4 | Thêm tài sản, cập nhật giá | Trang Đầu tư (nút Thêm mã, bút sửa giá) |
| F1.2.5 | Quy tắc tự phân loại | Menu Danh mục → Quy tắc phân loại (có ô thử quy tắc) |
| F1.3.1, F1.3.2 | Ghi thu, chi, chuyển khoản | Nút Thêm ghi chép (mọi trang) hoặc trang Thu chi |
| F1.3.3, F1.3.4 | Xoá, tìm và lọc giao dịch | Trang Thu chi (bộ lọc, nút thùng rác) |
| F1.3.5, F1.3.6 | Ngân sách và cảnh báo | Trang Ngân sách; cảnh báo hiện ngay sau khi ghi chi |
| F1.3.7 đến F1.3.9 | Hóa đơn định kỳ: lập, trả, hủy | Trang Hóa đơn định kỳ |
| F1.3.10 | Điều chỉnh số dư | Thêm ghi chép → thẻ Điều chỉnh số dư |
| F1.3.11 | Mục tiêu tiết kiệm | Trang Mục tiêu tiết kiệm |
| F1.3.12 | Nhập sao kê từ file CSV | Mũi tên cạnh Thêm ghi chép → Nhập sao kê từ file; hoặc nút Nhập sao kê ở trang Thu chi |
| F1.4.1 đến F1.4.4 | Mua, bán, cách tính giá vốn, lịch sử lệnh | Trang Đầu tư |
| F1.5.1 | Tổng quan | Trang chủ `/` |
| F1.5.2 đến F1.5.7 | Báo cáo tháng, tài sản ròng, lãi/lỗ, dự báo, quỹ khẩn cấp, Excel | Trang Báo cáo |
| F1.5.8 | Lịch chi tiêu | Menu Báo cáo → Lịch chi tiêu |

## Nếu được hỏi thêm

- **Nhiều người dùng cùng lúc thế nào?** Ai đăng ký cũng có một sổ riêng (một CSDL riêng); người được mời vào sổ thì dùng chung sổ đó với vai trò được giao. Cookie chỉ chứa mã người dùng và mã sổ; mỗi lần bấm, chương trình mở đúng CSDL của sổ đó và đọc lại vai trò, nên đổi vai trò hay xoá người có hiệu lực ngay.
- **Đề tài là tài chính cá nhân, sao có thành viên?** Mặc định sổ chỉ của một người. Mời người thân là tùy chọn, giống chia sẻ một bảng tính: chủ sổ vẫn là một cá nhân, người được mời chỉ ghi hoặc chỉ xem trong sổ đó.
- **Sao không kết nối ngân hàng tự động?** Cần dịch vụ kết nối ngân hàng trả phí, và dịch vụ phổ biến chưa hỗ trợ ngân hàng Việt Nam. Thay vào đó: nhập file sao kê CSV mà ngân hàng nào cũng xuất được, cộng quy tắc tự phân loại.
- **Quên mật khẩu?** Chưa có máy chủ gửi thư nên không đặt lại qua email; thành viên nhờ chủ sổ đặt lại, trang đăng nhập có ghi hướng dẫn.
- **Khác gì phân quyền ở phòng gym hay nhà thuốc?** Ở đó vai trò gắn với nghiệp vụ của cửa hàng (lễ tân, dược sĩ, quản lý). Ở đây là sổ của một gia đình: chủ sổ, người cùng ghi chép, người chỉ xem. Cách làm giống nhau: ma trận vai trò và quyền trong `User.Has`, kiểm tra ở cả giao diện lẫn Service.
- **Rẽ nhánh, lặp lại ở đâu?** Rẽ nhánh: không đủ tiền thì báo lỗi; chi từ 80% hạn mức thì cảnh báo. Lặp: hóa đơn trả xong tự tạo kỳ sau.
- **Master-detail là gì?** Một bản ghi chính kèm danh sách chi tiết của nó, ví dụ chọn một tài khoản thì hiện các giao dịch của tài khoản đó (trang Tài khoản).
- **Thêm cách tính giá vốn LIFO?** Tạo lớp `LifoCostStrategy` cài `ICostBasisStrategy`, thêm vào danh sách trong `AppServices.Create`. Không sửa `Holding` hay `PortfolioService`.
- **Chạy kiểm thử:** `dotnet test` (316 unit test, 10 test tích hợp LocalDB). Bấm thử giao diện: `$env:FINFLOW_UI = "1"; dotnet test tests/PersonalFinance.UiTests` (84 bước, mở Edge).
