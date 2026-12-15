USE QLBanVePTDL;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ============================================================================
-- Nâng cấp CSDL cho chức năng Lộ trình & Điểm dừng xe khách (Nhiệm vụ 2)
-- Script idempotent: có thể chạy lại nhiều lần mà không xóa/ghi đè CSDL hiện có.
-- ============================================================================

IF OBJECT_ID(N'dbo.tblDiemDungXeKhach', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblDiemDungXeKhach (
        MaDiemDung INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_tblDiemDungXeKhach PRIMARY KEY,
        TenDiemDung NVARCHAR(150) NOT NULL,
        DiaChi NVARCHAR(300) NOT NULL,
        ViDo DECIMAL(9,6) NULL,
        KinhDo DECIMAL(9,6) NULL,
        TrangThai BIT NOT NULL
            CONSTRAINT DF_tblDiemDungXeKhach_TrangThai DEFAULT (1),

        CONSTRAINT CK_tblDiemDungXeKhach_TenKhongRong
            CHECK (LEN(LTRIM(RTRIM(TenDiemDung))) > 0),
        CONSTRAINT CK_tblDiemDungXeKhach_DiaChiKhongRong
            CHECK (LEN(LTRIM(RTRIM(DiaChi))) > 0),
        CONSTRAINT CK_tblDiemDungXeKhach_ViDo
            CHECK (ViDo IS NULL OR (ViDo >= -90 AND ViDo <= 90)),
        CONSTRAINT CK_tblDiemDungXeKhach_KinhDo
            CHECK (KinhDo IS NULL OR (KinhDo >= -180 AND KinhDo <= 180)),
        CONSTRAINT CK_tblDiemDungXeKhach_ToaDoDongBo
            CHECK ((ViDo IS NULL AND KinhDo IS NULL) OR (ViDo IS NOT NULL AND KinhDo IS NOT NULL))
    );
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_tblDiemDungXeKhach_TrangThai_Ten'
      AND object_id = OBJECT_ID(N'dbo.tblDiemDungXeKhach')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_tblDiemDungXeKhach_TrangThai_Ten
        ON dbo.tblDiemDungXeKhach (TrangThai, TenDiemDung);
END
GO

IF OBJECT_ID(N'dbo.tblLoTrinhXeKhach', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.tblLoTrinhXeKhach (
        MaLoTrinh INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_tblLoTrinhXeKhach PRIMARY KEY,
        MaChuyenDi INT NOT NULL
            CONSTRAINT FK_tblLoTrinhXeKhach_ChuyenDi FOREIGN KEY REFERENCES dbo.tblChuyenDi(MaChuyenDi),
        MaDiemDung INT NOT NULL
            CONSTRAINT FK_tblLoTrinhXeKhach_DiemDung FOREIGN KEY REFERENCES dbo.tblDiemDungXeKhach(MaDiemDung),
        ThuTu INT NOT NULL,
        PhutTuLucKhoiHanh INT NOT NULL
            CONSTRAINT DF_tblLoTrinhXeKhach_PhutTuLucKhoiHanh DEFAULT (0),
        ThoiGianDungPhut INT NOT NULL
            CONSTRAINT DF_tblLoTrinhXeKhach_ThoiGianDungPhut DEFAULT (0),
        LoaiDiem VARCHAR(20) NOT NULL,
        GhiChu NVARCHAR(255) NULL,

        CONSTRAINT CK_tblLoTrinhXeKhach_ThuTu
            CHECK (ThuTu >= 1),
        CONSTRAINT CK_tblLoTrinhXeKhach_PhutTuLucKhoiHanh
            CHECK (PhutTuLucKhoiHanh >= 0),
        CONSTRAINT CK_tblLoTrinhXeKhach_ThoiGianDungPhut
            CHECK (ThoiGianDungPhut >= 0),
        CONSTRAINT CK_tblLoTrinhXeKhach_LoaiDiem
            CHECK (LoaiDiem IN ('XUAT_PHAT', 'DIEM_DUNG', 'TRAM_NGHI', 'DIEM_DEN')),
        CONSTRAINT UQ_tblLoTrinhXeKhach_Chuyen_ThuTu
            UNIQUE (MaChuyenDi, ThuTu)
    );
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UQ_tblLoTrinhXeKhach_Chuyen_XuatPhat'
      AND object_id = OBJECT_ID(N'dbo.tblLoTrinhXeKhach')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UQ_tblLoTrinhXeKhach_Chuyen_XuatPhat
        ON dbo.tblLoTrinhXeKhach (MaChuyenDi)
        WHERE LoaiDiem = 'XUAT_PHAT';
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UQ_tblLoTrinhXeKhach_Chuyen_DiemDen'
      AND object_id = OBJECT_ID(N'dbo.tblLoTrinhXeKhach')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UQ_tblLoTrinhXeKhach_Chuyen_DiemDen
        ON dbo.tblLoTrinhXeKhach (MaChuyenDi)
        WHERE LoaiDiem = 'DIEM_DEN';
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_tblLoTrinhXeKhach_MaChuyenDi_ThuTu'
      AND object_id = OBJECT_ID(N'dbo.tblLoTrinhXeKhach')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_tblLoTrinhXeKhach_MaChuyenDi_ThuTu
        ON dbo.tblLoTrinhXeKhach (MaChuyenDi, ThuTu)
        INCLUDE (MaDiemDung, PhutTuLucKhoiHanh, ThoiGianDungPhut, LoaiDiem);
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_tblLoTrinhXeKhach_MaDiemDung'
      AND object_id = OBJECT_ID(N'dbo.tblLoTrinhXeKhach')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_tblLoTrinhXeKhach_MaDiemDung
        ON dbo.tblLoTrinhXeKhach (MaDiemDung);
END
GO

