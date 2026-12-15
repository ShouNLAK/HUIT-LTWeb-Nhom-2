using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class ThanhToanServiceTests : CsdlTestBase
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

            public KetQuaTruyVan KetQuaTruyVanMacDinh { get; set; } = new KetQuaTruyVan
            {
                TrangThai = TrangThaiTruyVan.ChuaThanhToan,
                MaPhanHoi = "91",
                DuLieuTho = "raw-query"
            };

            public KetQuaHoan KetQuaHoanMacDinh { get; set; } = new KetQuaHoan
            {
                ThanhCong = true,
                MaGDCong = "REFUND001",
                MaPhanHoi = "00",
                DuLieuTho = "raw-refund"
            };

            public Action TruocKhiTraTruyVan { get; set; }

            public int DoTreHoanMs { get; set; }

            public List<LanGoiHoanTien> CacLanHoanTien { get; } = new List<LanGoiHoanTien>();

            public KetQuaTruyVan TruyVan(string txnRef, DateTime ngayTaoGiaoDich, string orderInfo, string ip)
            {
                TruocKhiTraTruyVan?.Invoke();
                return KetQuaTruyVanMacDinh;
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
                return KetQuaHoanMacDinh;
            }
        }

        private static string TaoMaGheNgauNhien()
        {
            return "Z" + Guid.NewGuid().ToString("N").Substring(0, 6).ToUpperInvariant();
        }

        [TestMethod]
        public void LayHoacTaoGiaoDich_DonCho_TaoDongKhoiTao()
        {
            DateTime now = new DateTime(2026, 12, 14, 15, 30, 45, 789);
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");

                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(
                    hd,
                    now,
                    false,
                    g => "https://vnpay.invalid/pay?ref=" + g.MaThamChieu);

                Assert.IsNotNull(gd);
                Assert.IsTrue(gd.MaGD > 0);
                Assert.AreEqual(hd.TongTien, gd.SoTien);
                Assert.AreEqual("PAY", gd.LoaiGD);
                Assert.AreEqual("KHOI_TAO", gd.TrangThai);
                Assert.IsTrue(gd.MaThamChieu.StartsWith(hd.MaHD + "T20261214153045", StringComparison.Ordinal));
                Assert.AreEqual((hd.MaHD + "T20261214153045").Length + 4, gd.MaThamChieu.Length);
                Assert.AreEqual(0, gd.ThoiDiemTao.Millisecond);
                Assert.AreEqual("https://vnpay.invalid/pay?ref=" + gd.MaThamChieu, gd.UrlThanhToan);
            }
        }

        [TestMethod]
        public void LayHoacTaoGiaoDich_GoiHaiLan_DungLaiGiaoDich()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");
                int soLanGoiUrl = 0;

                tblGiaoDichThanhToan gd1 = svc.LayHoacTaoGiaoDich(hd, now, false, g =>
                {
                    soLanGoiUrl++;
                    return "https://vnpay.invalid/pay/" + g.MaThamChieu;
                });

                tblGiaoDichThanhToan gd2 = svc.LayHoacTaoGiaoDich(hd, now.AddSeconds(5), false, g =>
                {
                    soLanGoiUrl++;
                    return "https://vnpay.invalid/pay/" + g.MaThamChieu;
                });

                Assert.AreEqual(gd1.MaGD, gd2.MaGD);
                Assert.AreEqual(1, soLanGoiUrl);
                Assert.AreEqual(1, db.tblGiaoDichThanhToans.Count(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY"));
            }
        }

        [TestMethod]
        public void LayHoacTaoGiaoDich_LanTruocThatBai_TaoMoi()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");

                tblGiaoDichThanhToan gd1 = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/1");
                KetQuaXacNhan kq = svc.XuLyKetQua(gd1.MaThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThatBai,
                    MaPhanHoi = "24",
                    DuLieuTho = "fail"
                });
                Assert.AreEqual(KetQuaXacNhan.ThatBai, kq);

                tblGiaoDichThanhToan gd2 = svc.LayHoacTaoGiaoDich(hd, now.AddSeconds(10), false, g => "https://vnpay.invalid/2");

                Assert.AreNotEqual(gd1.MaGD, gd2.MaGD);
                Assert.AreEqual("THAT_BAI", db.tblGiaoDichThanhToans.Single(g => g.MaGD == gd1.MaGD).TrangThai);
                Assert.AreEqual("KHOI_TAO", db.tblGiaoDichThanhToans.Single(g => g.MaGD == gd2.MaGD).TrangThai);
            }
        }

        [TestMethod]
        public void LayHoacTaoGiaoDich_BatBuocTaoMoi_TaoMoi()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");

                tblGiaoDichThanhToan gd1 = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/1");
                tblGiaoDichThanhToan gd2 = svc.LayHoacTaoGiaoDich(hd, now.AddSeconds(5), true, g => "https://vnpay.invalid/2");

                Assert.AreNotEqual(gd1.MaGD, gd2.MaGD);
                Assert.AreEqual(2, db.tblGiaoDichThanhToans.Count(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY" && g.TrangThai == "KHOI_TAO"));
            }
        }

        [TestMethod]
        public void LayHoacTaoGiaoDich_HaiLuongSongSong_MotGiaoDich()
        {
            DateTime now = DateTime.Now;
            int maHD;
            using (var db = TaoDb())
            {
                maHD = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien()).MaHD;
            }

            using (var barrier = new Barrier(2))
            {
                Task<int> t1 = Task.Run(() =>
                {
                    using (var db1 = TaoDb())
                    {
                        tblHoaDon hd1 = db1.tblHoaDons.Single(h => h.MaHD == maHD);
                        var svc1 = new ThanhToanService(db1, new VnpayGia(), "127.0.0.1");
                        barrier.SignalAndWait(TimeSpan.FromSeconds(10));
                        return svc1.LayHoacTaoGiaoDich(hd1, now, false, g => "https://vnpay.invalid/" + g.MaThamChieu).MaGD;
                    }
                });

                Task<int> t2 = Task.Run(() =>
                {
                    using (var db2 = TaoDb())
                    {
                        tblHoaDon hd2 = db2.tblHoaDons.Single(h => h.MaHD == maHD);
                        var svc2 = new ThanhToanService(db2, new VnpayGia(), "127.0.0.1");
                        barrier.SignalAndWait(TimeSpan.FromSeconds(10));
                        return svc2.LayHoacTaoGiaoDich(hd2, now, false, g => "https://vnpay.invalid/" + g.MaThamChieu).MaGD;
                    }
                });

                Task.WaitAll(t1, t2);
                Assert.AreEqual(t1.Result, t2.Result);
            }

            using (var db = TaoDb())
            {
                Assert.AreEqual(1, db.tblGiaoDichThanhToans.Count(g => g.MaHD == maHD && g.LoaiGD == "PAY"));
            }
        }

        [TestMethod]
        public void LayHoacTaoGiaoDich_DonSapHetHan_NemLoi()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddSeconds(30), TaoMaGheNgauNhien());
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");

                Assert.ThrowsException<InvalidOperationException>(() =>
                    svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay"));
            }
        }

        [TestMethod]
        public void LayHoacTaoGiaoDich_DonDaThanhToan_NemLoi()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 1, now.AddMinutes(15), TaoMaGheNgauNhien());
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");

                Assert.ThrowsException<InvalidOperationException>(() =>
                    svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay"));
            }
        }

        [TestMethod]
        public void XuLyKetQua_ThanhCong_DonSang1()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay");

                KetQuaXacNhan kq = svc.XuLyKetQua(gd.MaThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "VNP123456",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "vnp_ResponseCode=00"
                });

                Assert.AreEqual(KetQuaXacNhan.DaThanhToan, kq);
                Assert.AreEqual(1, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);

                tblGiaoDichThanhToan gdSau = db.tblGiaoDichThanhToans.Single(g => g.MaGD == gd.MaGD);
                Assert.AreEqual("THANH_CONG", gdSau.TrangThai);
                Assert.AreEqual("VNP123456", gdSau.MaGDCong);
                Assert.AreEqual("NCB", gdSau.MaNganHang);
            }
        }

        [TestMethod]
        public void XuLyKetQua_GoiLaiLanHai_DaXacNhanTruoc()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var api = new VnpayGia();
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay");

                var kqVnp = new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "VNP123456",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "raw1"
                };

                Assert.AreEqual(KetQuaXacNhan.DaThanhToan, svc.XuLyKetQua(gd.MaThamChieu, kqVnp));
                Assert.AreEqual(KetQuaXacNhan.DaXacNhanTruoc, svc.XuLyKetQua(gd.MaThamChieu, kqVnp));
                Assert.AreEqual(0, db.tblGiaoDichThanhToans.Count(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND"));
                Assert.AreEqual(0, api.CacLanHoanTien.Count);
            }
        }

        [TestMethod]
        public void XuLyKetQua_SaiSoTien()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay");

                KetQuaXacNhan kq = svc.XuLyKetQua(gd.MaThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien - 1,
                    MaGDCong = "VNP999",
                    MaPhanHoi = "00",
                    DuLieuTho = "tamper"
                });

                Assert.AreEqual(KetQuaXacNhan.SaiSoTien, kq);
                Assert.AreEqual(2, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.AreEqual("KHOI_TAO", db.tblGiaoDichThanhToans.Single(g => g.MaGD == gd.MaGD).TrangThai);
            }
        }

        [TestMethod]
        public void XuLyKetQua_KhongTimThay()
        {
            using (var db = TaoDb())
            {
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");
                KetQuaXacNhan kq = svc.XuLyKetQua("KHONGCO", new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = 100000m
                });

                Assert.AreEqual(KetQuaXacNhan.KhongTimThay, kq);
            }
        }

        [TestMethod]
        public void XuLyKetQua_ThatBai_GdThatBai_DonVan2_GheVanGiu()
        {
            string soGhe = TaoMaGheNgauNhien();
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), soGhe);
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay");

                KetQuaXacNhan kq = svc.XuLyKetQua(gd.MaThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThatBai,
                    MaPhanHoi = "24",
                    DuLieuTho = "cancel"
                });

                Assert.AreEqual(KetQuaXacNhan.ThatBai, kq);
                Assert.AreEqual("THAT_BAI", db.tblGiaoDichThanhToans.Single(g => g.MaGD == gd.MaGD).TrangThai);
                Assert.AreEqual(2, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.IsTrue(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        [TestMethod]
        public void XuLyKetQua_TienVeSauHetHan_TuHoanVaSang4()
        {
            string soGhe = TaoMaGheNgauNhien();
            DateTime now = DateTime.Now;
            int maHD;
            string maThamChieu;

            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), soGhe);
                maHD = hd.MaHD;
                var svcTao = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");
                maThamChieu = svcTao.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay").MaThamChieu;

                hd.HanThanhToan = DateTime.Now.AddMinutes(-5);
                db.SaveChanges();

                DonHangService.XuLyDonHetHan(db, _ => true);
                Assert.AreEqual(3, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);

                tblGhe ghe = db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe);
                ghe.DaDat = true;
                db.SaveChanges();
            }

            using (var db = TaoDb())
            {
                var api = new VnpayGia();
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblHoaDon hd = db.tblHoaDons.Single(h => h.MaHD == maHD);

                KetQuaXacNhan kq = svc.XuLyKetQua(maThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "VNP_LATE_1",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "late-ipn"
                });

                Assert.AreEqual(KetQuaXacNhan.DaHoanVeMuon, kq);
                Assert.AreEqual(4, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
                Assert.AreEqual(1, api.CacLanHoanTien.Count);
                Assert.IsTrue(api.CacLanHoanTien[0].ToanPhan);
                Assert.AreEqual(hd.TongTien, api.CacLanHoanTien[0].SoTien);
                Assert.AreEqual("he-thong", api.CacLanHoanTien[0].NguoiTao);
                Assert.IsTrue(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        // Duyệt hoàn 0 đ không có dòng REFUND; giao dịch đó vẫn là khoản thanh toán của đơn, không được coi là tiền thừa.
        [TestMethod]
        public void GiaoDichCanHoanLai_Don4DuyetHoan0d_KhongLietKe()
        {
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 4, null, TaoMaGheNgauNhien());
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan { MaHD = hd.MaHD, LoaiGD = "PAY", MaThamChieu = hd.MaHD + "T" + Hex(12), SoTien = hd.TongTien, TrangThai = "THANH_CONG", ThoiDiemTao = DateTime.Now.AddHours(-2) });
                db.tblYeuCauHoanTiens.Add(new tblYeuCauHoanTien { MaHD = hd.MaHD, ChiTietTinh = "[]", LyDo = HoanTienService.CacLyDo[0], SoTienHoan = 0m, TrangThai = HoanTienService.DaHoan, ThoiDiemGui = DateTime.Now.AddHours(-1) });
                db.SaveChanges();

                Assert.IsFalse(ThanhToanService.GiaoDichCanHoanLai(db).Any(g => g.MaHD == hd.MaHD));

                // Trả thêm lần hai: giao dịch đó mới là tiền thừa.
                var pay2 = new tblGiaoDichThanhToan { MaHD = hd.MaHD, LoaiGD = "PAY", MaThamChieu = hd.MaHD + "T" + Hex(12), SoTien = hd.TongTien, TrangThai = "THANH_CONG", ThoiDiemTao = DateTime.Now.AddMinutes(-90) };
                db.tblGiaoDichThanhToans.Add(pay2);
                db.SaveChanges();
                Assert.AreEqual(pay2.MaGD, ThanhToanService.GiaoDichCanHoanLai(db).Single(g => g.MaHD == hd.MaHD).MaGD);
            }
        }

        // Lần xác nhận trước ghi được THANH_CONG nhưng lỗi trước khi đổi trạng thái đơn: IPN gửi lại phải đưa đơn sang 1.
        [TestMethod]
        public void XuLyKetQua_PayDaThanhCongDonCon2_GuiLaiThiSang1()
        {
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, DateTime.Now.AddMinutes(15), TaoMaGheNgauNhien());
                var gd = new tblGiaoDichThanhToan { MaHD = hd.MaHD, LoaiGD = "PAY", MaThamChieu = hd.MaHD + "T" + Hex(12), SoTien = hd.TongTien, TrangThai = "THANH_CONG", MaPhanHoi = "00", ThoiDiemTao = DateTime.Now.AddMinutes(-2) };
                db.tblGiaoDichThanhToans.Add(gd);
                db.SaveChanges();

                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");
                KetQuaXacNhan kq = svc.XuLyKetQua(gd.MaThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong, SoTien = hd.TongTien, MaGDCong = "X", MaPhanHoi = "00", DuLieuTho = "ipn-lai"
                });

                Assert.AreEqual(KetQuaXacNhan.DaXacNhanTruoc, kq);
                Assert.AreEqual(1, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.IsNull(db.tblGiaoDichThanhToans.AsNoTracking().Single(g => g.MaGD == gd.MaGD).DuLieuTho);
            }
        }

        // Khách trả hai lần cho đơn đã thanh toán, lần hoàn tự động lỗi: giao dịch sau hiện trong danh sách cần hoàn,
        // Quản trị viên gửi lại lệnh được; giao dịch giữ lại của đơn không bao giờ vào danh sách.
        [TestMethod]
        public void HoanLaiTienThua_Don1TraHaiLan()
        {
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 1, null, TaoMaGheNgauNhien());
                DateTime t = DateTime.Now.AddHours(-1);
                var pay1 = new tblGiaoDichThanhToan { MaHD = hd.MaHD, LoaiGD = "PAY", MaThamChieu = hd.MaHD + "T" + Hex(12), SoTien = hd.TongTien, TrangThai = "THANH_CONG", MaGDCong = "P1", ThoiDiemTao = t };
                var pay2 = new tblGiaoDichThanhToan { MaHD = hd.MaHD, LoaiGD = "PAY", MaThamChieu = hd.MaHD + "T" + Hex(12), SoTien = hd.TongTien, TrangThai = "THANH_CONG", MaGDCong = "P2", ThoiDiemTao = t.AddMinutes(1) };
                db.tblGiaoDichThanhToans.Add(pay1);
                db.tblGiaoDichThanhToans.Add(pay2);
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan { MaHD = hd.MaHD, LoaiGD = "REFUND", MaThamChieu = pay2.MaThamChieu + "R1", SoTien = hd.TongTien, TrangThai = "THAT_BAI", ThoiDiemTao = t.AddMinutes(2) });
                db.SaveChanges();

                var canHoan = ThanhToanService.GiaoDichCanHoanLai(db).Where(g => g.MaHD == hd.MaHD).ToList();
                Assert.AreEqual(1, canHoan.Count);
                Assert.AreEqual(pay2.MaGD, canHoan[0].MaGD);

                var api = new VnpayGia();
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblNguoiDung nhanVien = db.tblNguoiDungs.First(u => u.MaVaiTro == 2 && u.TrangThai);
                Assert.ThrowsException<UnauthorizedAccessException>(() => svc.HoanLaiTienThua(pay2.MaGD, nhanVien, out _));

                tblNguoiDung quanTri = db.tblNguoiDungs.First(u => u.MaVaiTro == 1 && u.TrangThai);
                Assert.AreEqual(KetQuaXacNhan.KhongTimThay, svc.HoanLaiTienThua(pay1.MaGD, quanTri, out _));
                Assert.AreEqual(KetQuaXacNhan.DaHoanVeMuon, svc.HoanLaiTienThua(pay2.MaGD, quanTri, out string thongBao), thongBao);
                Assert.AreEqual(pay2.MaThamChieu, api.CacLanHoanTien.Single().TxnRef);
                Assert.AreEqual("THANH_CONG", db.tblGiaoDichThanhToans.AsNoTracking().Single(g => g.MaThamChieu == pay2.MaThamChieu + "R2").TrangThai);
                Assert.AreEqual(1, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.IsFalse(ThanhToanService.GiaoDichCanHoanLai(db).Any(g => g.MaHD == hd.MaHD));
            }
        }

        // Lệnh hoàn không rõ kết quả (mất kết nối, sai chữ ký phản hồi): giữ KHOI_TAO, IPN sau không hoàn thêm lần nữa.
        [TestMethod]
        public void XuLyKetQua_TienVeMuon_HoanKhongRo_GiuKhoiTao_KhongHoanLai()
        {
            string soGhe = TaoMaGheNgauNhien();
            DateTime now = DateTime.Now;
            int maHD;
            string maThamChieu;

            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), soGhe);
                maHD = hd.MaHD;
                var svcTao = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");
                maThamChieu = svcTao.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay").MaThamChieu;

                hd.HanThanhToan = DateTime.Now.AddMinutes(-5);
                db.SaveChanges();

                DonHangService.XuLyDonHetHan(db, _ => true);
            }

            using (var db = TaoDb())
            {
                var api = new VnpayGia
                {
                    KetQuaHoanMacDinh = new KetQuaHoan
                    {
                        ThanhCong = false,
                        KhongRo = true,
                        ThongBao = "Không gửi được yêu cầu hoàn tiền: timeout"
                    }
                };
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblHoaDon hd = db.tblHoaDons.Single(h => h.MaHD == maHD);
                var ipn = new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "VNP_LATE_KR",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "late-ipn"
                };

                Assert.AreEqual(KetQuaXacNhan.LoiHoanVeMuon, svc.XuLyKetQua(maThamChieu, ipn));
                tblGiaoDichThanhToan refund = db.tblGiaoDichThanhToans.AsNoTracking()
                    .Single(g => g.MaHD == maHD && g.LoaiGD == "REFUND");
                Assert.AreEqual("KHOI_TAO", refund.TrangThai);
                Assert.AreEqual(3, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == maHD).MaTinhTrang);

                svc.XuLyKetQua(maThamChieu, ipn);
                Assert.AreEqual(1, api.CacLanHoanTien.Count);
                Assert.AreEqual(1, db.tblGiaoDichThanhToans.Count(g => g.MaHD == maHD && g.LoaiGD == "REFUND"));
            }
        }

        [TestMethod]
        public void XuLyKetQua_TienVeMuon_HoanLoi_DonVan3_ThuLaiDuoc()
        {
            string soGhe = TaoMaGheNgauNhien();
            DateTime now = DateTime.Now;
            int maHD;
            string maThamChieu;

            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), soGhe);
                maHD = hd.MaHD;
                var svcTao = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");
                maThamChieu = svcTao.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay").MaThamChieu;

                hd.HanThanhToan = DateTime.Now.AddMinutes(-5);
                db.SaveChanges();

                DonHangService.XuLyDonHetHan(db, _ => true);
                Assert.AreEqual(3, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
            }

            using (var db = TaoDb())
            {
                var api = new VnpayGia
                {
                    KetQuaHoanMacDinh = new KetQuaHoan
                    {
                        ThanhCong = false,
                        MaPhanHoi = "99",
                        DuLieuTho = "refund-fail"
                    }
                };
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblHoaDon hd = db.tblHoaDons.Single(h => h.MaHD == maHD);

                KetQuaXacNhan kq = svc.XuLyKetQua(maThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "VNP_LATE_2",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "late-ipn"
                });

                Assert.AreEqual(KetQuaXacNhan.LoiHoanVeMuon, kq);
                Assert.AreEqual(3, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);

                tblGiaoDichThanhToan refund1 = db.tblGiaoDichThanhToans
                    .Single(g => g.MaHD == maHD && g.LoaiGD == "REFUND");
                Assert.AreEqual("THAT_BAI", refund1.TrangThai);
                Assert.AreEqual(maThamChieu + "R1", refund1.MaThamChieu);

                api.KetQuaHoanMacDinh = new KetQuaHoan
                {
                    ThanhCong = true,
                    MaGDCong = "REFUND_OK_2",
                    MaPhanHoi = "00",
                    DuLieuTho = "refund-ok"
                };

                svc.KiemLaiDon(hd, false);

                Assert.AreEqual(4, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
                tblGiaoDichThanhToan refund2 = db.tblGiaoDichThanhToans
                    .SingleOrDefault(g => g.MaHD == maHD && g.LoaiGD == "REFUND" && g.MaThamChieu == maThamChieu + "R2");
                Assert.IsNotNull(refund2);
                Assert.AreEqual("THANH_CONG", refund2.TrangThai);
            }
        }

        [TestMethod]
        public void XuLyKetQua_ThanhToanLanHai_TuHoan()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var api = new VnpayGia();
                var svc = new ThanhToanService(db, api, "127.0.0.1");

                tblGiaoDichThanhToan gd1 = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/1");
                tblGiaoDichThanhToan gd2 = svc.LayHoacTaoGiaoDich(hd, now.AddSeconds(1), true, g => "https://vnpay.invalid/2");

                KetQuaXacNhan kq1 = svc.XuLyKetQua(gd1.MaThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "VNP_1",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "pay1"
                });
                Assert.AreEqual(KetQuaXacNhan.DaThanhToan, kq1);
                Assert.AreEqual(1, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);

                KetQuaXacNhan kq2 = svc.XuLyKetQua(gd2.MaThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "VNP_2",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "pay2"
                });

                Assert.AreEqual(KetQuaXacNhan.DaHoanVeMuon, kq2);
                Assert.AreEqual(1, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.AreEqual(1, api.CacLanHoanTien.Count);
                Assert.AreEqual(gd2.MaThamChieu, api.CacLanHoanTien[0].TxnRef);
            }
        }

        [TestMethod]
        public void XuLyKetQua_ThatBaiRoiThanhCong_VanXacNhan()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var svc = new ThanhToanService(db, new VnpayGia(), "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay");

                Assert.AreEqual(KetQuaXacNhan.ThatBai, svc.XuLyKetQua(gd.MaThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThatBai,
                    MaPhanHoi = "24",
                    DuLieuTho = "return-24"
                }));

                Assert.AreEqual(KetQuaXacNhan.DaThanhToan, svc.XuLyKetQua(gd.MaThamChieu, new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "VNP_RETRY_OK",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "ipn-00"
                }));
                Assert.AreEqual(1, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void KiemLaiDon_Ma91_TruocHetHan_GdHetHan_TraTrue()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var api = new VnpayGia
                {
                    KetQuaTruyVanMacDinh = new KetQuaTruyVan
                    {
                        TrangThai = TrangThaiTruyVan.ChuaThanhToan,
                        MaPhanHoi = "91",
                        DuLieuTho = "query-91"
                    }
                };
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay");

                bool choHetHan = svc.KiemLaiDon(hd, true);

                Assert.IsTrue(choHetHan);
                Assert.AreEqual("HET_HAN", db.tblGiaoDichThanhToans.Single(g => g.MaGD == gd.MaGD).TrangThai);
            }
        }

        [TestMethod]
        public void KiemLaiDon_LoiMang_KhongChoHetHan()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var api = new VnpayGia
                {
                    KetQuaTruyVanMacDinh = new KetQuaTruyVan
                    {
                        TrangThai = TrangThaiTruyVan.KhongRo,
                        DuLieuTho = "timeout"
                    }
                };
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay");

                hd.HanThanhToan = DateTime.Now.AddMinutes(-5);
                db.SaveChanges();

                Assert.IsFalse(svc.KiemLaiDon(hd, true));

                DonHangService.XuLyDonHetHan(db, h => svc.KiemLaiDon(h, true));
                Assert.AreEqual(2, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void KiemLaiDon_DaTraTien_DonSang1_TraFalse()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var api = new VnpayGia
                {
                    KetQuaTruyVanMacDinh = new KetQuaTruyVan
                    {
                        TrangThai = TrangThaiTruyVan.ThanhCong,
                        SoTien = hd.TongTien,
                        MaGDCong = "VNP_Q_OK",
                        MaNganHang = "NCB",
                        MaPhanHoi = "00",
                        DuLieuTho = "query-00"
                    }
                };
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay");

                bool choHetHan = svc.KiemLaiDon(hd, true);

                Assert.IsFalse(choHetHan);
                Assert.AreEqual(1, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void KiemLaiDon_DaXacNhanTruoc_TruocHetHan_KhongChoHetHan()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var api = new VnpayGia();
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay");

                api.KetQuaTruyVanMacDinh = new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "VNP_IPN_RACE",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "query-race"
                };
                api.TruocKhiTraTruyVan = () =>
                {
                    using (var dbKhac = TaoDb())
                    {
                        dbKhac.Database.ExecuteSqlCommand(
                            "UPDATE tblGiaoDichThanhToan SET TrangThai = 'THANH_CONG' WHERE MaGD = @p0",
                            gd.MaGD);
                    }
                };

                bool choHetHan = svc.KiemLaiDon(hd, true);

                Assert.IsFalse(choHetHan);
                // Luồng kia chỉ ghi được THANH_CONG; lần xác nhận này làm nốt bước đổi trạng thái nên đơn sang 1, không bị huỷ.
                Assert.AreEqual(1, db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void KiemLaiDon_Don3_TienVeMuon_HoanLoi_ChiGoiHoanMotLan()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(15), TaoMaGheNgauNhien());
                var api = new VnpayGia();
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay");

                Assert.IsTrue(DonHangService.ChuyenTrangThai(db, hd.MaHD, TinhTrangDon.ChoThanhToan, TinhTrangDon.DaHuy, "Hết hạn giữ chỗ"));

                api.KetQuaTruyVanMacDinh = new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "VNP_LATE_FAIL",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "query-ok"
                };
                api.KetQuaHoanMacDinh = new KetQuaHoan
                {
                    ThanhCong = false,
                    MaPhanHoi = "99",
                    DuLieuTho = "refund-fail"
                };

                svc.KiemLaiDon(hd, false);

                Assert.AreEqual(1, api.CacLanHoanTien.Count);
                List<tblGiaoDichThanhToan> refunds = db.tblGiaoDichThanhToans
                    .Where(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND")
                    .ToList();
                Assert.AreEqual(1, refunds.Count);
                Assert.AreEqual(gd.MaThamChieu + "R1", refunds[0].MaThamChieu);
                Assert.AreEqual("THAT_BAI", refunds[0].TrangThai);
                Assert.AreEqual(3, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void XuLyTienVeMuon_DangCoHoanKhoiTao_KhongGoiHoan()
        {
            DateTime now = DateTime.Now;
            DateTime thoiDiemTao = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second);
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 3, now.AddMinutes(-5), TaoMaGheNgauNhien());
                string maThamChieu = hd.MaHD + "T" + thoiDiemTao.ToString("yyyyMMddHHmmss") + "1234";
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD,
                    LoaiGD = "PAY",
                    MaThamChieu = maThamChieu,
                    SoTien = hd.TongTien,
                    TrangThai = "THANH_CONG",
                    MaGDCong = "VNP_PAID",
                    ThoiDiemTao = thoiDiemTao,
                    ThoiDiemCapNhat = now
                });
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD,
                    LoaiGD = "REFUND",
                    MaThamChieu = maThamChieu + "R1",
                    SoTien = hd.TongTien,
                    TrangThai = "KHOI_TAO",
                    ThoiDiemTao = now,
                    ThoiDiemCapNhat = now
                });
                db.SaveChanges();

                var api = new VnpayGia();
                var svc = new ThanhToanService(db, api, "127.0.0.1");

                svc.KiemLaiDon(hd, false);

                Assert.AreEqual(0, api.CacLanHoanTien.Count);
                Assert.AreEqual(3, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void KiemLaiDon_HaiLuongSongSong_Don3_ChiHoanMotLan()
        {
            DateTime now = DateTime.Now;
            DateTime thoiDiemTao = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second);
            int maHD;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 3, now.AddMinutes(-5), TaoMaGheNgauNhien());
                maHD = hd.MaHD;
                string maThamChieu = maHD + "T" + thoiDiemTao.ToString("yyyyMMddHHmmss") + "5678";
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
                {
                    MaHD = maHD,
                    LoaiGD = "PAY",
                    MaThamChieu = maThamChieu,
                    SoTien = hd.TongTien,
                    TrangThai = "THANH_CONG",
                    MaGDCong = "VNP_PAID_RACE",
                    ThoiDiemTao = thoiDiemTao,
                    ThoiDiemCapNhat = now
                });
                db.SaveChanges();
            }

            var api = new VnpayGia { DoTreHoanMs = 1000 };
            using (var barrier = new Barrier(2))
            {
                Task t1 = Task.Run(() =>
                {
                    using (var db1 = TaoDb())
                    {
                        tblHoaDon hd1 = db1.tblHoaDons.Single(h => h.MaHD == maHD);
                        var svc1 = new ThanhToanService(db1, api, "127.0.0.1");
                        barrier.SignalAndWait(TimeSpan.FromSeconds(10));
                        svc1.KiemLaiDon(hd1, false);
                    }
                });

                Task t2 = Task.Run(() =>
                {
                    using (var db2 = TaoDb())
                    {
                        tblHoaDon hd2 = db2.tblHoaDons.Single(h => h.MaHD == maHD);
                        var svc2 = new ThanhToanService(db2, api, "127.0.0.1");
                        barrier.SignalAndWait(TimeSpan.FromSeconds(10));
                        svc2.KiemLaiDon(hd2, false);
                    }
                });

                Task.WaitAll(t1, t2);
            }

            Assert.AreEqual(1, api.CacLanHoanTien.Count);
            using (var db = TaoDb())
            {
                List<tblGiaoDichThanhToan> refunds = db.tblGiaoDichThanhToans
                    .Where(g => g.MaHD == maHD && g.LoaiGD == "REFUND")
                    .ToList();
                Assert.AreEqual(1, refunds.Count);
                Assert.AreEqual("THANH_CONG", refunds[0].TrangThai);
                Assert.AreEqual(4, db.tblHoaDons.Single(h => h.MaHD == maHD).MaTinhTrang);
            }
        }

        [TestMethod]
        public void OrderInfo_VaBankCode_DungQuyUoc()
        {
            var hd = new tblHoaDon { MaDonHang = "VTH2612140001" };
            Assert.AreEqual("Thanh toan don VTH2612140001", ThanhToanService.OrderInfo(hd));
            Assert.AreEqual("VNPAYQR", ThanhToanService.BankCode("vnpayqr"));
            Assert.AreEqual("VNBANK", ThanhToanService.BankCode("bank"));
            Assert.AreEqual("INTCARD", ThanhToanService.BankCode("card"));
            Assert.AreEqual("", ThanhToanService.BankCode("momo"));
            Assert.AreEqual("", ThanhToanService.BankCode(null));
        }

        [TestMethod]
        public void XacNhanTuReturn_QueryKhongRo_ChoPhepDuPhongSandbox_ChuyenDonDaThanhToan()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(10), TaoMaGheNgauNhien());
                var api = new VnpayGia
                {
                    KetQuaTruyVanMacDinh = new KetQuaTruyVan
                    {
                        TrangThai = TrangThaiTruyVan.KhongRo,
                        MaPhanHoi = "99",
                        DuLieuTho = "{\"vnp_ResponseCode\":\"99\"}"
                    }
                };
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay?ref=" + g.MaThamChieu);

                var kqReturn = new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "14422574",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "vnp_ResponseCode=00&vnp_TransactionStatus=00"
                };

                KetQuaXacNhan ketQua = svc.XacNhanTuReturn(gd.MaThamChieu, kqReturn, true, out bool daDungDuPhong);

                Assert.AreEqual(KetQuaXacNhan.DaThanhToan, ketQua);
                Assert.IsTrue(daDungDuPhong);
                Assert.AreEqual(1, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                tblGiaoDichThanhToan gdSau = db.tblGiaoDichThanhToans.Single(g => g.MaGD == gd.MaGD);
                Assert.AreEqual("THANH_CONG", gdSau.TrangThai);
                Assert.AreEqual("14422574", gdSau.MaGDCong);
                Assert.AreEqual("NCB", gdSau.MaNganHang);
            }
        }

        [TestMethod]
        public void XacNhanTuReturn_QueryKhongRo_KhongChoPhepDuPhongProduction_GiuKhongRo()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(10), TaoMaGheNgauNhien());
                var api = new VnpayGia
                {
                    KetQuaTruyVanMacDinh = new KetQuaTruyVan
                    {
                        TrangThai = TrangThaiTruyVan.KhongRo,
                        MaPhanHoi = "99",
                        DuLieuTho = "{\"vnp_ResponseCode\":\"99\"}"
                    }
                };
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay?ref=" + g.MaThamChieu);

                var kqReturn = new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "14422574",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "vnp_ResponseCode=00&vnp_TransactionStatus=00"
                };

                KetQuaXacNhan ketQua = svc.XacNhanTuReturn(gd.MaThamChieu, kqReturn, false, out bool daDungDuPhong);

                Assert.AreEqual(KetQuaXacNhan.KhongRo, ketQua);
                Assert.IsFalse(daDungDuPhong);
                Assert.AreEqual(2, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.AreEqual("KHOI_TAO", db.tblGiaoDichThanhToans.Single(g => g.MaGD == gd.MaGD).TrangThai);
            }
        }

        [TestMethod]
        public void XacNhanTuReturn_QueryThatBai_KhongDuPhongDuChoPhep()
        {
            DateTime now = DateTime.Now;
            using (var db = TaoDb())
            {
                tblHoaDon hd = TaoDonMau(db, 2, now.AddMinutes(10), TaoMaGheNgauNhien());
                var api = new VnpayGia
                {
                    KetQuaTruyVanMacDinh = new KetQuaTruyVan
                    {
                        TrangThai = TrangThaiTruyVan.ThatBai,
                        MaPhanHoi = "24",
                        DuLieuTho = "{\"vnp_ResponseCode\":\"00\",\"vnp_TransactionStatus\":\"02\"}"
                    }
                };
                var svc = new ThanhToanService(db, api, "127.0.0.1");
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(hd, now, false, g => "https://vnpay.invalid/pay?ref=" + g.MaThamChieu);

                var kqReturn = new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThanhCong,
                    SoTien = hd.TongTien,
                    MaGDCong = "14422574",
                    MaNganHang = "NCB",
                    MaPhanHoi = "00",
                    DuLieuTho = "vnp_ResponseCode=00&vnp_TransactionStatus=00"
                };

                KetQuaXacNhan ketQua = svc.XacNhanTuReturn(gd.MaThamChieu, kqReturn, true, out bool daDungDuPhong);

                Assert.AreEqual(KetQuaXacNhan.ThatBai, ketQua);
                Assert.IsFalse(daDungDuPhong);
                Assert.AreEqual(2, db.tblHoaDons.Single(h => h.MaHD == hd.MaHD).MaTinhTrang);
                Assert.AreEqual("THAT_BAI", db.tblGiaoDichThanhToans.Single(g => g.MaGD == gd.MaGD).TrangThai);
            }
        }
    }
}
