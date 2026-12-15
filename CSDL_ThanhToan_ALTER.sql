USE QLBanVePTDL
GO
-- Bảng và cột cho thanh toán VNPAY, hoàn tiền, soát vé. Chạy MỘT lần, ngay sau CSDL_QLBanVePTDL.sql.
INSERT INTO tblTinhTrang (MaTinhTrang, TenTinhTrang) VALUES (5, N'Chờ duyệt hoàn tiền')
GO
ALTER TABLE tblHoaDon ADD
    HanThanhToan DATETIME NULL,          -- NgayDat + 15 phút; NULL với đơn cũ
    LyDoHuy NVARCHAR(255) NULL,
    MaTruyCap VARCHAR(40) NULL,          -- mã ngẫu nhiên cho link xem đơn của khách vãng lai
    MaKM INT NULL CONSTRAINT FK_HoaDon_KhuyenMai FOREIGN KEY REFERENCES tblKhuyenMai(MaKM)  -- voucher đã dùng
GO
ALTER TABLE tblChiTietHoaDon ADD
    NgayKhoiHanh DATETIME NULL,          -- ngày khách chọn + tblChuyenDi.GioKhoiHanh
    MaVe VARCHAR(40) NULL,               -- mã ngẫu nhiên in trong QR vé
    ThoiDiemCheckIn DATETIME NULL,
    MaNDCheckIn INT NULL CONSTRAINT FK_CTHD_NguoiCheckIn FOREIGN KEY REFERENCES tblNguoiDung(MaND)
GO
SET QUOTED_IDENTIFIER ON  -- sqlcmd mặc định OFF, index có điều kiện lọc cần ON
GO
CREATE UNIQUE INDEX UQ_CTHD_MaVe ON tblChiTietHoaDon(MaVe) WHERE MaVe IS NOT NULL
GO
CREATE TABLE tblGiaoDichThanhToan (
    MaGD INT IDENTITY PRIMARY KEY,
    MaHD INT NOT NULL CONSTRAINT FK_GiaoDich_HoaDon FOREIGN KEY REFERENCES tblHoaDon(MaHD),
    LoaiGD VARCHAR(10) NOT NULL CHECK (LoaiGD IN ('PAY','REFUND')),
    MaThamChieu VARCHAR(50) NOT NULL UNIQUE,   -- vnp_TxnRef, mới cho mỗi lần thử
    SoTien DECIMAL(18,0) NOT NULL CHECK (SoTien >= 0),
    TrangThai VARCHAR(20) NOT NULL CONSTRAINT CK_tblGiaoDich_TrangThai CHECK (TrangThai IN ('KHOI_TAO', 'THANH_CONG', 'THAT_BAI', 'HET_HAN')),
    MaGDCong VARCHAR(50) NULL,                 -- vnp_TransactionNo
    MaNganHang VARCHAR(20) NULL,
    MaPhanHoi VARCHAR(10) NULL,                -- vnp_ResponseCode / vnp_TransactionStatus
    DuLieuTho NVARCHAR(MAX) NULL,              -- query string / JSON nhận được, để đối soát
    ThoiDiemTao DATETIME NOT NULL DEFAULT GETDATE(),
    ThoiDiemCapNhat DATETIME NULL,
    UrlThanhToan VARCHAR(2000) NULL            -- link VNPAY đã ký của lần thử, để dùng lại
)
GO
CREATE TABLE tblChinhSachHoan (
    MaCS INT IDENTITY PRIMARY KEY,
    MaLoaiPT INT NOT NULL CONSTRAINT FK_ChinhSachHoan_LoaiPT FOREIGN KEY REFERENCES tblLoaiPhuongTien(MaLoaiPT),
    SoGioToiThieu INT NOT NULL CHECK (SoGioToiThieu >= 0),
    TyLeHoan DECIMAL(5,2) NOT NULL CHECK (TyLeHoan >= 0 AND TyLeHoan <= 1),
    CONSTRAINT UQ_ChinhSachHoan UNIQUE (MaLoaiPT, SoGioToiThieu)
)
GO
CREATE TABLE tblYeuCauHoanTien (
    MaYC INT IDENTITY PRIMARY KEY,
    MaHD INT NOT NULL UNIQUE CONSTRAINT FK_YeuCauHoan_HoaDon FOREIGN KEY REFERENCES tblHoaDon(MaHD),  -- mỗi đơn một yêu cầu
    SoTienHoan DECIMAL(18,0) NOT NULL CHECK (SoTienHoan >= 0),
    ChiTietTinh NVARCHAR(MAX) NOT NULL,        -- ảnh chụp cách tính từng vé lúc gửi (JSON)
    LyDo NVARCHAR(255) NOT NULL,
    TrangThai VARCHAR(20) NOT NULL CONSTRAINT CK_tblYeuCauHoan_TrangThai CHECK (TrangThai IN ('CHO_DUYET', 'DA_HOAN', 'TU_CHOI', 'LOI_CONG')),
    LyDoTuChoi NVARCHAR(255) NULL,
    MaNDXuLy INT NULL CONSTRAINT FK_YeuCauHoan_NguoiXuLy FOREIGN KEY REFERENCES tblNguoiDung(MaND),
    ThoiDiemGui DATETIME NOT NULL DEFAULT GETDATE(),
    ThoiDiemXuLy DATETIME NULL
)
GO
-- Chính sách hoàn theo mốc giờ trước giờ khởi hành. MaLoaiPT: 1 Máy bay, 2 Tàu hoả, 3 Xe khách.
INSERT INTO tblChinhSachHoan (MaLoaiPT, SoGioToiThieu, TyLeHoan) VALUES
(2, 24, 0.90), (2, 4, 0.80), (2, 0, 0),
(3, 4, 0.90), (3, 2, 0.70), (3, 0, 0),
(1, 24, 0.70), (1, 3, 0.50), (1, 0, 0)
GO
ALTER TABLE tblPhuongThucThanhToan ADD TrangThai BIT NOT NULL CONSTRAINT DF_tblPTTT_TrangThai DEFAULT 1
GO
UPDATE tblPhuongThucThanhToan SET TrangThai = 0 WHERE MaDinhDanh IN ('momo', 'zalopay')
INSERT INTO tblPhuongThucThanhToan (MaPTTT, MaDinhDanh, TenPTTT, HinhAnh, TyLeGiam, TrangThai) VALUES
(5, 'vnpayqr', N'VNPAY-QR', N'Content/img/Vi-VNPay.jpg', 0, 1)
UPDATE tblKhuyenMai SET TrangThai = 0 WHERE CodeKM = 'MOMO5'
GO
