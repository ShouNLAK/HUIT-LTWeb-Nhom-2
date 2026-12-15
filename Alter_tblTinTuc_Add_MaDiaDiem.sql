-- =========================================================================
-- ALTER BẢNG: dbo.tblTinTuc (CSDL: QLBanVePTDL)
-- Mục đích: Thêm cột MaDiaDiem (cho phép NULL) để gắn điểm đến cho bài viết
--           và tạo khóa ngoại tham chiếu sang bảng dbo.tblDiaDiem(MaDiaDiem).
-- =========================================================================
USE QLBanVePTDL;
GO

IF COL_LENGTH('dbo.tblTinTuc', 'MaDiaDiem') IS NULL
BEGIN
    ALTER TABLE dbo.tblTinTuc
    ADD MaDiaDiem VARCHAR(10) NULL;
END
GO

IF OBJECT_ID('dbo.FK_tblTinTuc_tblDiaDiem', 'F') IS NULL
BEGIN
    ALTER TABLE dbo.tblTinTuc
    ADD CONSTRAINT FK_tblTinTuc_tblDiaDiem
    FOREIGN KEY (MaDiaDiem) REFERENCES dbo.tblDiaDiem(MaDiaDiem);
END
GO

-- (Tùy chọn) Gán sẵn MaDiaDiem cho các bài viết hiện có nếu tiêu đề có nhắc tên địa điểm
UPDATE t
SET t.MaDiaDiem = (
    SELECT TOP 1 d.MaDiaDiem
    FROM dbo.tblDiaDiem d
    WHERE t.TieuDe LIKE N'%' + d.TenDiaDiem + N'%'
       OR t.TomTat LIKE N'%' + d.TenDiaDiem + N'%'
    ORDER BY LEN(d.TenDiaDiem) DESC
)
FROM dbo.tblTinTuc t
WHERE t.MaDiaDiem IS NULL;
GO
