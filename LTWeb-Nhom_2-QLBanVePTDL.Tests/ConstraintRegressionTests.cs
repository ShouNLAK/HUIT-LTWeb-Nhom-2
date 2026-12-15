using System;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class ConstraintRegressionTests : CsdlTestBase
    {
        [TestMethod]
        public void VnValidation_Phone_KiemTraDauSo()
        {
            Assert.IsTrue(VnValidation.IsValidPhone("0901234567"));
            Assert.IsTrue(VnValidation.IsValidPhone("02838161018"));
            Assert.IsFalse(VnValidation.IsValidPhone("0123456789"));
            Assert.IsFalse(VnValidation.IsValidPhone("090123456"));
            Assert.IsFalse(VnValidation.IsValidPhone(""));
        }

        [TestMethod]
        public void VnValidation_Cccd_ServerVaHtmlDongBoChan000000()
        {
            Assert.IsTrue(VnValidation.IsValidCccd("079095123456"));
            Assert.IsTrue(VnValidation.IsValidCccd("123456789"));
            Assert.IsFalse(VnValidation.IsValidCccd("079200000000"));
            Assert.IsFalse(VnValidation.IsValidCccd("000000000"));
            Assert.IsFalse(VnValidation.IsValidCccd("B1234567"));

            string htmlPattern = "^(" + VnValidation.HtmlCccdPattern + ")$";
            Assert.IsTrue(Regex.IsMatch("079095123456", htmlPattern));
            Assert.IsFalse(Regex.IsMatch("079200000000", htmlPattern));
            Assert.IsFalse(Regex.IsMatch("000000000", htmlPattern));
        }

        [TestMethod]
        public void VnValidation_Email_ChanDinhDangDiDang()
        {
            Assert.IsTrue(VnValidation.IsValidEmail("user@vietravelhub.vn"));
            Assert.IsTrue(VnValidation.IsValidEmail("a@b.vn"));
            Assert.IsFalse(VnValidation.IsValidEmail("a@b..c"));
            Assert.IsFalse(VnValidation.IsValidEmail("a@.vn"));
            Assert.IsFalse(VnValidation.IsValidEmail("a@b.vn."));
            Assert.IsFalse(VnValidation.IsValidEmail("a@b.c"));
            Assert.IsFalse(VnValidation.IsValidEmail("not-an-email"));
        }

        [TestMethod]
        public void VnValidation_FutureDate_VaMasking()
        {
            string norm;
            Assert.IsTrue(VnValidation.TryNormalizeFutureDate(DateTime.Today.ToString("yyyy-MM-dd"), out norm));
            Assert.IsTrue(VnValidation.TryNormalizeFutureDate(DateTime.Today.AddYears(1).ToString("yyyy-MM-dd"), out norm));
            Assert.IsFalse(VnValidation.TryNormalizeFutureDate("2020-01-01", out norm));
            Assert.IsFalse(VnValidation.TryNormalizeFutureDate(DateTime.Today.AddYears(2).AddDays(1).ToString("yyyy-MM-dd"), out norm));
            Assert.IsFalse(VnValidation.TryNormalizeFutureDate("abc", out norm));

            Assert.AreEqual("090****567", VnValidation.MaskPhone("0901234567"));
            Assert.AreEqual("********3456", VnValidation.MaskCccd("079095123456"));
            Assert.AreEqual("ab****@gmail.com", VnValidation.MaskEmail("abcdef@gmail.com"));
            Assert.AreEqual("N***** V** A*", VnValidation.MaskName("Nguyễn Văn An"));
        }

        [TestMethod]
        public void PasswordHasher_HashVerifyVaNangCapLegacy()
        {
            string h1 = PasswordHasher.HashPassword("Secret@123");
            string h2 = PasswordHasher.HashPassword("Secret@123");
            Assert.AreNotEqual(h1, h2);
            bool needsRehash;
            Assert.IsTrue(PasswordHasher.VerifyPassword(h1, "Secret@123", out needsRehash));
            Assert.IsFalse(needsRehash);
            Assert.IsFalse(PasswordHasher.VerifyPassword(h1, "WrongPass", out needsRehash));

            Assert.IsTrue(PasswordHasher.VerifyPassword("admin123", "admin123", out needsRehash));
            Assert.IsTrue(needsRehash);
            Assert.IsFalse(PasswordHasher.VerifyPassword("PBKDF2$999$bad$bad", "x", out needsRehash));
        }

        [TestMethod]
        public void SoDoCho_ChuanHoaHoaThuongVaDemChoChinhXac()
        {
            var flight = new tblChuyenDi { MaLoaiPT = 1, MaHang = 1, PhuongTien = "Airbus A321", GiaCoBan = 1500000m };
            var train = new tblChuyenDi { MaLoaiPT = 2, SoHieuChuyen = "SE1", PhuongTien = "SE", GiaCoBan = 800000m };
            var bus = new tblChuyenDi { MaLoaiPT = 3, PhuongTien = "Limousine 34", GiaCoBan = 300000m };

            Assert.IsTrue(SoDoCho.Tinh(flight, "2a").HopLe);
            Assert.IsFalse(SoDoCho.Tinh(flight, "3B").HopLe);
            Assert.IsTrue(SoDoCho.Tinh(train, "t1-3").HopLe);
            Assert.IsTrue(SoDoCho.Tinh(bus, "a01").HopLe);
            Assert.AreEqual(201, SoDoCho.TongSoChoTheoSoDo(flight));
            Assert.AreEqual(199, SoDoCho.TinhSoChoTrongThucTe(flight, new[] { "2A", "2a", "2C" }));
            Assert.AreEqual(240, SoDoCho.TongSoChoTheoSoDo(train));
            Assert.AreEqual(34, SoDoCho.TongSoChoTheoSoDo(bus));
        }

        [TestMethod]
        public void Cart_Them_ChanTrungGheKhacHoaThuong()
        {
            var cart = new Cart();
            cart.Them(new CartItem(1, "VN", "SGN - HAN", 2500000m, "Chỗ: 2A | Hạng: Thương gia", "flight", ""));
            cart.Them(new CartItem(1, "VN", "SGN - HAN", 2500000m, "Chỗ: 2a | Hạng: Thương gia", "flight", ""));
            Assert.AreEqual(1, cart.Items.Count);
        }

        [TestMethod]
        public void Csdl_TatCaHoaDonSeedDungCongThucTongTien()
        {
            using (var db = TaoDb())
            {
                var saiCongThuc = db.tblHoaDons
                    .Where(h => h.TongTien != h.TamTinh - h.GiamGia + h.PhiDichVu + h.ThueVAT)
                    .Select(h => h.MaDonHang)
                    .ToList();
                Assert.AreEqual(0, saiCongThuc.Count, "Đơn sai TongTien: " + string.Join(", ", saiCongThuc));

                var v9002 = db.tblHoaDons.Single(h => h.MaDonHang == "VTH-9002");
                Assert.AreEqual(2300000m, v9002.TamTinh);
                Assert.AreEqual(115000m, v9002.GiamGia);
                Assert.AreEqual(2185000m, v9002.TongTien);
            }
        }

        [TestMethod]
        public void Csdl_CheckConstraints_ChanDuLieuSai()
        {
            using (var db = TaoDb())
            {
                Assert.ThrowsException<SqlException>(() =>
                    db.Database.ExecuteSqlCommand(
                        "INSERT INTO tblHoaDon (MaDonHang, HoTenNguoiDat, SoDienThoai, Email, CCCD, TamTinh, GiamGia, PhiDichVu, ThueVAT, TongTien, MaPTTT, MaTinhTrang) " +
                        "VALUES ('BAD-TOTAL-CHK', N'Test', '0901234567', 't@t.vn', '079095123456', 100000, 10000, 0, 0, 100000, 1, 2)"));

                Assert.ThrowsException<SqlException>(() =>
                    db.Database.ExecuteSqlCommand(
                        "INSERT INTO tblGiaoDichThanhToan (MaHD, LoaiGD, MaThamChieu, SoTien, TrangThai) " +
                        "VALUES (1, 'PAY', 'BAD-STATUS-CHK', 100000, 'KHONG_HOP_LE')"));
            }
        }

        [TestMethod]
        public void SoDoCho_TatCaDongPhuongTienTrongDanhSach_TraVeDungSoCho()
        {
            Assert.AreEqual(176, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 1, MaHang = 1, PhuongTien = "Airbus A320" }));
            Assert.AreEqual(180, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 1, MaHang = 2, PhuongTien = "Airbus A320 Neo" }));
            Assert.AreEqual(201, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 1, MaHang = 1, PhuongTien = "Airbus A321" }));
            Assert.AreEqual(261, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 1, MaHang = 1, PhuongTien = "Airbus A350" }));
            Assert.AreEqual(262, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 1, MaHang = 1, PhuongTien = "Boeing 787-9 Dreamliner" }));
            Assert.AreEqual(267, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 1, MaHang = 1, PhuongTien = "Boeing 787-10 Dreamliner" }));
            Assert.AreEqual(98, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 1, MaHang = 3, PhuongTien = "Embraer E190" }));

            Assert.AreEqual(240, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 2, PhuongTien = "Đoàn tàu SE Thống Nhất" }));
            Assert.AreEqual(162, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 2, PhuongTien = "Đoàn tàu Hoa Phượng Đỏ" }));
            Assert.AreEqual(176, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 2, PhuongTien = "Đoàn tàu Du Lịch Sapa" }));

            Assert.AreEqual(40, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 3, PhuongTien = "Giường Nằm 40 Chỗ" }));
            Assert.AreEqual(34, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 3, PhuongTien = "Limousine VIP 34 Giường" }));
            Assert.AreEqual(22, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 3, PhuongTien = "Cabin Đơn VIP 22 Phòng" }));
            Assert.AreEqual(24, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 3, PhuongTien = "Cabin Đôi Cao Tốc 24 Phòng" }));
            Assert.AreEqual(20, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 3, PhuongTien = "Limousine Tràng An 20 Ghế VIP" }));
            Assert.AreEqual(11, SoDoCho.TongSoChoTheoSoDo(new tblChuyenDi { MaLoaiPT = 3, PhuongTien = "Limousine 11 Chỗ VIP" }));
        }

        [TestMethod]
        public void Csdl_TuyenDuongVaChuyenDiSeed_DongBoDiemDungHopLe()
        {
            using (var db = TaoDb())
            {
                var tuyenSaiHub = db.tblTuyenDuongs
                    .Where(t => (t.MaLoaiPT == 1 && (string.IsNullOrEmpty(t.tblDiaDiem.TenSanBay) || string.IsNullOrEmpty(t.tblDiaDiem1.TenSanBay)))
                             || (t.MaLoaiPT == 2 && (string.IsNullOrEmpty(t.tblDiaDiem.TenGaTau) || string.IsNullOrEmpty(t.tblDiaDiem1.TenGaTau)))
                             || (t.MaLoaiPT == 3 && (string.IsNullOrEmpty(t.tblDiaDiem.TenBenXe) || string.IsNullOrEmpty(t.tblDiaDiem1.TenBenXe))))
                    .Select(t => t.MaTuyenCode)
                    .ToList();
                Assert.AreEqual(0, tuyenSaiHub.Count, "Tuyến sai bến/ga/sân bay: " + string.Join(", ", tuyenSaiHub));

                var tuyenSet = db.tblTuyenDuongs
                    .Select(t => new { t.MaLoaiPT, t.MaDiemDi, t.MaDiemDen })
                    .ToList();
                var chuyenThieuTuyen = db.tblChuyenDis
                    .Select(c => new { c.MaChuyen, c.MaLoaiPT, c.MaDiemDi, c.MaDiemDen })
                    .ToList()
                    .Where(c => !tuyenSet.Any(t => t.MaLoaiPT == c.MaLoaiPT && t.MaDiemDi == c.MaDiemDi && t.MaDiemDen == c.MaDiemDen))
                    .Select(c => c.MaChuyen)
                    .ToList();
                Assert.AreEqual(0, chuyenThieuTuyen.Count, "Chuyến thiếu tuyến đường: " + string.Join(", ", chuyenThieuTuyen));
            }
        }
    }
}
