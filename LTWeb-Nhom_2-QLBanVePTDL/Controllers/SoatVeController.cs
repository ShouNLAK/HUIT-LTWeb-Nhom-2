using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class SoatVeController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        private tblNguoiDung NhanVienHienTai()
        {
            var sessionUser = Session != null ? Session["TaiKhoan"] as tblNguoiDung : null;
            if (!DonHangService.LaNhanVien(db, sessionUser))
            {
                return null;
            }
            return db.tblNguoiDungs.Find(sessionUser.MaND);
        }

        private static DateTime DocNgay(string ngay)
        {
            DateTime d;
            if (!string.IsNullOrWhiteSpace(ngay)
                && DateTime.TryParseExact(ngay.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            {
                return d.Date;
            }
            return DateTime.Today;
        }

        public ActionResult Index(int? maChuyenDi, string ngay)
        {
            tblNguoiDung nv = NhanVienHienTai();
            if (nv == null)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "SoatVe") });
            }

            DateTime ngaySoat = DocNgay(ngay);
            ViewBag.ChuyenDis = db.tblChuyenDis
                .Include(c => c.tblLoaiPhuongTien)
                .OrderBy(c => c.MaLoaiPT)
                .ThenBy(c => c.SoHieuChuyen)
                .ToList();
            ViewBag.MaChuyenDi = maChuyenDi;
            ViewBag.Ngay = ngaySoat;
            ViewBag.LaQuanTri = nv.MaVaiTro == 1;

            tblChuyenDi chuyen = maChuyenDi.HasValue ? db.tblChuyenDis.Find(maChuyenDi.Value) : null;
            ViewBag.ChuyenDangSoat = chuyen;
            List<HanhKhachSoat> ds = chuyen != null
                ? SoatVeService.DanhSachHanhKhach(db, chuyen.MaChuyenDi, ngaySoat)
                : new List<HanhKhachSoat>();
            return View(ds);
        }

        [HttpGet]
        public ActionResult DanhSach(int maChuyenDi, string ngay)
        {
            if (NhanVienHienTai() == null)
            {
                return new HttpStatusCodeResult(403);
            }
            return PartialView("_DanhSachHanhKhach", SoatVeService.DanhSachHanhKhach(db, maChuyenDi, DocNgay(ngay)));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult KiemVe(string maVe, int maChuyenDi, string ngay, bool boQuaKhungGio = false)
        {
            tblNguoiDung nv = NhanVienHienTai();
            if (nv == null)
            {
                Response.StatusCode = 403;
                Response.TrySkipIisCustomErrors = true;
                return Json(new { hopLe = false, ketQua = "KhongCoQuyen", thongBao = "Phiên đăng nhập đã hết. Đăng nhập lại bằng tài khoản nhân viên." });
            }

            string ma = (maVe ?? "").Trim();
            if (ma.Length == 0 || ma.Length > 64)
            {
                return Json(new { hopLe = false, ketQua = KetQuaSoatVe.KhongTimThay.ToString(), thongBao = "Không tìm thấy vé có mã này." });
            }

            KetQuaKiemVe kq = SoatVeService.KiemVaCheckIn(db, ma, maChuyenDi, DocNgay(ngay), nv, boQuaKhungGio, DateTime.Now);
            return Json(new
            {
                hopLe = kq.KetQua == KetQuaSoatVe.HopLe,
                ketQua = kq.KetQua.ToString(),
                thongBao = kq.ThongBao,
                soGhe = kq.SoGhe,
                hoTen = kq.HoTen,
                maDonHang = kq.MaDonHang,
                ngoaiKhungGio = kq.NgoaiKhungGio
            });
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
