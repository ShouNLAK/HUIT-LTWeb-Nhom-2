USE QLBanVePTDL;
GO
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.tblNguoiDung','CCCD') IS NULL THROW 50001, 'Missing tblNguoiDung', 1;
IF OBJECT_ID('dbo.UQ_tblNguoiDung_CCCD','UQ') IS NOT NULL
    ALTER TABLE dbo.tblNguoiDung DROP CONSTRAINT UQ_tblNguoiDung_CCCD;
IF OBJECT_ID('dbo.UQ_tblNguoiDung_SoDienThoai','UQ') IS NOT NULL
    ALTER TABLE dbo.tblNguoiDung DROP CONSTRAINT UQ_tblNguoiDung_SoDienThoai;
IF COLUMNPROPERTY(OBJECT_ID('dbo.tblNguoiDung'),'SoDienThoai','AllowsNull')=0
    ALTER TABLE dbo.tblNguoiDung ALTER COLUMN SoDienThoai nvarchar(20) NULL;
IF COLUMNPROPERTY(OBJECT_ID('dbo.tblNguoiDung'),'CCCD','AllowsNull')=0
    ALTER TABLE dbo.tblNguoiDung ALTER COLUMN CCCD nvarchar(20) NULL;
ALTER TABLE dbo.tblNguoiDung ALTER COLUMN NgaySinh date NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.tblNguoiDung') AND name='UX_UserPhone')
    CREATE UNIQUE INDEX UX_UserPhone ON dbo.tblNguoiDung(SoDienThoai) WHERE SoDienThoai IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.tblNguoiDung') AND name='UX_UserCCCD')
    CREATE UNIQUE INDEX UX_UserCCCD ON dbo.tblNguoiDung(CCCD) WHERE CCCD IS NOT NULL;
IF OBJECT_ID('dbo.tblGoogleLogin','U') IS NULL
    CREATE TABLE dbo.tblGoogleLogin (
        MaND int PRIMARY KEY REFERENCES dbo.tblNguoiDung(MaND) ON DELETE CASCADE,
        GoogleSubject varchar(255) COLLATE Latin1_General_100_BIN2 NOT NULL UNIQUE
    );
COMMIT;
