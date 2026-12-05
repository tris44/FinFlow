-- =====================================================================
-- Nâng CSDL mẫu tạo từ bản cũ (chỉ có chủ sở hữu và khách) lên mô hình hộ gia đình 3 vai trò.
-- Chương trình chỉ chạy file này đúng một lần: khi cột Users.DisplayName vừa được thêm vào CSDL cũ
-- và cấu hình cho phép dữ liệu mẫu. CSDL mới tạo đã có đủ 3 người dùng từ 03_default_users.sql.
--   1) đặt tên hiển thị cho hai tài khoản mẫu cũ (nếu còn và chưa có tên);
--   2) thêm tài khoản mẫu "thanhvien" / ThanhVien@123 nếu chưa có ai dùng tên đó.
-- =====================================================================
UPDATE dbo.Users SET DisplayName = N'Minh Trí' WHERE Username = N'owner' AND DisplayName = N'';
UPDATE dbo.Users SET DisplayName = N'Bố mẹ' WHERE Username = N'khach' AND DisplayName = N'';
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'thanhvien')
    INSERT INTO dbo.Users (Id, Username, PasswordHash, Role, DisplayName) VALUES ('8C1B6E52-4A0D-4E57-9F0B-6F2B7D9A1C03', N'thanhvien', N'PBKDF2-SHA256$100000$7yVHvkf6CWITSPZCVX3HFw==$IFY3FqILEuWfwT0+cD9m6tDF7kKESgZ6KffANI75ghA=', N'Member', N'Thu Hà');
