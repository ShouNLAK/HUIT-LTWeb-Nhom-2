using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using QRCoder;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class HoaDonController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        private tblNguoiDung NguoiDungPhien()
        {
            return Session != null ? Session["TaiKhoan"] as tblNguoiDung : null;
        }

        private string LayIpKhach()
        {
            string ip = Request != null ? Request.UserHostAddress : null;
            if (string.IsNullOrWhiteSpace(ip) || string.Equals(ip.Trim(), "::1", StringComparison.Ordinal))
            {
                return "127.0.0.1";
            }
            return ip.Trim();
        }

        private tblHoaDon NapHoaDonDayDu(string maDon)
        {
            return db.tblHoaDons
                .Include(h => h.tblChiTietHoaDons)
                .Include(h => h.tblTinhTrang)
                .Include(h => h.tblPhuongThucThanhToan)
                .Include(h => h.tblGiaoDichThanhToans)
                .Include(h => h.tblKhuyenMai)
                .Include(h => h.tblYeuCauHoanTiens)
                .FirstOrDefault(h => h.MaDonHang == maDon);
        }

        private bool CoQuyenXemDayDu(tblHoaDon hd, string token = null)
        {
            if (hd == null)
            {
                return false;
            }

            if (DonHangService.CoQuyenXem(db, hd, NguoiDungPhien(), token))
            {
                return true;
            }

            var recent = Session != null ? Session["RecentOrders"] as HashSet<string> : null;
            return recent != null && recent.Contains(hd.MaDonHang);
        }

        public ActionResult ChiTiet(string maDon, string token)
        {
            DonHangService.XuLyDonHetHan(db);

            string ma = (maDon ?? "").Trim();
            if (string.IsNullOrEmpty(ma))
            {
                return RedirectToAction("TraCuu");
            }

            tblHoaDon hd = NapHoaDonDayDu(ma);
            if (hd == null)
            {
                ViewBag.Loi = "Không tìm thấy hóa đơn điện tử cho mã đơn này.";
                return View();
            }

            if ((hd.MaTinhTrang == TinhTrangDon.ChoThanhToan || hd.MaTinhTrang == TinhTrangDon.DaHuy) && CoQuyenXemDayDu(hd, token))
            {
                VnpayClient client = VnpayClient.TuCauHinh();
                if (client != null)
                {
                    new ThanhToanService(db, client, LayIpKhach()).KiemLaiDon(hd, false);
                    hd = NapHoaDonDayDu(ma);
                }
            }

            bool xemDayDu = CoQuyenXemDayDu(hd, token);
            bool tokenHopLe = !string.IsNullOrEmpty(hd.MaTruyCap) && DonHangService.SoSanhAnToan(token, hd.MaTruyCap);
            bool coTheHuy = hd.MaTinhTrang == TinhTrangDon.ChoThanhToan
                && DonHangService.LaChuDon(db, hd, NguoiDungPhien());

            bool laChuDon = DonHangService.LaChuDon(db, hd, NguoiDungPhien());
            string lyDoKhongHoan = hd.MaTinhTrang == TinhTrangDon.DaThanhToan && laChuDon
                ? HoanTienService.LyDoKhongDuDieuKien(hd, true, DateTime.Now)
                : null;

            ViewBag.XemDayDu = xemDayDu;
            ViewBag.CoTheHuy = coTheHuy;
            ViewBag.LaChuDon = laChuDon;
            ViewBag.CoTheYeuCauHoan = hd.MaTinhTrang == TinhTrangDon.DaThanhToan && laChuDon && lyDoKhongHoan == null;
            ViewBag.LyDoKhongHoan = lyDoKhongHoan;
            ViewBag.TokenHopLe = tokenHopLe;
            ViewBag.TokenTruyen = tokenHopLe ? hd.MaTruyCap : null;
            return View(hd);
        }

        [HttpGet]
        public ActionResult QrVe(string maVe, string token)
        {
            string ma = (maVe ?? "").Trim();
            if (string.IsNullOrEmpty(ma))
            {
                return HttpNotFound();
            }

            tblChiTietHoaDon ct = db.tblChiTietHoaDons
                .Include(c => c.tblHoaDon)
                .FirstOrDefault(c => c.MaVe == ma);

            if (ct == null || ct.tblHoaDon == null)
            {
                return HttpNotFound();
            }

            if (ct.tblHoaDon.MaTinhTrang != TinhTrangDon.DaThanhToan
                && ct.tblHoaDon.MaTinhTrang != TinhTrangDon.ChoDuyetHoan)
            {
                return HttpNotFound();
            }

            if (!CoQuyenXemDayDu(ct.tblHoaDon, token))
            {
                return HttpNotFound();
            }

            byte[] png;
            using (var generator = new QRCodeGenerator())
            using (QRCodeData data = generator.CreateQrCode(ct.MaVe, QRCodeGenerator.ECCLevel.M))
            using (var qrCode = new PngByteQRCode(data))
            {
                png = qrCode.GetGraphic(8);
            }

            Response.Cache.SetCacheability(HttpCacheability.Private);
            Response.Cache.SetNoStore();
            return File(png, "image/png");
        }

        public ActionResult TraCuu(string maDon, string sdt)
        {
            string ma = (maDon ?? "").Trim();
            string phone = (sdt ?? "").Trim();
            bool laNhanVien = DonHangService.LaNhanVien(db, NguoiDungPhien());
            ViewBag.LaNhanVien = laNhanVien;

            if (string.IsNullOrEmpty(ma) && string.IsNullOrEmpty(phone))
            {
                return View();
            }

            if (!laNhanVien && (string.IsNullOrEmpty(ma) || string.IsNullOrEmpty(phone)))
            {
                ViewBag.LoiTraCuu = "Nhập cả mã đơn và số điện thoại đặt vé";
                ViewBag.MaDon = ma;
                ViewBag.SDT = phone;
                return View();
            }

            if (ma.Length > 30 || phone.Length > 20)
            {
                ViewBag.MaDon = ma;
                ViewBag.SDT = phone;
                return View(new List<tblHoaDon>());
            }

            var query = db.tblHoaDons.AsQueryable();
            if (!string.IsNullOrEmpty(ma))
            {
                string maUpper = ma.ToUpper();
                query = query.Where(h => h.MaDonHang.ToUpper() == maUpper);
            }
            if (!string.IsNullOrEmpty(phone))
            {
                query = query.Where(h => h.SoDienThoai == phone);
            }

            var results = query.OrderByDescending(h => h.NgayDat).ToList();
            var allowedFull = new HashSet<string>(results.Where(h => CoQuyenXemDayDu(h)).Select(h => h.MaDonHang));
            ViewBag.AllowedFullIds = allowedFull;
            ViewBag.MaDon = ma;
            ViewBag.SDT = phone;
            return View(results);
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
