-- =====================================================================
-- Mục tiêu tiết kiệm mẫu. Chạy đúng một lần, khi bảng SavingsGoals vừa được tạo.
-- Phủ đủ 3 trạng thái: đang thực hiện, đã đạt, quá hạn (so với ngày demo 28/11/2026).
-- =====================================================================
INSERT INTO dbo.SavingsGoals (Id, Name, TargetAmount, TargetDate, SavedAmount, CreatedOn) VALUES ('4D2E7A10-9B31-4C5E-8F21-0A6B3C9D1E01', N'Quỹ khẩn cấp 6 tháng', 60000000, '2027-06-30', 34500000, '2026-03-01');
INSERT INTO dbo.SavingsGoals (Id, Name, TargetAmount, TargetDate, SavedAmount, CreatedOn) VALUES ('4D2E7A10-9B31-4C5E-8F21-0A6B3C9D1E02', N'Du lịch Đà Lạt dịp Tết', 8000000, '2027-02-10', 5200000, '2026-09-01');
INSERT INTO dbo.SavingsGoals (Id, Name, TargetAmount, TargetDate, SavedAmount, CreatedOn) VALUES ('4D2E7A10-9B31-4C5E-8F21-0A6B3C9D1E03', N'Mua laptop mới', 25000000, '2026-12-31', 25000000, '2026-05-15');
INSERT INTO dbo.SavingsGoals (Id, Name, TargetAmount, TargetDate, SavedAmount, CreatedOn) VALUES ('4D2E7A10-9B31-4C5E-8F21-0A6B3C9D1E04', N'Khoá học IELTS', 12000000, '2026-10-31', 4000000, '2026-06-01');
