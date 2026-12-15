USE QLBanVePTDL;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
IF OBJECT_ID('dbo.tblThongBaoDaDoc', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblThongBaoDaDoc (
        MaND int NOT NULL REFERENCES dbo.tblNguoiDung(MaND) ON DELETE CASCADE,
        MaThongBao varchar(64) NOT NULL,
        DaDocLuc datetime2 NOT NULL DEFAULT SYSDATETIME(),
        CONSTRAINT PK_tblThongBaoDaDoc PRIMARY KEY(MaND, MaThongBao)
    );
END
GO
