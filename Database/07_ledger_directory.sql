-- =====================================================================
-- Danh bạ đăng nhập (chỉ có ở CSDL gốc): tên đăng nhập nào thuộc sổ nào.
-- Mỗi người tự đăng ký có một sổ riêng là một CSDL riêng "<tên CSDL gốc>_<mã sổ>".
-- Sổ gốc (CSDL này) mang mã cố định 00000000-0000-0000-0000-000000000001.
-- Chạy được nhiều lần: chương trình chạy file này mỗi lần khởi động.
-- =====================================================================
IF OBJECT_ID(N'dbo.LedgerLogins', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LedgerLogins
    (
        -- Collation mặc định không phân biệt hoa thường: "Tri" và "tri" là một tên.
        Username  NVARCHAR(50)     NOT NULL CONSTRAINT PK_LedgerLogins PRIMARY KEY,
        LedgerId  UNIQUEIDENTIFIER NOT NULL,
        CreatedAt DATETIME2(0)     NOT NULL CONSTRAINT DF_LedgerLogins_CreatedAt DEFAULT (SYSUTCDATETIME())
    );
    CREATE INDEX IX_LedgerLogins_LedgerId ON dbo.LedgerLogins (LedgerId);
END
GO

-- Người dùng của sổ gốc (có từ trước khi có chức năng đăng ký) chưa có trong danh bạ thì ghi vào.
INSERT INTO dbo.LedgerLogins (Username, LedgerId)
SELECT u.Username, '00000000-0000-0000-0000-000000000001'
FROM dbo.Users AS u
WHERE NOT EXISTS (SELECT 1 FROM dbo.LedgerLogins AS l WHERE l.Username = u.Username);
GO
