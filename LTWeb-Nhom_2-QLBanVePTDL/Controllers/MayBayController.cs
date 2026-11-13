using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class MayBayController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        public ActionResult Index(string from, string to, string date, string hang, string gia, string sort)
        {
            var query = db.tblChuyenDis.Where(c => c.MaLoaiPT == 1 && c.TrangThai);

            if (!string.IsNullOrEmpty(from))
            {
                query = query.Where(c => c.MaDiemDi == from);
            }
            if (!string.IsNullOrEmpty(to))
            {
                query = query.Where(c => c.MaDiemDen == to);
            }
            if (!string.IsNullOrEmpty(hang) && int.TryParse(hang, out int hangId))
            {
                query = query.Where(c => c.MaHang == hangId);
            }
            if (!string.IsNullOrEmpty(gia))
            {
                switch (gia)
                {
                    case "1":
                        query = query.Where(c => c.GiaCoBan < 1500000);
                        break;
                    case "2":
                        query = query.Where(c => c.GiaCoBan >= 1500000 && c.GiaCoBan <= 2500000);
                        break;
                    case "3":
                        query = query.Where(c => c.GiaCoBan > 2500000);
                        break;
                }
            }

            if (sort == "price_asc")
            {
                query = query.OrderBy(c => c.GiaCoBan);
            }
            else if (sort == "price_desc")
            {
                query = query.OrderByDescending(c => c.GiaCoBan);
            }
            else
            {
                query = query.OrderBy(c => c.GioKhoiHanh);
            }

            VnValidation.TryNormalizeFutureDate(date, out string ngayHopLe);
            ViewBag.From = from;
            ViewBag.To = to;
            ViewBag.Date = ngayHopLe;
            ViewBag.Hang = hang;
            ViewBag.Gia = gia;
            ViewBag.Sort = sort;

            ViewBag.DiaDiems = db.tblDiaDiems
                .Where(d => d.TenSanBay != null && d.TenSanBay != "")
                .OrderBy(d => d.TenDiaDiem)
                .ToList();
            ViewBag.Hangs = db.tblHangVanChuyens.Where(h => h.MaLoaiPT == 1).ToList();

            var list = query.ToList();
            SoDoCho.DongBoDanhSach(db, list);
            return View(list);
        }

        public ActionResult Details(int? id)
        {
            if (!id.HasValue || id.Value <= 0)
            {
                return RedirectToAction("Index");
            }

            var chuyen = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == id.Value && c.MaLoaiPT == 1 && c.TrangThai);
            if (chuyen == null)
            {
                return RedirectToAction("Index");
            }

            var lienQuan = db.tblChuyenDis
                .Where(c => c.MaLoaiPT == 1 && c.MaDiemDi == chuyen.MaDiemDi && c.MaDiemDen == chuyen.MaDiemDen && c.MaChuyenDi != id.Value && c.TrangThai)
                .Take(3).ToList();
            SoDoCho.DongBoDanhSach(db, lienQuan.Concat(new[] { chuyen }));
            ViewBag.ChuyenLienQuan = lienQuan;

            return View(chuyen);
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

