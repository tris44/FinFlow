# Bảng ca kiểm thử chính

Toàn bộ 316 unit test (không cần CSDL) và 10 test tích hợp (chạy trên SQL Server LocalDB) nằm trong `tests/PersonalFinance.Tests`, chạy bằng `dotnet test`.
84 bước bấm thử giao diện tự động (Playwright cho .NET) nằm trong `tests/PersonalFinance.UiTests`.
Mỗi chức năng được lần theo đến test nào: xem [`MA-TRAN-TRUY-VET.md`](MA-TRAN-TRUY-VET.md).
Bảng dưới chọn ra các ca tiêu biểu cho những phương thức xử lý chính, dùng làm minh chứng cho tiêu chí 18.

| # | Phương thức được kiểm | Tình huống | Kết quả mong đợi | Tên test (file) |
|---|---|---|---|---|
| 1 | `Account.Withdraw` | Rút nhiều hơn số dư | Ném `DomainException`, số dư giữ nguyên | `Withdraw_MoreThanBalance_ThrowsAndKeepsBalance` (AccountTests) |
| 2 | `CreditAccount.AvailableToSpend` | Thẻ hạn mức 10 triệu, chi 4 triệu | Số dư −4 triệu, còn được chi 6 triệu | `CreditAccount_WithdrawWithinLimit_BalanceGoesNegative` (AccountTests) |
| 3 | `Account.Withdraw` qua kiểu cha | Cùng lời gọi trên 3 loại tài khoản | Mỗi loại áp đúng quy tắc của mình | `AnyAccountKind_UsedThroughBaseType_ObeysItsOwnSpendingRule` (AccountTests) |
| 4 | `TransferTransaction.Apply` | Tài khoản nguồn không đủ tiền | Cả hai tài khoản không đổi | `Transfer_Apply_WhenSourceInsufficient_ChangesNeitherAccount` (TransactionTests) |
| 5 | `TransactionService.AddExpense` + `IClock` | Ngày hôm nay / ngày mai (đồng hồ giả cố định 20/11/2026) | Hôm nay được ghi; ngày mai ném `DomainException`, không lưu gì | `AddExpense_DatedToday_IsAllowed`, `AddExpense_DatedTomorrow_ThrowsAndStoresNothing` (TransactionServiceTests) |
| 6 | `Budget.Evaluate` | Chi 79,9% / 80% / 100% / hơn 100% hạn mức | Ok / Warning / Warning / Exceeded | `Evaluate_ReturnsStatusByAmountSpent` (BudgetTests) |
| 7 | `Budget.CalculateSpent` | Lẫn khoản chi khác tháng, khác danh mục, khoản thu | Chỉ cộng khoản chi đúng danh mục và đúng tháng | `CalculateSpent_CountsOnlyExpensesOfSameCategoryAndMonth` (BudgetTests) |
| 8 | `TransactionService.AddExpense` | Chi quá số dư | Ném lỗi, không lưu giao dịch nào | `AddExpense_WhenInsufficient_ThrowsAndStoresNothing` (TransactionServiceTests) |
| 9 | `TransactionService.Delete` | Xoá chuyển khoản | Số dư hai tài khoản trở về như cũ | `Delete_RevertsBalanceAndRemovesTransaction` (TransactionServiceTests) |
| 10 | `BudgetMonitor.CheckAfter` | Khoản chi đưa ngân sách lên 80% | Mọi observer nhận cảnh báo Warning | `ExpenseReachingThreshold_SendsWarning`, `EveryObserverIsNotified` (BudgetMonitorTests) |
| 11 | `Holding.Sell` + `AverageCostStrategy` | Mua 100 giá 10.000 và 100 giá 20.000, bán 50 giá 30.000 | Lãi 750.000 | `Sell_WithAverageCost_UsesAveragePriceForCost` (InvestmentTests) |
| 12 | `Holding.Sell` + `FifoCostStrategy` | Cùng dữ liệu như ca 11 | Lãi 1.000.000 | `Sell_WithFifo_UsesOldestLotsFirst` (InvestmentTests) |
| 13 | `Holding.Sell` | Bán nhiều hơn số đang nắm giữ | Ném lỗi, các lô giữ nguyên | `Sell_MoreThanHeld_ThrowsAndKeepsLots` (InvestmentTests) |
| 14 | `Stock.EnsureValidQuantity` | Mua 1,5 cổ phiếu; mua 1,5 chỉ vàng | Cổ phiếu bị từ chối, vàng được chấp nhận | `Stock_RejectsFractionalQuantity_ButGoldAndFundAllowIt` (InvestmentTests) |
| 15 | `PortfolioService.Buy` | Tài khoản không đủ tiền | Không trừ tiền, không thêm lô, không ghi lệnh | `Buy_WhenAccountCannotAfford_ChangesNothing` (PortfolioServiceTests) |
| 16 | `PortfolioService.UseStrategy` | Đổi sang FIFO rồi bán | Lãi tính theo FIFO | `UseStrategy_ChangesHowNextSaleIsCosted` (PortfolioServiceTests) |
| 17 | `ReportService.GetNetWorth` | Có tiền, nợ thẻ và cổ phiếu | Tài sản ròng = tiền + giá trị thị trường | `GetNetWorth_AddsCashAndInvestmentsAtMarketValue` (ReportServiceTests) |
| 18 | `TransactionService` + `IUnitOfWork` | CSDL hỏng đúng lúc lưu (Unit of Work giả ném lỗi) | Báo `RepositoryException`, không ghi gì, không phát cảnh báo ngân sách | `AddExpense_WhenSavingFails_ReportsErrorAndSendsNoBudgetAlert` (TransactionServiceTests) |
| 19 | `IRepository<T>` | 7 ca hợp đồng chung cho mọi loại kho (chạy trên kho bộ nhớ) | Kho giữ đúng hợp đồng thêm/sửa/xoá/tìm | `RepositoryContractTests` |
| 20 | `AccountFactory.Create` | Tạo theo từng loại, thiếu tên ngân hàng | Đúng lớp con; thiếu dữ liệu thì ném lỗi | `AccountFactory_CreatesClassMatchingKind` (FactoryTests) |
| 21 | Mọi phương thức ghi của 6 Service | Vai trò Khách gọi thẳng Service (bỏ qua giao diện), 17 thao tác ghi | Mỗi thao tác ném `PermissionDeniedException`, dữ liệu không đổi | `Viewer_CallingAnyWriteOperation_IsDenied`, `Viewer_DeniedWrite_ChangesNothing` (PermissionTests) |
| 22 | `UserSession.Require` | Chưa đăng nhập mà ghi dữ liệu | Bị chặn, báo cần đăng nhập | `NobodySignedIn_WriteIsDenied` (PermissionTests) |
| 23 | `AuthService.Login` | Sai mật khẩu và sai tên đăng nhập | Cùng một thông báo (không lộ tên tồn tại), không đăng nhập | `Login_WrongPasswordAndUnknownUser_GiveTheSameMessage` (AuthTests) |
| 24 | `Pbkdf2PasswordHasher` | Băm cùng mật khẩu hai lần; mã băm hỏng định dạng | Hai mã khác nhau (muối), không chứa mật khẩu gốc; mã hỏng trả về false thay vì lỗi | `Hash_NeverContainsThePassword_AndDiffersEachTime`, `Verify_MalformedStoredHash_ReturnsFalseInsteadOfCrashing` (AuthTests) |
| 25 | `BillService.Pay` | Trả hóa đơn 300.000 từ tài khoản 1.000.000 | Khoản chi 300.000, số dư 700.000, hóa đơn Đã thanh toán, có hóa đơn kỳ sau hạn +1 tháng | `Pay_RecordsExpense_UpdatesBalance_MarksPaid_AndCreatesNextPeriod` (BillServiceTests) |
| 26 | `BillService.Pay` | Trả hóa đơn lớn hơn số dư | Bị từ chối; số dư, trạng thái, số hóa đơn giữ nguyên | `Pay_NotEnoughMoney_ChangesNothing` (BillServiceTests) |
| 27 | `BillService.Pay` | Trả một hóa đơn hai lần | Lần 2 bị từ chối, tiền chỉ bị trừ một lần | `Pay_Twice_SecondTimeIsRejected_AndMoneyIsTakenOnce` (BillServiceTests) |
| 28 | `BillService.Pay` | CSDL hỏng khi lưu | Không có khoản chi, không có kỳ sau | `Pay_DatabaseFailsMidway_NothingIsSaved` (BillServiceTests) |
| 29 | `BillService.GetAll` | Hóa đơn quá hạn 3 ngày | Tự chuyển Quá hạn, đứng đầu danh sách | `GetAll_MarksPastDueBillsAsOverdue_AndListsThemFirst` (BillServiceTests) |
| 30 | `TransactionService.Delete` | Xoá khoản chi sinh từ thanh toán hóa đơn | Bị từ chối, số dư giữ nguyên | `DeletePaymentTransaction_IsRejected_SoBillStaysConsistent` (BillServiceTests) |
| 31 | `AuditingRepository.Add` | Thêm tài khoản qua kho đã bọc | Kho thật có tài khoản; đúng 1 dòng nhật ký: người dùng, thời điểm, loại, mô tả | `Add_SavesToInnerRepository_AndWritesOneEntry` (AuditingRepositoryTests) |
| 32 | `AuditingRepository.Remove` | Xoá tài khoản | Mô tả lấy trước khi xoá, nên vẫn có tên tài khoản | `Remove_DescribesItemBeforeItIsGone` |
| 33 | `AuditingRepository` | Kho bên trong ném lỗi | Không có dòng nhật ký "ảo" | `InnerRepositoryFails_NoEntryIsWritten` |
| 34 | `TransactionService` + kho đã bọc | Ghi khoản chi | Service chạy y như cũ; nhật ký có "Thêm giao dịch" và "Sửa tài khoản" | `ServiceUsingDecoratedRepositories_WorksUnchanged_AndEveryWriteIsLogged` |
| 35 | `AuditService.GetRecent` | Khách xem nhật ký | `PermissionDeniedException` | `AuditService_ViewerIsDenied_OwnerSeesNewestFirst` |
| 36 | `User.Has` | Từng vai trò với từng quyền | Chủ sổ có cả 4 quyền; thành viên xem và ghi; người xem chỉ xem | `PermissionMatrix_ThreeRoles` (MemberTests) |
| 37 | `MemberService.Add` | Chủ sổ thêm thành viên; mật khẩu yếu; tên trùng | Người mới đăng nhập được và có dòng nhật ký; mật khẩu yếu, tên trùng bị từ chối | `Owner_AddsMember_WhoCanThenLogIn_AndIsLogged`, `Add_WeakPassword_IsRejected`, `Add_DuplicateUsername_IsRejected` (MemberTests) |
| 38 | `MemberService.ChangeRole`, `Remove` | Tự hạ vai trò hoặc tự xoá mình; hạ chủ sổ cuối cùng | Bị từ chối; hộ luôn còn ít nhất một chủ sổ | `Owner_CannotChangeOwnRole_OrRemoveSelf`, `Household_AlwaysKeepsAnOwner_OwnersCanHandOverToEachOther` (MemberTests) |
| 39 | `MemberService` | Thành viên hoặc người xem gọi thẳng Service quản lý thành viên | `PermissionDeniedException` | `Member_And_Viewer_CannotManageMembers` (MemberTests) |
| 40 | `AuthService.ChangePassword` | Sai mật khẩu hiện tại; đúng mật khẩu hiện tại | Lần đầu bị từ chối; lần sau đổi được, mật khẩu cũ hết tác dụng | `ChangePassword_RequiresCurrentPassword_AndANewOne` (MemberTests) |
| 41 | `TransactionService.AdjustBalance` | Số dư thực tế cao hơn / thấp hơn / bằng số dư trong sổ | Ghi Điều chỉnh tăng / giảm đúng phần chênh lệch; bằng nhau thì báo lỗi, không ghi gì | `ActualHigher_RecordsAdjustUp_ForTheDifference`, `ActualLower_RecordsAdjustDown`, `SameBalance_IsRejected_AndNothingStored` (BalanceAdjustmentTests) |
| 42 | `ReportService.GetMonthlySummary` | Tháng có một lần điều chỉnh số dư | Không tính vào thu, không tính vào chi | `Adjustment_IsNotCountedAsIncomeOrExpense_InMonthlyReport` (BalanceAdjustmentTests) |
| 43 | `SavingsGoal.MonthlyNeeded` | Còn thiếu 12 triệu, còn 4 tháng tính cả tháng này | Mỗi tháng 3 triệu; không có hạn hoặc đã đủ thì không tính | `MonthlyNeeded_SplitsRemainingOverMonthsLeft_IncludingThisMonth`, `MonthlyNeeded_IsNull_WithoutDeadline_OrWhenReached` (SavingsGoalTests) |
| 44 | `SavingsGoal.Withdraw`, `StatusOn` | Rút nhiều hơn số đã góp; quá hạn mà chưa đủ | Bị từ chối, số tiền giữ nguyên; trạng thái Quá hạn | `Withdraw_MoreThanSaved_IsRejected_AndKeepsAmount`, `PastDeadline_NotReached_IsOverdue` (SavingsGoalTests) |
| 45 | `GoalService` | Hạn đã qua, tên trùng; người xem sửa mục tiêu | Bị từ chối; người xem nhận `PermissionDeniedException` | `GoalService_PastDeadline_And_DuplicateName_AreRejected`, `GoalService_Viewer_CannotChangeGoals` (SavingsGoalTests) |
| 46 | `RegistrationService.Register` | Người mới đăng ký | Có sổ riêng: đúng 1 người dùng là chủ sổ, 9 hạng mục mặc định, chưa có tài khoản hay giao dịch; danh bạ ghi tên vào đúng sổ | `Register_CreatesOwnLedger_WithOwnerAndDefaultCategoriesOnly` (RegistrationTests) |
| 47 | `InMemoryLedgerCatalog.Open` | Hai người đăng ký; người A thêm tài khoản | Sổ B và sổ gốc không thấy tài khoản, không thấy người dùng của A | `Ledgers_AreIsolated_DataOfOneLedgerNeverVisibleInAnother` (RegistrationTests) |
| 48 | `RegistrationService.Register` | Tên đã có ở sổ khác (`owner`, `OWNER`); đăng ký trùng tên hai lần | Bị từ chối, không tạo sổ | `Register_UsernameTakenAnywhere_Rejected`, `Register_SameNameTwice_SecondRejected` (RegistrationTests) |
| 49 | `RegistrationService.Register` | Chưa đồng ý điều khoản; thiếu tên; mật khẩu ngắn, thiếu chữ số, nhập lại không khớp; tên đăng nhập có dấu cách | Bị từ chối đúng lý do, không giữ chỗ tên, không tạo sổ | `Register_InvalidInput_RejectedAndNothingCreated` (RegistrationTests) |
| 50 | `RegistrationService.Register` | Tạo CSDL hỏng giữa chừng; bản chạy thử đã đủ số sổ | Báo lỗi, trả lại tên đăng nhập, không còn sổ dở dang | `Register_ProvisioningFails_UsernameReleased`, `Catalog_CapacityReached_RegistrationFailsCleanly` (RegistrationTests) |
| 51 | `LedgerLoginService.Login` | Người mới và chủ sổ gốc đăng nhập; sai mật khẩu; tên không tồn tại | Mỗi người vào đúng sổ của mình; hai trường hợp sai cùng một câu báo lỗi | `Login_FindsTheRightLedger`, `Login_WrongPasswordOrUnknownUser_SameMessage` (RegistrationTests) |
| 52 | `MemberService.Add`, `Remove` (có danh bạ) | Chủ sổ mới thêm người; thêm tên đã có ở sổ khác; xoá người | Tên mới vào danh bạ; tên trùng bị từ chối; xoá thì tên ra khỏi danh bạ | `Members_AreRegisteredInDirectory_AndNamesAreUniqueAcrossLedgers` (RegistrationTests) |
| 53 | `CategoryRule.Normalize`, `Matches` | "Ăn  trưa Đà Lạt", "GRAB", "gráb", "GOJEK" | Bỏ dấu, chữ thường, gộp khoảng trắng; khớp không phân biệt hoa thường và dấu | `Normalize_RemovesVietnameseMarks_LowercasesAndCollapsesSpaces`, `Matches_IgnoresCaseAndDiacritics` (CategoryRuleTests) |
| 54 | `CategoryRuleService.Suggest` | Có "grab" → Đi lại và "grab food" → Ăn uống; quy tắc "lương" (khoản thu) | "GRAB FOOD COM TAM" → Ăn uống, "GRAB CAR" → Đi lại; quy tắc thu không áp cho khoản chi | `Suggest_LongestKeywordWins`, `Suggest_OnlyRulesOfTheSameKind` (CategoryRuleTests) |
| 55 | `CategoryRuleService.Create`, `Update` | Thêm "GRÁB" khi đã có "Grab"; người xem thêm quy tắc; xoá hạng mục có quy tắc | Trùng bị từ chối; người xem bị chặn nhưng vẫn được gợi ý; quy tắc của hạng mục đã xoá hết hiệu lực | `Create_SameKeywordIgnoringMarksAndCase_Rejected`, `Viewer_CannotChangeRules_ButCanUseSuggestions`, `RulesOfDeletedCategory_NoLongerApply` (CategoryRuleTests) |
| 56 | `StatementParser.Parse` | Sao kê có dòng thông tin ở trên; cột Ghi nợ/Ghi có với dấu chấm phẩy và giờ; ô có dấu phẩy, ngoặc kép | Tự tìm dòng tiêu đề; đọc đúng ngày, số tiền, chiều tiền, nội dung | `SignedAmountColumn_WithAccountInfoAboveHeader`, `DebitCreditColumns_SemicolonDelimiter_DateWithTime`, `QuotedFields_WithDelimitersAndQuotes` (StatementParserTests) |
| 57 | `StatementParser.TryParseAmount` | "1.250.000", "1,250,000", "(45.000)", "1.250.000 đ", "1.234,56", "abc" | Đọc đúng kiểu Việt Nam và quốc tế; chữ thì trả về false | `TryParseAmount_VietnameseAndInternationalFormats`, `TryParseAmount_Garbage_False` (StatementParserTests) |
| 58 | `StatementParser.Parse` | Dòng hỏng ngày/số tiền; file không có tiêu đề; file không phải UTF-8; hơn 500 dòng | Dòng hỏng bị bỏ qua kèm lý do; ba trường hợp còn lại báo lỗi dễ hiểu | `BadRows_AreSkippedWithReason_OthersKept`, `NoHeader_ExplainsWhichColumnsAreNeeded`, `NotUtf8_ToldHowToSaveAsCsvUtf8`, `MoreThanMaxLines_Rejected` (StatementParserTests) |
| 59 | `StatementImportService.Preview` | Sao kê 3 dòng; xem trước lại sau khi đã nhập | Gợi ý hạng mục theo quy tắc, không ghi gì; lần sau mọi dòng bị đánh dấu có thể đã ghi | `Preview_SuggestsCategoriesByRule_InDateOrder`, `Preview_AfterImport_FlagsLikelyDuplicates` (StatementImportTests) |
| 60 | `StatementImportService.Import` | Nhập 3 dòng; ví 0 đồng có khoản chi trước khoản thu | Số dư cập nhật như ghi tay; khoản thu được ghi trước nên không bị chặn giữa chừng | `Import_RecordsEachLine_AndUpdatesBalance`, `Import_IncomesFirst_SoBalanceNeverDipsBelowZeroMidway` (StatementImportTests) |
| 61 | `StatementImportService.Import` | Tổng chi lớn hơn số được chi; ngày tương lai; hạng mục sai loại; người xem | Bị từ chối trước khi ghi, không dòng nào được ghi | `Import_TotalExpenseTooLarge_RejectedAndNothingRecorded`, `Import_FutureDate_Rejected`, `Import_WrongCategoryKind_Rejected`, `Viewer_CannotPreviewOrImport` (StatementImportTests) |
| 62 | `ReportService.GetDailyTotals` | Tháng có thu, chi, chuyển khoản; tháng 2 năm thường và năm nhuận | Đủ mọi ngày; cộng lại khớp báo cáo tháng; chuyển khoản không tính | `GetDailyTotals_EveryDayOfMonth_SumsMatchMonthlySummary`, `GetDailyTotals_February_HasRightNumberOfDays` (DailyTotalsTests) |

## Bảng chuyển trạng thái hóa đơn (mẫu State)

| Trạng thái hiện tại | Thanh toán | Hủy | Qua ngày đến hạn | Test |
|---|---|---|---|---|
| Chờ thanh toán | → Đã thanh toán | → Đã hủy | → Quá hạn (đúng ngày hạn vẫn là Chờ) | `Pending_DayAfterDueDate_BecomesOverdue`, `Pending_OnDueDate_StaysPending`, `Pending_Cancel_BecomesCancelled` |
| Quá hạn | → Đã thanh toán (trả muộn) | → Đã hủy | giữ nguyên | `Overdue_CanStillBePaid` |
| Đã thanh toán | **bị từ chối** | **bị từ chối** | giữ nguyên | `Paid_PayAgain_IsRejected`, `Paid_Cancel_IsRejected`, `FinalStates_NeverBecomeOverdue` |
| Đã hủy | **bị từ chối** | **bị từ chối** | giữ nguyên | `Cancelled_Pay_IsRejected_AndNothingChanges` |

Kỳ sau: hằng tháng +1, hằng quý +3, hằng năm +12 tháng; 31/01 + 1 tháng = 28/02 (`CreateNext_MovesDueDateByFrequency_AndStartsPending`, `CreateNext_EndOfMonth_ClampsToShorterMonth`).

## Trường hợp biên

| # | Tình huống | Kết quả mong đợi | Tên test (file) |
|---|---|---|---|
| B1 | Script SQL có dòng `GO`, khối chỉ chứa chú thích | Tách đúng thành các khối lệnh | `SplitBatches_SplitsOnGoLines_AndSkipsCommentOnlyBlocks` (DatabaseScriptTests) |
| B2 | Script đi kèm solution | Đủ 12 bảng, dữ liệu mẫu ≥ 60 bản ghi, hóa đơn mẫu đủ 4 trạng thái, 3 người dùng đủ 3 vai trò, có phần nâng cấp CSDL cũ | `SchemaAndSeedScripts_ShipWithTheSolution` (DatabaseScriptTests) |
| B12 | Script danh bạ đăng nhập và quy tắc mẫu | Tên đăng nhập là khoá chính; chạy lại không chèn trùng; xoá hạng mục thì quy tắc xoá theo | `LedgerDirectoryAndRuleScripts_AreRerunnable` (DatabaseScriptTests) |
| B3 | Mua tài sản khi CSDL hỏng lúc lưu | Báo `RepositoryException`, không ghi lệnh | `Buy_WhenSavingFails_ReportsError` (PortfolioServiceTests) |
| B6 | Cộng 0,1 và 0,2 | Đúng bằng 0,3 nhờ kiểu `decimal` | `MoneyUsesDecimal_SoSmallAmountsAddUpExactly` (BusinessEdgeCaseTests) |
| B7 | Xoá khoản thu khi tiền đã bị tiêu | Bị từ chối, dữ liệu giữ nguyên | `DeletingIncomeWhoseMoneyWasAlreadySpent_IsRejectedAndKeepsEverything` (BusinessEdgeCaseTests) |
| B8 | Chi đúng bằng hạn mức thẻ, rồi chi thêm 1 đồng | Lần đầu được, lần sau bị từ chối | `SpendingExactlyTheCreditLimit_IsAllowed_OneMoreIsNot` (BusinessEdgeCaseTests) |
| B9 | Giá bình quân là số thập phân vô hạn | Số lượng còn lại vẫn chính xác | `AverageCostWithNonTerminatingDecimal_KeepsQuantityExact` (BusinessEdgeCaseTests) |
| B10 | Tên chỉ gồm dấu cách | Bị từ chối ở mọi nơi | `NamesWithOnlySpaces_AreRejectedEverywhere` (BusinessEdgeCaseTests) |
| B11 | Mã không tồn tại | Báo lỗi nghiệp vụ, không sập | `UnknownIds_AreRejectedWithBusinessError_NotCrash` (BusinessEdgeCaseTests) |

## Ma trận phân quyền

| Quyền | Chủ sổ (`owner`) | Thành viên (`thanhvien`) | Người xem (`khach`) |
|---|---|---|---|
| Xem dữ liệu, báo cáo | Có | Có | Có |
| Thêm, sửa, xoá dữ liệu | Có | Có | Không |
| Xem nhật ký thao tác | Có | Không | Không |
| Quản lý thành viên | Có | Không | Không |

Mỗi ô "Không" được chặn hai lớp: giao diện ẩn nút, menu; Service gọi `UserSession.Require` và ném `PermissionDeniedException` nếu bị gọi thẳng. Ai cũng tự đổi được tên hiển thị và mật khẩu của mình.

## Ràng buộc ở tầng CSDL (Database/01_schema.sql)

Ngoài kiểm tra trong code, SQL Server cũng tự chặn dữ liệu sai bằng ràng buộc. Đây là lớp bảo vệ thứ hai:
dù có lỗi lập trình ở tầng trên, dữ liệu sai vẫn không vào được CSDL.

| Ràng buộc | Chặn điều gì |
|---|---|
| `CK_Accounts_Balance` | Số dư âm (trừ thẻ tín dụng trong hạn mức) |
| `CK_Accounts_BankName`, `CK_Accounts_CreditLimit` | Thiếu tên ngân hàng / hạn mức, hoặc có ở sai loại tài khoản |
| `CK_Transactions_Shape` | Thu/chi thiếu danh mục; chuyển khoản thiếu tài khoản đích hoặc chuyển cho chính nó |
| `CK_Transactions_Amount` | Số tiền ≤ 0 |
| `FK_Transactions_Account` | Xoá tài khoản đã có giao dịch |
| `UQ_Budgets_Category_Period` | Hai ngân sách cho cùng danh mục trong cùng tháng |
| `CK_Trades_BuyHasNoProfit` | Lệnh mua có lãi/lỗ đã thực hiện |
| `FK_Lots_Holding ... ON DELETE CASCADE` | Lô mua còn sót lại khi tài sản đã bị xoá |
| `CK_Users_PasswordHash` | Lưu mật khẩu không qua băm |
| `CK_Users_Role` | Vai trò ngoài Owner, Member, Viewer |
| `CK_Transactions_Kind`, `CK_Transactions_Shape` | Loại giao dịch lạ; điều chỉnh số dư mà lại có hạng mục hoặc tài khoản đích |
| `CK_SavingsGoals_Target`, `CK_SavingsGoals_Saved`, `UQ_SavingsGoals_Name` | Mục tiêu có số tiền cần ≤ 0, số đã góp âm, hai mục tiêu trùng tên |
| `UQ_Users_Username` | Hai người dùng trùng tên đăng nhập |
| `CK_Bills_Status`, `CK_Bills_Frequency` | Trạng thái / chu kỳ hóa đơn không thuộc danh sách cho phép |
| `CK_Bills_PaidShape` | Hóa đơn "Đã thanh toán" mà thiếu ngày trả hoặc khoản chi; hóa đơn chưa trả mà lại có ngày trả |
| `FK_Bills_PaymentTransaction` | Xoá khoản chi đang là khoản thanh toán của một hóa đơn |
| `FK_CategoryRules_Categories ... ON DELETE CASCADE` | Quy tắc phân loại trỏ tới hạng mục đã xoá |
| `PK_LedgerLogins` (07_ledger_directory.sql, CSDL gốc) | Hai người ở hai sổ khác nhau dùng cùng một tên đăng nhập, kể cả khi đăng ký cùng lúc |

## Test tích hợp trên SQL Server LocalDB

File `tests/PersonalFinance.Tests/Integration/SqlServerIntegrationTests.cs` và `SqlLedgerIntegrationTests.cs`. Mỗi test tạo một CSDL riêng tên `FinFlowTest_...`, chạy đúng các script trong `Database/` như lúc chương trình khởi động, rồi xoá CSDL khi xong. Máy không có LocalDB thì các test này báo "bỏ qua" (Skipped) thay vì báo lỗi. Chỉ chạy nhóm này: `dotnet test --filter Category=Integration`.

| # | Tình huống | Kết quả mong đợi | Tên test |
|---|---|---|---|
| I1 | Khởi động lần đầu trên CSDL trống, rồi khởi động lại | Có đủ 12 bảng; 5 tài khoản, 9 hạng mục, 38 giao dịch, 3 người dùng, 6 hóa đơn, 4 mục tiêu, 7 quy tắc; lần hai không tạo trùng | `FirstStart_CreatesTwelveTables_AndLoadsSampleDataOnce` |
| I2 | Ghi khoản chi 150.000 qua `TransactionService` | Mở kết nối mới vẫn đọc được giao dịch và số dư mới 850.000 | `Expense_ThroughService_IsSavedWithNewBalance` |
| I3 | Lỗi xảy ra giữa một Unit of Work đã chạy câu INSERT | Giao dịch CSDL bị huỷ, không còn dòng nào | `ErrorInsideUnitOfWork_RollsBackEveryWrite` |
| I4 | Gửi thẳng câu `UPDATE` đặt số dư âm, bỏ qua lớp `Account` | `CK_Accounts_Balance` chặn (lỗi 547), số dư giữ nguyên | `CheckConstraint_BlocksNegativeBalance_EvenWhenDomainIsBypassed` |
| I5 | Xoá tài khoản còn giao dịch ngay ở kho dữ liệu | `FK_Transactions_Account` chặn (lỗi 547), tài khoản còn nguyên | `ForeignKey_BlocksDeletingAccountThatStillHasTransactions` |
| I6 | Ghi chú chứa `x'); DROP TABLE dbo.Transactions; --` | Bảng vẫn còn, ghi chú lưu đúng từng ký tự | `SqlInjectionText_IsStoredAsPlainText` |
| I7 | Thêm tài khoản qua kho đã bọc `AuditingRepository` | Bảng `AuditLogs` có đúng 1 dòng: thao tác Thêm, đúng mã, người dùng `owner` | `AuditingDecorator_WritesRowsIntoAuditLogsTable` |
| I8 | Điều chỉnh số dư, góp vào mục tiêu, thêm người vai trò Thành viên, rồi đọc lại bằng kết nối mới | Qua được các ràng buộc mới; đọc lại đúng loại giao dịch, số dư, số đã góp, vai trò, tên hiển thị | `BalanceAdjustment_And_Goal_And_MemberRole_PassDatabaseConstraints` |
| I9 | Chuẩn bị danh bạ, đăng ký người mới, đăng nhập | Danh bạ có 3 người của sổ gốc; người mới có CSDL riêng chỉ chứa mình và 9 hạng mục; sổ gốc vẫn 38 giao dịch; đăng nhập vào đúng sổ; tên trùng bị từ chối; CSDL thử được xoá | `Register_CreatesSeparateDatabase_AndLoginFindsIt` (SqlLedgerIntegrationTests) |
| I10 | Xoá hạng mục có quy tắc phân loại | Quy tắc tự xoá theo nhờ ON DELETE CASCADE | `DeletingCategory_DeletesItsRules` (SqlLedgerIntegrationTests) |

## Kiểm thử giao diện tự động

`tests/PersonalFinance.UiTests` (Playwright cho .NET). Mỗi lớp tự chạy một bản web riêng với dữ liệu mẫu và ngày ghim 20/11/2026, mở Edge (Windows) hoặc Chrome (Linux), rồi bấm như người dùng. Chạy: `$env:FINFLOW_UI = "1"; dotnet test tests/PersonalFinance.UiTests`.

| Lớp | Số bước | Nội dung chính |
|---|---|---|
| `Dot1GiaoDichTests` | 18 | Đăng nhập, ghi nhớ, đổi tháng, lỗi tại ô, cảnh báo ngân sách, chi quá số dư, chuyển khoản, lọc, phân trang, xoá, tài khoản, hạng mục, người xem gửi POST giả |
| `Dot2NganSachHoaDonDauTuTests` | 23 | Ngân sách, hóa đơn (trả, hủy, thêm), dự báo thiếu tiền, đầu tư FIFO, báo cáo, xuất Excel, nhật ký, người xem bị chặn |
| `Dot3HoGiaDinhMucTieuTests` | 25 | Hộp Thêm ghi chép, điều chỉnh số dư, ẩn số dư, tùy chỉnh Tổng quan, mục tiêu tiết kiệm, thành viên 3 vai trò, đổi mật khẩu, người xem gửi POST giả |
| `Dot4DangKyQuyTacSaoKeLichTests` | 18 | Trang giới thiệu và đăng nhập gọn lại, đăng ký và sổ riêng, phần Bắt đầu, tên đăng nhập duy nhất, quy tắc phân loại, nhập sao kê CSV (xem trước, bỏ chọn, chặn trùng), lịch chi tiêu khớp Tổng quan, người xem không ghi được |
