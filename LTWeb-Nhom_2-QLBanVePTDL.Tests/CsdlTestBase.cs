using System;
using System.Linq;
using System.Security.Cryptography;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    public abstract class CsdlTestBase
    {
        protected const int ChuyenDiMau = 1;
        protected const decimal DonGiaMau = 500000;

        protected QLBanVePTDLEntities TaoDb()
        {
            return new QLBanVePTDLEntities();
        }

        protected static string Hex(int soKyTu)
        {
            var bytes = new byte[(soKyTu + 1) / 2];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            return BitConverter.ToString(bytes).Replace("-", "").Substring(0, soKyTu);
        }

        // Tạo đơn trên chuyến 1, mỗi ghế một dòng chi tiết. Trạng thái 1, 2, 5 giữ ghế (DaDat = true).
        protected tblHoaDon TaoDonMau(QLBanVePTDLEntities db, int maTinhTrang, DateTime? hanThanhToan, params string[] soGhe)
        {
            var giuGhe = maTinhTrang == 1 || maTinhTrang == 2 || maTinhTrang == 5;
            var ngayKhoiHanh = DateTime.Now.AddDays(2);
            var chuyen = db.tblChuyenDis.Single(c => c.MaChuyenDi == ChuyenDiMau);
            var maHangVe = db.tblHangVes.Where(h => h.MaLoaiPT == chuyen.MaLoaiPT).Select(h => h.MaHangVe).OrderBy(m => m).First();

            var tamTinh = DonGiaMau * soGhe.Length;
            var hd = new tblHoaDon
            {
                MaDonHang = "T" + Hex(16).ToUpperInvariant(),
                HoTenNguoiDat = "Khach Test",
                SoDienThoai = "0900000000",
                Email = "test@example.com",
                CCCD = "012345678901",
                NgayDat = DateTime.Now,
                TamTinh = tamTinh,
                GiamGia = 0,
                PhiDichVu = 0,
                ThueVAT = 0,
                TongTien = tamTinh,
                MaPTTT = 1,
                MaTinhTrang = maTinhTrang,
                HanThanhToan = hanThanhToan,
                MaTruyCap = Hex(32)
            };
            db.tblHoaDons.Add(hd);

            foreach (var so in soGhe)
            {
                hd.tblChiTietHoaDons.Add(new tblChiTietHoaDon
                {
                    MaChuyenDi = ChuyenDiMau,
                    LoaiDichVu = "Test",
                    TuyenDuong = "HAN - SGN",
                    SoLuong = 1,
                    DonGia = DonGiaMau,
                    ThanhTien = DonGiaMau,
                    ThongTinChoNgoi = "Chỗ: " + so + " | Test",
                    LoaiPT = "train",
                    Logo = "",
                    NgayKhoiHanh = ngayKhoiHanh
                });

                var ghe = db.tblGhes.SingleOrDefault(g => g.MaChuyenDi == ChuyenDiMau && g.SoGhe == so);
                if (ghe == null)
                {
                    ghe = new tblGhe { MaChuyenDi = ChuyenDiMau, SoGhe = so, MaHangVe = maHangVe };
                    db.tblGhes.Add(ghe);
                }
                ghe.DaDat = giuGhe;
            }

            db.SaveChanges();
            return hd;
        }
    }
}
