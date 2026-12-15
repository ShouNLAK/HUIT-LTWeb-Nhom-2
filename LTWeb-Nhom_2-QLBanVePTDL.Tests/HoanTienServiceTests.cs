using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class HoanTienServiceTests : CsdlTestBase
    {
        private class LanGoiHoanTien
        {
            public string TxnRef { get; set; }
            public decimal SoTien { get; set; }
            public bool ToanPhan { get; set; }
            public string MaGDCong { get; set; }
            public DateTime NgayTaoGiaoDich { get; set; }
            public string NguoiTao { get; set; }
            public string OrderInfo { get; set; }
            public string Ip { get; set; }
        }

        private class VnpayGia : IVnpayApi
        {
            private readonly object _hoanLock = new object();

            public KetQuaHoan KetQuaHoanMacDinh { get; set; } = new KetQuaHoan
            {
                ThanhCong = true,
                MaGDCong = "REFUND001",
                MaPhanHoi = "00",
                DuLieuTho = "raw-refund-ok"
            };

            public int DoTreHoanMs { get; set; }

            public bool NemLoiHoan { get; set; }

            public Action TruocKhiTraHoan { get; set; }

            public List<LanGoiHoanTien> CacLanHoanTien { get; } = new List<LanGoiHoanTien>();

            public KetQuaTruyVan TruyVan(string txnRef, DateTime ngayTaoGiaoDich, string orderInfo, string ip)
            {
                throw new NotSupportedException();
            }

            public KetQuaHoan HoanTien(
                string txnRef,
                decimal soTien,
                bool toanPhan,
                string maGDCong,
                DateTime ngayTaoGiaoDich,
                string nguoiTao,
                string orderInfo,
                string ip)
            {
                if (DoTreHoanMs > 0)
                {
                    Thread.Sleep(DoTreHoanMs);
                }

                lock (_hoanLock)
                {
                    CacLanHoanTien.Add(new LanGoiHoanTien
                    {
                        TxnRef = txnRef,
                        SoTien = soTien,
                        ToanPhan = toanPhan,
                        MaGDCong = maGDCong,
                        NgayTaoGiaoDich = ngayTaoGiaoDich,
                        NguoiTao = nguoiTao,
                        OrderInfo = orderInfo,
                        Ip = ip
                    });
                }

                TruocKhiTraHoan?.Invoke();
                if (NemLoiHoan)
                {
                    throw new System.Net.WebException("timeout");
                }
                return KetQuaHoanMacDinh;
            }
        }

        private static string TaoMaGheHoan()
        {
            return "H" + Hex(6).ToUpperInvariant();
        }

        private static tblNguoiDung LayKhach(QLBanVePTDLEntities db)
        {
            return db.tblNguoiDungs.First(u => u.MaVaiTro == 3 && u.TrangThai);
        }

        private static tblNguoiDung LayNhanVien(QLBanVePTDLEntities db)
        {
            return db.tblNguoiDungs.First(u => u.MaVaiTro == 2 && u.TrangThai);
        }

        private static tblNguoiDung LayQuanTri(QLBanVePTDLEntities db)
        {
            return db.tblNguoiDungs.First(u => u.MaVaiTro == 1 && u.TrangThai);
        }

        private static KetQuaHoan KetQuaKhongRo()
        {
            return new KetQuaHoan { ThanhCong = false, KhongRo = true, MaPhanHoi = "94", ThongBao = "Yêu cầu đang được xử lý" };
        }

        // Tạo đơn 5 có một lần hoàn chưa rõ kết quả (REFUND H1 ở KHOI_TAO).
        private tblYeuCauHoanTien TaoYeuCauChoDoiSoat(QLBanVePTDLEntities db, VnpayGia api, string ghe, out tblHoaDon hd)
        {
            tblNguoiDung khach = LayKhach(db);
            hd = TaoDonDaTra(db, khach.MaND, ghe);
            api.KetQuaHoanMacDinh = KetQuaKhongRo();
            var svc = new HoanTienService(db, api, "127.0.0.1");
            tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], DateTime.Now);
            Assert.AreEqual(KetQuaDuyetHoan.DangXuLy, svc.Duyet(yc.MaYC, LayNhanVien(db), out _));
            return yc;
        }

        private tblHoaDon TaoDonDaTra(QLBanVePTDLEntities db, int maND, params string[] ghe)
        {
            DateTime now = DateTime.Now;
            DateTime thoiDiemTao = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second).AddHours(-1);

            tblHoaDon hd = TaoDonMau(db, 1, null, ghe);
            hd.MaND = maND;

            foreach (tblChiTietHoaDon ct in hd.tblChiTietHoaDons)
            {
                ct.MaVe = DonHangService.TaoMaNgauNhien();
            }

            db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
            {
                MaHD = hd.MaHD,
                LoaiGD = "PAY",
                MaThamChieu = hd.MaHD + "T" + Hex(12),
                SoTien = hd.TongTien,
                TrangThai = "THANH_CONG",
                MaGDCong = "GD" + hd.MaHD,
                ThoiDiemTao = thoiDiemTao,
                ThoiDiemCapNhat = thoiDiemTao
            });

            db.SaveChanges();
            return hd;
        }

        private static tblHoaDon TaoDonTrongBoNho(DateTime now)
        {
            var hd = new tblHoaDon
            {
                MaHD = 1,
                MaDonHang = "VTH2612150001",
                MaND = 10,
                MaTinhTrang = 1,
                TamTinh = 500000m,
                TongTien = 500000m
            };
            hd.tblChiTietHoaDons.Add(new tblChiTietHoaDon
            {
                MaCTHD = 1,
                MaHD = 1,
                MaChuyenDi = 1,
                MaVe = "VE123456",
                NgayKhoiHanh = now.AddHours(10),
                ThanhTien = 500000m
            });
            hd.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
            {
                MaGD = 1,
                MaHD = 1,
                LoaiGD = "PAY",
                TrangThai = "THANH_CONG",
                MaThamChieu = "1T123",
                SoTien = 500000m,
                ThoiDiemTao = now.AddHours(-1)
            });
            return hd;
        }

        [TestMethod]
        public void LyDoKhongDuDieuKien_DuDieuKien()
        {
            DateTime now = new DateTime(2026, 12, 15, 10, 0, 0);
            tblHoaDon hd = TaoDonTrongBoNho(now);

            Assert.IsNull(HoanTienService.LyDoKhongDuDieuKien(hd, true, now));
        }

        [TestMethod]
        public void LyDoKhongDuDieuKien_KhongPhaiChuDon()
        {
            DateTime now = new DateTime(2026, 12, 15, 10, 0, 0);
            tblHoaDon hd = TaoDonTrongBoNho(now);

            Assert.AreEqual(
                "Chỉ tài khoản đã đặt đơn mới gửi được yêu cầu hoàn tiền.",
                HoanTienService.LyDoKhongDuDieuKien(hd, false, now));
        }

        [TestMethod]
        public void LyDoKhongDuDieuKien_Don2()
        {
            DateTime now = new DateTime(2026, 12, 15, 10, 0, 0);
            tblHoaDon hd = TaoDonTrongBoNho(now);
            hd.MaTinhTrang = 2;

            Assert.AreEqual(
                "Chỉ đơn đã thanh toán mới yêu cầu hoàn tiền được.",
                HoanTienService.LyDoKhongDuDieuKien(hd, true, now));
        }

        [TestMethod]
        public void LyDoKhongDuDieuKien_DaCoYeuCau()
        {
            DateTime now = new DateTime(2026, 12, 15, 10, 0, 0);
            tblHoaDon hd = TaoDonTrongBoNho(now);
            hd.tblYeuCauHoanTiens.Add(new tblYeuCauHoanTien { MaYC = 1, MaHD = 1, TrangThai = HoanTienService.ChoDuyet });

            Assert.AreEqual(
                "Đơn đã gửi yêu cầu hoàn một lần.",
                HoanTienService.LyDoKhongDuDieuKien(hd, true, now));
        }

        [TestMethod]
        public void LyDoKhongDuDieuKien_VeThieuMaVe()
        {
            DateTime now = new DateTime(2026, 12, 15, 10, 0, 0);
            tblHoaDon hd = TaoDonTrongBoNho(now);
            hd.tblChiTietHoaDons.First().MaVe = null;

            Assert.AreEqual(
                "Đơn đặt trước khi có vé điện tử, vui lòng liên hệ tổng đài để hoàn tiền.",
                HoanTienService.LyDoKhongDuDieuKien(hd, true, now));
        }

        [TestMethod]
        public void LyDoKhongDuDieuKien_KhongCoPay()
        {
            DateTime now = new DateTime(2026, 12, 15, 10, 0, 0);
            tblHoaDon hd = TaoDonTrongBoNho(now);
            hd.tblGiaoDichThanhToans.Clear();

            Assert.AreEqual(
                "Đơn không có giao dịch VNPAY thành công nên không hoàn qua hệ thống được.",
                HoanTienService.LyDoKhongDuDieuKien(hd, true, now));
        }

        [TestMethod]
        public void LyDoKhongDuDieuKien_CoVeCheckIn()
        {
            DateTime now = new DateTime(2026, 12, 15, 10, 0, 0);
            tblHoaDon hd = TaoDonTrongBoNho(now);
            hd.tblChiTietHoaDons.First().ThoiDiemCheckIn = now.AddMinutes(-5);

            Assert.AreEqual(
                "Đã có vé check-in nên đơn không hoàn tiền được.",
                HoanTienService.LyDoKhongDuDieuKien(hd, true, now));
        }

        [TestMethod]
        public void LyDoKhongDuDieuKien_DaQuaGioKhoiHanh()
        {
            DateTime now = new DateTime(2026, 12, 15, 10, 0, 0);
            tblHoaDon hd = TaoDonTrongBoNho(now);
            hd.tblChiTietHoaDons.First().NgayKhoiHanh = now;

            Assert.AreEqual(
                "Đã qua giờ khởi hành nên không thể yêu cầu hoàn tiền.",
                HoanTienService.LyDoKhongDuDieuKien(hd, true, now));
        }

        [TestMethod]
        public void GuiYeuCau_DuDieuKien_Sang5()
        {
            DateTime now = DateTime.Now;
            string ghe1 = TaoMaGheHoan();
            string ghe2 = TaoMaGheHoan();

            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, ghe1, ghe2);
                int maLoaiPT = db.tblChuyenDis.Single(c => c.MaChuyenDi == ChuyenDiMau).MaLoaiPT;
                List<tblChinhSachHoan> chinhSach = db.tblChinhSachHoans.ToList();

                var ves = hd.tblChiTietHoaDons
                    .OrderBy(c => c.MaCTHD)
                    .Select(c => new VeTinhHoan
                    {
                        MaCTHD = c.MaCTHD,
                        MaLoaiPT = maLoaiPT,
                        NgayKhoiHanh = c.NgayKhoiHanh.Value,
                        GiaVe = c.ThanhTien
                    })
                    .ToList();
                decimal kyVong = DonHangService.TinhTienHoan(ves, hd.TamTinh, hd.GiamGia, hd.TongTien, chinhSach, now)
                    .Sum(d => d.SoHoan);

                var svc = new HoanTienService(db, new VnpayGia(), "127.0.0.1");
                List<DongTinhHoan> bang = svc.TinhBangHoan(hd, now);
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], now);

                Assert.IsNotNull(yc);
                Assert.IsTrue(yc.MaYC > 0);
                Assert.AreEqual(HoanTienService.ChoDuyet, yc.TrangThai);
                Assert.AreEqual(bang.Sum(d => d.SoHoan), yc.SoTienHoan);
                Assert.AreEqual(kyVong, yc.SoTienHoan);
                Assert.AreEqual(2, JArray.Parse(yc.ChiTietTinh).Count);
                Assert.AreEqual(5, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.IsTrue(db.tblGhes.AsNoTracking().Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == ghe1).DaDat);
                Assert.IsTrue(db.tblGhes.AsNoTracking().Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == ghe2).DaDat);
            }
        }

        [TestMethod]
        public void GuiYeuCau_GuiLanHai_NemLoi()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());
                var svc = new HoanTienService(db, new VnpayGia(), "127.0.0.1");

                svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[1], now);

                var ex = Assert.ThrowsException<InvalidOperationException>(() =>
                    svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[1], now.AddMinutes(1)));
                Assert.IsFalse(string.IsNullOrWhiteSpace(ex.Message));
            }
        }

        [TestMethod]
        public void GuiYeuCau_LyDoNgoaiDanhSach_NemLoi()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());
                var svc = new HoanTienService(db, new VnpayGia(), "127.0.0.1");

                Assert.ThrowsException<InvalidOperationException>(() =>
                    svc.GuiYeuCau(hd.MaHD, khach, "Lý do tự chế", now));
            }
        }

        [TestMethod]
        public void GuiYeuCau_KhongPhaiChuDon_NemLoi()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());
                var svc = new HoanTienService(db, new VnpayGia(), "127.0.0.1");

                var ex = Assert.ThrowsException<InvalidOperationException>(() =>
                    svc.GuiYeuCau(hd.MaHD, nhanVien, HoanTienService.CacLyDo[0], now));
                Assert.AreEqual("Chỉ tài khoản đã đặt đơn mới gửi được yêu cầu hoàn tiền.", ex.Message);
            }
        }

        [TestMethod]
        public void Duyet_ThanhCong_Sang4_NhaGhe()
        {
            DateTime now = DateTime.Now;
            string ghe = TaoMaGheHoan();

            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, ghe);
                string maThamChieuGoc = db.tblGiaoDichThanhToans
                    .Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY" && g.TrangThai == "THANH_CONG")
                    .MaThamChieu;

                var api = new VnpayGia();
                var svc = new HoanTienService(db, api, "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], now);

                KetQuaDuyetHoan kq = svc.Duyet(yc.MaYC, nhanVien, out string thongBao);

                Assert.AreEqual(KetQuaDuyetHoan.DaHoan, kq);
                Assert.IsFalse(string.IsNullOrWhiteSpace(thongBao));
                Assert.AreEqual(4, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);

                tblYeuCauHoanTien ycSau = db.tblYeuCauHoanTiens.AsNoTracking().Single(y => y.MaYC == yc.MaYC);
                Assert.AreEqual(HoanTienService.DaHoan, ycSau.TrangThai);
                Assert.AreEqual(nhanVien.MaND, ycSau.MaNDXuLy);
                Assert.IsNotNull(ycSau.ThoiDiemXuLy);

                tblGiaoDichThanhToan gdHoan = db.tblGiaoDichThanhToans.AsNoTracking()
                    .Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND");
                Assert.AreEqual(maThamChieuGoc + "H1", gdHoan.MaThamChieu);
                Assert.AreEqual("THANH_CONG", gdHoan.TrangThai);

                Assert.AreEqual(1, api.CacLanHoanTien.Count);
                Assert.AreEqual(ycSau.SoTienHoan, api.CacLanHoanTien[0].SoTien);
                Assert.IsFalse(api.CacLanHoanTien[0].ToanPhan);
                Assert.IsFalse(db.tblGhes.AsNoTracking().Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == ghe).DaDat);
            }
        }

        [TestMethod]
        public void Duyet_LoiCong_GiuNguyen5_ThuLaiDuoc()
        {
            DateTime now = DateTime.Now;
            string ghe = TaoMaGheHoan();

            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, ghe);
                string maThamChieuGoc = db.tblGiaoDichThanhToans
                    .Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY" && g.TrangThai == "THANH_CONG")
                    .MaThamChieu;

                var api = new VnpayGia
                {
                    KetQuaHoanMacDinh = new KetQuaHoan
                    {
                        ThanhCong = false,
                        MaPhanHoi = "99",
                        ThongBao = "Loi he thong",
                        DuLieuTho = "raw-fail-99"
                    }
                };
                var svc = new HoanTienService(db, api, "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[2], now);

                KetQuaDuyetHoan kq1 = svc.Duyet(yc.MaYC, nhanVien, out string thongBao1);

                Assert.AreEqual(KetQuaDuyetHoan.LoiCong, kq1);
                StringAssert.Contains(thongBao1, "99");
                Assert.AreEqual(5, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.AreEqual(HoanTienService.LoiCong, db.tblYeuCauHoanTiens.AsNoTracking().Single(y => y.MaYC == yc.MaYC).TrangThai);
                Assert.IsTrue(db.tblGhes.AsNoTracking().Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == ghe).DaDat);

                tblGiaoDichThanhToan refund1 = db.tblGiaoDichThanhToans.AsNoTracking()
                    .Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND");
                Assert.AreEqual(maThamChieuGoc + "H1", refund1.MaThamChieu);
                Assert.AreEqual("THAT_BAI", refund1.TrangThai);

                api.KetQuaHoanMacDinh = new KetQuaHoan
                {
                    ThanhCong = true,
                    MaGDCong = "REFUND002",
                    MaPhanHoi = "00",
                    DuLieuTho = "raw-ok"
                };

                KetQuaDuyetHoan kq2 = svc.Duyet(yc.MaYC, nhanVien, out string thongBao2);

                Assert.AreEqual(KetQuaDuyetHoan.DaHoan, kq2);
                Assert.IsFalse(string.IsNullOrWhiteSpace(thongBao2));
                Assert.AreEqual(4, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                tblGiaoDichThanhToan refund2 = db.tblGiaoDichThanhToans.AsNoTracking()
                    .Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND" && g.MaThamChieu == maThamChieuGoc + "H2");
                Assert.AreEqual("THANH_CONG", refund2.TrangThai);
                Assert.IsFalse(db.tblGhes.AsNoTracking().Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == ghe).DaDat);
            }
        }

        [TestMethod]
        public void Duyet_GoiLanHai_KhongHoanTrung()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());

                var api = new VnpayGia();
                var svc = new HoanTienService(db, api, "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], now);

                Assert.AreEqual(KetQuaDuyetHoan.DaHoan, svc.Duyet(yc.MaYC, nhanVien, out _));
                Assert.AreEqual(KetQuaDuyetHoan.KhongHopLe, svc.Duyet(yc.MaYC, nhanVien, out _));
                Assert.AreEqual(1, api.CacLanHoanTien.Count);
            }
        }

        [TestMethod]
        public void Duyet_HaiLuongSongSong_ChiHoanMotLan()
        {
            DateTime now = DateTime.Now;
            int maYC;
            int maHD;
            tblNguoiDung nhanVien;

            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());
                maHD = hd.MaHD;
                var svcTao = new HoanTienService(db, new VnpayGia(), "127.0.0.1");
                maYC = svcTao.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], now).MaYC;
            }

            var api = new VnpayGia { DoTreHoanMs = 500 };
            using (var barrier = new Barrier(2))
            {
                Task<KetQuaDuyetHoan> t1 = Task.Run(() =>
                {
                    using (var db1 = TaoDb())
                    {
                        var svc1 = new HoanTienService(db1, api, "127.0.0.1");
                        barrier.SignalAndWait(TimeSpan.FromSeconds(10));
                        return svc1.Duyet(maYC, nhanVien, out _);
                    }
                });

                Task<KetQuaDuyetHoan> t2 = Task.Run(() =>
                {
                    using (var db2 = TaoDb())
                    {
                        var svc2 = new HoanTienService(db2, api, "127.0.0.1");
                        barrier.SignalAndWait(TimeSpan.FromSeconds(10));
                        return svc2.Duyet(maYC, nhanVien, out _);
                    }
                });

                Task.WaitAll(t1, t2);
                var ketQuas = new[] { t1.Result, t2.Result };
                Assert.IsTrue(ketQuas.Contains(KetQuaDuyetHoan.DaHoan));
                Assert.IsTrue(ketQuas.Any(k => k == KetQuaDuyetHoan.DangXuLy || k == KetQuaDuyetHoan.KhongHopLe));
            }

            Assert.AreEqual(1, api.CacLanHoanTien.Count);
            using (var db = TaoDb())
            {
                Assert.AreEqual(4, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
            }
        }

        // Khách trả hai lần: giao dịch sớm hơn đã được hoàn tự động (hậu tố R), hoàn theo yêu cầu phải dùng giao dịch còn lại.
        [TestMethod]
        public void Duyet_TraHaiLan_DungGiaoDichChuaHoanTuDong()
        {
            DateTime now = DateTime.Now;
            string ghe = TaoMaGheHoan();

            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, ghe);
                tblGiaoDichThanhToan gdDaHoan = db.tblGiaoDichThanhToans
                    .Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY");
                gdDaHoan.ThoiDiemTao = gdDaHoan.ThoiDiemTao.AddMinutes(-5);
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD,
                    LoaiGD = "REFUND",
                    MaThamChieu = gdDaHoan.MaThamChieu + "R1",
                    SoTien = gdDaHoan.SoTien,
                    TrangThai = "THANH_CONG",
                    ThoiDiemTao = now.AddMinutes(-30)
                });
                var gdConHieuLuc = new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD,
                    LoaiGD = "PAY",
                    MaThamChieu = hd.MaHD + "T" + Hex(12),
                    SoTien = hd.TongTien,
                    TrangThai = "THANH_CONG",
                    MaGDCong = "GDCONLAI",
                    ThoiDiemTao = gdDaHoan.ThoiDiemTao.AddMinutes(2)
                };
                db.tblGiaoDichThanhToans.Add(gdConHieuLuc);
                db.SaveChanges();

                var api = new VnpayGia();
                var svc = new HoanTienService(db, api, "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], now);

                Assert.AreEqual(KetQuaDuyetHoan.DaHoan, svc.Duyet(yc.MaYC, nhanVien, out _));
                Assert.AreEqual(1, api.CacLanHoanTien.Count);
                Assert.AreEqual(gdConHieuLuc.MaThamChieu, api.CacLanHoanTien[0].TxnRef);
                Assert.AreEqual("GDCONLAI", api.CacLanHoanTien[0].MaGDCong);
            }
        }

        [TestMethod]
        public void Duyet_KetQuaKhongRo_GiuKhoiTao_ChanThuLaiVaTuChoi()
        {
            string ghe = TaoMaGheHoan();
            using (var db = TaoDb())
            {
                var api = new VnpayGia();
                tblYeuCauHoanTien yc = TaoYeuCauChoDoiSoat(db, api, ghe, out tblHoaDon hd);
                tblNguoiDung nhanVien = LayNhanVien(db);
                var svc = new HoanTienService(db, api, "127.0.0.1");

                tblGiaoDichThanhToan refund = db.tblGiaoDichThanhToans.AsNoTracking()
                    .Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND");
                Assert.AreEqual("KHOI_TAO", refund.TrangThai);
                Assert.AreEqual("94", refund.MaPhanHoi);
                Assert.AreEqual(HoanTienService.ChoDuyet, db.tblYeuCauHoanTiens.AsNoTracking().Single(y => y.MaYC == yc.MaYC).TrangThai);
                Assert.AreEqual(5, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);

                api.KetQuaHoanMacDinh = new KetQuaHoan { ThanhCong = true, MaGDCong = "R2", MaPhanHoi = "00" };
                Assert.AreEqual(KetQuaDuyetHoan.DangXuLy, svc.Duyet(yc.MaYC, nhanVien, out _));
                Assert.IsFalse(svc.TuChoi(yc.MaYC, nhanVien, "Không thuộc diện hỗ trợ", out _));
                Assert.AreEqual(1, api.CacLanHoanTien.Count);
                Assert.AreEqual(5, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void Duyet_ApiNemLoi_GiuKhoiTao()
        {
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());
                var api = new VnpayGia { NemLoiHoan = true };
                var svc = new HoanTienService(db, api, "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], DateTime.Now);

                Assert.AreEqual(KetQuaDuyetHoan.DangXuLy, svc.Duyet(yc.MaYC, LayNhanVien(db), out string thongBao));
                // Thông báo chỉ mã PAY gốc (vnp_TxnRef thật gửi VNPAY), không phải mã nội bộ có hậu tố H.
                string maPay = db.tblGiaoDichThanhToans.AsNoTracking().Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY").MaThamChieu;
                StringAssert.Contains(thongBao, "mã giao dịch " + maPay + " ");
                Assert.AreEqual("KHOI_TAO", db.tblGiaoDichThanhToans.AsNoTracking()
                    .Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND").TrangThai);
            }
        }

        [TestMethod]
        public void DoiSoatHoanThuCong_DaHoan_Sang4()
        {
            string ghe = TaoMaGheHoan();
            using (var db = TaoDb())
            {
                var api = new VnpayGia();
                tblYeuCauHoanTien yc = TaoYeuCauChoDoiSoat(db, api, ghe, out tblHoaDon hd);
                int maGD = db.tblGiaoDichThanhToans.Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND").MaGD;
                var svc = new HoanTienService(db, null, "127.0.0.1");

                bool ok = svc.DoiSoatHoanThuCong(maGD, LayQuanTri(db), true, DateTime.Now.AddMinutes(15), out string thongBao);

                Assert.IsTrue(ok, thongBao);
                Assert.AreEqual(4, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.AreEqual(HoanTienService.DaHoan, db.tblYeuCauHoanTiens.AsNoTracking().Single(y => y.MaYC == yc.MaYC).TrangThai);
                Assert.AreEqual("THANH_CONG", db.tblGiaoDichThanhToans.AsNoTracking().Single(g => g.MaGD == maGD).TrangThai);
                Assert.IsFalse(db.tblGhes.AsNoTracking().Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == ghe).DaDat);
                Assert.IsFalse(svc.DoiSoatHoanThuCong(maGD, LayQuanTri(db), false, DateTime.Now.AddMinutes(15), out _));
            }
        }

        [TestMethod]
        public void DoiSoatHoanThuCong_ChuaHoan_ChoThuLai()
        {
            using (var db = TaoDb())
            {
                var api = new VnpayGia();
                tblYeuCauHoanTien yc = TaoYeuCauChoDoiSoat(db, api, TaoMaGheHoan(), out tblHoaDon hd);
                tblGiaoDichThanhToan gd1 = db.tblGiaoDichThanhToans.AsNoTracking().Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND");

                var svc = new HoanTienService(db, api, "127.0.0.1");
                Assert.IsTrue(svc.DoiSoatHoanThuCong(gd1.MaGD, LayQuanTri(db), false, DateTime.Now.AddMinutes(15), out _));
                Assert.AreEqual("THAT_BAI", db.tblGiaoDichThanhToans.AsNoTracking().Single(g => g.MaGD == gd1.MaGD).TrangThai);
                Assert.AreEqual(HoanTienService.LoiCong, db.tblYeuCauHoanTiens.AsNoTracking().Single(y => y.MaYC == yc.MaYC).TrangThai);
                Assert.AreEqual(5, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);

                api.KetQuaHoanMacDinh = new KetQuaHoan { ThanhCong = true, MaGDCong = "R2", MaPhanHoi = "00" };
                Assert.AreEqual(KetQuaDuyetHoan.DaHoan, svc.Duyet(yc.MaYC, LayNhanVien(db), out _));
                Assert.AreEqual(2, api.CacLanHoanTien.Count);
                string maGoc = gd1.MaThamChieu.Substring(0, gd1.MaThamChieu.Length - 2);
                Assert.AreEqual("THANH_CONG", db.tblGiaoDichThanhToans.AsNoTracking().Single(g => g.MaThamChieu == maGoc + "H2").TrangThai);
            }
        }

        [TestMethod]
        public void DoiSoatHoanThuCong_VaiTro2_BiChan_QuaSom_False()
        {
            using (var db = TaoDb())
            {
                var api = new VnpayGia();
                TaoYeuCauChoDoiSoat(db, api, TaoMaGheHoan(), out tblHoaDon hd);
                int maGD = db.tblGiaoDichThanhToans.Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND").MaGD;
                var svc = new HoanTienService(db, null, "127.0.0.1");

                Assert.ThrowsException<UnauthorizedAccessException>(
                    () => svc.DoiSoatHoanThuCong(maGD, LayNhanVien(db), true, DateTime.Now.AddMinutes(15), out _));
                Assert.IsFalse(svc.DoiSoatHoanThuCong(maGD, LayQuanTri(db), true, DateTime.Now, out string thongBao));
                StringAssert.Contains(thongBao, "phút");
                Assert.AreEqual("KHOI_TAO", db.tblGiaoDichThanhToans.AsNoTracking().Single(g => g.MaGD == maGD).TrangThai);
                Assert.AreEqual(5, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
            }
        }

        // Hoàn tự động cho tiền về sau khi đơn đã huỷ (hậu tố R): xác nhận đã hoàn thì đơn 3 sang 4.
        [TestMethod]
        public void DoiSoatHoanThuCong_HoanTuDong_Don3Sang4()
        {
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 3, null, TaoMaGheHoan());
                string maPay = hd.MaHD + "T" + Hex(12);
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD, LoaiGD = "PAY", MaThamChieu = maPay, SoTien = hd.TongTien,
                    TrangThai = "THANH_CONG", ThoiDiemTao = DateTime.Now.AddHours(-1)
                });
                var gdR = new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD, LoaiGD = "REFUND", MaThamChieu = maPay + "R1", SoTien = hd.TongTien,
                    TrangThai = "KHOI_TAO", ThoiDiemTao = DateTime.Now.AddMinutes(-20)
                };
                db.tblGiaoDichThanhToans.Add(gdR);
                db.SaveChanges();

                var svc = new HoanTienService(db, null, "127.0.0.1");
                Assert.IsTrue(svc.DoiSoatHoanThuCong(gdR.MaGD, LayQuanTri(db), true, DateTime.Now, out string thongBao), thongBao);

                tblHoaDon hdSau = db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD);
                Assert.AreEqual(4, hdSau.MaTinhTrang);
                StringAssert.Contains(hdSau.LyDoHuy, "đã hoàn đủ");
                Assert.AreEqual("THANH_CONG", db.tblGiaoDichThanhToans.AsNoTracking().Single(g => g.MaGD == gdR.MaGD).TrangThai);
            }
        }

        // Lệnh gọi kéo dài, Quản trị viên đối soát "đã hoàn" trong lúc chờ; phản hồi lỗi đến muộn không được đè kết quả.
        [TestMethod]
        public void Duyet_PhanHoiMuonSauDoiSoat_KhongGhiDe()
        {
            string ghe = TaoMaGheHoan();
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, ghe);
                int maHD = hd.MaHD;
                var api = new VnpayGia
                {
                    KetQuaHoanMacDinh = new KetQuaHoan { ThanhCong = false, MaPhanHoi = "95", ThongBao = "Từ chối", DuLieuTho = "late-fail" },
                    TruocKhiTraHoan = () =>
                    {
                        using (var db2 = TaoDb())
                        {
                            int maGD = db2.tblGiaoDichThanhToans.Single(g => g.MaHD == maHD && g.LoaiGD == "REFUND").MaGD;
                            Assert.IsTrue(new HoanTienService(db2, null, "127.0.0.1")
                                .DoiSoatHoanThuCong(maGD, LayQuanTri(db2), true, DateTime.Now.AddMinutes(15), out _));
                        }
                    }
                };
                var svc = new HoanTienService(db, api, "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], DateTime.Now);

                Assert.AreEqual(KetQuaDuyetHoan.KhongHopLe, svc.Duyet(yc.MaYC, LayNhanVien(db), out string thongBao));
                StringAssert.Contains(thongBao, "đối soát");

                tblGiaoDichThanhToan refund = db.tblGiaoDichThanhToans.AsNoTracking().Single(g => g.MaHD == maHD && g.LoaiGD == "REFUND");
                Assert.AreEqual("THANH_CONG", refund.TrangThai);
                StringAssert.Contains(refund.DuLieuTho, "Phản hồi đến sau đối soát");
                Assert.AreEqual(HoanTienService.DaHoan, db.tblYeuCauHoanTiens.AsNoTracking().Single(y => y.MaYC == yc.MaYC).TrangThai);
                Assert.AreEqual(4, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == maHD).MaTinhTrang);
            }
        }

        // Giao dịch có lệnh hoàn tự động R đang chờ đối soát thì hoàn theo yêu cầu dùng giao dịch khác.
        [TestMethod]
        public void Duyet_PayCoRDangChoDoiSoat_DungGiaoDichKhac()
        {
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());
                tblGiaoDichThanhToan pay1 = db.tblGiaoDichThanhToans.Single(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY");
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD, LoaiGD = "REFUND", MaThamChieu = pay1.MaThamChieu + "R1", SoTien = pay1.SoTien,
                    TrangThai = "KHOI_TAO", ThoiDiemTao = DateTime.Now.AddMinutes(-30)
                });
                var pay2 = new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD, LoaiGD = "PAY", MaThamChieu = hd.MaHD + "T" + Hex(12), SoTien = hd.TongTien,
                    TrangThai = "THANH_CONG", MaGDCong = "GDPAY2", ThoiDiemTao = pay1.ThoiDiemTao.AddMinutes(1)
                };
                db.tblGiaoDichThanhToans.Add(pay2);
                db.SaveChanges();

                var api = new VnpayGia();
                var svc = new HoanTienService(db, api, "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], DateTime.Now);

                Assert.AreEqual(KetQuaDuyetHoan.DaHoan, svc.Duyet(yc.MaYC, LayNhanVien(db), out _));
                Assert.AreEqual(pay2.MaThamChieu, api.CacLanHoanTien.Single().TxnRef);
            }
        }

        [TestMethod]
        public void Duyet_SoTienHoan0_KhongGoiApi()
        {
            DateTime now = DateTime.Now;
            string ghe = TaoMaGheHoan();

            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, ghe);

                var api = new VnpayGia();
                var svc = new HoanTienService(db, api, "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[3], now);
                yc.SoTienHoan = 0m;
                db.SaveChanges();

                KetQuaDuyetHoan kq = svc.Duyet(yc.MaYC, nhanVien, out _);

                Assert.AreEqual(KetQuaDuyetHoan.DaHoan, kq);
                Assert.AreEqual(0, api.CacLanHoanTien.Count);
                Assert.AreEqual(4, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.IsFalse(db.tblGhes.AsNoTracking().Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == ghe).DaDat);
            }
        }

        [TestMethod]
        public void Duyet_BangTongTien_HoanToanPhan()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());

                var api = new VnpayGia();
                var svc = new HoanTienService(db, api, "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], now);
                yc.SoTienHoan = hd.TongTien;
                db.SaveChanges();

                KetQuaDuyetHoan kq = svc.Duyet(yc.MaYC, nhanVien, out _);

                Assert.AreEqual(KetQuaDuyetHoan.DaHoan, kq);
                Assert.AreEqual(1, api.CacLanHoanTien.Count);
                Assert.IsTrue(api.CacLanHoanTien[0].ToanPhan);
                Assert.AreEqual(hd.TongTien, api.CacLanHoanTien[0].SoTien);
            }
        }

        [TestMethod]
        public void TuChoi_LyDoNgan_False()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());
                var svc = new HoanTienService(db, new VnpayGia(), "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], now);

                bool ok = svc.TuChoi(yc.MaYC, nhanVien, "  abc ", out string thongBao);

                Assert.IsFalse(ok);
                Assert.AreEqual("Nhập lý do ít nhất 5 ký tự để khách hiểu vì sao bị từ chối.", thongBao);
            }
        }

        [TestMethod]
        public void TuChoi_HopLe_DonVe1()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());
                var svc = new HoanTienService(db, new VnpayGia(), "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], now);

                bool ok = svc.TuChoi(yc.MaYC, nhanVien, "Không thuộc diện hỗ trợ hoàn", out string thongBao);

                Assert.IsTrue(ok);
                Assert.IsFalse(string.IsNullOrWhiteSpace(thongBao));

                tblHoaDon hdSau = db.tblHoaDons
                    .Include("tblChiTietHoaDons")
                    .Include("tblGiaoDichThanhToans")
                    .Include("tblYeuCauHoanTiens")
                    .Single(h => h.MaHD == hd.MaHD);
                db.Entry(hdSau).Reload();
                Assert.AreEqual(1, hdSau.MaTinhTrang);

                tblYeuCauHoanTien ycSau = db.tblYeuCauHoanTiens.AsNoTracking().Single(y => y.MaYC == yc.MaYC);
                Assert.AreEqual("TU_CHOI", ycSau.TrangThai);
                Assert.AreEqual("Không thuộc diện hỗ trợ hoàn", ycSau.LyDoTuChoi);
                Assert.AreEqual(
                    "Đơn đã gửi yêu cầu hoàn một lần.",
                    HoanTienService.LyDoKhongDuDieuKien(hdSau, true, now));
            }
        }

        [TestMethod]
        public void TuChoi_SauKhiDaHoan_False()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblNguoiDung khach = LayKhach(db);
                tblNguoiDung nhanVien = LayNhanVien(db);
                tblHoaDon hd = TaoDonDaTra(db, khach.MaND, TaoMaGheHoan());
                var svc = new HoanTienService(db, new VnpayGia(), "127.0.0.1");
                tblYeuCauHoanTien yc = svc.GuiYeuCau(hd.MaHD, khach, HoanTienService.CacLyDo[0], now);

                Assert.AreEqual(KetQuaDuyetHoan.DaHoan, svc.Duyet(yc.MaYC, nhanVien, out _));

                bool ok = svc.TuChoi(yc.MaYC, nhanVien, "Từ chối muộn", out string thongBao);

                Assert.IsFalse(ok);
                Assert.AreEqual("Yêu cầu đã được xử lý hoặc đang gửi tới VNPAY.", thongBao);
            }
        }
    }
}
