USE QLBanVePTDL;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ============================================================================
-- DỮ LIỆU MINH HỌA CHỈ DÙNG CHO KIỂM THỬ GIAO DIỆN
-- LƯU Ý: Đây KHÔNG phải lộ trình chính thức hay GPS thực tế của các nhà xe.
-- File tách riêng khỏi script nâng cấp CSDL_LoTrinhXeKhach_ALTER.sql.
-- ============================================================================

IF OBJECT_ID(N'dbo.tblDiemDungXeKhach', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.tblLoTrinhXeKhach', N'U') IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.tblDiemDungXeKhach WHERE TenDiemDung = N'[Minh họa] Bến xe Miền Đông Mới')
        INSERT INTO dbo.tblDiemDungXeKhach (TenDiemDung, DiaChi, ViDo, KinhDo, TrangThai)
        VALUES (N'[Minh họa] Bến xe Miền Đông Mới', N'501 Hoàng Hữu Nam, TP. Thủ Đức, TP. Hồ Chí Minh', 10.879400, 106.813600, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.tblDiemDungXeKhach WHERE TenDiemDung = N'[Minh họa] Điểm đón Ngã Tư Dầu Giây')
        INSERT INTO dbo.tblDiemDungXeKhach (TenDiemDung, DiaChi, ViDo, KinhDo, TrangThai)
        VALUES (N'[Minh họa] Điểm đón Ngã Tư Dầu Giây', N'Quốc lộ 1A, Thị trấn Dầu Giây, Thống Nhất, Đồng Nai', 10.946200, 107.143400, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.tblDiemDungXeKhach WHERE TenDiemDung = N'[Minh họa] Trạm dừng chân Madagui')
        INSERT INTO dbo.tblDiemDungXeKhach (TenDiemDung, DiaChi, ViDo, KinhDo, TrangThai)
        VALUES (N'[Minh họa] Trạm dừng chân Madagui', N'Quốc lộ 20, Thị trấn Madagui, Đạ Huoai, Lâm Đồng', 11.391700, 107.552800, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.tblDiemDungXeKhach WHERE TenDiemDung = N'[Minh họa] Điểm trả nội thị Bảo Lộc (chưa có tọa độ)')
        INSERT INTO dbo.tblDiemDungXeKhach (TenDiemDung, DiaChi, ViDo, KinhDo, TrangThai)
        VALUES (N'[Minh họa] Điểm trả nội thị Bảo Lộc (chưa có tọa độ)', N'Quốc lộ 20, TP. Bảo Lộc, Lâm Đồng', NULL, NULL, 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.tblDiemDungXeKhach WHERE TenDiemDung = N'[Minh họa] Bến xe Liên tỉnh Đà Lạt')
        INSERT INTO dbo.tblDiemDungXeKhach (TenDiemDung, DiaChi, ViDo, KinhDo, TrangThai)
        VALUES (N'[Minh họa] Bến xe Liên tỉnh Đà Lạt', N'01 Tô Hiến Thành, Phường 3, TP. Đà Lạt, Lâm Đồng', 11.930900, 108.445200, 1);

    DECLARE @MaChuyenMau INT = (SELECT TOP 1 MaChuyenDi FROM dbo.tblChuyenDi WHERE MaChuyen = 'b1' AND MaLoaiPT = 3);
    IF @MaChuyenMau IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM dbo.tblLoTrinhXeKhach WHERE MaChuyenDi = @MaChuyenMau)
    BEGIN
        DECLARE @D1 INT = (SELECT TOP 1 MaDiemDung FROM dbo.tblDiemDungXeKhach WHERE TenDiemDung = N'[Minh họa] Bến xe Miền Đông Mới');
        DECLARE @D2 INT = (SELECT TOP 1 MaDiemDung FROM dbo.tblDiemDungXeKhach WHERE TenDiemDung = N'[Minh họa] Điểm đón Ngã Tư Dầu Giây');
        DECLARE @D3 INT = (SELECT TOP 1 MaDiemDung FROM dbo.tblDiemDungXeKhach WHERE TenDiemDung = N'[Minh họa] Trạm dừng chân Madagui');
        DECLARE @D4 INT = (SELECT TOP 1 MaDiemDung FROM dbo.tblDiemDungXeKhach WHERE TenDiemDung = N'[Minh họa] Điểm trả nội thị Bảo Lộc (chưa có tọa độ)');
        DECLARE @D5 INT = (SELECT TOP 1 MaDiemDung FROM dbo.tblDiemDungXeKhach WHERE TenDiemDung = N'[Minh họa] Bến xe Liên tỉnh Đà Lạt');

        INSERT INTO dbo.tblLoTrinhXeKhach (MaChuyenDi, MaDiemDung, ThuTu, PhutTuLucKhoiHanh, ThoiGianDungPhut, LoaiDiem, GhiChu)
        VALUES
            (@MaChuyenMau, @D1, 1, 0, 0, 'XUAT_PHAT', N'Dữ liệu minh họa kiểm thử - có mặt trước 15 phút'),
            (@MaChuyenMau, @D2, 2, 75, 10, 'DIEM_DUNG', N'Dữ liệu minh họa kiểm thử - đón khách dọc tuyến'),
            (@MaChuyenMau, @D3, 3, 180, 20, 'TRAM_NGHI', N'Dữ liệu minh họa kiểm thử - qua 00:00, nghỉ giải lao 20 phút'),
            (@MaChuyenMau, @D4, 4, 255, 5, 'DIEM_DUNG', N'Dữ liệu minh họa kiểm thử - điểm chưa gắn tọa độ'),
            (@MaChuyenMau, @D5, 5, 420, 0, 'DIEM_DEN', N'Dữ liệu minh họa kiểm thử - kết thúc hành trình');

        UPDATE dbo.tblChuyenDi SET SoDiemDung = 3 WHERE MaChuyenDi = @MaChuyenMau;
    END
END
GO

