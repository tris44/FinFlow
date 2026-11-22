# Bảng ca kiểm thử chính

Toàn bộ 159 ca kiểm thử nằm trong `tests/PersonalFinance.Tests` và chạy bằng `dotnet test`.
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
| 18 | `JsonDataStore.Open` | Lưu rồi mở lại | Đúng loại lớp, giao dịch trỏ đúng tài khoản | `Reopen_RestoresTransactionsLinkedToTheSameAccountObjects` (JsonDataStoreTests) |
| 19 | `IRepository<T>` (cả hai kho) | Cùng 7 ca cho kho bộ nhớ và kho JSON | Hai kho cho kết quả giống nhau | `RepositoryContractTests` |
| 20 | `AccountFactory.Create` | Tạo theo từng loại, thiếu tên ngân hàng | Đúng lớp con; thiếu dữ liệu thì ném lỗi | `AccountFactory_CreatesClassMatchingKind` (FactoryTests) |

## Trường hợp biên

| # | Tình huống | Kết quả mong đợi | Tên test (file) |
|---|---|---|---|
| B1 | File dữ liệu rỗng (0 byte) | Báo `RepositoryException`, không sập | `EmptyFile_IsReportedAsCorrupted` (StorageEdgeCaseTests) |
| B2 | File chứa nội dung rác | Báo `RepositoryException` | `FileContainingGarbage_IsReportedAsCorrupted` (StorageEdgeCaseTests) |
| B3 | File có loại tài khoản không tồn tại | Báo `RepositoryException` | `UnknownKindInFile_IsReportedAsCorrupted` (StorageEdgeCaseTests) |
| B4 | Không ghi được file | Báo `RepositoryException` | `WhenFileCannotBeWritten_SaveReportsRepositoryException` (StorageEdgeCaseTests) |
| B5 | Giao dịch trỏ tới tài khoản đã mất | Báo `RepositoryException` | `Open_WhenTransactionPointsToMissingAccount_ThrowsRepositoryException` (JsonDataStoreTests) |
| B6 | Cộng 0,1 và 0,2 | Đúng bằng 0,3 nhờ kiểu `decimal` | `MoneyUsesDecimal_SoSmallAmountsAddUpExactly` (BusinessEdgeCaseTests) |
| B7 | Xoá khoản thu khi tiền đã bị tiêu | Bị từ chối, dữ liệu giữ nguyên | `DeletingIncomeWhoseMoneyWasAlreadySpent_IsRejectedAndKeepsEverything` (BusinessEdgeCaseTests) |
| B8 | Chi đúng bằng hạn mức thẻ, rồi chi thêm 1 đồng | Lần đầu được, lần sau bị từ chối | `SpendingExactlyTheCreditLimit_IsAllowed_OneMoreIsNot` (BusinessEdgeCaseTests) |
| B9 | Giá bình quân là số thập phân vô hạn | Số lượng còn lại vẫn chính xác | `AverageCostWithNonTerminatingDecimal_KeepsQuantityExact` (BusinessEdgeCaseTests) |
| B10 | Tên chỉ gồm dấu cách | Bị từ chối ở mọi nơi | `NamesWithOnlySpaces_AreRejectedEverywhere` (BusinessEdgeCaseTests) |
| B11 | Mã không tồn tại | Báo lỗi nghiệp vụ, không sập | `UnknownIds_AreRejectedWithBusinessError_NotCrash` (BusinessEdgeCaseTests) |
