using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class XeKhachController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        public ActionResult Index(string from, string to, string date, string nhaXe, string gia, string gio, string loaiXe, string sort, string q)
        {
            var query = db.tblChuyenDis.Where(c => c.MaLoaiPT == 3 && c.TrangThai);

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
            if (!string.IsNullOrEmpty(nhaXe) && int.TryParse(nhaXe, out int hangId))
            {
                query = query.Where(c => c.MaHang == hangId);
            }
            if (!string.IsNullOrEmpty(gia))
            {
                switch (gia)
                {
                    case "1":
                        query = query.Where(c => c.GiaCoBan < 300000);
                        break;
                    case "2":
                        query = query.Where(c => c.GiaCoBan >= 300000 && c.GiaCoBan <= 450000);
                        break;
                    case "3":
                        query = query.Where(c => c.GiaCoBan > 450000);
                        break;
                }
            }

            // Lọc theo giờ khởi hành
            if (!string.IsNullOrEmpty(gio))
            {
                switch (gio)
                {
                    case "sang": // 00:00 - 11:59
                        query = query.Where(c => string.Compare(c.GioKhoiHanh, "12:00") < 0);
                        break;
                    case "chieu": // 12:00 - 17:59
                        query = query.Where(c => string.Compare(c.GioKhoiHanh, "12:00") >= 0 && string.Compare(c.GioKhoiHanh, "18:00") < 0);
                        break;
                    case "toi": // 18:00 - 23:59
                        query = query.Where(c => string.Compare(c.GioKhoiHanh, "18:00") >= 0);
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
            ViewBag.NhaXe = nhaXe;
            ViewBag.Gia = gia;
            ViewBag.Gio = gio;
            ViewBag.LoaiXe = loaiXe;
            ViewBag.Sort = sort;
            ViewBag.Q = keyword;

            ViewBag.DiaDiems = db.tblDiaDiems
                .Where(d => d.TenBenXe != null && d.TenBenXe != "")
                .OrderBy(d => d.TenDiaDiem)
                .ToList();
            ViewBag.NhaXes = db.tblHangVanChuyens.Where(h => h.MaLoaiPT == 3).ToList();

            var list = query.ToList();
            if (!string.IsNullOrEmpty(loaiXe))
            {
                switch (loaiXe)
                {
                    case "giuong40":
                        list = list.Where(c => SoDoCho.XacDinhMauXeKhach(c) == "SLEEPER_40").ToList();
                        break;
                    case "limo34":
                        list = list.Where(c => SoDoCho.XacDinhMauXeKhach(c) == "LIMO_34").ToList();
                        break;
                    case "cabin":
                        list = list.Where(c => {
                            var m = SoDoCho.XacDinhMauXeKhach(c);
                            return m == "CABIN_22" || m == "CABIN_24";
                        }).ToList();
                        break;
                    case "ghevip":
                        list = list.Where(c => {
                            var m = SoDoCho.XacDinhMauXeKhach(c);
                            return m == "LIMO_11" || m == "LIMO_20";
                        }).ToList();
                        break;
                }
            }
            SoDoCho.DongBoDanhSach(db, list);
            return View(list);
        }

        public ActionResult Details(int? id)
        {
            if (!id.HasValue || id.Value <= 0)
            {
                return RedirectToAction("Index");
            }

            var chuyen = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == id.Value && c.MaLoaiPT == 3 && c.TrangThai);
            if (chuyen == null)
            {
                return RedirectToAction("Index");
            }

            var lienQuan = db.tblChuyenDis
                .Where(c => c.MaLoaiPT == 3 && c.MaDiemDi == chuyen.MaDiemDi && c.MaDiemDen == chuyen.MaDiemDen && c.MaChuyenDi != id.Value && c.TrangThai)
                .Take(3).ToList();
            if (lienQuan.Count < 3)
            {
                var daChon = lienQuan.Select(x => x.MaChuyenDi).Concat(new[] { id.Value }).ToList();
                var cungDiemDi = db.tblChuyenDis
                    .Where(c => c.MaLoaiPT == 3 && c.MaDiemDi == chuyen.MaDiemDi && !daChon.Contains(c.MaChuyenDi) && c.TrangThai)
                    .OrderBy(c => c.GioKhoiHanh)
                    .Take(3 - lienQuan.Count).ToList();
                lienQuan.AddRange(cungDiemDi);
            }
            if (lienQuan.Count < 3)
            {
                var daChon = lienQuan.Select(x => x.MaChuyenDi).Concat(new[] { id.Value }).ToList();
                var cungLoai = db.tblChuyenDis
                    .Where(c => c.MaLoaiPT == 3 && !daChon.Contains(c.MaChuyenDi) && c.TrangThai)
                    .OrderBy(c => c.GioKhoiHanh)
                    .Take(3 - lienQuan.Count).ToList();
                lienQuan.AddRange(cungLoai);
            }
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
