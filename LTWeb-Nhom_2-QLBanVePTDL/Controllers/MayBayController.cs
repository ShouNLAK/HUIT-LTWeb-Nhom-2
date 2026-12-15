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

        public ActionResult Index(string from, string to, string date, string hang, string gia, string sort, string q)
        {
            var query = db.tblChuyenDis.Where(c => c.MaLoaiPT == 1 && c.TrangThai);

            string keyword = (q ?? "").Trim();
            if (keyword.Length > 100) keyword = keyword.Substring(0, 100);
            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(c =>
                    c.SoHieuChuyen.Contains(keyword) ||
                    c.TenChuyenDi.Contains(keyword) ||
                    c.PhuongTien.Contains(keyword) ||
                    c.LoaiChuyen.Contains(keyword) ||
                    (c.tblHangVanChuyen != null && c.tblHangVanChuyen.TenHang.Contains(keyword)));
            }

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

            bool ngayHopLeFlag = VnValidation.TryNormalizeFutureDate(date, out string ngayHopLe);
            if (!string.IsNullOrWhiteSpace(date) && !ngayHopLeFlag)
            {
                ViewBag.CanhBaoNgay = "Ngày khởi hành không hợp lệ hoặc ngoài phạm vi (hôm nay đến 2 năm tới). Đã đặt lại về hôm nay.";
            }
            if (!string.IsNullOrEmpty(from) && !string.IsNullOrEmpty(to) && string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.CanhBaoTuyen = "Điểm đi và điểm đến không thể trùng nhau. Vui lòng chọn hai địa điểm khác nhau.";
            }
            ViewBag.From = from;
            ViewBag.To = to;
            ViewBag.Date = ngayHopLe;
            ViewBag.Hang = hang;
            ViewBag.Gia = gia;
            ViewBag.Sort = sort;
            ViewBag.Q = keyword;

            ViewBag.DiaDiems = db.tblDiaDiems
                .Where(d => d.TenSanBay != null && d.TenSanBay != "")
                .OrderBy(d => d.TenDiaDiem)
                .ToList();
            ViewBag.Hangs = db.tblHangVanChuyens.Where(h => h.MaLoaiPT == 1).ToList();

            var list = query.ToList();
            SoDoCho.DongBoDanhSach(db, list);
            return View(list);
        }

        public ActionResult Details(int? id, string date)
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
            if (lienQuan.Count < 3)
            {
                var daChon = lienQuan.Select(x => x.MaChuyenDi).Concat(new[] { id.Value }).ToList();
                var cungDiemDi = db.tblChuyenDis
                    .Where(c => c.MaLoaiPT == 1 && c.MaDiemDi == chuyen.MaDiemDi && !daChon.Contains(c.MaChuyenDi) && c.TrangThai)
                    .OrderBy(c => c.GioKhoiHanh)
                    .Take(3 - lienQuan.Count).ToList();
                lienQuan.AddRange(cungDiemDi);
            }
            if (lienQuan.Count < 3)
            {
                var daChon = lienQuan.Select(x => x.MaChuyenDi).Concat(new[] { id.Value }).ToList();
                var cungLoai = db.tblChuyenDis
                    .Where(c => c.MaLoaiPT == 1 && !daChon.Contains(c.MaChuyenDi) && c.TrangThai)
                    .OrderBy(c => c.GioKhoiHanh)
                    .Take(3 - lienQuan.Count).ToList();
                lienQuan.AddRange(cungLoai);
            }
            SoDoCho.DongBoDanhSach(db, lienQuan.Concat(new[] { chuyen }));
            VnValidation.TryNormalizeFutureDate(date, out string ngayHopLe);
            ViewBag.Date = ngayHopLe;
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

