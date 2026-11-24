-- =====================================================================
-- Hai tài khoản đăng nhập mặc định. Chương trình chạy file này khi bảng Users còn trống.
--   owner / Owner@123  : Chủ sở hữu, toàn quyền
--   khach / Khach@123  : Khách / kiểm toán, chỉ xem
-- Cột PasswordHash chỉ chứa MÃ BĂM (PBKDF2-SHA256, 100.000 vòng, muối ngẫu nhiên),
-- được tạo bằng chính lớp Pbkdf2PasswordHasher của chương trình.
-- =====================================================================
INSERT INTO dbo.Users (Id, Username, PasswordHash, Role) VALUES ('8C1B6E52-4A0D-4E57-9F0B-6F2B7D9A1C01', N'owner', N'PBKDF2-SHA256$100000$KAOxHcV9dhWr65CL4W+bCQ==$g83F8s8oHRC7Ji2cmMwWpZltrNn3i8p6Hu9IGxMHCXU=', N'Owner');
INSERT INTO dbo.Users (Id, Username, PasswordHash, Role) VALUES ('8C1B6E52-4A0D-4E57-9F0B-6F2B7D9A1C02', N'khach', N'PBKDF2-SHA256$100000$VdlWsa7PhbUYUrpGirpjJg==$Oqjg4kr4gna33eEuZyhEj7XeNK18CiLsxgIQhe7vOiw=', N'Viewer');
