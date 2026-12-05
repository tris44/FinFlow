-- =====================================================================
-- Quy tắc tự phân loại mẫu cho CSDL có dữ liệu mẫu (02_seed.sql). Chương trình chạy file này
-- đúng một lần, khi bảng CategoryRules vừa được tạo. Hạng mục nào không còn thì bỏ qua quy tắc đó.
-- "grab food" dài hơn "grab" nên thắng khi cùng khớp (VD "GRAB FOOD COM TAM" → Ăn uống).
-- =====================================================================
INSERT INTO dbo.CategoryRules (Id, Keyword, CategoryId)
SELECT r.Id, r.Keyword, r.CategoryId
FROM (VALUES
    ('6E1F0A21-3C4D-4B5A-9E01-7F2A1B3C4D01', N'grab',      '15EE429A-AEDA-458F-9790-34FEE4C5E475'), -- Đi lại
    ('6E1F0A21-3C4D-4B5A-9E01-7F2A1B3C4D02', N'grab food', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2'), -- Ăn uống
    ('6E1F0A21-3C4D-4B5A-9E01-7F2A1B3C4D03', N'highlands', '03DB3CE5-D577-49F7-A3C2-25C24B6AAFB2'), -- Ăn uống
    ('6E1F0A21-3C4D-4B5A-9E01-7F2A1B3C4D04', N'shopee',    '345DACB3-7F75-40A2-A109-19FF4BAA4D00'), -- Mua sắm
    ('6E1F0A21-3C4D-4B5A-9E01-7F2A1B3C4D05', N'cinema',    '133B5110-0D0C-4050-BEFF-53BBE3AA2459'), -- Giải trí
    ('6E1F0A21-3C4D-4B5A-9E01-7F2A1B3C4D06', N'lương',     '8A08FC23-704A-46AB-9234-E45E9A43C7B6'), -- Lương
    ('6E1F0A21-3C4D-4B5A-9E01-7F2A1B3C4D07', N'hoàn tiền', '127EBD2B-6B0C-460D-AAB4-90B1326B3863')  -- Thu nhập khác
) AS r (Id, Keyword, CategoryId)
WHERE EXISTS (SELECT 1 FROM dbo.Categories AS c WHERE c.Id = r.CategoryId)
  AND NOT EXISTS (SELECT 1 FROM dbo.CategoryRules AS x WHERE x.Id = r.Id);
GO
