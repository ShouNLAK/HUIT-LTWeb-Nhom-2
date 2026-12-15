using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class HomeController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        public ActionResult Index()
        {
            DateTime now = DateTime.Now;
            ViewBag.DiaDiems = db.tblDiaDiems.AsNoTracking().ToList();
            ViewBag.ChuyenBayNoiBat = db.tblChuyenDis.AsNoTracking().Include(c => c.tblHangVanChuyen).Where(c => c.MaLoaiPT == 1 && c.TrangThai).OrderBy(c => c.MaChuyenDi).Take(6).ToList();
            ViewBag.ChuyenTauNoiBat = db.tblChuyenDis.AsNoTracking().Include(c => c.tblHangVanChuyen).Where(c => c.MaLoaiPT == 2 && c.TrangThai).OrderBy(c => c.MaChuyenDi).Take(4).ToList();
            ViewBag.ChuyenXeNoiBat = db.tblChuyenDis.AsNoTracking().Include(c => c.tblHangVanChuyen).Where(c => c.MaLoaiPT == 3 && c.TrangThai).OrderBy(c => c.MaChuyenDi).Take(4).ToList();
            ViewBag.KhuyenMais = db.tblKhuyenMais.AsNoTracking().Where(k => k.TrangThai && k.NgayBatDau <= now && k.NgayKetThuc >= now).OrderBy(k => k.NgayKetThuc).ToList();
            ViewBag.TinTucs = db.tblTinTucs.AsNoTracking().OrderByDescending(t => t.NgayDang).Take(3).ToList();
            ViewBag.HangVanChuyen = db.tblHangVanChuyens.AsNoTracking().OrderBy(h => h.MaLoaiPT).ThenBy(h => h.MaHang).ToList();
            ViewBag.TongTuyen = db.tblTuyenDuongs.Count();
            ViewBag.TongChuyen = db.tblChuyenDis.Count();
            ViewBag.TongKhach = db.tblNguoiDungs.Count(u => u.MaVaiTro == 3);
            return View();
        }

        public ActionResult About()
        {
            ViewBag.TongTuyen = db.tblTuyenDuongs.Count();
            ViewBag.TongChuyen = db.tblChuyenDis.Count();
            ViewBag.TongKhach = db.tblNguoiDungs.Count(u => u.MaVaiTro == 3);
            ViewBag.HangVanChuyen = db.tblHangVanChuyens.ToList();
            return View();
        }

        public ActionResult Contact()
        {
            return View();
        }

        public ActionResult Error()
        {
            return View("~/Views/Shared/Error.cshtml");
        }

        [HttpGet]
        public ActionResult ThoiTiet(string codes)
        {
            var danhSach = (codes ?? "")
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var duLieu = ThoiTietService.MacDinh.LayThoiTiet(danhSach);
            return Json(new { success = true, data = duLieu }, JsonRequestBehavior.AllowGet);
        }

        private void LuuTamLienHe(string hoTen, string email, string sdt, string tieuDe, string noiDung)
        {
            TempData["LienHe_HoTen"] = hoTen;
            TempData["LienHe_Email"] = email;
            TempData["LienHe_SDT"] = sdt;
            TempData["LienHe_TieuDe"] = tieuDe;
            TempData["LienHe_NoiDung"] = noiDung;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GuiLienHe(string HoTen, string Email, string SoDienThoai, string TieuDe, string NoiDung)
        {
            string ten = (HoTen ?? "").Trim();
            string email = (Email ?? "").Trim();
            string sdt = (SoDienThoai ?? "").Trim();
            string tieuDe = (TieuDe ?? "").Trim();
            string noiDung = (NoiDung ?? "").Trim();

            if (string.IsNullOrEmpty(ten) || ten.Length < 2 || ten.Length > 100)
            {
                LuuTamLienHe(ten, email, sdt, tieuDe, noiDung);
                TempData["LoiLienHe"] = "Họ và tên cần dài từ 2 đến 100 ký tự.";
                return RedirectToAction("Contact");
            }
            if (!VnValidation.IsValidEmail(email))
            {
                LuuTamLienHe(ten, email, sdt, tieuDe, noiDung);
                TempData["LoiLienHe"] = "Địa chỉ email không đúng định dạng.";
                return RedirectToAction("Contact");
            }
            if (!string.IsNullOrEmpty(sdt) && (!VnValidation.IsValidPhone(sdt) || sdt.Length > 20))
            {
                LuuTamLienHe(ten, email, sdt, tieuDe, noiDung);
                TempData["LoiLienHe"] = "Số điện thoại phải là đầu số di động/cố định hợp lệ tại Việt Nam (10-11 chữ số).";
                return RedirectToAction("Contact");
            }
            if (tieuDe.Length > 200)
            {
                LuuTamLienHe(ten, email, sdt, tieuDe, noiDung);
                TempData["LoiLienHe"] = "Tiêu đề không được vượt quá 200 ký tự.";
                return RedirectToAction("Contact");
            }
            if (string.IsNullOrEmpty(noiDung) || noiDung.Length < 5 || noiDung.Length > 4000)
            {
                LuuTamLienHe(ten, email, sdt, tieuDe, noiDung);
                TempData["LoiLienHe"] = "Nội dung cần hỗ trợ phải từ 5 đến 4000 ký tự.";
                return RedirectToAction("Contact");
            }

            tblLienHe lh = new tblLienHe
            {
                HoTen = ten,
                Email = email,
                SoDienThoai = sdt,
                TieuDe = string.IsNullOrEmpty(tieuDe) ? "Yêu cầu hỗ trợ" : tieuDe,
                NoiDung = noiDung,
                NgayGui = System.DateTime.Now,
                DaXuLy = false
            };
            db.tblLienHes.Add(lh);
            db.SaveChanges();
            TempData["ThongBaoLienHe"] = "Cảm ơn bạn đã gửi liên hệ. Ban quản trị sẽ phản hồi trong thời gian sớm nhất!";
            return RedirectToAction("Contact");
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

