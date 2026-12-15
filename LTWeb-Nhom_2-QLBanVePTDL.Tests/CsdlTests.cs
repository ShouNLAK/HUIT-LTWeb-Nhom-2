using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class CsdlTests : CsdlTestBase
    {
        [TestMethod]
        public void BangMoi_DocDuoc()
        {
            using (var db = TaoDb())
            {
                Assert.AreEqual(9, db.tblChinhSachHoans.Count());
                Assert.AreEqual("Chờ duyệt hoàn tiền", db.tblTinhTrangs.Find(5).TenTinhTrang);
                CollectionAssert.AreEquivalent(new[] { "bank", "card", "vnpayqr" },
                    db.tblPhuongThucThanhToans.Where(p => p.TrangThai).Select(p => p.MaDinhDanh).ToArray());
                Assert.IsFalse(db.tblKhuyenMais.Single(k => k.CodeKM == "MOMO5").TrangThai);
                Assert.AreEqual(0, db.tblGiaoDichThanhToans.Count(g => g.MaHD < 0));
            }
        }

        [TestMethod]
        public void TaoDonMau_GhiDuocCotMoi()
        {
            int maHD;
            using (var db = TaoDb())
            {
                var hd = TaoDonMau(db, 2, DateTime.Now.AddMinutes(15), "Z1");
                maHD = hd.MaHD;
                db.tblGiaoDichThanhToans.Add(new tblGiaoDichThanhToan
                {
                    MaHD = maHD,
                    LoaiGD = "PAY",
                    MaThamChieu = "TEST" + Hex(20),
                    SoTien = hd.TongTien,
                    TrangThai = "KHOI_TAO",
                    ThoiDiemTao = DateTime.Now,
                    UrlThanhToan = "https://example.invalid/pay"
                });
                db.SaveChanges();
            }

            using (var db = TaoDb())
            {
                var hd = db.tblHoaDons.Single(h => h.MaHD == maHD);
                Assert.IsNotNull(hd.HanThanhToan);
                Assert.IsNotNull(hd.MaTruyCap);
                Assert.AreEqual(1, hd.tblChiTietHoaDons.Count);
                Assert.IsNotNull(hd.tblChiTietHoaDons.Single().NgayKhoiHanh);
                Assert.AreEqual(1, hd.tblGiaoDichThanhToans.Count);
                Assert.IsTrue(db.tblGhes.Single(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == "Z1").DaDat);
            }
        }
    }
}
