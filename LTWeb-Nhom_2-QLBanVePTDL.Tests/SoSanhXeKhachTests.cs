using System;
using System.Collections.Generic;
using System.Linq;
using System.Transactions;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class SoSanhXeKhachTests : CsdlTestBase
    {
        private static int LayIdTheoMaChuyen(QLBanVePTDLEntities db, string maChuyen)
        {
            return db.tblChuyenDis
                .Where(c => c.MaChuyen == maChuyen)
                .Select(c => c.MaChuyenDi)
                .Single();
        }

        [TestMethod]
        public void ChuaChonChuyen_TraLoi()
        {
            using (var db = TaoDb())
            {
                string ngay = DateTime.Today.AddDays(3).ToString("yyyy-MM-dd");

                var vmNull = SoSanhXeKhachService.LayDuLieuSoSanh(db, (string)null, ngay, xuLyDonHetHan: false);
                Assert.IsFalse(vmNull.HopLe);
                Assert.AreEqual("CHUA_CHON", vmNull.MaLoi);

                var vmEmpty = SoSanhXeKhachService.LayDuLieuSoSanh(db, "   ", ngay, xuLyDonHetHan: false);
                Assert.IsFalse(vmEmpty.HopLe);
                Assert.AreEqual("CHUA_CHON", vmEmpty.MaLoi);

                var vmListEmpty = SoSanhXeKhachService.LayDuLieuSoSanh(db, new List<int>(), ngay, xuLyDonHetHan: false);
                Assert.IsFalse(vmListEmpty.HopLe);
                Assert.AreEqual("CHUA_CHON", vmListEmpty.MaLoi);
            }
        }

        [TestMethod]
        public void ChonMotChuyen_TraLoi()
        {
            using (var db = TaoDb())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                string ngay = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd");

                var vm = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1.ToString(), ngay, xuLyDonHetHan: false);
                Assert.IsFalse(vm.HopLe);
                Assert.AreEqual("QUA_IT", vm.MaLoi);
            }
        }

        [TestMethod]
        public void ChonHaiChuyen_CungTuyen_HopLeVaNoiBatDung()
        {
            using (var db = TaoDb())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1"); // PH-B1, SGN->DLI, 300k, 34 chỗ
                int b2 = LayIdTheoMaChuyen(db, "b2"); // TH-B2, SGN->DLI, 420k, 22 chỗ
                string ngay = DateTime.Today.AddDays(5).ToString("yyyy-MM-dd");

                var vm = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + "," + b2, ngay, xuLyDonHetHan: false);

                Assert.IsTrue(vm.HopLe);
                Assert.AreEqual(2, vm.DanhSachChuyen.Count);
                Assert.AreEqual(ngay, vm.NgayDaChon);
                Assert.AreEqual("SGN", vm.MaDiemDi);
                Assert.AreEqual("DLI", vm.MaDiemDen);
                Assert.AreEqual("TP. Hồ Chí Minh", vm.TenDiemDi);
                Assert.AreEqual("Đà Lạt (Lâm Đồng)", vm.TenDiemDen);
                Assert.IsTrue(vm.CoDuLieuTienNghi);

                var c1 = vm.DanhSachChuyen[0];
                var c2 = vm.DanhSachChuyen[1];

                Assert.AreEqual(b1, c1.MaChuyenDi);
                Assert.AreEqual(34, c1.TongSoCho);
                Assert.AreEqual(2, c1.SoTang);
                Assert.IsTrue(c1.LaGiaThapNhat);
                Assert.IsFalse(c1.DongHangGiaThapNhat);
                Assert.IsTrue(c1.LaNhieuChoTrongNhat);

                Assert.AreEqual(b2, c2.MaChuyenDi);
                Assert.AreEqual(22, c2.TongSoCho);
                Assert.AreEqual(2, c2.SoTang);
                Assert.IsFalse(c2.LaGiaThapNhat);

                // Cả 2 chuyến đều 7h 00p -> đồng hạng thời gian ngắn nhất
                Assert.IsTrue(c1.LaThoiGianNganNhat);
                Assert.IsTrue(c1.DongHangThoiGianNganNhat);
                Assert.IsTrue(c2.LaThoiGianNganNhat);
                Assert.IsTrue(c2.DongHangThoiGianNganNhat);
            }
        }

        [TestMethod]
        public void ChonBaChuyen_CungTuyen_HopLe()
        {
            using (var db = TaoDb())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                int b2 = LayIdTheoMaChuyen(db, "b2");
                int b3 = LayIdTheoMaChuyen(db, "b3");
                string ngay = DateTime.Today.AddDays(4).ToString("yyyy-MM-dd");

                var vm = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + "," + b2 + "," + b3, ngay, xuLyDonHetHan: false);

                Assert.IsTrue(vm.HopLe);
                Assert.AreEqual(3, vm.DanhSachChuyen.Count);
                Assert.AreEqual(b1, vm.DanhSachChuyen[0].MaChuyenDi);
                Assert.AreEqual(b2, vm.DanhSachChuyen[1].MaChuyenDi);
                Assert.AreEqual(b3, vm.DanhSachChuyen[2].MaChuyenDi);

                // b3 giá 230k thấp nhất và 40 chỗ nhiều chỗ trống nhất
                var c3 = vm.DanhSachChuyen[2];
                Assert.AreEqual(40, c3.TongSoCho);
                Assert.IsTrue(c3.LaGiaThapNhat);
                Assert.IsFalse(c3.DongHangGiaThapNhat);
                Assert.IsTrue(c3.LaNhieuChoTrongNhat);
            }
        }

        [TestMethod]
        public void ChonChuyenThuTu_TraLoi()
        {
            using (var db = TaoDb())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                int b2 = LayIdTheoMaChuyen(db, "b2");
                int b3 = LayIdTheoMaChuyen(db, "b3");
                int b4 = LayIdTheoMaChuyen(db, "b4");
                string ngay = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd");

                var vm = SoSanhXeKhachService.LayDuLieuSoSanh(
                    db,
                    string.Join(",", b1, b2, b3, b4),
                    ngay,
                    xuLyDonHetHan: false);

                Assert.IsFalse(vm.HopLe);
                Assert.AreEqual("QUA_NHIEU", vm.MaLoi);
            }
        }

        [TestMethod]
        public void ChonTrungChuyen_TraLoi()
        {
            using (var db = TaoDb())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                int b2 = LayIdTheoMaChuyen(db, "b2");
                string ngay = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd");

                var vm2 = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + "," + b1, ngay, xuLyDonHetHan: false);
                Assert.IsFalse(vm2.HopLe);
                Assert.AreEqual("TRUNG_LAP", vm2.MaLoi);

                var vm3 = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + "," + b2 + "," + b1, ngay, xuLyDonHetHan: false);
                Assert.IsFalse(vm3.HopLe);
                Assert.AreEqual("TRUNG_LAP", vm3.MaLoi);
            }
        }

        [TestMethod]
        public void ChuyenKhongTonTai_HoacKhongPhaiXeKhach_TraLoi()
        {
            using (var db = TaoDb())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                int f1 = LayIdTheoMaChuyen(db, "f1"); // Máy bay MaLoaiPT = 1
                int t1 = LayIdTheoMaChuyen(db, "t1"); // Tàu hỏa MaLoaiPT = 2
                string ngay = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd");

                var vmNotFound = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + ",999999", ngay, xuLyDonHetHan: false);
                Assert.IsFalse(vmNotFound.HopLe);
                Assert.AreEqual("KHONG_TON_TAI_HOAC_NGUNG", vmNotFound.MaLoi);

                var vmPlane = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + "," + f1, ngay, xuLyDonHetHan: false);
                Assert.IsFalse(vmPlane.HopLe);
                Assert.AreEqual("KHONG_TON_TAI_HOAC_NGUNG", vmPlane.MaLoi);

                var vmTrain = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + "," + t1, ngay, xuLyDonHetHan: false);
                Assert.IsFalse(vmTrain.HopLe);
                Assert.AreEqual("KHONG_TON_TAI_HOAC_NGUNG", vmTrain.MaLoi);
            }
        }

        [TestMethod]
        public void ChuyenNgungHoatDong_TraLoi()
        {
            using (new TransactionScope())
            using (var db = TaoDb())
            {
                var chuyen1 = db.tblChuyenDis.Single(c => c.MaChuyen == "b1");
                var chuyen2 = db.tblChuyenDis.Single(c => c.MaChuyen == "b2");
                chuyen2.TrangThai = false;
                db.SaveChanges();

                string ngay = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd");
                var vm = SoSanhXeKhachService.LayDuLieuSoSanh(
                    db,
                    chuyen1.MaChuyenDi + "," + chuyen2.MaChuyenDi,
                    ngay,
                    xuLyDonHetHan: false);

                Assert.IsFalse(vm.HopLe);
                Assert.AreEqual("KHONG_TON_TAI_HOAC_NGUNG", vm.MaLoi);
            }
        }

        [TestMethod]
        public void ChuyenKhacTuyen_TraLoi()
        {
            using (var db = TaoDb())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1"); // SGN -> DLI
                int b4 = LayIdTheoMaChuyen(db, "b4"); // SGN -> CXR
                string ngay = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd");

                var vm = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + "," + b4, ngay, xuLyDonHetHan: false);
                Assert.IsFalse(vm.HopLe);
                Assert.AreEqual("KHAC_TUYEN", vm.MaLoi);
            }
        }

        [TestMethod]
        public void CacChuyenBangGia_DongHangGiaThapNhat()
        {
            using (new TransactionScope())
            using (var db = TaoDb())
            {
                var b1 = db.tblChuyenDis.Single(c => c.MaChuyen == "b1");
                var b2 = db.tblChuyenDis.Single(c => c.MaChuyen == "b2");
                var b3 = db.tblChuyenDis.Single(c => c.MaChuyen == "b3");

                b1.GiaCoBan = 250000m;
                b2.GiaCoBan = 250000m;
                b3.GiaCoBan = 390000m;
                db.SaveChanges();

                string ngay = DateTime.Today.AddDays(3).ToString("yyyy-MM-dd");
                var vm = SoSanhXeKhachService.LayDuLieuSoSanh(
                    db,
                    string.Join(",", b1.MaChuyenDi, b2.MaChuyenDi, b3.MaChuyenDi),
                    ngay,
                    xuLyDonHetHan: false);

                Assert.IsTrue(vm.HopLe);
                Assert.IsTrue(vm.DanhSachChuyen[0].LaGiaThapNhat);
                Assert.IsTrue(vm.DanhSachChuyen[0].DongHangGiaThapNhat);
                Assert.IsTrue(vm.DanhSachChuyen[1].LaGiaThapNhat);
                Assert.IsTrue(vm.DanhSachChuyen[1].DongHangGiaThapNhat);
                Assert.IsFalse(vm.DanhSachChuyen[2].LaGiaThapNhat);
                Assert.IsFalse(vm.DanhSachChuyen[2].DongHangGiaThapNhat);
            }
        }

        [TestMethod]
        public void ChuyenHetCho_VaTatCaHetCho_XuLyDung()
        {
            using (new TransactionScope())
            using (var db = TaoDb())
            {
                // b13 là Limousine 11 chỗ VIP (A01..A11)
                var b13 = db.tblChuyenDis.Single(c => c.MaChuyen == "b13");
                var b1 = db.tblChuyenDis.Single(c => c.MaChuyen == "b1");
                // Đưa b13 về cùng tuyến với b1 trong phạm vi TransactionScope để so sánh trực tiếp
                b13.MaDiemDi = b1.MaDiemDi;
                b13.MaDiemDen = b1.MaDiemDen;

                var existingGhe = db.tblGhes.Where(g => g.MaChuyenDi == b13.MaChuyenDi).ToList();
                foreach (var g in existingGhe)
                {
                    g.DaDat = true;
                }
                for (int i = 1; i <= 11; i++)
                {
                    string soGhe = "A" + i.ToString("00");
                    if (!existingGhe.Any(g => string.Equals(g.SoGhe, soGhe, StringComparison.OrdinalIgnoreCase)))
                    {
                        db.tblGhes.Add(new tblGhe
                        {
                            MaChuyenDi = b13.MaChuyenDi,
                            SoGhe = soGhe,
                            Tang = "lower",
                            MaHangVe = 7,
                            DaDat = true
                        });
                    }
                }
                db.SaveChanges();

                string ngay = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd");
                var vm = SoSanhXeKhachService.LayDuLieuSoSanh(
                    db,
                    b1.MaChuyenDi + "," + b13.MaChuyenDi,
                    ngay,
                    xuLyDonHetHan: false);

                Assert.IsTrue(vm.HopLe);
                var itemHetCho = vm.DanhSachChuyen[1];
                Assert.AreEqual(11, itemHetCho.TongSoCho);
                Assert.AreEqual(0, itemHetCho.SoChoTrong);
                Assert.IsTrue(itemHetCho.HetCho);
                Assert.IsFalse(itemHetCho.LaNhieuChoTrongNhat);
                Assert.IsTrue(vm.DanhSachChuyen[0].LaNhieuChoTrongNhat);
            }

            // Kiểm tra trường hợp toàn bộ các chuyến đều hết chỗ (0 chỗ trống)
            var tatCaHet = new List<ChuyenXeKhachSoSanhItem>
            {
                new ChuyenXeKhachSoSanhItem { MaChuyenDi = 1, GiaCoBan = 200000m, ThoiGianPhut = 300, SoChoTrong = 0, HetCho = true },
                new ChuyenXeKhachSoSanhItem { MaChuyenDi = 2, GiaCoBan = 250000m, ThoiGianPhut = 360, SoChoTrong = 0, HetCho = true }
            };
            SoSanhXeKhachService.TinhNoiBat(tatCaHet);
            Assert.IsFalse(tatCaHet[0].LaNhieuChoTrongNhat);
            Assert.IsFalse(tatCaHet[1].LaNhieuChoTrongNhat);
        }

        [TestMethod]
        public void NgayDi_BaoToanNgayHopLe_VaTuChoiNgayQuaKhu()
        {
            using (var db = TaoDb())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                int b2 = LayIdTheoMaChuyen(db, "b2");
                string ngayTuongLai = DateTime.Today.AddDays(10).ToString("yyyy-MM-dd");

                var vmValid = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + "," + b2, ngayTuongLai, xuLyDonHetHan: false);
                Assert.IsTrue(vmValid.HopLe);
                Assert.AreEqual(ngayTuongLai, vmValid.NgayDaChon);
                Assert.IsFalse(vmValid.NgayDuocChuanHoa);

                string ngayQuaKhu = DateTime.Today.AddDays(-3).ToString("yyyy-MM-dd");
                var vmPast = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + "," + b2, ngayQuaKhu, xuLyDonHetHan: false);
                Assert.IsFalse(vmPast.HopLe);
                Assert.AreEqual("NGAY_QUA_KHU", vmPast.MaLoi);

                var vmBad = SoSanhXeKhachService.LayDuLieuSoSanh(db, b1 + "," + b2, "2026-02-30", xuLyDonHetHan: false);
                Assert.IsFalse(vmBad.HopLe);
                Assert.AreEqual("NGAY_SAI_DINH_DANG", vmBad.MaLoi);
            }
        }

        [TestMethod]
        public void PhanTichThoiGianPhut_VaSoTang_DungTheoSoDoCho()
        {
            Assert.AreEqual(420, SoSanhXeKhachService.PhanTichThoiGianPhut("7h 00p", "22:00", "05:00"));
            Assert.AreEqual(105, SoSanhXeKhachService.PhanTichThoiGianPhut("1 giờ 45 phút", "09:00", "10:45"));
            Assert.AreEqual(435, SoSanhXeKhachService.PhanTichThoiGianPhut("Khoảng 7 giờ 15 phút", "22:00", "05:15"));
            Assert.AreEqual(330, SoSanhXeKhachService.PhanTichThoiGianPhut("05:30", "07:00", "12:30"));
            Assert.AreEqual(540, SoSanhXeKhachService.PhanTichThoiGianPhut("", "20:00", "05:00"));

            Assert.AreEqual(1, SoSanhXeKhachService.LaySoTang("LIMO_11"));
            Assert.AreEqual(1, SoSanhXeKhachService.LaySoTang("LIMO_20"));
            Assert.AreEqual(2, SoSanhXeKhachService.LaySoTang("CABIN_22"));
            Assert.AreEqual(2, SoSanhXeKhachService.LaySoTang("CABIN_24"));
            Assert.AreEqual(2, SoSanhXeKhachService.LaySoTang("LIMO_34"));
            Assert.AreEqual(2, SoSanhXeKhachService.LaySoTang("SLEEPER_40"));
        }
    }
}

