using System.Linq;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using QRCoder;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class Task9Tests : CsdlTestBase
    {
        [TestMethod]
        public void QrCoder_TaoAnhPngHopLe()
        {
            byte[] png;
            using (var gen = new QRCodeGenerator())
            using (QRCodeData data = gen.CreateQrCode("ABCDEF0123456789ABCDEF0123456789", QRCodeGenerator.ECCLevel.M))
            using (var qr = new PngByteQRCode(data))
            {
                png = qr.GetGraphic(8);
            }

            Assert.IsNotNull(png);
            Assert.IsTrue(png.Length > 100);
            // Chữ ký header chuẩn PNG: 89 50 4E 47
            Assert.AreEqual(0x89, png[0]);
            Assert.AreEqual(0x50, png[1]);
            Assert.AreEqual(0x4E, png[2]);
            Assert.AreEqual(0x47, png[3]);
        }

        [TestMethod]
        public void DonCu_Vth9002_KhongCoHanThanhToanVaMaVe_KhongBiHetHan()
        {
            using (var db = TaoDb())
            {
                tblHoaDon hd = db.tblHoaDons.FirstOrDefault(h => h.MaDonHang == "VTH-9002");
                if (hd != null)
                {
                    Assert.IsNull(hd.HanThanhToan);
                    int soChuyen = DonHangService.XuLyDonHetHan(db, _ => true);
                    tblHoaDon sau = db.tblHoaDons.AsNoTracking().Single(h => h.MaHD == hd.MaHD);
                    Assert.AreEqual(hd.MaTinhTrang, sau.MaTinhTrang);
                    Assert.IsTrue(soChuyen >= 0);
                }
            }
        }
    }
}
