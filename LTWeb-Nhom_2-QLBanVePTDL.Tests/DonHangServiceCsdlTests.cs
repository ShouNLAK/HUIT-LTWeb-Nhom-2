using System;
using System.Linq;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class DonHangServiceCsdlTests : CsdlTestBase
    {
        private static string TaoMaGheNgauNhien()
        {
            return "Z" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
        }

        private static int LayMaHangVeMau(QLBanVePTDLEntities db)
        {
            var chuyen = db.tblChuyenDis.Single(c => c.MaChuyenDi == ChuyenDiMau);
            return db.tblHangVes
                .Where(h => h.MaLoaiPT == chuyen.MaLoaiPT)
                .Select(h => h.MaHangVe)
                .OrderBy(m => m)
                .First();
        }

        private static tblNguoiDung TaoNguoiDungMau(QLBanVePTDLEntities db, int maVaiTro, bool trangThai)
        {
            string tag = Hex(8);
            var user = new tblNguoiDung
            {
                TenDangNhap = "test_" + tag,
                MatKhau = "hash",
                HoTen = "Test " + tag,
                Email = "test_" + tag + "@example.com",
                SoDienThoai = "09" + Guid.NewGuid().ToString("N").Substring(0, 8),
                CCCD = "099" + Guid.NewGuid().ToString("N").Substring(0, 9),
                NgaySinh = new DateTime(1995, 1, 1),
                GioiTinh = "Nam",
                DiaChi = "Test",
                AnhDaiDien = "default.png",
                MaVaiTro = maVaiTro,
                NgayTao = DateTime.Now,
                TrangThai = trangThai
            };
            db.tblNguoiDungs.Add(user);
            db.SaveChanges();
            return user;
        }

        private static void ThemGiaoDichKhoiTao(QLBanVePTDLEntities db, tblHoaDon hd)
        {
            db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
            {
                MaHD = hd.MaHD,
                LoaiGD = "PAY",
                MaThamChieu = "TEST" + Hex(20),
                SoTien = hd.TongTien,
                TrangThai = "KHOI_TAO",
                ThoiDiemTao = DateTime.Now,
                UrlThanhToan = "https://example.invalid/pay"
            });
            db.SaveChanges();
        }

        [TestMethod]
        public void ChuyenTrangThai_2Sang3_NhaGheVaGhiLyDo()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;

            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, DateTime.Now.AddMinutes(15), soGhe);
                maHD = hd.MaHD;

                bool ok = DonHangService.ChuyenTrangThai(db, maHD, 2, 3, "Khách huỷ");
                Assert.IsTrue(ok);
            }

            using (var db = TaoDb())
            {
                var hd = db.tblHoaDons.Single(h => h.MaHD == maHD);
                Assert.AreEqual(3, hd.MaTinhTrang);
                Assert.AreEqual("Khách huỷ", hd.LyDoHuy);
                Assert.IsFalse(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        [TestMethod]
        public void ChuyenTrangThai_GoiLanHai_TraFalse()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;

            using (var db = TaoDb())
            {
                maHD = TaoDonMau(db, 2, DateTime.Now.AddMinutes(15), soGhe).MaHD;
            }

            using (var db1 = TaoDb())
            {
                Assert.IsTrue(DonHangService.ChuyenTrangThai(db1, maHD, 2, 1));
            }

            using (var db2 = TaoDb())
            {
                Assert.IsFalse(DonHangService.ChuyenTrangThai(db2, maHD, 2, 1));
            }

            using (var db = TaoDb())
            {
                Assert.AreEqual(1, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void ChuyenTrangThai_3Sang4_KhongDungGhe()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;

            using (var db = TaoDb())
            {
                maHD = TaoDonMau(db, 3, null, soGhe).MaHD;
                var ghe = db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe);
                ghe.DaDat = true;
                db.SaveChanges();

                Assert.IsTrue(DonHangService.ChuyenTrangThai(db, maHD, 3, 4));
            }

            using (var db = TaoDb())
            {
                Assert.AreEqual(4, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
                Assert.IsTrue(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        [TestMethod]
        public void ChuyenTrangThai_ReloadEntityDangTheoDoi()
        {
            string soGhe = TaoMaGheNgauNhien();

            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, DateTime.Now.AddMinutes(15), soGhe);
                Assert.AreEqual(2, hd.MaTinhTrang);

                bool ok = DonHangService.ChuyenTrangThai(db, hd.MaHD, 2, 1);
                Assert.IsTrue(ok);
                Assert.AreEqual(1, hd.MaTinhTrang);
            }
        }

        [TestMethod]
        public void ChuyenTrangThai_TrongTransactionNgoai_RollbackHoanTac()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;

            using (var db = TaoDb())
            {
                maHD = TaoDonMau(db, 2, DateTime.Now.AddMinutes(15), soGhe).MaHD;
            }

            using (var db = TaoDb())
            {
                using (var tx = db.Database.BeginTransaction())
                {
                    bool ok = DonHangService.ChuyenTrangThai(db, maHD, 2, 3, "x");
                    Assert.IsTrue(ok);
                    tx.Rollback();
                }
            }

            using (var db = TaoDb())
            {
                var hd = db.tblHoaDons.Single(h => h.MaHD == maHD);
                Assert.AreEqual(2, hd.MaTinhTrang);
                Assert.IsTrue(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        [TestMethod]
        public void ChuyenTrangThai_KhongXaThayDoiDoDangCuaNguoiGoi()
        {
            string ghe1 = TaoMaGheNgauNhien();
            string ghe2 = TaoMaGheNgauNhien();
            int maHD1;
            int maHD2;
            string ghiChuBanDau;

            using (var db = TaoDb())
            {
                var hd1 = TaoDonMau(db, 2, DateTime.Now.AddMinutes(15), ghe1);
                var hd2 = TaoDonMau(db, 2, DateTime.Now.AddMinutes(15), ghe2);
                maHD1 = hd1.MaHD;
                maHD2 = hd2.MaHD;
                ghiChuBanDau = hd2.GhiChu;

                hd2.GhiChu = "Thay doi do dang chua luu";
                bool ok = DonHangService.ChuyenTrangThai(db, maHD1, 2, 3, "Huy don 1");
                Assert.IsTrue(ok);
            }

            using (var db = TaoDb())
            {
                var hd1 = db.tblHoaDons.Single(h => h.MaHD == maHD1);
                var hd2 = db.tblHoaDons.Single(h => h.MaHD == maHD2);
                Assert.AreEqual(3, hd1.MaTinhTrang);
                Assert.AreEqual(ghiChuBanDau, hd2.GhiChu);
            }
        }

        [TestMethod]
        public void ChuyenTrangThai_SoChoTrongDuocTinhLai()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;
            int tamSai;

            using (var db = TaoDb())
            {
                maHD = TaoDonMau(db, 2, DateTime.Now.AddMinutes(15), soGhe).MaHD;
                var chuyen = db.tblChuyenDis.Single(c => c.MaChuyenDi == ChuyenDiMau);
                var ghe = db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe);
                tamSai = chuyen.SoChoTrong == 0 ? 1 : 0;
                chuyen.SoChoTrong = tamSai;
                db.SaveChanges();

                bool ok = DonHangService.ChuyenTrangThai(db, maHD, 2, 3, "Huy tinh lai cho");
                Assert.IsTrue(ok);
                Assert.AreNotEqual(tamSai, chuyen.SoChoTrong);
                Assert.IsFalse(ghe.DaDat);
            }

            using (var db = TaoDb())
            {
                var chuyen = db.tblChuyenDis.AsNoTracking().Single(c => c.MaChuyenDi == ChuyenDiMau);
                var ghesDaDat = db.tblGhes
                    .AsNoTracking()
                    .Where(g => g.MaChuyenDi == ChuyenDiMau && g.DaDat)
                    .Select(g => g.SoGhe)
                    .ToList();
                int kyVong = SoDoCho.TinhSoChoTrongThucTe(chuyen, ghesDaDat);
                Assert.AreEqual(kyVong, chuyen.SoChoTrong);
            }
        }

        [TestMethod]
        public void GiuGhe_GheMoi_TaoDong()
        {
            string soGhe = TaoMaGheNgauNhien();

            using (var db = TaoDb())
            {
                int maHangVe = LayMaHangVeMau(db);
                bool ok = DonHangService.GiuGhe(db, ChuyenDiMau, soGhe, maHangVe);
                Assert.IsTrue(ok);
                db.SaveChanges();
            }

            using (var db = TaoDb())
            {
                var ghe = db.tblGhes.SingleOrDefault(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe);
                Assert.IsNotNull(ghe);
                Assert.IsTrue(ghe.DaDat);
            }
        }

        [TestMethod]
        public void GiuGhe_GheDaDat_TraFalse()
        {
            string soGhe = TaoMaGheNgauNhien();

            using (var db = TaoDb())
            {
                int maHangVe = LayMaHangVeMau(db);
                Assert.IsTrue(DonHangService.GiuGhe(db, ChuyenDiMau, soGhe, maHangVe));
                db.SaveChanges();
            }

            using (var db = TaoDb())
            {
                int maHangVe = LayMaHangVeMau(db);
                Assert.IsFalse(DonHangService.GiuGhe(db, ChuyenDiMau, soGhe, maHangVe));
            }
        }

        [TestMethod]
        public void GiuGhe_GheDangTrong_DatTrue()
        {
            string soGhe = TaoMaGheNgauNhien();

            using (var db = TaoDb())
            {
                TaoDonMau(db, 3, null, soGhe);
            }

            using (var db = TaoDb())
            {
                int maHangVe = LayMaHangVeMau(db);
                Assert.IsTrue(DonHangService.GiuGhe(db, ChuyenDiMau, soGhe, maHangVe));
                db.SaveChanges();
            }

            using (var db = TaoDb())
            {
                Assert.IsTrue(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        [TestMethod]
        public void XuLyDonHetHan_DonQuaHan_ChuyenSang3()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;

            using (var db = TaoDb())
            {
                maHD = TaoDonMau(db, 2, DateTime.Now.AddMinutes(-1), soGhe).MaHD;
                int soDon = DonHangService.XuLyDonHetHan(db);
                Assert.IsTrue(soDon >= 1);
            }

            using (var db = TaoDb())
            {
                var hd = db.tblHoaDons.Single(h => h.MaHD == maHD);
                Assert.AreEqual(3, hd.MaTinhTrang);
                Assert.AreEqual("Hết hạn giữ chỗ", hd.LyDoHuy);
                Assert.IsFalse(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        [TestMethod]
        public void XuLyDonHetHan_ConHan_KhongDoi()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;

            using (var db = TaoDb())
            {
                maHD = TaoDonMau(db, 2, DateTime.Now.AddMinutes(5), soGhe).MaHD;
                DonHangService.XuLyDonHetHan(db);
            }

            using (var db = TaoDb())
            {
                Assert.AreEqual(2, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
                Assert.IsTrue(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        [TestMethod]
        public void XuLyDonHetHan_BoQuaDonKhongCoHan()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;

            using (var db = TaoDb())
            {
                maHD = TaoDonMau(db, 2, null, soGhe).MaHD;
                DonHangService.XuLyDonHetHan(db);
            }

            using (var db = TaoDb())
            {
                Assert.AreEqual(2, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
            }
        }

        // querydr không rõ kết quả mãi (sandbox trả 99): quá hạn chờ thì vẫn huỷ để nhả ghế, giao dịch giữ KHOI_TAO.
        [TestMethod]
        public void XuLyDonHetHan_KhoiTaoQuaHanCho_VanHuy()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;
            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, DateTime.Now.AddMinutes(-(DonHangService.SoPhutChoKetQuaSauHetHan + 5)), soGhe);
                maHD = hd.MaHD;
                ThemGiaoDichKhoiTao(db, hd);
                bool daGoiKiem = false;
                DonHangService.XuLyDonHetHan(db, _ => { daGoiKiem = true; return false; });
                Assert.IsFalse(daGoiKiem);
            }
            using (var db = TaoDb())
            {
                Assert.AreEqual(3, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
                Assert.IsFalse(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
                Assert.AreEqual("KHOI_TAO", db.tblGiaoDichThanhToans.Single(g => g.MaHD == maHD).TrangThai);
            }
        }

        // Giao dịch đã THANH_CONG mà đơn còn 2 (lỗi giữa hai bước xác nhận): hết hạn thì đưa sang 1, không huỷ.
        [TestMethod]
        public void XuLyDonHetHan_DaCoPayThanhCong_ChuyenSang1()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;
            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, DateTime.Now.AddMinutes(-1), soGhe);
                maHD = hd.MaHD;
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD, LoaiGD = "PAY", MaThamChieu = hd.MaHD + "T" + Hex(12), SoTien = hd.TongTien,
                    TrangThai = "THANH_CONG", ThoiDiemTao = DateTime.Now.AddMinutes(-10)
                });
                db.SaveChanges();
                DonHangService.XuLyDonHetHan(db, _ => false);
            }
            using (var db = TaoDb())
            {
                Assert.AreEqual(1, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
                Assert.IsTrue(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        [TestMethod]
        public void XuLyDonHetHan_CoGiaoDichKhoiTao_KhongCoHamKiem_BoQua()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;

            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, DateTime.Now.AddMinutes(-1), soGhe);
                maHD = hd.MaHD;
                ThemGiaoDichKhoiTao(db, hd);

                DonHangService.XuLyDonHetHan(db);
            }

            using (var db = TaoDb())
            {
                Assert.AreEqual(2, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void XuLyDonHetHan_HamKiemTraFalse_BoQua()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;

            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, DateTime.Now.AddMinutes(-1), soGhe);
                maHD = hd.MaHD;
                ThemGiaoDichKhoiTao(db, hd);

                DonHangService.XuLyDonHetHan(db, _ => false);
            }

            using (var db = TaoDb())
            {
                Assert.AreEqual(2, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void XuLyDonHetHan_HamKiemTraTrue_ChuyenSang3()
        {
            string soGhe = TaoMaGheNgauNhien();
            int maHD;

            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, DateTime.Now.AddMinutes(-1), soGhe);
                maHD = hd.MaHD;
                ThemGiaoDichKhoiTao(db, hd);

                int soDon = DonHangService.XuLyDonHetHan(db, h => h.MaHD == maHD);
                Assert.IsTrue(soDon >= 1);
            }

            using (var db = TaoDb())
            {
                var hd = db.tblHoaDons.Single(h => h.MaHD == maHD);
                Assert.AreEqual(3, hd.MaTinhTrang);
                Assert.AreEqual("Hết hạn giữ chỗ", hd.LyDoHuy);
                Assert.IsFalse(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        [TestMethod]
        public void CoQuyenXem_TokenDung_True()
        {
            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, null, TaoMaGheNgauNhien());
                Assert.IsTrue(DonHangService.CoQuyenXem(db, hd, null, hd.MaTruyCap));
            }
        }

        [TestMethod]
        public void CoQuyenXem_TokenSai_False()
        {
            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, null, TaoMaGheNgauNhien());
                Assert.IsFalse(DonHangService.CoQuyenXem(db, hd, null, "SAI_" + hd.MaTruyCap));
            }
        }

        [TestMethod]
        public void CoQuyenXem_TokenNull_DonKhongCoMa_False()
        {
            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, null, TaoMaGheNgauNhien());
                hd.MaTruyCap = null;
                db.SaveChanges();

                Assert.IsFalse(DonHangService.CoQuyenXem(db, hd, null, null));
            }
        }

        [TestMethod]
        public void LaChuDon_VaLaNhanVien_KiemTraTrangThaiVaVaiTro()
        {
            using (var db = TaoDb())
            {
                var khach = TaoNguoiDungMau(db, 3, true);
                var khachKhoa = TaoNguoiDungMau(db, 3, false);
                var quanTri = TaoNguoiDungMau(db, 1, true);
                var nhanVien = TaoNguoiDungMau(db, 2, true);
                var nhanVienKhoa = TaoNguoiDungMau(db, 2, false);

                var hd = TaoDonMau(db, 1, null, TaoMaGheNgauNhien());
                hd.MaND = khach.MaND;
                db.SaveChanges();

                Assert.IsTrue(DonHangService.LaChuDon(db, hd, khach));
                Assert.IsFalse(DonHangService.LaChuDon(db, hd, nhanVien));
                Assert.IsFalse(DonHangService.LaChuDon(db, hd, null));

                var hdCuaKhachKhoa = TaoDonMau(db, 1, null, TaoMaGheNgauNhien());
                hdCuaKhachKhoa.MaND = khachKhoa.MaND;
                db.SaveChanges();
                Assert.IsFalse(DonHangService.LaChuDon(db, hdCuaKhachKhoa, khachKhoa));

                Assert.IsTrue(DonHangService.LaNhanVien(db, quanTri));
                Assert.IsTrue(DonHangService.LaNhanVien(db, nhanVien));
                Assert.IsFalse(DonHangService.LaNhanVien(db, nhanVienKhoa));
                Assert.IsFalse(DonHangService.LaNhanVien(db, khach));

                Assert.IsTrue(DonHangService.CoQuyenXem(db, hd, khach, null));
                Assert.IsTrue(DonHangService.CoQuyenXem(db, hd, nhanVien, null));
                Assert.IsFalse(DonHangService.CoQuyenXem(db, hd, nhanVienKhoa, null));
            }
        }
    }
}
