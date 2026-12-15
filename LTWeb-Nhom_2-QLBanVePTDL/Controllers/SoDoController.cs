using System.Linq;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class SoDoController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        public JsonResult LayGheDaDat(int id, string date = null)
        {
            var kqNgay = VnValidation.PhanTichNgayKhoiHanh(date, batBuoc: false);
            if (!kqNgay.HopLe)
            {
                return Json(new { success = false, maLoi = kqNgay.MaLoi, message = kqNgay.ThongBaoLoi }, JsonRequestBehavior.AllowGet);
            }

            DonHangService.XuLyDonHetHan(db);
            var chuyen = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == id && c.TrangThai);
            if (chuyen == null)
            {
                return Json(new { success = false, message = "Chuyến đi không tồn tại hoặc đã ngừng khai thác." }, JsonRequestBehavior.AllowGet);
            }

            var tatCaDaDat = db.tblGhes.Where(g => g.MaChuyenDi == id && g.DaDat).Select(g => g.SoGhe).ToList();
            var daDat = tatCaDaDat
                .Where(s => SoDoCho.Tinh(chuyen, s).HopLe)
                .Select(s => s.Trim().ToUpperInvariant())
                .Distinct(System.StringComparer.OrdinalIgnoreCase)
                .ToList();
            int tongSoCho = SoDoCho.TongSoChoTheoSoDo(chuyen);
            int soChoTrong = SoDoCho.TinhSoChoTrongThucTe(chuyen, daDat);
            string tenHang = chuyen.tblHangVanChuyen != null ? chuyen.tblHangVanChuyen.TenHang : chuyen.TenChuyenDi;
            string logoHang = chuyen.tblHangVanChuyen != null && !string.IsNullOrEmpty(chuyen.tblHangVanChuyen.Logo)
                ? Url.Content("~/" + chuyen.tblHangVanChuyen.Logo)
                : (!string.IsNullOrEmpty(chuyen.HinhAnh) ? Url.Content("~/" + chuyen.HinhAnh) : "");

            string mauXe = chuyen.MaLoaiPT == 1
                ? SoDoCho.XacDinhMauMayBay(chuyen)
                : (chuyen.MaLoaiPT == 2 ? SoDoCho.XacDinhCauHinhTau(chuyen) : SoDoCho.XacDinhMauXeKhach(chuyen));

            return Json(new
            {
                success = true,
                ngayDi = kqNgay.NgayChuanHoa,
                ngayDiHienThi = kqNgay.NgayHienThi,
                maChuyen = chuyen.MaChuyenDi,
                maLoaiPT = chuyen.MaLoaiPT,
                maHang = chuyen.MaHang,
                soHieu = chuyen.SoHieuChuyen,
                tenHang = tenHang,
                logoHang = logoHang,
                phuongTien = chuyen.PhuongTien,
                loaiChuyen = chuyen.LoaiChuyen,
                mauPhuongTien = mauXe,
                tienNghi = chuyen.TienNghi,
                soChoTrong = soChoTrong,
                tongSoCho = tongSoCho,
                giaGoc = chuyen.GiaCoBan,
                daDat = daDat
            }, JsonRequestBehavior.AllowGet);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
