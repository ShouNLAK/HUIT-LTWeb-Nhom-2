using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class HoaDonController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        private bool CoQuyenXemDayDu(tblHoaDon hd)
        {
            if (hd == null) return false;
            var sessionUser = Session["TaiKhoan"] as tblNguoiDung;
            if (sessionUser != null)
            {
                var user = db.tblNguoiDungs.FirstOrDefault(u => u.MaND == sessionUser.MaND && u.TrangThai);
                if (user != null)
                {
                    if (user.MaVaiTro == 1 || user.MaVaiTro == 2) return true;
                    if (hd.MaND == user.MaND) return true;
                }
            }
            var recent = Session["RecentOrders"] as HashSet<string>;
            return recent != null && recent.Contains(hd.MaDonHang);
        }

        public ActionResult ChiTiet(string maDon)
        {
            string ma = (maDon ?? "").Trim();
            if (string.IsNullOrEmpty(ma))
            {
                return RedirectToAction("TraCuu");
            }

            var hd = db.tblHoaDons.FirstOrDefault(h => h.MaDonHang == ma);
            if (hd == null)
            {
                ViewBag.Loi = "Không tìm thấy hóa đơn điện tử cho mã đơn này.";
                return View();
            }

            ViewBag.XemDayDu = CoQuyenXemDayDu(hd);
            return View(hd);
        }

        public ActionResult TraCuu(string maDon, string sdt)
        {
            string ma = (maDon ?? "").Trim();
            string phone = (sdt ?? "").Trim();
            if (string.IsNullOrEmpty(ma) && string.IsNullOrEmpty(phone))
            {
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
            var allowedFull = new HashSet<string>(results.Where(CoQuyenXemDayDu).Select(h => h.MaDonHang));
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

