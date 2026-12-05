# Ma trận truy vết

Mỗi chức năng lá trong sơ đồ phân cấp chức năng (BFD) được lần theo đến: trang giao diện, phương thức xử lý ở tầng Services và các test chứng minh nó chạy đúng.

- **Unit test**: `tests/PersonalFinance.Tests`, chạy bằng `dotnet test`. Tên trong bảng là tên phương thức test, kèm tên lớp test trong ngoặc.
- **Tích hợp**: `tests/PersonalFinance.Tests/Integration`, chạy trên SQL Server LocalDB thật.
- **Giao diện**: các bước bấm thử tự động (Playwright cho .NET) trong `tests/PersonalFinance.UiTests`, ghi theo tên bước.

## F1.1. Quản trị hệ thống

| Mã | Chức năng | Trang | Phương thức xử lý | Unit test | Tích hợp / giao diện |
|---|---|---|---|---|---|
| F1.1.1 | Đăng nhập | `frm000_dang_nhap` | `AuthService.Login`, `Pbkdf2PasswordHasher.Verify` | `Login_WithCorrectPassword_SignsIn`, `Login_WrongPasswordAndUnknownUser_GiveTheSameMessage`, `Hash_NeverContainsThePassword_AndDiffersEachTime` (AuthTests) | Giao diện: "sai mật khẩu báo lỗi", "ghi nhớ đăng nhập: cookie có hạn" |
| F1.1.2 | Đăng xuất | `_Layout` (nút đăng xuất) | `AuthService.Logout` | `Logout_ClearsTheSession` (AuthTests) | |
| F1.1.3 | Phân quyền 3 vai trò: chủ sổ, thành viên, người xem | mọi trang | `UserSession.Require`, `User.Has`, `Permission` | `Viewer_CallingAnyWriteOperation_IsDenied`, `Viewer_DeniedWrite_ChangesNothing`, `NobodySignedIn_WriteIsDenied` (PermissionTests), `PermissionMatrix_ThreeRoles`, `Member_And_Viewer_CannotManageMembers` (MemberTests) | Giao diện: "người xem không thấy biểu mẫu", "POST giả của người xem bị chặn", "vai trò Thành viên: ghi được, không thấy Nhật ký và Thành viên", "vai trò Thành viên: POST giả thêm chủ sổ bị chặn ở Service" |
| F1.1.4 | Xem nhật ký thao tác | `frm010_bc_nhat_ky` | `AuditingRepository<T>` (ghi), `AuditService.GetRecent` (xem) | `Add_SavesToInnerRepository_AndWritesOneEntry`, `Remove_DescribesItemBeforeItIsGone`, `AuditService_ViewerIsDenied_OwnerSeesNewestFirst` (AuditingRepositoryTests) | Tích hợp: `AuditingDecorator_WritesRowsIntoAuditLogsTable`. Giao diện: "nhật ký: chủ sổ thấy các thao tác vừa làm", "người xem: gõ thẳng /nhat-ky bị chặn ở Service" |
| F1.1.5 | Quản lý thành viên (chủ sổ) | `frm016_ht_thanh_vien` | `MemberService.Add`, `ChangeRole`, `ResetPassword`, `Remove` | `Owner_AddsMember_WhoCanThenLogIn_AndIsLogged`, `Owner_CannotChangeOwnRole_OrRemoveSelf`, `Household_AlwaysKeepsAnOwner_OwnersCanHandOverToEachOther`, `ResetPassword_OldPasswordStopsWorking`, `Remove_Member_CannotLogInAnymore` (MemberTests) | Tích hợp: `BalanceAdjustment_And_Goal_And_MemberRole_PassDatabaseConstraints`. Giao diện: "thành viên: mật khẩu yếu bị từ chối", "thành viên: thêm với vai trò Thành viên", "thành viên: đổi vai trò sang Người xem" |
| F1.1.6 | Đổi mật khẩu, tên hiển thị | `frm017_ht_ho_so` | `AuthService.ChangePassword`, `UpdateDisplayName`; `PasswordPolicy` | `ChangePassword_RequiresCurrentPassword_AndANewOne`, `Add_WeakPassword_IsRejected` (MemberTests) | Giao diện: "hồ sơ: sai mật khẩu hiện tại bị từ chối", "hồ sơ: đổi mật khẩu rồi đăng nhập bằng mật khẩu mới" |
| F1.1.7 | Đăng ký tài khoản (mỗi người một sổ riêng) | `frm018_dang_ky`, `frm001_tong_quan` (phần Bắt đầu) | `RegistrationService.Register`, `LedgerLoginService.Login`; `ILedgerDirectory`, `ILedgerProvisioner` (cài đặt: `InMemoryLedgerCatalog`, `SqlServerLedgerCatalog`) | `Register_CreatesOwnLedger_WithOwnerAndDefaultCategoriesOnly`, `Ledgers_AreIsolated_DataOfOneLedgerNeverVisibleInAnother`, `Register_UsernameTakenAnywhere_Rejected`, `Register_InvalidInput_RejectedAndNothingCreated`, `Register_ProvisioningFails_UsernameReleased`, `Login_FindsTheRightLedger`, `Members_AreRegisteredInDirectory_AndNamesAreUniqueAcrossLedgers` (RegistrationTests) | Tích hợp: `Register_CreatesSeparateDatabase_AndLoginFindsIt`. Giao diện: "đăng ký: vào Tổng quan, sổ trống hiện phần Bắt đầu 0/3", "sổ riêng: không có giao dịch của sổ mẫu", "sổ mẫu: vẫn 5 tài khoản, không thấy người dùng lananh", "thành viên: tên đã có ở sổ khác thì không thêm được" |

## F1.2. Quản lý danh mục

| Mã | Chức năng | Trang | Phương thức xử lý | Unit test | Tích hợp / giao diện |
|---|---|---|---|---|---|
| F1.2.1 | Thêm, sửa, xoá tài khoản | `frm002_dm_tai_khoan` | `AccountService.Create`, `Rename`, `Delete`; `AccountFactory.Create` | `AccountService_Create_StoresAccountOfRequestedKind`, `AccountService_Delete_AccountWithTransactions_Throws` (ManagementServiceTests), `AccountFactory_CreatesClassMatchingKind` (FactoryTests) | Tích hợp: `ForeignKey_BlocksDeletingAccountThatStillHasTransactions`, `CheckConstraint_BlocksNegativeBalance_EvenWhenDomainIsBypassed`. Giao diện: "thẻ thiếu hạn mức báo lỗi tại ô", "không xoá được tài khoản có giao dịch" |
| F1.2.2 | Thêm, sửa, xoá hạng mục thu chi | `frm003_dm_danh_muc` | `CategoryService.Create`, `Rename`, `Delete` | `CategoryService_Create_DuplicateName_Throws`, `CategoryService_Delete_UsedByTransactionOrBudget_Throws` (ManagementServiceTests) | Giao diện: "đổi tên hạng mục" |
| F1.2.3 | Thêm tài sản đầu tư | `frm006_nv_dau_tu` | `PortfolioService.AddAsset`, `AssetFactory.Create` | `AddAsset_DuplicateSymbol_Throws` (PortfolioServiceTests), `AssetFactory_CreatesClassMatchingKind` (InvestmentTests) | |
| F1.2.4 | Cập nhật giá tài sản | `frm006_nv_dau_tu` | `PortfolioService.UpdatePrice` | `UpdatePrice_ChangesMarketValue` (PortfolioServiceTests) | Giao diện: "đầu tư: cập nhật giá" |
| F1.2.5 | Quy tắc tự phân loại | `frm020_dm_quy_tac` | `CategoryRuleService.Create`, `Update`, `Delete`, `Suggest`; `CategoryRule.Matches` | `Matches_IgnoresCaseAndDiacritics`, `Suggest_LongestKeywordWins`, `Suggest_OnlyRulesOfTheSameKind`, `Create_SameKeywordIgnoringMarksAndCase_Rejected`, `Viewer_CannotChangeRules_ButCanUseSuggestions`, `RulesOfDeletedCategory_NoLongerApply` (CategoryRuleTests) | Tích hợp: `DeletingCategory_DeletesItsRules`. Giao diện: "quy tắc: 7 quy tắc mẫu; GRAB FOOD COM TAM xếp vào Ăn uống", "quy tắc: thêm bhd được, thêm BHD lần nữa bị chặn" |

## F1.3. Quản lý thu chi

| Mã | Chức năng | Trang | Phương thức xử lý | Unit test | Tích hợp / giao diện |
|---|---|---|---|---|---|
| F1.3.1 | Ghi khoản thu, khoản chi | `frm004_nv_giao_dich`, hộp Thêm ghi chép ở mọi trang | `TransactionService.AddIncome`, `AddExpense` | `AddExpense_UpdatesBalanceAndStoresTransaction`, `AddExpense_WhenInsufficient_ThrowsAndStoresNothing`, `AddExpense_DatedTomorrow_ThrowsAndStoresNothing` (TransactionServiceTests) | Tích hợp: `Expense_ThroughService_IsSavedWithNewBalance`, `SqlInjectionText_IsStoredAsPlainText`. Giao diện: "báo lỗi từng ô, tiếng Việt", "ghi chi thành công", "chặn chi quá số dư" |
| F1.3.2 | Chuyển khoản | `frm004_nv_giao_dich` | `TransactionService.AddTransfer` | `AddTransfer_MovesMoneyBetweenAccounts` (TransactionServiceTests), `Transfer_Apply_WhenSourceInsufficient_ChangesNeitherAccount` (TransactionTests) | Giao diện: "chuyển khoản ẩn ô hạng mục", "chuyển cùng tài khoản bị chặn" |
| F1.3.3 | Xoá giao dịch | `frm004_nv_giao_dich` | `TransactionService.Delete` | `Delete_RevertsBalanceAndRemovesTransaction` (TransactionServiceTests), `DeletingIncomeWhoseMoneyWasAlreadySpent_IsRejectedAndKeepsEverything` (BusinessEdgeCaseTests) | Tích hợp: `ErrorInsideUnitOfWork_RollsBackEveryWrite`. Giao diện: "xoá xong vẫn ở trang 2" |
| F1.3.4 | Tìm kiếm, lọc giao dịch | `frm004_nv_giao_dich` | `TransactionService.Search`, `TransactionFilter` | `CombinedCriteria_MustAllMatch`, `Keyword_AlsoMatchesCategoryName`, `FromAfterTo_IsRejected` (TransactionSearchTests) | Giao diện: "lọc từ khoá 'chợ'", "phân trang trang 2" |
| F1.3.5 | Lập, sửa, xoá ngân sách tháng | `frm005_nv_ngan_sach` | `BudgetService.Create`, `ChangeLimit`, `Delete` | `BudgetService_Create_DuplicateForSameMonth_Throws`, `BudgetService_ChangeLimitAndDelete` (ManagementServiceTests), `Evaluate_ReturnsStatusByAmountSpent` (BudgetTests) | Giao diện: "ngân sách: lập mới", "ngân sách: đổi hạn mức → vượt (4,5tr/4tr)", "ngân sách: xoá" |
| F1.3.6 | Cảnh báo vượt ngân sách | `frm004_nv_giao_dich`, `frm005_nv_ngan_sach` | `BudgetMonitor.CheckAfter` (mẫu Observer) | `ExpenseReachingThreshold_SendsWarning`, `ExpenseBeyondLimit_SendsExceeded`, `EveryObserverIsNotified` (BudgetMonitorTests) | Giao diện: "cảnh báo ngân sách" |
| F1.3.7 | Lập, xoá hóa đơn định kỳ | `frm009_nv_hoa_don` | `BillService.Create`, `Delete` | `InvalidBill_IsRejected` (BillStateTests), `Delete_PaidBill_IsRejected` (BillServiceTests) | Giao diện: "hóa đơn: thêm thiếu dữ liệu báo lỗi", "hóa đơn: thêm mới" |
| F1.3.8 | Thanh toán hóa đơn | `frm009_nv_hoa_don` | `BillService.Pay`, `BillState` (mẫu State) | `Pay_RecordsExpense_UpdatesBalance_MarksPaid_AndCreatesNextPeriod`, `Pay_Twice_SecondTimeIsRejected_AndMoneyIsTakenOnce`, `Pay_DatabaseFailsMidway_NothingIsSaved` (BillServiceTests) | Giao diện: "hóa đơn: trả hóa đơn quá hạn", "hóa đơn: bớt một hóa đơn quá hạn, chuông giảm 1" |
| F1.3.9 | Hủy hóa đơn | `frm009_nv_hoa_don` | `BillService.Cancel` | `Pending_Cancel_BecomesCancelled`, `Paid_Cancel_IsRejected` (BillStateTests) | Giao diện: "hóa đơn: hủy" |
| F1.3.10 | Điều chỉnh số dư | hộp Thêm ghi chép (`_QuickAdd`, xử lý ở `frm004_nv_giao_dich`) | `TransactionService.AdjustBalance`, `BalanceAdjustment` | `ActualHigher_RecordsAdjustUp_ForTheDifference`, `ActualLower_RecordsAdjustDown`, `SameBalance_IsRejected_AndNothingStored`, `Adjustment_IsNotCountedAsIncomeOrExpense_InMonthlyReport`, `DeletingAdjustment_RestoresBalance` (BalanceAdjustmentTests) | Tích hợp: `BalanceAdjustment_And_Goal_And_MemberRole_PassDatabaseConstraints`. Giao diện: "điều chỉnh số dư: ghi phần chênh lệch", "điều chỉnh số dư: số đã khớp thì báo lỗi" |
| F1.3.11 | Lập mục tiêu tiết kiệm, góp, rút | `frm015_nv_muc_tieu` | `GoalService.Create`, `Update`, `Contribute`, `Withdraw`, `Delete`; `SavingsGoal` | `MonthlyNeeded_SplitsRemainingOverMonthsLeft_IncludingThisMonth`, `Withdraw_MoreThanSaved_IsRejected_AndKeepsAmount`, `PastDeadline_NotReached_IsOverdue`, `GoalService_ContributeAndWithdraw_AreSaved`, `GoalService_Viewer_CannotChangeGoals` (SavingsGoalTests) | Giao diện: "mục tiêu: tạo mới, có số tiền cần để dành mỗi tháng", "mục tiêu: góp thêm, tiến độ 16,7%", "mục tiêu: rút quá số đã góp bị chặn" |
| F1.3.12 | Nhập sao kê từ file CSV | `frm019_nv_nhap_sao_ke` | `StatementParser.Parse`, `StatementImportService.Preview`, `Import` | `SignedAmountColumn_WithAccountInfoAboveHeader`, `DebitCreditColumns_SemicolonDelimiter_DateWithTime`, `BadRows_AreSkippedWithReason_OthersKept` (StatementParserTests), `Preview_SuggestsCategoriesByRule_InDateOrder`, `Preview_AfterImport_FlagsLikelyDuplicates`, `Import_RecordsEachLine_AndUpdatesBalance`, `Import_TotalExpenseTooLarge_RejectedAndNothingRecorded` (StatementImportTests) | Giao diện: "nhập sao kê: xem trước 7 dòng, 6 dòng có hạng mục theo quy tắc", "nhập sao kê: bỏ chọn một dòng, nhập 6 giao dịch", "nhập sao kê: nhập lại cùng file thì 6 dòng bị đánh dấu" |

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
| F1.5.1 | Xem tổng quan tài chính | `frm001_tong_quan` | `ReportService.GetNetWorth`, `GetMonthlySummary` (tháng này và tháng trước); `BudgetService.GetSummaries`; `GoalService.GetAll` | `GetNetWorth_AddsCashAndInvestmentsAtMarketValue` (ReportServiceTests), `BudgetService_GetSummaries_ReportsSpentRemainingAndStatus` (ManagementServiceTests) | Giao diện: "vào tổng quan, chào theo tên", "đổi tháng 10", "tổng quan: biểu đồ chi tiêu cộng dồn và tài khoản theo loại", "tùy chỉnh tổng quan: ẩn/hiện khối, về mặc định" |
| F1.5.2 | Lập báo cáo thu chi tháng | `frm008_bc_bao_cao` | `ReportService.GetMonthlySummary` | `GetMonthlySummary_TotalsIncomeAndExpenseOfThatMonthOnly`, `GetMonthlySummary_EmptyMonth_ReturnsZeros` (ReportServiceTests) | |
| F1.5.3 | Lập báo cáo tài sản ròng | `frm008_bc_bao_cao` | `ReportService.GetNetWorth` | `GetNetWorth_AddsCashAndInvestmentsAtMarketValue` (ReportServiceTests) | |
| F1.5.4 | Xem lãi/lỗ đầu tư | `frm006_nv_dau_tu`, `frm008_bc_bao_cao` | `PortfolioService.GetPortfolio` | `Portfolio_SumsHoldingsAndComputesAllocation`, `Sell_AtLowerPrice_ReturnsLoss` (InvestmentTests) | |
| F1.5.5 | Dự báo số dư 30 ngày | `frm008_bc_bao_cao` | `PlanningService.ForecastBalance` | `Forecast_SubtractsUnpaidBillsInOrder_OverdueCountsAsToday_LaterBillsIgnored`, `Forecast_AccountCannotCoverBill_IsFlaggedEvenIfTotalIsPositive` (PlanningServiceTests) | Giao diện: "dự báo: cảnh báo ví MoMo thiếu tiền" |
| F1.5.6 | Đánh giá quỹ khẩn cấp | `frm008_bc_bao_cao` | `PlanningService.EvaluateEmergencyFund` | `EmergencyFund_UsesLastThreeFullMonths_AndRatesByMonthsCovered`, `EmergencyFund_CreditCardDebtIsNotLiquidMoney` (PlanningServiceTests) | Giao diện: "báo cáo: có dự báo và quỹ khẩn cấp" |
| F1.5.7 | Xuất báo cáo Excel | `frm004_nv_giao_dich`, `frm008_bc_bao_cao` | `ExcelExport`, `XlsxWriter` (tầng Web, thư mục `Common`) | (chưa có unit test: phần ghi tệp nằm ở tầng Web, project test không tham chiếu tầng này) | Giao diện: "thu chi: xuất Excel theo bộ lọc", "báo cáo: tải Excel" |
| F1.5.8 | Xem lịch chi tiêu theo tháng | `frm021_bc_lich` | `ReportService.GetDailyTotals` | `GetDailyTotals_EveryDayOfMonth_SumsMatchMonthlySummary`, `GetDailyTotals_February_HasRightNumberOfDays` (DailyTotalsTests) | Giao diện: "lịch chi tiêu: 30 ô ngày, ngày 18 có BHD STAR CINEMA, tổng chi khớp Tổng quan" |

## Yêu cầu phi chức năng

| Yêu cầu | Cách đáp ứng | Test |
|---|---|---|
| Dữ liệu không dở dang khi lỗi giữa chừng | Unit of Work: giao dịch CSDL bọc các thao tác nhiều bảng | `AddExpense_WhenSavingFails_ReportsErrorAndSendsNoBudgetAlert`, `Pay_DatabaseFailsMidway_NothingIsSaved`; tích hợp `ErrorInsideUnitOfWork_RollsBackEveryWrite` |
| Chống SQL injection | Mọi câu lệnh truyền dữ liệu qua tham số | Tích hợp `SqlInjectionText_IsStoredAsPlainText` |
| Ràng buộc dữ liệu ở cả CSDL | CHECK, khoá ngoại, UNIQUE trong `Database/01_schema.sql` | Tích hợp `CheckConstraint_BlocksNegativeBalance_EvenWhenDomainIsBypassed`, `ForeignKey_BlocksDeletingAccountThatStillHasTransactions` |
| Máy mới chạy là dùng được | Tự tạo CSDL, bảng và dữ liệu mẫu lần đầu; chạy lại không nạp trùng; CSDL bản cũ tự được nâng cấp | Tích hợp `FirstStart_CreatesTwelveTables_AndLoadsSampleDataOnce` |
| Dữ liệu các sổ tách hẳn nhau | Mỗi sổ một CSDL riêng (bản chạy thử: một bộ kho riêng); mỗi lượt yêu cầu chỉ mở kho của sổ ghi trong cookie | `Ledgers_AreIsolated_DataOfOneLedgerNeverVisibleInAnother` (RegistrationTests); tích hợp `Register_CreatesSeparateDatabase_AndLoginFindsIt` |
| Nhiều người đăng ký cùng tên cùng lúc | Giữ chỗ tên trong danh bạ trước khi tạo sổ; khoá chính `PK_LedgerLogins` | `Register_SameNameTwice_SecondRejected`, `Register_ProvisioningFails_UsernameReleased` (RegistrationTests) |
| Không lộ số dư khi cho người khác xem màn hình | Nút con mắt cạnh tổng số dư làm mờ các số dư, nhớ ở trình duyệt | Giao diện: "ẩn số dư: bật, giữ sau khi tải lại, tắt được" |
| Mật khẩu không lưu dạng gốc | PBKDF2-SHA256 có muối | `Hash_NeverContainsThePassword_AndDiffersEachTime` (AuthTests) |
| Tiền tính chính xác | Kiểu `decimal` | `MoneyUsesDecimal_SoSmallAmountsAddUpExactly` (BusinessEdgeCaseTests) |
