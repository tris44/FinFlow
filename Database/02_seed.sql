-- =====================================================================
-- Dữ liệu mẫu: 3 tháng (09–11/2026) của một người dùng.
-- Sinh tự động bằng chính các Service của chương trình, nên số dư tài khoản
-- khớp đúng với các giao dịch. Chương trình chỉ nạp file này khi CSDL còn trống.
-- Thứ tự INSERT tuân theo khoá ngoại: bảng cha trước, bảng con sau.
-- =====================================================================
-- Tài khoản (số dư là số dư cuối kỳ sau mọi giao dịch bên dưới)
INSERT INTO dbo.Accounts (Id, Kind, Name, Balance, BankName, CreditLimit) VALUES ('242ED233-6363-47D2-A54C-E21A5D5A6141', N'Cash', N'Ví tiền mặt', 3910000, NULL, NULL);
INSERT INTO dbo.Accounts (Id, Kind, Name, Balance, BankName, CreditLimit) VALUES ('32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', N'Bank', N'Tài khoản lương', 41600000, N'Vietcombank', NULL);
INSERT INTO dbo.Accounts (Id, Kind, Name, Balance, BankName, CreditLimit) VALUES ('14456554-D02D-4804-9CB2-91C2754CAC7D', N'Credit', N'Thẻ Visa', -2300000, NULL, 20000000);
INSERT INTO dbo.Accounts (Id, Kind, Name, Balance, BankName, CreditLimit) VALUES ('E19A0FEA-E2A6-47BD-8733-F74AD67313B9', N'EWallet', N'Ví MoMo', 1050000, NULL, NULL);
INSERT INTO dbo.Accounts (Id, Kind, Name, Balance, BankName, CreditLimit) VALUES ('5864F8BC-3784-436B-BBBD-282633FC7AC9', N'Bank', N'Tài khoản chứng khoán', 10787500.0, N'Techcombank', NULL);

-- Danh mục thu/chi
INSERT INTO dbo.Categories (Id, Name, Kind) VALUES ('8A08FC23-704A-46AB-9234-E45E9A43C7B6', N'Lương', N'Income');
INSERT INTO dbo.Categories (Id, Name, Kind) VALUES ('083E823F-C8E1-4DE5-A8BB-A1A56FC34312', N'Thưởng', N'Income');
INSERT INTO dbo.Categories (Id, Name, Kind) VALUES ('127EBD2B-6B0C-460D-AAB4-90B1326B3863', N'Thu nhập khác', N'Income');
INSERT INTO dbo.Categories (Id, Name, Kind) VALUES ('03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', N'Ăn uống', N'Expense');
INSERT INTO dbo.Categories (Id, Name, Kind) VALUES ('15EE429A-AEDA-458F-9790-34FEE4C5E475', N'Đi lại', N'Expense');
INSERT INTO dbo.Categories (Id, Name, Kind) VALUES ('F206265C-F66C-49DE-B94D-716B5CA30594', N'Nhà ở', N'Expense');
INSERT INTO dbo.Categories (Id, Name, Kind) VALUES ('345DACB3-7F75-40A2-A109-19FF4BAA4D00', N'Mua sắm', N'Expense');
INSERT INTO dbo.Categories (Id, Name, Kind) VALUES ('133B5110-0D0C-4050-BEFF-53BBE3AA2459', N'Giải trí', N'Expense');
INSERT INTO dbo.Categories (Id, Name, Kind) VALUES ('D7D883DA-0F99-4C7F-AC62-28922269D5BF', N'Chi phí khác', N'Expense');

-- Giao dịch
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('4159274D-1F54-4E2E-B68A-5DE269809E39', N'Income', '2026-09-05', 18000000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', '8A08FC23-704A-46AB-9234-E45E9A43C7B6', NULL, N'Lương tháng 9');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('370D3A1D-6106-456C-B2B3-7DD2550AAB72', N'Expense', '2026-09-06', 4500000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', 'F206265C-F66C-49DE-B94D-716B5CA30594', NULL, N'Tiền thuê nhà');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('BEFC5DEA-DDB5-448F-91F0-9F8C772E40DC', N'Transfer', '2026-09-06', 3000000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', NULL, '242ED233-6363-47D2-A54C-E21A5D5A6141', N'Rút tiền mặt');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('794CE159-8460-4B12-A44B-E255C6B1B61D', N'Transfer', '2026-09-07', 1000000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', NULL, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', N'Nạp MoMo');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('FD0B7FF1-9811-4A2A-9021-9AA887E519B1', N'Expense', '2026-09-08', 650000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Đi chợ tuần 1');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('F597AF43-6A5C-4578-9396-20C391DBF0A2', N'Expense', '2026-09-09', 300000, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', '15EE429A-AEDA-458F-9790-34FEE4C5E475', NULL, N'Xăng xe');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('D3EAA22B-861C-403A-A0EF-FEE628EFAE30', N'Expense', '2026-09-12', 720000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Đi chợ tuần 2');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('DA694E07-0C51-4E85-9030-DFB6A7F2005E', N'Expense', '2026-09-15', 540000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Đi chợ tuần 3');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('D69FC3B4-B77A-4729-8A97-E835022C400E', N'Expense', '2026-09-18', 250000, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', '133B5110-0D0C-4050-BEFF-53BBE3AA2459', NULL, N'Xem phim');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('B83AF1AD-14FA-435B-9722-07F7194DA080', N'Income', '2026-09-20', 1200000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', '127EBD2B-6B0C-460D-AAB4-90B1326B3863', NULL, N'Bán đồ cũ');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('3680206D-C5A6-4B4E-874D-7A80A1BD63EB', N'Expense', '2026-09-25', 900000, '14456554-D02D-4804-9CB2-91C2754CAC7D', '345DACB3-7F75-40A2-A109-19FF4BAA4D00', NULL, N'Mua giày');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('13C895F8-D7BF-430E-801A-1D2BF65794FE', N'Income', '2026-10-05', 18000000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', '8A08FC23-704A-46AB-9234-E45E9A43C7B6', NULL, N'Lương tháng 10');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('1776EA7D-8539-49D0-85B8-E8E9C537D12E', N'Expense', '2026-10-06', 4500000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', 'F206265C-F66C-49DE-B94D-716B5CA30594', NULL, N'Tiền thuê nhà');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('E31FBB1B-AC78-40F2-9442-DC8955F6E973', N'Transfer', '2026-10-06', 3000000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', NULL, '242ED233-6363-47D2-A54C-E21A5D5A6141', N'Rút tiền mặt');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('4F4BA3A4-633C-4188-91D7-D4403214C414', N'Transfer', '2026-10-07', 1000000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', NULL, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', N'Nạp MoMo');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('57A5E4B7-A800-4983-BA30-C22488289BE9', N'Expense', '2026-10-08', 650000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Đi chợ tuần 1');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('F272AFA7-26DF-4DAE-9719-109C02985147', N'Expense', '2026-10-09', 300000, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', '15EE429A-AEDA-458F-9790-34FEE4C5E475', NULL, N'Xăng xe');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('CFFD185F-34C5-4132-80E0-D62DC2371F37', N'Transfer', '2026-10-10', 900000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', NULL, '14456554-D02D-4804-9CB2-91C2754CAC7D', N'Trả nợ thẻ tháng 9');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('CC6E8311-8C8F-4B39-82DF-B9CA2A9FB760', N'Expense', '2026-10-12', 720000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Đi chợ tuần 2');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('8FA645CB-708C-4520-AD78-70C5F99211A7', N'Expense', '2026-10-15', 540000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Đi chợ tuần 3');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('05E300FE-A8BE-4EA7-93BC-F3EB4A7F0D5C', N'Expense', '2026-10-18', 250000, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', '133B5110-0D0C-4050-BEFF-53BBE3AA2459', NULL, N'Xem phim');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('CB81D6EC-A08E-4106-998F-BB1D53134927', N'Income', '2026-10-20', 2000000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', '083E823F-C8E1-4DE5-A8BB-A1A56FC34312', NULL, N'Thưởng dự án');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('4861E95C-E2BA-4D47-A7BB-09AE4E2C704D', N'Expense', '2026-10-22', 1200000, '14456554-D02D-4804-9CB2-91C2754CAC7D', '345DACB3-7F75-40A2-A109-19FF4BAA4D00', NULL, N'Quần áo');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('B471174F-2205-4BFE-9E4C-0270AD426E42', N'Expense', '2026-10-25', 350000, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', '133B5110-0D0C-4050-BEFF-53BBE3AA2459', NULL, N'Cà phê cuối tuần');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('9C5BD0D4-C542-4D23-900F-B19139781FB4', N'Expense', '2026-11-03', 480000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Sinh nhật bạn');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('436C47DA-D985-4700-8C4B-BB35897B8EE1', N'Income', '2026-11-05', 18000000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', '8A08FC23-704A-46AB-9234-E45E9A43C7B6', NULL, N'Lương tháng 11');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('AAA3C733-CAE5-439B-8729-8ED081288C7B', N'Expense', '2026-11-06', 4500000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', 'F206265C-F66C-49DE-B94D-716B5CA30594', NULL, N'Tiền thuê nhà');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('27E1DE2F-6F7C-4C0A-8DCD-80BC4AF4B1E4', N'Transfer', '2026-11-06', 3000000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', NULL, '242ED233-6363-47D2-A54C-E21A5D5A6141', N'Rút tiền mặt');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('B734F03A-93DC-49BE-9538-47C8C47198EC', N'Transfer', '2026-11-07', 1000000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', NULL, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', N'Nạp MoMo');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('4F859398-4201-477B-9C64-A000ADAE38DB', N'Expense', '2026-11-08', 650000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Đi chợ tuần 1');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('1233A169-89C4-4289-B648-5E77DCE030EB', N'Expense', '2026-11-09', 300000, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', '15EE429A-AEDA-458F-9790-34FEE4C5E475', NULL, N'Xăng xe');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('FDDF2C5D-B201-4F22-88D1-A743515CDA96', N'Transfer', '2026-11-10', 1200000, '32BEEAC1-002B-4FEE-AA7A-D3360CF6CEDB', NULL, '14456554-D02D-4804-9CB2-91C2754CAC7D', N'Trả nợ thẻ tháng 10');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('D9B0AC1C-B70A-4F9B-AD68-24482DEB4F9A', N'Expense', '2026-11-10', 2300000, '14456554-D02D-4804-9CB2-91C2754CAC7D', '345DACB3-7F75-40A2-A109-19FF4BAA4D00', NULL, N'Giày và balo');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('9B70ECAA-3840-4D48-8055-413DDDE9D53C', N'Expense', '2026-11-12', 720000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Đi chợ tuần 2');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('CFE1B3BC-FA89-4B5E-9703-4871BA25DCBD', N'Expense', '2026-11-13', 620000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Ăn ngoài');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('01331A03-1525-4D8D-847F-7725891259DE', N'Expense', '2026-11-14', 250000, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', '133B5110-0D0C-4050-BEFF-53BBE3AA2459', NULL, N'Cà phê sách');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('AA018FA1-F37D-4EF4-9028-4C4EF21FC788', N'Expense', '2026-11-15', 300000, '242ED233-6363-47D2-A54C-E21A5D5A6141', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', NULL, N'Đi chợ tuần 3');
INSERT INTO dbo.Transactions (Id, Kind, [Date], Amount, AccountId, CategoryId, ToAccountId, Note) VALUES ('48CAB29D-ADBD-4FB8-BB83-9584671EE509', N'Expense', '2026-11-18', 250000, 'E19A0FEA-E2A6-47BD-8733-F74AD67313B9', '133B5110-0D0C-4050-BEFF-53BBE3AA2459', NULL, N'Xem phim');

-- Ngân sách tháng 10 và 11
INSERT INTO dbo.Budgets (Id, CategoryId, [Year], [Month], [Limit], WarningThreshold) VALUES ('2876EE9B-D445-4881-9E78-658596B41232', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', 2026, 10, 3000000, 0.8);
INSERT INTO dbo.Budgets (Id, CategoryId, [Year], [Month], [Limit], WarningThreshold) VALUES ('73F1C02B-C7F3-47A1-98D2-B1CA89DEB9D3', '15EE429A-AEDA-458F-9790-34FEE4C5E475', 2026, 10, 1000000, 0.8);
INSERT INTO dbo.Budgets (Id, CategoryId, [Year], [Month], [Limit], WarningThreshold) VALUES ('D377BC48-7E4D-4EEF-9CD2-0C0B92EE4603', '345DACB3-7F75-40A2-A109-19FF4BAA4D00', 2026, 10, 2000000, 0.8);
INSERT INTO dbo.Budgets (Id, CategoryId, [Year], [Month], [Limit], WarningThreshold) VALUES ('F50C0827-D720-4B08-A7CF-3B1EDE8032A3', '133B5110-0D0C-4050-BEFF-53BBE3AA2459', 2026, 10, 800000, 0.8);
INSERT INTO dbo.Budgets (Id, CategoryId, [Year], [Month], [Limit], WarningThreshold) VALUES ('1DCCFE45-5EC8-4721-A369-21653676EAB1', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2', 2026, 11, 3000000, 0.8);
INSERT INTO dbo.Budgets (Id, CategoryId, [Year], [Month], [Limit], WarningThreshold) VALUES ('31E54C02-96A2-4543-955F-C50F5F4A330D', '15EE429A-AEDA-458F-9790-34FEE4C5E475', 2026, 11, 1000000, 0.8);
INSERT INTO dbo.Budgets (Id, CategoryId, [Year], [Month], [Limit], WarningThreshold) VALUES ('C095EBFF-60E5-479A-A63B-4BFDA109C25D', '345DACB3-7F75-40A2-A109-19FF4BAA4D00', 2026, 11, 2000000, 0.8);
INSERT INTO dbo.Budgets (Id, CategoryId, [Year], [Month], [Limit], WarningThreshold) VALUES ('029509B0-9717-44DC-8653-5905459F0AB4', '133B5110-0D0C-4050-BEFF-53BBE3AA2459', 2026, 11, 800000, 0.8);

-- Tài sản đầu tư (giá hiện tại đã cập nhật)
INSERT INTO dbo.Holdings (Id, AssetKind, Symbol, Name, CurrentPrice) VALUES ('240C3A7A-43E6-4454-A0C8-3BE7F98B4DCD', N'Stock', N'FPT', N'Công ty Cổ phần FPT', 120000);
INSERT INTO dbo.Holdings (Id, AssetKind, Symbol, Name, CurrentPrice) VALUES ('1F2EDE09-299E-4A3E-A0A9-65A7E94B185E', N'Gold', N'SJC', N'Vàng miếng SJC', 8500000);
INSERT INTO dbo.Holdings (Id, AssetKind, Symbol, Name, CurrentPrice) VALUES ('FDCE13C0-52C3-4E6B-84AA-8EB70A24AFF5', N'Fund', N'VESAF', N'Quỹ đầu tư cổ phiếu VinaCapital VESAF', 24000);

-- Các lô còn nắm giữ (sau lệnh bán FIFO của FPT và bán bình quân của SJC)
INSERT INTO dbo.Lots (HoldingId, [Date], Quantity, UnitCost) VALUES ('240C3A7A-43E6-4454-A0C8-3BE7F98B4DCD', '2026-09-15', 50, 95000);
INSERT INTO dbo.Lots (HoldingId, [Date], Quantity, UnitCost) VALUES ('240C3A7A-43E6-4454-A0C8-3BE7F98B4DCD', '2026-10-12', 100, 110000);
INSERT INTO dbo.Lots (HoldingId, [Date], Quantity, UnitCost) VALUES ('1F2EDE09-299E-4A3E-A0A9-65A7E94B185E', '2026-09-20', 1.5, 8200000);
INSERT INTO dbo.Lots (HoldingId, [Date], Quantity, UnitCost) VALUES ('FDCE13C0-52C3-4E6B-84AA-8EB70A24AFF5', '2026-10-15', 500.5, 25000);

-- Lệnh mua/bán
INSERT INTO dbo.Trades (Id, [Date], Side, HoldingId, AccountId, Quantity, UnitPrice, RealizedProfit) VALUES ('C3BFC33D-A82F-4469-8548-CEEAD016310E', '2026-09-15', N'Buy', '240C3A7A-43E6-4454-A0C8-3BE7F98B4DCD', '5864F8BC-3784-436B-BBBD-282633FC7AC9', 100, 95000, 0);
INSERT INTO dbo.Trades (Id, [Date], Side, HoldingId, AccountId, Quantity, UnitPrice, RealizedProfit) VALUES ('AF0A2491-56C4-4908-AA7D-84F50BC82CEF', '2026-09-20', N'Buy', '1F2EDE09-299E-4A3E-A0A9-65A7E94B185E', '5864F8BC-3784-436B-BBBD-282633FC7AC9', 2, 8200000, 0);
INSERT INTO dbo.Trades (Id, [Date], Side, HoldingId, AccountId, Quantity, UnitPrice, RealizedProfit) VALUES ('5E7FD2B4-715C-4FA6-A6CE-3A28D4DE8CE5', '2026-10-12', N'Buy', '240C3A7A-43E6-4454-A0C8-3BE7F98B4DCD', '5864F8BC-3784-436B-BBBD-282633FC7AC9', 100, 110000, 0);
INSERT INTO dbo.Trades (Id, [Date], Side, HoldingId, AccountId, Quantity, UnitPrice, RealizedProfit) VALUES ('EC30DFD1-B228-4CA9-BB45-7ADFFA78B7E2', '2026-10-15', N'Buy', 'FDCE13C0-52C3-4E6B-84AA-8EB70A24AFF5', '5864F8BC-3784-436B-BBBD-282633FC7AC9', 500.5, 25000, 0);
INSERT INTO dbo.Trades (Id, [Date], Side, HoldingId, AccountId, Quantity, UnitPrice, RealizedProfit) VALUES ('10E20FAC-EC47-4620-A1FE-0035A688940C', '2026-11-11', N'Sell', '240C3A7A-43E6-4454-A0C8-3BE7F98B4DCD', '5864F8BC-3784-436B-BBBD-282633FC7AC9', 50, 118000, 1150000);
INSERT INTO dbo.Trades (Id, [Date], Side, HoldingId, AccountId, Quantity, UnitPrice, RealizedProfit) VALUES ('92BB3AC6-CFFC-4911-8160-8F103A187760', '2026-11-18', N'Sell', '1F2EDE09-299E-4A3E-A0A9-65A7E94B185E', '5864F8BC-3784-436B-BBBD-282633FC7AC9', 0.5, 8600000, 200000.0);
