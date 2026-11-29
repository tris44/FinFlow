# Ma trận truy vết

Mỗi chức năng lá trong sơ đồ phân cấp chức năng (BFD) được lần theo đến: trang giao diện, phương thức xử lý ở tầng Services và các test chứng minh nó chạy đúng.

- **Unit test**: `tests/PersonalFinance.Tests`, chạy bằng `dotnet test`. Tên trong bảng là tên phương thức test, kèm tên lớp test trong ngoặc.
- **Tích hợp**: `tests/PersonalFinance.Tests/Integration`, chạy trên SQL Server LocalDB thật.
- **Giao diện**: các bước bấm thử tự động trong `tests/ui/kiem_thu_web_dot1.py` và `kiem_thu_web_dot2.py`, ghi theo tên bước.

## F1.1. Quản trị hệ thống

| Mã | Chức năng | Trang | Phương thức xử lý | Unit test | Tích hợp / giao diện |
|---|---|---|---|---|---|
| F1.1.1 | Đăng nhập | `frm000_dang_nhap` | `AuthService.Login`, `Pbkdf2PasswordHasher.Verify` | `Login_WithCorrectPassword_SignsIn`, `Login_WrongPasswordAndUnknownUser_GiveTheSameMessage`, `Hash_NeverContainsThePassword_AndDiffersEachTime` (AuthTests) | Giao diện: "sai mật khẩu báo lỗi", "ghi nhớ đăng nhập: cookie có hạn" |
| F1.1.2 | Đăng xuất | `_Layout` (nút đăng xuất) | `AuthService.Logout` | `Logout_ClearsTheSession` (AuthTests) | |
| F1.1.3 | Phân quyền chủ sở hữu, chỉ xem | mọi trang | `UserSession.Require`, `Permission` | `Viewer_CallingAnyWriteOperation_IsDenied`, `Viewer_DeniedWrite_ChangesNothing`, `NobodySignedIn_WriteIsDenied`, `PermissionMatrix_OwnerHasAll_ViewerOnlyViews` (PermissionTests) | Giao diện: "người xem không thấy biểu mẫu", "POST giả của người xem bị chặn", "khách: không có biểu mẫu ghi ở 3 trang mới" |
| F1.1.4 | Xem nhật ký thao tác | `frm010_bc_nhat_ky` | `AuditingRepository<T>` (ghi), `AuditService.GetRecent` (xem) | `Add_SavesToInnerRepository_AndWritesOneEntry`, `Remove_DescribesItemBeforeItIsGone`, `AuditService_ViewerIsDenied_OwnerSeesNewestFirst` (AuditingRepositoryTests) | Tích hợp: `AuditingDecorator_WritesRowsIntoAuditLogsTable`. Giao diện: "nhật ký: chủ sở hữu thấy các thao tác vừa làm", "khách: gõ thẳng /nhat-ky bị chặn ở Service" |

## F1.2. Quản lý danh mục

| Mã | Chức năng | Trang | Phương thức xử lý | Unit test | Tích hợp / giao diện |
|---|---|---|---|---|---|
| F1.2.1 | Thêm, sửa, xoá tài khoản | `frm002_dm_tai_khoan` | `AccountService.Create`, `Rename`, `Delete`; `AccountFactory.Create` | `AccountService_Create_StoresAccountOfRequestedKind`, `AccountService_Delete_AccountWithTransactions_Throws` (ManagementServiceTests), `AccountFactory_CreatesClassMatchingKind` (FactoryTests) | Tích hợp: `ForeignKey_BlocksDeletingAccountThatStillHasTransactions`, `CheckConstraint_BlocksNegativeBalance_EvenWhenDomainIsBypassed`. Giao diện: "thẻ thiếu hạn mức báo lỗi tại ô", "không xoá được tài khoản có giao dịch" |
| F1.2.2 | Thêm, sửa, xoá hạng mục thu chi | `frm003_dm_danh_muc` | `CategoryService.Create`, `Rename`, `Delete` | `CategoryService_Create_DuplicateName_Throws`, `CategoryService_Delete_UsedByTransactionOrBudget_Throws` (ManagementServiceTests) | Giao diện: "đổi tên hạng mục" |
| F1.2.3 | Thêm tài sản đầu tư | `frm006_nv_dau_tu` | `PortfolioService.AddAsset`, `AssetFactory.Create` | `AddAsset_DuplicateSymbol_Throws` (PortfolioServiceTests), `AssetFactory_CreatesClassMatchingKind` (InvestmentTests) | |
| F1.2.4 | Cập nhật giá tài sản | `frm006_nv_dau_tu` | `PortfolioService.UpdatePrice` | `UpdatePrice_ChangesMarketValue` (PortfolioServiceTests) | Giao diện: "đầu tư: cập nhật giá" |

## F1.3. Quản lý thu chi

| Mã | Chức năng | Trang | Phương thức xử lý | Unit test | Tích hợp / giao diện |
|---|---|---|---|---|---|
| F1.3.1 | Ghi khoản thu, khoản chi | `frm004_nv_giao_dich` | `TransactionService.AddIncome`, `AddExpense` | `AddExpense_UpdatesBalanceAndStoresTransaction`, `AddExpense_WhenInsufficient_ThrowsAndStoresNothing`, `AddExpense_DatedTomorrow_ThrowsAndStoresNothing` (TransactionServiceTests) | Tích hợp: `Expense_ThroughService_IsSavedWithNewBalance`, `SqlInjectionText_IsStoredAsPlainText`. Giao diện: "báo lỗi từng ô, tiếng Việt", "ghi chi thành công", "chặn chi quá số dư" |
| F1.3.2 | Chuyển khoản | `frm004_nv_giao_dich` | `TransactionService.AddTransfer` | `AddTransfer_MovesMoneyBetweenAccounts` (TransactionServiceTests), `Transfer_Apply_WhenSourceInsufficient_ChangesNeitherAccount` (TransactionTests) | Giao diện: "chuyển khoản ẩn ô hạng mục", "chuyển cùng tài khoản bị chặn" |
| F1.3.3 | Xoá giao dịch | `frm004_nv_giao_dich` | `TransactionService.Delete` | `Delete_RevertsBalanceAndRemovesTransaction` (TransactionServiceTests), `DeletingIncomeWhoseMoneyWasAlreadySpent_IsRejectedAndKeepsEverything` (BusinessEdgeCaseTests) | Tích hợp: `ErrorInsideUnitOfWork_RollsBackEveryWrite`. Giao diện: "xoá xong vẫn ở trang 2" |
| F1.3.4 | Tìm kiếm, lọc giao dịch | `frm004_nv_giao_dich` | `TransactionService.Search`, `TransactionFilter` | `CombinedCriteria_MustAllMatch`, `Keyword_AlsoMatchesCategoryName`, `FromAfterTo_IsRejected` (TransactionSearchTests) | Giao diện: "lọc từ khoá 'chợ'", "phân trang trang 2" |
| F1.3.5 | Lập, sửa, xoá ngân sách tháng | `frm005_nv_ngan_sach` | `BudgetService.Create`, `ChangeLimit`, `Delete` | `BudgetService_Create_DuplicateForSameMonth_Throws`, `BudgetService_ChangeLimitAndDelete` (ManagementServiceTests), `Evaluate_ReturnsStatusByAmountSpent` (BudgetTests) | Giao diện: "ngân sách: lập mới", "ngân sách: đổi hạn mức → vượt (4,5tr/4tr)", "ngân sách: xoá" |
| F1.3.6 | Cảnh báo vượt ngân sách | `frm004_nv_giao_dich`, `frm005_nv_ngan_sach` | `BudgetMonitor.CheckAfter` (mẫu Observer) | `ExpenseReachingThreshold_SendsWarning`, `ExpenseBeyondLimit_SendsExceeded`, `EveryObserverIsNotified` (BudgetMonitorTests) | Giao diện: "cảnh báo ngân sách" |
| F1.3.7 | Lập, xoá hóa đơn định kỳ | `frm009_nv_hoa_don` | `BillService.Create`, `Delete` | `InvalidBill_IsRejected` (BillStateTests), `Delete_PaidBill_IsRejected` (BillServiceTests) | Giao diện: "hóa đơn: thêm thiếu dữ liệu báo lỗi", "hóa đơn: thêm mới" |
| F1.3.8 | Thanh toán hóa đơn | `frm009_nv_hoa_don` | `BillService.Pay`, `BillState` (mẫu State) | `Pay_RecordsExpense_UpdatesBalance_MarksPaid_AndCreatesNextPeriod`, `Pay_Twice_SecondTimeIsRejected_AndMoneyIsTakenOnce`, `Pay_DatabaseFailsMidway_NothingIsSaved` (BillServiceTests) | Giao diện: "hóa đơn: trả hóa đơn quá hạn", "hóa đơn: bớt một hóa đơn quá hạn, chuông giảm 1" |
| F1.3.9 | Hủy hóa đơn | `frm009_nv_hoa_don` | `BillService.Cancel` | `Pending_Cancel_BecomesCancelled`, `Paid_Cancel_IsRejected` (BillStateTests) | Giao diện: "hóa đơn: hủy" |

## F1.4. Quản lý đầu tư

| Mã | Chức năng | Trang | Phương thức xử lý | Unit test | Tích hợp / giao diện |
|---|---|---|---|---|---|
| F1.4.1 | Mua tài sản theo lô | `frm006_nv_dau_tu` | `PortfolioService.Buy`, `Holding.Buy` | `Buy_DeductsMoneyAddsLotAndRecordsTrade`, `Buy_WhenAccountCannotAfford_ChangesNothing` (PortfolioServiceTests), `Stock_RejectsFractionalQuantity_ButGoldAndFundAllowIt` (InvestmentTests) | |
| F1.4.2 | Bán một phần tài sản | `frm006_nv_dau_tu` | `PortfolioService.Sell`, `Holding.Sell` | `Sell_AddsMoneyAndRecordsRealizedProfit_WithDefaultAverageCost`, `Sell_MoreThanHeld_ChangesNothing` (PortfolioServiceTests) | Giao diện: "đầu tư: bán theo FIFO ghi lãi", "đầu tư: bán quá số lượng bị chặn" |
| F1.4.3 | Chọn cách tính giá vốn | `frm006_nv_dau_tu` | `PortfolioService.UseStrategy` (mẫu Strategy) | `Sell_WithAverageCost_UsesAveragePriceForCost`, `Sell_WithFifo_UsesOldestLotsFirst` (InvestmentTests), `UseStrategy_ChangesHowNextSaleIsCosted` (PortfolioServiceTests) | Giao diện: "đầu tư: đổi sang FIFO (nhớ bằng cookie)" |
| F1.4.4 | Xem lịch sử lệnh | `frm006_nv_dau_tu` | `PortfolioService.GetTrades` | `Buy_DeductsMoneyAddsLotAndRecordsTrade` (PortfolioServiceTests) | |

## F1.5. Báo cáo thống kê

| Mã | Chức năng | Trang | Phương thức xử lý | Unit test | Tích hợp / giao diện |
|---|---|---|---|---|---|
| F1.5.1 | Xem tổng quan tài chính | `frm001_tong_quan` | `ReportService.GetNetWorth`, `GetMonthlySummary`; `BudgetService.GetSummaries` | `GetNetWorth_AddsCashAndInvestmentsAtMarketValue` (ReportServiceTests), `BudgetService_GetSummaries_ReportsSpentRemainingAndStatus` (ManagementServiceTests) | Giao diện: "vào tổng quan", "đổi tháng 10" |
| F1.5.2 | Lập báo cáo thu chi tháng | `frm008_bc_bao_cao` | `ReportService.GetMonthlySummary` | `GetMonthlySummary_TotalsIncomeAndExpenseOfThatMonthOnly`, `GetMonthlySummary_EmptyMonth_ReturnsZeros` (ReportServiceTests) | |
| F1.5.3 | Lập báo cáo tài sản ròng | `frm008_bc_bao_cao` | `ReportService.GetNetWorth` | `GetNetWorth_AddsCashAndInvestmentsAtMarketValue` (ReportServiceTests) | |
| F1.5.4 | Xem lãi/lỗ đầu tư | `frm006_nv_dau_tu`, `frm008_bc_bao_cao` | `PortfolioService.GetPortfolio` | `Portfolio_SumsHoldingsAndComputesAllocation`, `Sell_AtLowerPrice_ReturnsLoss` (InvestmentTests) | |
| F1.5.5 | Dự báo số dư 30 ngày | `frm008_bc_bao_cao` | `PlanningService.ForecastBalance` | `Forecast_SubtractsUnpaidBillsInOrder_OverdueCountsAsToday_LaterBillsIgnored`, `Forecast_AccountCannotCoverBill_IsFlaggedEvenIfTotalIsPositive` (PlanningServiceTests) | Giao diện: "dự báo: cảnh báo ví MoMo thiếu tiền" |
| F1.5.6 | Đánh giá quỹ khẩn cấp | `frm008_bc_bao_cao` | `PlanningService.EvaluateEmergencyFund` | `EmergencyFund_UsesLastThreeFullMonths_AndRatesByMonthsCovered`, `EmergencyFund_CreditCardDebtIsNotLiquidMoney` (PlanningServiceTests) | Giao diện: "báo cáo: có dự báo và quỹ khẩn cấp" |
| F1.5.7 | Xuất báo cáo Excel | `frm004_nv_giao_dich`, `frm008_bc_bao_cao` | `ExcelExport`, `XlsxWriter` (tầng Web, thư mục `Common`) | (chưa có unit test: phần ghi tệp nằm ở tầng Web, project test không tham chiếu tầng này) | Giao diện: "thu chi: xuất Excel theo bộ lọc", "báo cáo: tải Excel" |

## Yêu cầu phi chức năng

| Yêu cầu | Cách đáp ứng | Test |
|---|---|---|
| Dữ liệu không dở dang khi lỗi giữa chừng | Unit of Work: giao dịch CSDL bọc các thao tác nhiều bảng | `AddExpense_WhenSavingFails_ReportsErrorAndSendsNoBudgetAlert`, `Pay_DatabaseFailsMidway_NothingIsSaved`; tích hợp `ErrorInsideUnitOfWork_RollsBackEveryWrite` |
| Chống SQL injection | Mọi câu lệnh truyền dữ liệu qua tham số | Tích hợp `SqlInjectionText_IsStoredAsPlainText` |
| Ràng buộc dữ liệu ở cả CSDL | CHECK, khoá ngoại, UNIQUE trong `Database/01_schema.sql` | Tích hợp `CheckConstraint_BlocksNegativeBalance_EvenWhenDomainIsBypassed`, `ForeignKey_BlocksDeletingAccountThatStillHasTransactions` |
| Máy mới chạy là dùng được | Tự tạo CSDL, bảng và dữ liệu mẫu lần đầu; chạy lại không nạp trùng | Tích hợp `FirstStart_CreatesTenTables_AndLoadsSampleDataOnce` |
| Mật khẩu không lưu dạng gốc | PBKDF2-SHA256 có muối | `Hash_NeverContainsThePassword_AndDiffersEachTime` (AuthTests) |
| Tiền tính chính xác | Kiểu `decimal` | `MoneyUsesDecimal_SoSmallAmountsAddUpExactly` (BusinessEdgeCaseTests) |
