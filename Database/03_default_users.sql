-- =====================================================================
-- Ba tài khoản đăng nhập mặc định của một hộ. Chương trình chạy file này khi bảng Users còn trống.
--   owner     / Owner@123     : Chủ sổ, toàn quyền, quản lý thành viên
--   thanhvien / ThanhVien@123 : Thành viên, cùng ghi chép
--   khach     / Khach@123     : Người xem (người thân, người tư vấn), chỉ xem
-- Cột PasswordHash chỉ chứa MÃ BĂM (PBKDF2-SHA256, 100.000 vòng, muối ngẫu nhiên),
-- được tạo bằng chính lớp Pbkdf2PasswordHasher của chương trình.
-- =====================================================================
INSERT INTO dbo.Users (Id, Username, PasswordHash, Role, DisplayName) VALUES ('8C1B6E52-4A0D-4E57-9F0B-6F2B7D9A1C01', N'owner', N'PBKDF2-SHA256$100000$KAOxHcV9dhWr65CL4W+bCQ==$g83F8s8oHRC7Ji2cmMwWpZltrNn3i8p6Hu9IGxMHCXU=', N'Owner', N'Minh Trí');
INSERT INTO dbo.Users (Id, Username, PasswordHash, Role, DisplayName) VALUES ('8C1B6E52-4A0D-4E57-9F0B-6F2B7D9A1C03', N'thanhvien', N'PBKDF2-SHA256$100000$7yVHvkf6CWITSPZCVX3HFw==$IFY3FqILEuWfwT0+cD9m6tDF7kKESgZ6KffANI75ghA=', N'Member', N'Thu Hà');
INSERT INTO dbo.Users (Id, Username, PasswordHash, Role, DisplayName) VALUES ('8C1B6E52-4A0D-4E57-9F0B-6F2B7D9A1C02', N'khach', N'PBKDF2-SHA256$100000$VdlWsa7PhbUYUrpGirpjJg==$Oqjg4kr4gna33eEuZyhEj7XeNK18CiLsxgIQhe7vOiw=', N'Viewer', N'Bố mẹ');
