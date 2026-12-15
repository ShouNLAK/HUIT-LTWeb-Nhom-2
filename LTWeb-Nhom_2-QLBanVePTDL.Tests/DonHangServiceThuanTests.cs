using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class DonHangServiceThuanTests
    {
        private static List<tblChinhSachHoan> TaoChinhSachMau()
        {
            return new List<tblChinhSachHoan>
            {
                new tblChinhSachHoan { MaLoaiPT = 2, SoGioToiThieu = 24, TyLeHoan = 0.90m },
                new tblChinhSachHoan { MaLoaiPT = 2, SoGioToiThieu = 4, TyLeHoan = 0.80m },
                new tblChinhSachHoan { MaLoaiPT = 2, SoGioToiThieu = 0, TyLeHoan = 0m },
                new tblChinhSachHoan { MaLoaiPT = 3, SoGioToiThieu = 4, TyLeHoan = 0.90m },
                new tblChinhSachHoan { MaLoaiPT = 3, SoGioToiThieu = 2, TyLeHoan = 0.70m },
                new tblChinhSachHoan { MaLoaiPT = 3, SoGioToiThieu = 0, TyLeHoan = 0m },
                new tblChinhSachHoan { MaLoaiPT = 1, SoGioToiThieu = 24, TyLeHoan = 0.70m },
                new tblChinhSachHoan { MaLoaiPT = 1, SoGioToiThieu = 3, TyLeHoan = 0.50m },
                new tblChinhSachHoan { MaLoaiPT = 1, SoGioToiThieu = 0, TyLeHoan = 0m }
            };
        }

        [TestMethod]
        public void PhanBoThucTra_BaVeDongGia_TongDungBangTongTien()
        {
            var r = DonHangService.PhanBoThucTra(new[] { 300000m, 300000m, 300000m }, 900000m, 100000m, 800000m);

            CollectionAssert.AreEqual(new[] { 266667m, 266667m, 266666m }, r);
            Assert.AreEqual(800000m, r.Sum());
        }

        [TestMethod]
        public void PhanBoThucTra_KhongGiam_GiuNguyenGia()
        {
            var r = DonHangService.PhanBoThucTra(new[] { 500000m, 250000m }, 750000m, 0m, 750000m);

            CollectionAssert.AreEqual(new[] { 500000m, 250000m }, r);
        }

        [TestMethod]
        public void PhanBoThucTra_TamTinhBang0_TraVe0()
        {
            var r = DonHangService.PhanBoThucTra(new[] { 0m }, 0m, 0m, 0m);

            CollectionAssert.AreEqual(new[] { 0m }, r);
        }

        [TestMethod]
        public void LayTyLeHoan_TauHoa()
        {
            var csTau = TaoChinhSachMau().Where(c => c.MaLoaiPT == 2).ToList();

            Assert.AreEqual(0.90m, DonHangService.LayTyLeHoan(csTau, 30));
            Assert.AreEqual(0.90m, DonHangService.LayTyLeHoan(csTau, 24));
            Assert.AreEqual(0.80m, DonHangService.LayTyLeHoan(csTau, 23.9));
            Assert.AreEqual(0.80m, DonHangService.LayTyLeHoan(csTau, 4));
            Assert.AreEqual(0m, DonHangService.LayTyLeHoan(csTau, 3.99));
            Assert.AreEqual(0m, DonHangService.LayTyLeHoan(csTau, -1));
        }

        [TestMethod]
        public void LayTyLeHoan_XeKhach_2Gio()
        {
            var csXe = TaoChinhSachMau().Where(c => c.MaLoaiPT == 3).ToList();

            Assert.AreEqual(0.70m, DonHangService.LayTyLeHoan(csXe, 2));
        }

        [TestMethod]
        public void LayTyLeHoan_MayBay_3Gio()
        {
            var csMayBay = TaoChinhSachMau().Where(c => c.MaLoaiPT == 1).ToList();

            Assert.AreEqual(0.50m, DonHangService.LayTyLeHoan(csMayBay, 3));
        }

        [TestMethod]
        public void TinhTienHoan_HaiMucKhacNhau()
        {
            var now = new DateTime(2026, 12, 14, 10, 0, 0);
            var ves = new List<VeTinhHoan>
            {
                new VeTinhHoan { MaCTHD = 1, MaLoaiPT = 2, NgayKhoiHanh = now.AddHours(30), GiaVe = 400000m },
                new VeTinhHoan { MaCTHD = 2, MaLoaiPT = 2, NgayKhoiHanh = now.AddHours(5), GiaVe = 400000m }
            };

            var ketQua = DonHangService.TinhTienHoan(ves, 800000m, 0m, 800000m, TaoChinhSachMau(), now);

            Assert.AreEqual(2, ketQua.Count);
            Assert.AreEqual(360000m, ketQua[0].SoHoan);
            Assert.AreEqual(320000m, ketQua[1].SoHoan);
            Assert.AreEqual(680000m, ketQua.Sum(d => d.SoHoan));
        }

        [TestMethod]
        public void TinhTienHoan_Hoan100_DungBangTongTien()
        {
            var now = new DateTime(2026, 12, 14, 10, 0, 0);
            var ves = new List<VeTinhHoan>
            {
                new VeTinhHoan { MaCTHD = 1, MaLoaiPT = 2, NgayKhoiHanh = now.AddHours(10), GiaVe = 300000m },
                new VeTinhHoan { MaCTHD = 2, MaLoaiPT = 2, NgayKhoiHanh = now.AddHours(10), GiaVe = 300000m },
                new VeTinhHoan { MaCTHD = 3, MaLoaiPT = 2, NgayKhoiHanh = now.AddHours(10), GiaVe = 300000m }
            };
            var csGia = new List<tblChinhSachHoan>
            {
                new tblChinhSachHoan { MaLoaiPT = 2, SoGioToiThieu = 0, TyLeHoan = 1.0m }
            };

            var ketQua = DonHangService.TinhTienHoan(ves, 900000m, 100000m, 800000m, csGia, now);

            Assert.AreEqual(800000m, ketQua.Sum(d => d.SoHoan));
        }

        [TestMethod]
        public void TryDocNgayDi_DinhDangHienTai()
        {
            bool ok = DonHangService.TryDocNgayDi("Chỗ: 1A | Hạng: Phổ thông | Chuyến: VN123 | Ngày đi: 2026-12-20", out DateTime ngayDi);

            Assert.IsTrue(ok);
            Assert.AreEqual(new DateTime(2026, 12, 20), ngayDi);
        }

        [TestMethod]
        public void TryDocNgayDi_DinhDangDdMm()
        {
            bool ok = DonHangService.TryDocNgayDi("Chỗ: 1A | Ngày đi: 20/12/2026", out DateTime ngayDi);

            Assert.IsTrue(ok);
            Assert.AreEqual(new DateTime(2026, 12, 20), ngayDi);
        }

        [TestMethod]
        public void TryDocNgayDi_KhongCo()
        {
            Assert.IsFalse(DonHangService.TryDocNgayDi("Chỗ: 1A", out _));
            Assert.IsFalse(DonHangService.TryDocNgayDi(null, out _));
        }

        [TestMethod]
        public void TryGhepNgayKhoiHanh_CacDinhDang()
        {
            var ngay = new DateTime(2026, 12, 20);

            Assert.IsTrue(DonHangService.TryGhepNgayKhoiHanh(ngay, "06:00", out DateTime dt1));
            Assert.AreEqual(new DateTime(2026, 12, 20, 6, 0, 0), dt1);

            Assert.IsTrue(DonHangService.TryGhepNgayKhoiHanh(ngay, "7:05", out DateTime dt2));
            Assert.AreEqual(new DateTime(2026, 12, 20, 7, 5, 0), dt2);

            Assert.IsFalse(DonHangService.TryGhepNgayKhoiHanh(ngay, "25:00", out _));
        }

        [TestMethod]
        public void TaoMaNgauNhien_32KyTuHexKhongTrung()
        {
            var tapMa = new HashSet<string>();
            for (int i = 0; i < 1000; i++)
            {
                string ma = DonHangService.TaoMaNgauNhien();
                Assert.AreEqual(32, ma.Length);
                Assert.IsTrue(Regex.IsMatch(ma, "^[0-9A-F]{32}$"));
                Assert.IsTrue(tapMa.Add(ma));
            }
        }

        [TestMethod]
        public void TaoMaDonHang_DungDinhDang()
        {
            var now = new DateTime(2026, 12, 14, 9, 5, 3);
            string ma = DonHangService.TaoMaDonHang(now);

            Assert.IsTrue(Regex.IsMatch(ma, @"^VTH\d{12}[A-HJ-NP-Z2-9]{4}$"));
            Assert.IsTrue(ma.StartsWith("VTH261214090503", StringComparison.Ordinal));
        }

        [TestMethod]
        public void SoSanhAnToan_KiemTraDung()
        {
            Assert.IsTrue(DonHangService.SoSanhAnToan("abc", "abc"));
            Assert.IsFalse(DonHangService.SoSanhAnToan("abc", "abd"));
            Assert.IsFalse(DonHangService.SoSanhAnToan(null, "a"));
            Assert.IsFalse(DonHangService.SoSanhAnToan("a", null));
        }

        [TestMethod]
        public void TinhTrangDon_VaHangSoDonHangService_DungGiaTri()
        {
            Assert.AreEqual(1, TinhTrangDon.DaThanhToan);
            Assert.AreEqual(2, TinhTrangDon.ChoThanhToan);
            Assert.AreEqual(3, TinhTrangDon.DaHuy);
            Assert.AreEqual(4, TinhTrangDon.DaHoanTien);
            Assert.AreEqual(5, TinhTrangDon.ChoDuyetHoan);

            Assert.IsTrue(TinhTrangDon.GiuGhe(TinhTrangDon.DaThanhToan));
            Assert.IsTrue(TinhTrangDon.GiuGhe(TinhTrangDon.ChoThanhToan));
            Assert.IsTrue(TinhTrangDon.GiuGhe(TinhTrangDon.ChoDuyetHoan));
            Assert.IsFalse(TinhTrangDon.GiuGhe(TinhTrangDon.DaHuy));
            Assert.IsFalse(TinhTrangDon.GiuGhe(TinhTrangDon.DaHoanTien));

            Assert.AreEqual("Hết hạn giữ chỗ", DonHangService.LyDoHetHan);
            Assert.AreEqual(15, DonHangService.ThoiGianGiuChoPhut);
        }
    }
}
