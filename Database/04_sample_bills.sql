-- =====================================================================
-- Hóa đơn định kỳ mẫu: đủ 4 trạng thái để demo máy trạng thái.
-- Chỉ chạy khi bảng Bills vừa được tạo, và chỉ khi CSDL có đúng các tài khoản,
-- danh mục, giao dịch của dữ liệu mẫu (02_seed.sql). Không đổi số dư tài khoản nào.
-- =====================================================================
IF NOT EXISTS (SELECT 1 FROM dbo.Bills)
   AND EXISTS (SELECT 1 FROM dbo.Accounts WHERE Id = '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB')
   AND EXISTS (SELECT 1 FROM dbo.Accounts WHERE Id = '14456554-D02D-4804-9CB2-91C2754CAC7D')
   AND EXISTS (SELECT 1 FROM dbo.Accounts WHERE Id = 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9')
   AND EXISTS (SELECT 1 FROM dbo.Transactions WHERE Id = 'AAA3C733-CAE5-439B-8729-8ED081288C7B')
BEGIN
    INSERT INTO dbo.Bills (Id, Name, Amount, CategoryId, AccountId, DueDate, Frequency, Status, PaidDate, PaymentTransactionId)
    VALUES
    -- Đã thanh toán: gắn với khoản chi "Tiền thuê nhà" ngày 06/11 trong dữ liệu mẫu.
    ('B1110000-0000-4000-8000-000000000001', N'Tiền thuê nhà', 4500000, 'F206265C-F66C-49DE-B94D-716B5CA30594',
     '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', '2026-11-06', N'Monthly', N'Paid', '2026-11-06', 'AAA3C733-CAE5-439B-8729-8ED081288C7B'),
    -- Kỳ sau của tiền nhà: chờ thanh toán.
    ('B1110000-0000-4000-8000-000000000002', N'Tiền thuê nhà', 4500000, 'F206265C-F66C-49DE-B94D-716B5CA30594',
     '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', '2026-12-06', N'Monthly', N'Pending', NULL, NULL),
    -- Quá hạn: hạn 15/11 mà chưa trả.
    ('B1110000-0000-4000-8000-000000000003', N'Tiền điện', 850000, 'F206265C-F66C-49DE-B94D-716B5CA30594',
     '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', '2026-11-15', N'Monthly', N'Overdue', NULL, NULL),
    -- Chờ thanh toán, trả bằng ví MoMo.
    ('B1110000-0000-4000-8000-000000000004', N'Internet FPT', 250000, 'F206265C-F66C-49DE-B94D-716B5CA30594',
     'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', '2026-11-28', N'Monthly', N'Pending', NULL, NULL),
    -- Đã hủy: ngừng gói xem phim.
    ('B1110000-0000-4000-8000-000000000005', N'Gói xem phim trực tuyến', 79000, '133B5110-0D0C-4050-BEFF-53BBE3AA2459',
     '14456554-D02D-4804-9CB2-91C2754CAC7D', '2026-11-10', N'Monthly', N'Cancelled', NULL, NULL),
    -- Hằng năm, trả bằng thẻ tín dụng.
    ('B1110000-0000-4000-8000-000000000006', N'Bảo hiểm xe máy', 66000, 'D7D883DA-0F99-4C7F-AC62-28922269D5BF',
     '14456554-D02D-4804-9CB2-91C2754CAC7D', '2027-01-10', N'Yearly', N'Pending', NULL, NULL);
END
