using System;
using System.Collections.Generic;
using System.Linq;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class Task4Tests : CsdlTestBase
    {
        [TestMethod]
        public void HuyDonModalModel_KhoiTaoVaGanGiaTri()
        {
            var model = new HuyDonModalModel
            {
                MaDonHang = "VTH2612130957",
                DanhSachGhe = new List<string> { "A05", "A06" }
            };

            Assert.AreEqual("VTH2612130957", model.MaDonHang);
            CollectionAssert.AreEqual(new[] { "A05", "A06" }, model.DanhSachGhe);
        }

        [TestMethod]
        public void HuyDonModalModel_MacDinhDanhSachGheKhongNull()
        {
            var model = new HuyDonModalModel();

            Assert.IsNotNull(model.DanhSachGhe);
            Assert.AreEqual(0, model.DanhSachGhe.Count);
        }

        [TestMethod]
        public void ChuyenTrangThai_KhachHuyDon2_ThanhCongVaNhaGhe()
        {
            string soGhe = "T4" + Hex(5);
            int maHD;

            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, TinhTrangDon.ChoThanhToan, DateTime.Now.AddMinutes(15), soGhe);
                maHD = hd.MaHD;

                bool ok = DonHangService.ChuyenTrangThai(
                    db,
                    maHD,
                    TinhTrangDon.ChoThanhToan,
                    TinhTrangDon.DaHuy,
                    "Khách huỷ đơn");

                Assert.IsTrue(ok);
            }

            using (var db = TaoDb())
            {
                var hd = db.tblHoaDons.Single(h => h.MaHD == maHD);
                Assert.AreEqual(TinhTrangDon.DaHuy, hd.MaTinhTrang);
                Assert.AreEqual("Khách huỷ đơn", hd.LyDoHuy);
                Assert.IsFalse(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }

        [TestMethod]
        public void ChuyenTrangThai_DonDaThanhToan_KhongChuyenSangDaHuy()
        {
            string soGhe = "T4" + Hex(5);
            int maHD;

            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, TinhTrangDon.DaThanhToan, null, soGhe);
                maHD = hd.MaHD;

                bool ok = DonHangService.ChuyenTrangThai(
                    db,
                    maHD,
                    TinhTrangDon.ChoThanhToan,
                    TinhTrangDon.DaHuy,
                    "Khách huỷ đơn");

                Assert.IsFalse(ok);
            }

            using (var db = TaoDb())
            {
                var hd = db.tblHoaDons.Single(h => h.MaHD == maHD);
                Assert.AreEqual(TinhTrangDon.DaThanhToan, hd.MaTinhTrang);
                Assert.IsTrue(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == soGhe).DaDat);
            }
        }
    }
}
