using System;
using System.Data.Entity;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class AccountController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        private tblNguoiDung LayNguoiDungHienTai()
        {
            tblNguoiDung sessionUser = Session["TaiKhoan"] as tblNguoiDung;
            if (sessionUser == null)
            {
                return null;
            }
            var user = db.tblNguoiDungs.FirstOrDefault(u => u.MaND == sessionUser.MaND && u.TrangThai);
            if (user == null)
            {
                Session.Remove("TaiKhoan");
                Session.Remove("HoTen");
                Session.Remove("VaiTro");
                return null;
            }
            Session["TaiKhoan"] = user;
            Session["HoTen"] = user.HoTen;
            Session["VaiTro"] = user.MaVaiTro;
            return user;
        }

        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login_Check(string username, string password, string returnUrl)
        {
            string taiKhoan = (username ?? "").Trim();
            if (string.IsNullOrEmpty(taiKhoan) || string.IsNullOrEmpty(password) || taiKhoan.Length > 100 || password.Length > 100)
            {
                ViewBag.ReturnUrl = returnUrl;
                ViewBag.Loi = "Vui lòng nhập đầy đủ tên đăng nhập/email và mật khẩu hợp lệ.";
                return View("Login");
            }

            var user = db.tblNguoiDungs.FirstOrDefault(u => u.Email == taiKhoan || u.TenDangNhap == taiKhoan);
            if (user != null && PasswordHasher.VerifyPassword(user.MatKhau, password, out bool needsRehash))
            {
                if (!user.TrangThai)
                {
                    ViewBag.ReturnUrl = returnUrl;
                    ViewBag.Loi = "Tài khoản này đang tạm khóa. Vui lòng liên hệ quản trị viên.";
                    return View("Login");
                }

                if (needsRehash)
                {
                    user.MatKhau = PasswordHasher.HashPassword(password);
                    db.SaveChanges();
                }

                Session.Remove("RecentOrders");
                Session.Remove("DonVuaDat");
                Session.Remove("DonVuaDatToken");
                Session.Remove("VeVuaGo");
                Session["TaiKhoan"] = user;
                Session["HoTen"] = user.HoTen;
                Session["VaiTro"] = user.MaVaiTro;

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                if (user.MaVaiTro == 1 || user.MaVaiTro == 2)
                {
                    return RedirectToAction("Index", "Admin");
                }
                return RedirectToAction("Index", "Home");
            }

            ViewBag.ReturnUrl = returnUrl;
            ViewBag.Loi = "Tài khoản hoặc mật khẩu không chính xác.";
            return View("Login");
        }

        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register_Save(string TenDangNhap, string Email, string MatKhau, string NhapLaiMatKhau, string HoTen, string SoDienThoai, string CCCD, string DiaChi)
        {
            string username = (TenDangNhap ?? "").Trim();
            string email = (Email ?? "").Trim();
            string hoTen = (HoTen ?? "").Trim();
            string sdt = (SoDienThoai ?? "").Trim();
            string cccd = (CCCD ?? "").Trim();
            string diaChi = (DiaChi ?? "").Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(MatKhau) || string.IsNullOrEmpty(hoTen))
            {
                ViewBag.Loi = "Vui lòng điền đầy đủ các thông tin bắt buộc.";
                return View("Register");
            }

            if (!Regex.IsMatch(username, @"^[a-zA-Z0-9_]{4,30}$"))
            {
                ViewBag.Loi = "Tên đăng nhập từ 4-30 ký tự, chỉ gồm chữ, số và dấu gạch dưới.";
                return View("Register");
            }

            if (hoTen.Length < 2 || hoTen.Length > 100)
            {
                ViewBag.Loi = "Họ tên không hợp lệ (từ 2 đến 100 ký tự).";
                return View("Register");
            }

            if (diaChi.Length > 255)
            {
                ViewBag.Loi = "Địa chỉ không được vượt quá 255 ký tự.";
                return View("Register");
            }

            if (!VnValidation.IsValidEmail(email))
            {
                ViewBag.Loi = "Địa chỉ email không đúng định dạng.";
                return View("Register");
            }

            if (MatKhau.Length < 6 || MatKhau.Length > 100)
            {
                ViewBag.Loi = "Mật khẩu phải từ 6 đến 100 ký tự.";
                return View("Register");
            }

            if (!string.Equals(MatKhau, NhapLaiMatKhau ?? "", StringComparison.Ordinal))
            {
                ViewBag.Loi = "Mật khẩu xác nhận không khớp.";
                return View("Register");
            }

            if (!string.IsNullOrEmpty(sdt) && !VnValidation.IsValidPhone(sdt))
            {
                ViewBag.Loi = "Số điện thoại phải thuộc đầu số hợp pháp tại Việt Nam (10-11 chữ số).";
                return View("Register");
            }

            if (!string.IsNullOrEmpty(cccd) && !VnValidation.IsValidCccd(cccd))
            {
                ViewBag.Loi = "Số CCCD (12 số theo mã 63 tỉnh thành) hoặc CMND (9 số) không hợp lệ.";
                return View("Register");
            }

            if (db.tblNguoiDungs.Any(u => u.TenDangNhap.ToLower() == username.ToLower()))
            {
                ViewBag.Loi = "Tên đăng nhập này đã được sử dụng.";
                return View("Register");
            }

            if (db.tblNguoiDungs.Any(u => u.Email.ToLower() == email.ToLower()))
            {
                ViewBag.Loi = "Email này đã được đăng ký tài khoản.";
                return View("Register");
            }

            if (!string.IsNullOrEmpty(sdt) && db.tblNguoiDungs.Any(u => u.SoDienThoai == sdt))
            {
                ViewBag.Loi = "Số điện thoại này đã được liên kết với tài khoản khác.";
                return View("Register");
            }

            if (!string.IsNullOrEmpty(cccd) && db.tblNguoiDungs.Any(u => u.CCCD == cccd))
            {
                ViewBag.Loi = "Số CCCD này đã được đăng ký trước đó.";
                return View("Register");
            }

            Random rnd = new Random();
            if (string.IsNullOrEmpty(sdt))
            {
                do
                {
                    sdt = "09" + rnd.Next(10000000, 99999999).ToString();
                } while (db.tblNguoiDungs.Any(u => u.SoDienThoai == sdt));
            }
            if (string.IsNullOrEmpty(cccd))
            {
                do
                {
                    cccd = "079095" + rnd.Next(100001, 999999).ToString();
                } while (db.tblNguoiDungs.Any(u => u.CCCD == cccd));
            }

            tblNguoiDung uMoi = new tblNguoiDung
            {
                TenDangNhap = username,
                Email = email,
                MatKhau = PasswordHasher.HashPassword(MatKhau),
                HoTen = hoTen,
                SoDienThoai = sdt,
                CCCD = cccd,
                NgaySinh = new DateTime(1995, 1, 1),
                GioiTinh = "Nam",
                DiaChi = !string.IsNullOrEmpty(diaChi) ? diaChi : "Việt Nam",
                AnhDaiDien = "Content/img/Logo.jpg",
                MaVaiTro = 3,
                NgayTao = DateTime.Now,
                TrangThai = true
            };

            db.tblNguoiDungs.Add(uMoi);
            db.SaveChanges();

            TempData["ThanhCong"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
            TempData["ThongBao"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("Index", "Home");
        }

        public new ActionResult Profile()
        {
            tblNguoiDung user = LayNguoiDungHienTai();
            if (user == null)
            {
                return RedirectToAction("Login", new { returnUrl = Url.Action("Profile") });
            }

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatProfile(string HoTen, string SoDienThoai, string CCCD, string DiaChi, string MatKhauCu, string MatKhauMoi, string XacNhanMatKhauMoi)
        {
            tblNguoiDung user = LayNguoiDungHienTai();
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            string hoTen = (HoTen ?? "").Trim();
            string sdt = (SoDienThoai ?? "").Trim();
            string cccd = (CCCD ?? "").Trim();
            string diaChi = (DiaChi ?? "").Trim();

            if (hoTen.Length < 2 || hoTen.Length > 100)
            {
                ViewBag.Loi = "Họ tên phải từ 2 đến 100 ký tự.";
                return View("Profile", user);
            }
            if (diaChi.Length > 255)
            {
                ViewBag.Loi = "Địa chỉ không được vượt quá 255 ký tự.";
                return View("Profile", user);
            }
            if (!VnValidation.IsValidPhone(sdt))
            {
                ViewBag.Loi = "Số điện thoại phải thuộc đầu số hợp pháp tại Việt Nam (10-11 chữ số).";
                return View("Profile", user);
            }
            if (!VnValidation.IsValidCccd(cccd))
            {
                ViewBag.Loi = "Số CCCD (12 số theo mã 63 tỉnh thành) hoặc CMND (9 số) không hợp lệ.";
                return View("Profile", user);
            }
            if (db.tblNguoiDungs.Any(u => u.SoDienThoai == sdt && u.MaND != user.MaND))
            {
                ViewBag.Loi = "Số điện thoại này đã được tài khoản khác sử dụng.";
                return View("Profile", user);
            }
            if (db.tblNguoiDungs.Any(u => u.CCCD == cccd && u.MaND != user.MaND))
            {
                ViewBag.Loi = "Số CCCD này đã được tài khoản khác sử dụng.";
                return View("Profile", user);
            }

            if (!string.IsNullOrEmpty(MatKhauMoi))
            {
                if (!PasswordHasher.VerifyPassword(user.MatKhau, MatKhauCu ?? "", out _))
                {
                    ViewBag.Loi = "Mật khẩu cũ không chính xác.";
                    return View("Profile", user);
                }
                if (MatKhauMoi.Length < 6 || MatKhauMoi.Length > 100)
                {
                    ViewBag.Loi = "Mật khẩu mới phải từ 6 đến 100 ký tự.";
                    return View("Profile", user);
                }
                if (!string.Equals(MatKhauMoi, XacNhanMatKhauMoi ?? "", StringComparison.Ordinal))
                {
                    ViewBag.Loi = "Xác nhận mật khẩu mới không khớp.";
                    return View("Profile", user);
                }
                user.MatKhau = PasswordHasher.HashPassword(MatKhauMoi);
            }

            user.HoTen = hoTen;
            user.SoDienThoai = sdt;
            user.CCCD = cccd;
            user.DiaChi = string.IsNullOrEmpty(diaChi) ? user.DiaChi : diaChi;

            db.SaveChanges();
            Session["TaiKhoan"] = user;
            Session["HoTen"] = user.HoTen;
            ViewBag.ThanhCong = "Cập nhật thông tin thành công!";

            return View("Profile", user);
        }

        public ActionResult LichSuDatVe()
        {
            tblNguoiDung current = LayNguoiDungHienTai();
            if (current == null)
            {
                return RedirectToAction("Login", new { returnUrl = Url.Action("LichSuDatVe") });
            }

            DonHangService.XuLyDonHetHan(db);

            VnpayClient client = VnpayClient.TuCauHinh();
            if (client != null)
            {
                string ip = Request != null ? Request.UserHostAddress : null;
                if (string.IsNullOrWhiteSpace(ip) || string.Equals(ip.Trim(), "::1", StringComparison.Ordinal))
                {
                    ip = "127.0.0.1";
                }
                var svc = new ThanhToanService(db, client, ip.Trim());
                var donCanKiems = db.tblHoaDons
                    .Where(h => h.MaND == current.MaND
                        && (h.MaTinhTrang == TinhTrangDon.ChoThanhToan
                            || (h.MaTinhTrang == TinhTrangDon.DaHuy
                                && h.tblGiaoDichThanhToans.Any(g => g.LoaiGD == "PAY" && g.TrangThai == "THANH_CONG"))))
                    .ToList();
                foreach (var hd in donCanKiems)
                {
                    svc.KiemLaiDon(hd, false);
                }
            }

            var orders = db.tblHoaDons
                .Include(h => h.tblChiTietHoaDons)
                .Include(h => h.tblTinhTrang)
                .Include(h => h.tblPhuongThucThanhToan)
                .Include(h => h.tblGiaoDichThanhToans)
                .Include(h => h.tblYeuCauHoanTiens)
                .Where(h => h.MaND == current.MaND)
                .OrderByDescending(h => h.NgayDat)
                .ToList();

            return View(orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HuyVe(string maDon)
        {
            tblNguoiDung current = LayNguoiDungHienTai();
            if (current == null)
            {
                return RedirectToAction("Login");
            }

            string ma = (maDon ?? "").Trim();
            var hd = db.tblHoaDons.FirstOrDefault(h => h.MaDonHang == ma);
            if (hd == null || !DonHangService.LaChuDon(db, hd, current))
            {
                TempData["Loi"] = "Không tìm thấy đơn hàng hoặc bạn không có quyền huỷ đơn này.";
                return RedirectToAction("LichSuDatVe");
            }

            VnpayClient client = VnpayClient.TuCauHinh();
            if (client != null && hd.MaTinhTrang == TinhTrangDon.ChoThanhToan)
            {
                new ThanhToanService(db, client, "127.0.0.1").KiemLaiDon(hd, false);
                db.Entry(hd).Reload();
            }

            if (hd.MaTinhTrang == TinhTrangDon.DaThanhToan)
            {
                TempData["Loi"] = "Đơn đã thanh toán không huỷ trực tiếp được. Dùng nút Yêu cầu hoàn tiền ở hoá đơn.";
                return RedirectToAction("LichSuDatVe");
            }

            if (hd.MaTinhTrang != TinhTrangDon.ChoThanhToan ||
                !DonHangService.ChuyenTrangThai(db, hd.MaHD, TinhTrangDon.ChoThanhToan, TinhTrangDon.DaHuy, "Khách huỷ đơn"))
            {
                TempData["Loi"] = "Đơn đã thay đổi trạng thái, vui lòng tải lại.";
                return RedirectToAction("LichSuDatVe");
            }

            TempData["ThongBao"] = $"Đã hủy đơn hàng {ma} thành công.";
            return RedirectToAction("LichSuDatVe");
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
