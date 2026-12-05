-- =====================================================================
-- Schema CSDL: Quản lý tài chính cá nhân và danh mục đầu tư (SQL Server)
-- Chạy được nhiều lần: bảng/chỉ mục nào đã có thì bỏ qua.
-- Chương trình tự chạy file này khi khởi động (DatabaseInitializer).
-- Dòng "GO" chỉ là dấu ngăn cách các khối lệnh, không phải lệnh T-SQL.
-- =====================================================================

-- 1. Tài khoản tiền. Một bảng cho cả 4 loại (cột Kind phân biệt loại);
--    cột riêng của từng loại được phép NULL và bị ràng buộc bằng CHECK.
IF OBJECT_ID(N'dbo.Accounts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Accounts
    (
        Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Accounts PRIMARY KEY,
        Kind        NVARCHAR(20)     NOT NULL,
        Name        NVARCHAR(100)    NOT NULL,
        Balance     DECIMAL(19, 4)   NOT NULL,
        BankName    NVARCHAR(100)    NULL,
        CreditLimit DECIMAL(19, 4)   NULL,
        CONSTRAINT CK_Accounts_Kind CHECK (Kind IN (N'Cash', N'Bank', N'Credit', N'EWallet')),
        CONSTRAINT CK_Accounts_Name CHECK (LEN(Name) > 0),
        -- Chỉ tài khoản ngân hàng mới có (và bắt buộc có) tên ngân hàng.
        CONSTRAINT CK_Accounts_BankName CHECK (
            (Kind = N'Bank' AND BankName IS NOT NULL) OR (Kind <> N'Bank' AND BankName IS NULL)),
        -- Chỉ thẻ tín dụng mới có (và bắt buộc có) hạn mức dương.
        CONSTRAINT CK_Accounts_CreditLimit CHECK (
            (Kind = N'Credit' AND CreditLimit > 0) OR (Kind <> N'Credit' AND CreditLimit IS NULL)),
        -- Bất biến số dư: không âm, riêng thẻ tín dụng được âm tới hạn mức.
        CONSTRAINT CK_Accounts_Balance CHECK (
            Balance >= 0 OR (Kind = N'Credit' AND Balance >= -CreditLimit))
    );
END
GO

-- 2. Danh mục thu/chi. Không trùng tên trong cùng một nhóm.
IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Categories
    (
        Id   UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
        Name NVARCHAR(100)    NOT NULL,
        Kind NVARCHAR(10)     NOT NULL,
        CONSTRAINT CK_Categories_Kind CHECK (Kind IN (N'Income', N'Expense')),
        CONSTRAINT CK_Categories_Name CHECK (LEN(Name) > 0),
        CONSTRAINT UQ_Categories_Kind_Name UNIQUE (Kind, Name)
    );
END
GO

-- 3. Giao dịch thu / chi / chuyển khoản. Một bảng cho cả 3 loại;
--    CHECK bảo đảm mỗi loại có đúng các cột cần thiết.
IF OBJECT_ID(N'dbo.Transactions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Transactions
    (
        Id          UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Transactions PRIMARY KEY,
        Kind        NVARCHAR(10)     NOT NULL,
        [Date]      DATE             NOT NULL,
        Amount      DECIMAL(19, 4)   NOT NULL,
        AccountId   UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT FK_Transactions_Account REFERENCES dbo.Accounts (Id),
        CategoryId  UNIQUEIDENTIFIER NULL
            CONSTRAINT FK_Transactions_Category REFERENCES dbo.Categories (Id),
        ToAccountId UNIQUEIDENTIFIER NULL
            CONSTRAINT FK_Transactions_ToAccount REFERENCES dbo.Accounts (Id),
        Note        NVARCHAR(500)    NOT NULL CONSTRAINT DF_Transactions_Note DEFAULT (N''),
        CONSTRAINT CK_Transactions_Kind CHECK (Kind IN (N'Income', N'Expense', N'Transfer', N'AdjustUp', N'AdjustDown')),
        CONSTRAINT CK_Transactions_Amount CHECK (Amount > 0),
        CONSTRAINT CK_Transactions_Shape CHECK (
            (Kind IN (N'Income', N'Expense') AND CategoryId IS NOT NULL AND ToAccountId IS NULL)
            OR (Kind = N'Transfer' AND CategoryId IS NULL AND ToAccountId IS NOT NULL AND ToAccountId <> AccountId)
            OR (Kind IN (N'AdjustUp', N'AdjustDown') AND CategoryId IS NULL AND ToAccountId IS NULL))
    );
END
GO

-- Chỉ mục cho các truy vấn lọc theo ngày, theo tài khoản, theo danh mục.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Transactions_Date')
    CREATE INDEX IX_Transactions_Date ON dbo.Transactions ([Date]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Transactions_AccountId')
    CREATE INDEX IX_Transactions_AccountId ON dbo.Transactions (AccountId);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Transactions_CategoryId')
    CREATE INDEX IX_Transactions_CategoryId ON dbo.Transactions (CategoryId);
GO

-- 4. Ngân sách tháng cho một danh mục chi. Mỗi danh mục chỉ có một ngân sách mỗi tháng.
IF OBJECT_ID(N'dbo.Budgets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Budgets
    (
        Id               UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Budgets PRIMARY KEY,
        CategoryId       UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT FK_Budgets_Category REFERENCES dbo.Categories (Id),
        [Year]           INT              NOT NULL,
        [Month]          INT              NOT NULL,
        [Limit]          DECIMAL(19, 4)   NOT NULL,
        WarningThreshold DECIMAL(5, 4)    NOT NULL,
        CONSTRAINT CK_Budgets_Year CHECK ([Year] BETWEEN 1 AND 9999),
        CONSTRAINT CK_Budgets_Month CHECK ([Month] BETWEEN 1 AND 12),
        CONSTRAINT CK_Budgets_Limit CHECK ([Limit] > 0),
        CONSTRAINT CK_Budgets_WarningThreshold CHECK (WarningThreshold > 0 AND WarningThreshold <= 1),
        CONSTRAINT UQ_Budgets_Category_Period UNIQUE (CategoryId, [Year], [Month])
    );
END
GO

-- 5. Tài sản đầu tư đang theo dõi (cổ phiếu, chứng chỉ quỹ, vàng) và giá hiện tại.
IF OBJECT_ID(N'dbo.Holdings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Holdings
    (
        Id           UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Holdings PRIMARY KEY,
        AssetKind    NVARCHAR(10)     NOT NULL,
        Symbol       NVARCHAR(20)     NOT NULL,
        Name         NVARCHAR(100)    NOT NULL,
        CurrentPrice DECIMAL(28, 10)  NOT NULL,
        CONSTRAINT CK_Holdings_AssetKind CHECK (AssetKind IN (N'Stock', N'Fund', N'Gold')),
        CONSTRAINT CK_Holdings_CurrentPrice CHECK (CurrentPrice > 0),
        CONSTRAINT UQ_Holdings_Symbol UNIQUE (Symbol)
    );
END
GO

-- 6. Các lô mua còn nắm giữ của một tài sản. Lô thuộc hẳn về tài sản (quan hệ hợp thành):
--    xoá tài sản thì các lô của nó bị xoá theo (ON DELETE CASCADE).
IF OBJECT_ID(N'dbo.Lots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Lots
    (
        Id        INT IDENTITY(1, 1) NOT NULL CONSTRAINT PK_Lots PRIMARY KEY,
        HoldingId UNIQUEIDENTIFIER   NOT NULL
            CONSTRAINT FK_Lots_Holding REFERENCES dbo.Holdings (Id) ON DELETE CASCADE,
        [Date]    DATE               NOT NULL,
        Quantity  DECIMAL(19, 4)     NOT NULL,
        UnitCost  DECIMAL(28, 10)    NOT NULL,
        CONSTRAINT CK_Lots_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_Lots_UnitCost CHECK (UnitCost > 0)
    );
END
GO

-- 7. Lệnh mua/bán: bảng liên kết nhiều–nhiều giữa Tài khoản và Tài sản,
--    có thuộc tính riêng (ngày, số lượng, giá, lãi/lỗ đã thực hiện).
IF OBJECT_ID(N'dbo.Trades', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Trades
    (
        Id             UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Trades PRIMARY KEY,
        [Date]         DATE             NOT NULL,
        Side           NVARCHAR(4)      NOT NULL,
        HoldingId      UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT FK_Trades_Holding REFERENCES dbo.Holdings (Id),
        AccountId      UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT FK_Trades_Account REFERENCES dbo.Accounts (Id),
        Quantity       DECIMAL(19, 4)   NOT NULL,
        UnitPrice      DECIMAL(28, 10)  NOT NULL,
        RealizedProfit DECIMAL(19, 4)   NOT NULL CONSTRAINT DF_Trades_RealizedProfit DEFAULT (0),
        CONSTRAINT CK_Trades_Side CHECK (Side IN (N'Buy', N'Sell')),
        CONSTRAINT CK_Trades_Quantity CHECK (Quantity > 0),
        CONSTRAINT CK_Trades_UnitPrice CHECK (UnitPrice > 0),
        CONSTRAINT CK_Trades_BuyHasNoProfit CHECK (Side = N'Sell' OR RealizedProfit = 0)
    );
END
GO

-- 8. Người dùng và vai trò. Chỉ lưu mã băm mật khẩu (PBKDF2-SHA256 có muối), không lưu mật khẩu gốc.
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        Id           UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
        Username     NVARCHAR(50)     NOT NULL,
        PasswordHash NVARCHAR(200)    NOT NULL,
        Role         NVARCHAR(10)     NOT NULL,
        DisplayName  NVARCHAR(60)     NOT NULL CONSTRAINT DF_Users_DisplayName DEFAULT (N''),
        CONSTRAINT CK_Users_Role CHECK (Role IN (N'Owner', N'Member', N'Viewer')),
        CONSTRAINT CK_Users_PasswordHash CHECK (PasswordHash LIKE N'PBKDF2-SHA256$%'),
        CONSTRAINT UQ_Users_Username UNIQUE (Username)
    );
END
GO

-- 9. Hóa đơn định kỳ. Mỗi dòng là một kỳ; trả xong thì chương trình thêm dòng cho kỳ sau.
--    Status lưu trạng thái của máy trạng thái (mẫu State): Pending → Paid / Overdue / Cancelled.
IF OBJECT_ID(N'dbo.Bills', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Bills
    (
        Id                   UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Bills PRIMARY KEY,
        Name                 NVARCHAR(100)    NOT NULL,
        Amount               DECIMAL(19, 4)   NOT NULL,
        CategoryId           UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT FK_Bills_Category REFERENCES dbo.Categories (Id),
        AccountId            UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT FK_Bills_Account REFERENCES dbo.Accounts (Id),
        DueDate              DATE             NOT NULL,
        Frequency            NVARCHAR(10)     NOT NULL,
        Status               NVARCHAR(10)     NOT NULL,
        PaidDate             DATE             NULL,
        PaymentTransactionId UNIQUEIDENTIFIER NULL
            CONSTRAINT FK_Bills_PaymentTransaction REFERENCES dbo.Transactions (Id),
        CONSTRAINT CK_Bills_Amount CHECK (Amount > 0),
        CONSTRAINT CK_Bills_Frequency CHECK (Frequency IN (N'Monthly', N'Quarterly', N'Yearly')),
        CONSTRAINT CK_Bills_Status CHECK (Status IN (N'Pending', N'Overdue', N'Paid', N'Cancelled')),
        -- Chỉ hóa đơn Đã thanh toán mới có ngày trả và khoản chi đi kèm.
        CONSTRAINT CK_Bills_PaidShape CHECK (
            (Status = N'Paid' AND PaidDate IS NOT NULL AND PaymentTransactionId IS NOT NULL)
            OR (Status <> N'Paid' AND PaidDate IS NULL AND PaymentTransactionId IS NULL))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Bills_DueDate')
    CREATE INDEX IX_Bills_DueDate ON dbo.Bills (DueDate);
GO

-- 10. Nhật ký thao tác (mẫu Decorator ghi vào đây). Chỉ thêm, không sửa, không xoá.
--     Không có khoá ngoại: đối tượng bị xoá rồi thì dòng nhật ký về nó vẫn phải còn.
IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs
    (
        Id          BIGINT           IDENTITY(1, 1) NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY,
        [Timestamp] DATETIME2(0)     NOT NULL,
        Username    NVARCHAR(50)     NOT NULL,
        Action      NVARCHAR(10)     NOT NULL,
        EntityType  NVARCHAR(30)     NOT NULL,
        EntityId    UNIQUEIDENTIFIER NOT NULL,
        Description NVARCHAR(300)    NOT NULL,
        CONSTRAINT CK_AuditLogs_Action CHECK (Action IN (N'Add', N'Update', N'Remove'))
    );
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AuditLogs_Timestamp')
    CREATE INDEX IX_AuditLogs_Timestamp ON dbo.AuditLogs ([Timestamp] DESC);
GO

-- 11. Mục tiêu tiết kiệm. SavedAmount là số đã để dành, theo dõi riêng, không trừ vào tài khoản.
IF OBJECT_ID(N'dbo.SavingsGoals', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SavingsGoals
    (
        Id           UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SavingsGoals PRIMARY KEY,
        Name         NVARCHAR(100)    NOT NULL,
        TargetAmount DECIMAL(19, 4)   NOT NULL,
        TargetDate   DATE             NULL,
        SavedAmount  DECIMAL(19, 4)   NOT NULL CONSTRAINT DF_SavingsGoals_Saved DEFAULT (0),
        CreatedOn    DATE             NOT NULL,
        CONSTRAINT CK_SavingsGoals_Target CHECK (TargetAmount > 0),
        CONSTRAINT CK_SavingsGoals_Saved CHECK (SavedAmount >= 0),
        CONSTRAINT UQ_SavingsGoals_Name UNIQUE (Name)
    );
END
GO

-- 12. Quy tắc tự phân loại: nội dung giao dịch chứa từ khóa thì xếp vào hạng mục.
--     Xoá hạng mục thì các quy tắc của nó xoá theo (ON DELETE CASCADE).
IF OBJECT_ID(N'dbo.CategoryRules', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CategoryRules
    (
        Id         UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_CategoryRules PRIMARY KEY,
        Keyword    NVARCHAR(50)     NOT NULL,
        CategoryId UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT FK_CategoryRules_Categories REFERENCES dbo.Categories (Id) ON DELETE CASCADE,
        CONSTRAINT CK_CategoryRules_Keyword CHECK (LEN(Keyword) >= 2)
    );
    CREATE INDEX IX_CategoryRules_CategoryId ON dbo.CategoryRules (CategoryId);
END
GO

-- =====================================================================
-- Nâng cấp CSDL tạo từ bản cũ. Mỗi khối chỉ chạy khi chưa nâng cấp, nên chạy lại nhiều lần vẫn an toàn.
-- =====================================================================
-- Vai trò Thành viên (Member) và tên hiển thị.
IF COL_LENGTH(N'dbo.Users', N'DisplayName') IS NULL
    ALTER TABLE dbo.Users ADD DisplayName NVARCHAR(60) NOT NULL CONSTRAINT DF_Users_DisplayName DEFAULT (N'');
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Users_Role' AND definition NOT LIKE N'%Member%')
BEGIN
    ALTER TABLE dbo.Users DROP CONSTRAINT CK_Users_Role;
    ALTER TABLE dbo.Users ADD CONSTRAINT CK_Users_Role CHECK (Role IN (N'Owner', N'Member', N'Viewer'));
END
GO
-- Hai loại giao dịch điều chỉnh số dư.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Transactions_Kind' AND definition NOT LIKE N'%AdjustUp%')
BEGIN
    ALTER TABLE dbo.Transactions DROP CONSTRAINT CK_Transactions_Kind;
    ALTER TABLE dbo.Transactions ADD CONSTRAINT CK_Transactions_Kind
        CHECK (Kind IN (N'Income', N'Expense', N'Transfer', N'AdjustUp', N'AdjustDown'));
END
GO
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Transactions_Shape' AND definition NOT LIKE N'%AdjustUp%')
BEGIN
    ALTER TABLE dbo.Transactions DROP CONSTRAINT CK_Transactions_Shape;
    ALTER TABLE dbo.Transactions ADD CONSTRAINT CK_Transactions_Shape CHECK (
        (Kind IN (N'Income', N'Expense') AND CategoryId IS NOT NULL AND ToAccountId IS NULL)
        OR (Kind = N'Transfer' AND CategoryId IS NULL AND ToAccountId IS NOT NULL AND ToAccountId <> AccountId)
        OR (Kind IN (N'AdjustUp', N'AdjustDown') AND CategoryId IS NULL AND ToAccountId IS NULL));
END
GO
