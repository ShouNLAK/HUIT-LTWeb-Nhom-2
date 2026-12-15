using System;
using System.Collections.Generic;
using System.Linq;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class SoatVeServiceTests : CsdlTestBase
    {
        private static string TaoMaGheSoat()
        {
            return "S" + Hex(6).ToUpperInvariant();
        }

        private static tblNguoiDung LayQuanTri(QLBanVePTDLEntities db)
        {
            return db.tblNguoiDungs.First(u => u.MaVaiTro == 1 && u.TrangThai);
        }

        private static tblNguoiDung LayNhanVien(QLBanVePTDLEntities db)
        {
            return db.tblNguoiDungs.First(u => u.MaVaiTro == 2 && u.TrangThai);
        }

        private static tblNguoiDung LayKhach(QLBanVePTDLEntities db)
        {
            return db.tblNguoiDungs.First(u => u.MaVaiTro == 3 && u.TrangThai);
        }

        private static DateTime CatGiay(DateTime dt)
        {
            return new DateTime(dt.Year, dt.Month, dt.Day, dt.Hour, dt.Minute, dt.Second);
        }

        private tblHoaDon TaoDonCoVe(QLBanVePTDLEntities db, int maTinhTrang, DateTime ngayKhoiHanh, params string[] ghe)
        {
            tblHoaDon hd = TaoDonMau(db, maTinhTrang, null, ghe);
            foreach (tblChiTietHoaDon ct in hd.tblChiTietHoaDons)
            {
                ct.MaVe = DonHangService.TaoMaNgauNhien();
                ct.NgayKhoiHanh = ngayKhoiHanh;
            }
            db.SaveChanges();
            return hd;
        }

        [TestMethod]
        public void KiemVaCheckIn_HopLe()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(1);

            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, ct.MaVe, ChuyenDiMau, ngayKhoiHanh.Date, nhanVien, false, now);

                Assert.AreEqual(KetQuaSoatVe.HopLe, kq.KetQua);
                Assert.IsFalse(kq.NgoaiKhungGio);
                Assert.AreEqual(hd.MaDonHang, kq.MaDonHang);
                Assert.AreEqual(hd.HoTenNguoiDat, kq.HoTen);

                tblChiTietHoaDon ctSau = db.tblChiTietHoaDons.AsNoTracking().Single(c => c.MaCTHD == ct.MaCTHD);
                Assert.AreEqual(now, ctSau.ThoiDiemCheckIn);
                Assert.AreEqual(nhanVien.MaND, ctSau.MaNDCheckIn);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_QuetLai_BaoDaCheckIn()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(1);

            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                Assert.AreEqual(
                    KetQuaSoatVe.HopLe,
                    SoatVeService.KiemVaCheckIn(db, ct.MaVe, ChuyenDiMau, ngayKhoiHanh.Date, nhanVien, false, now).KetQua);

                KetQuaKiemVe kq2 = SoatVeService.KiemVaCheckIn(
                    db, ct.MaVe, ChuyenDiMau, ngayKhoiHanh.Date, nhanVien, false, ngayKhoiHanh.AddHours(2));

                Assert.AreEqual(KetQuaSoatVe.DaCheckIn, kq2.KetQua);
                StringAssert.Contains(kq2.ThongBao, nhanVien.HoTen);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_SaiChuyen()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(1);

            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                int chuyenKhac = db.tblChuyenDis.Where(c => c.MaChuyenDi != ChuyenDiMau).Select(c => c.MaChuyenDi).First();
                tblHoaDon hd = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, ct.MaVe, chuyenKhac, ngayKhoiHanh.Date, nhanVien, false, now);

                Assert.AreEqual(KetQuaSoatVe.SaiChuyen, kq.KetQua);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_SaiNgay()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(1);

            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, ct.MaVe, ChuyenDiMau, ngayKhoiHanh.Date.AddDays(1), nhanVien, false, now);

                Assert.AreEqual(KetQuaSoatVe.SaiNgay, kq.KetQua);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_ChuaToiGio()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(5);

            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, ct.MaVe, ChuyenDiMau, ngayKhoiHanh.Date, nhanVien, false, now);

                Assert.AreEqual(KetQuaSoatVe.ChuaToiGio, kq.KetQua);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_DaKhoiHanh()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddMinutes(-1);

            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, ct.MaVe, ChuyenDiMau, ngayKhoiHanh.Date, nhanVien, false, now);

                Assert.AreEqual(KetQuaSoatVe.DaKhoiHanh, kq.KetQua);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_KhongTimThay()
        {
            DateTime now = CatGiay(DateTime.Now);
            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, "MAVEKHONGCOTATCA" + Hex(8), ChuyenDiMau, now.Date, nhanVien, false, now);

                Assert.AreEqual(KetQuaSoatVe.KhongTimThay, kq.KetQua);
                Assert.AreEqual("Không tìm thấy vé có mã này.", kq.ThongBao);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_DonChoHoan_TuChoi()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(1);

            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonCoVe(db, 5, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, ct.MaVe, ChuyenDiMau, ngayKhoiHanh.Date, nhanVien, false, now);

                Assert.AreEqual(KetQuaSoatVe.DonChoHoan, kq.KetQua);
                Assert.AreEqual("Vé đang chờ hoàn tiền, không soát được.", kq.ThongBao);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_DonHuy_DonKhongHopLe()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(1);

            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonCoVe(db, 3, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, ct.MaVe, ChuyenDiMau, ngayKhoiHanh.Date, nhanVien, false, now);

                Assert.AreEqual(KetQuaSoatVe.DonKhongHopLe, kq.KetQua);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_QuanTriBoQuaKhungGio_HopLe()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(5);

            using (var db = TaoDb())
            {
                tblNguoiDung quanTri = LayQuanTri(db);
                tblHoaDon hd = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, ct.MaVe, ChuyenDiMau, ngayKhoiHanh.Date, quanTri, true, now);

                Assert.AreEqual(KetQuaSoatVe.HopLe, kq.KetQua);
                Assert.IsTrue(kq.NgoaiKhungGio);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_NhanVienBoQuaKhungGio_VanTuChoi()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(5);

            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, ct.MaVe, ChuyenDiMau, ngayKhoiHanh.Date, nhanVien, true, now);

                Assert.AreEqual(KetQuaSoatVe.ChuaToiGio, kq.KetQua);
            }
        }

        [TestMethod]
        public void KiemVaCheckIn_MaVeChuThuong_VanTimThay()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(1);

            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat());
                tblChiTietHoaDon ct = hd.tblChiTietHoaDons.Single();

                KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(
                    db, "  " + ct.MaVe.ToLowerInvariant() + " ", ChuyenDiMau, ngayKhoiHanh.Date, nhanVien, false, now);

                Assert.AreEqual(KetQuaSoatVe.HopLe, kq.KetQua);
            }
        }

        [TestMethod]
        public void DanhSachHanhKhach_DemDung()
        {
            using (var db = TaoDb())
            {
                tblNguoiDung nhanVien = LayNhanVien(db);
                DateTime ngay = new DateTime(2095, 1, 1);
                while (SoatVeService.DanhSachHanhKhach(db, ChuyenDiMau, ngay).Count > 0)
                {
                    ngay = ngay.AddDays(1);
                }

                DateTime ngayKhoiHanh = ngay.AddHours(10);
                DateTime now = ngayKhoiHanh.AddHours(-1);

                tblHoaDon hd1 = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat(), TaoMaGheSoat());
                tblHoaDon hd5 = TaoDonCoVe(db, 5, ngayKhoiHanh, TaoMaGheSoat());
                TaoDonCoVe(db, 3, ngayKhoiHanh, TaoMaGheSoat());

                string maVeCheckIn = hd1.tblChiTietHoaDons.First().MaVe;
                Assert.AreEqual(
                    KetQuaSoatVe.HopLe,
                    SoatVeService.KiemVaCheckIn(db, maVeCheckIn, ChuyenDiMau, ngay, nhanVien, false, now).KetQua);

                List<HanhKhachSoat> ds = SoatVeService.DanhSachHanhKhach(db, ChuyenDiMau, ngay);

                Assert.AreEqual(3, ds.Count);
                Assert.AreEqual(1, ds.Count(x => x.ThoiDiemCheckIn.HasValue));
                Assert.IsTrue(ds.Any(x => x.MaDonHang == hd5.MaDonHang));
            }
        }

        [TestMethod]
        public void GuiYeuCau_SauCheckIn_NemLoi()
        {
            DateTime now = CatGiay(DateTime.Now);
            DateTime ngayKhoiHanh = now.AddHours(2);

            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonCoVe(db, 1, ngayKhoiHanh, TaoMaGheSoat());
                hd.MaND = khach.MaND;
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD,
                    LoaiGD = "PAY",
                    MaThamChieu = hd.MaHD + "T" + Hex(12),
                    SoTien = hd.TongTien,
                    TrangThai = "THANH_CONG",
                    MaGDCong = "GD" + hd.MaHD,
                    ThoiDiemTao = now.AddHours(-1),
                    ThoiDiemCapNhat = now.AddHours(-1)
                });
                db.SaveChanges();

                string maVe = hd.tblChiTietHoaDons.Single().MaVe;
                Assert.AreEqual(
                    KetQuaSoatVe.HopLe,
                    SoatVeService.KiemVaCheckIn(db, maVe, ChuyenDiMau, ngayKhoiHanh.Date, nhanVien, false, now).KetQua);

                var svc = new HoanTienService(db, null, "127.0.0.1");
                var ex = Assert.ThrowsException<InvalidOperationException>(() =>
                    svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], now.AddMinutes(1)));
                Assert.AreEqual("Đã có vé check-in nên đơn không hoàn tiền được.", ex.Message);
            }
        }
    }
}
