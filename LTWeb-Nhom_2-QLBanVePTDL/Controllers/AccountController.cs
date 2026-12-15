using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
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

        private string LayIpKhach()
        {
            string ip = Request != null ? Request.UserHostAddress : null;
            if (string.IsNullOrWhiteSpace(ip) || string.Equals(ip.Trim(), "::1", StringComparison.Ordinal))
            {
                return "127.0.0.1";
            }
            return ip.Trim();
        }

        private static bool LaLoiTrungKhoaUnique(DbUpdateException ex)
        {
            Exception current = ex;
            while (current != null)
            {
                if (current is SqlException sqlEx && (sqlEx.Number == 2627 || sqlEx.Number == 2601))
                {
                    return true;
                }
                current = current.InnerException;
            }
            return false;
        }

        private void LuuFormDangKy(string username, string email, string hoTen, string sdt, string cccd, string diaChi)
        {
            ViewBag.TenDangNhap = username;
            ViewBag.Email = email;
            ViewBag.HoTen = hoTen;
            ViewBag.SoDienThoai = sdt;
            ViewBag.CCCD = cccd;
            ViewBag.DiaChi = diaChi;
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
                ViewBag.Username = taiKhoan;
                ViewBag.Loi = "Vui lòng nhập đầy đủ tên đăng nhập/email và mật khẩu hợp lệ.";
                return View("Login");
            }

            var user = db.tblNguoiDungs.FirstOrDefault(u => u.Email == taiKhoan || u.TenDangNhap == taiKhoan);
            if (user != null && PasswordHasher.VerifyPassword(user.MatKhau, password, out bool needsRehash))
            {
                if (!user.TrangThai)
                {
                    ViewBag.ReturnUrl = returnUrl;
                    ViewBag.Username = taiKhoan;
                    ViewBag.Loi = "Tài khoản này đang tạm khóa. Vui lòng liên hệ quản trị viên.";
                    return View("Login");
                }

                if (needsRehash)
                {
                    user.MatKhau = PasswordHasher.HashPassword(password);
                    db.SaveChanges();
                }

                return FinishLogin(user, returnUrl);
            }

            ViewBag.ReturnUrl = returnUrl;
            ViewBag.Username = taiKhoan;
            ViewBag.Loi = "Tài khoản hoặc mật khẩu không chính xác.";
            return View("Login");
        }

        private ActionResult FinishLogin(tblNguoiDung user, string returnUrl)
        {
            Session.Remove("GooglePending");
            Session.Remove("GoogleNonce");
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

        [Serializable]
        private sealed class PendingGoogle
        {
            public string Subject, Email, ReturnUrl;
            public string Key = Guid.NewGuid().ToString("N");
            public DateTime Expires = DateTime.UtcNow.AddMinutes(15);
        }

        private PendingGoogle Pending(string key)
        {
            var google = Session["GooglePending"] as PendingGoogle;
            return google != null && google.Key == key && google.Expires > DateTime.UtcNow ? google : null;
        }

        private ActionResult LoginError(string message, string returnUrl = null)
        {
            ViewBag.Loi = message;
            ViewBag.ReturnUrl = returnUrl;
            return View("Login");
        }

        private void LinkGoogle(int userId, PendingGoogle google)
        {
            db.Database.ExecuteSqlCommand(
                "INSERT INTO dbo.tblGoogleLogin (MaND, GoogleSubject) VALUES (@p0, @p1)", userId, google.Subject);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async System.Threading.Tasks.Task<ActionResult> GoogleLogin(string credential, string returnUrl)
        {
            string client = System.Configuration.ConfigurationManager.AppSettings["GoogleClientId"];
            string nonce = Session["GoogleNonce"] as string;
            Session.Remove("GoogleNonce");
            Session.Remove("GooglePending");
            if (string.IsNullOrWhiteSpace(client) || string.IsNullOrEmpty(nonce) ||
                string.IsNullOrEmpty(credential) || credential.Length > 12000)
                return LoginError("Phiên đăng nhập Google đã hết hạn. Vui lòng thử lại.", returnUrl);

            Google.Apis.Auth.GoogleJsonWebSignature.Payload token;
            try
            {
                token = await Google.Apis.Auth.GoogleJsonWebSignature.ValidateAsync(credential,
                    new Google.Apis.Auth.GoogleJsonWebSignature.ValidationSettings { Audience = new[] { client } });
            }
            catch (Google.Apis.Auth.InvalidJwtException)
            {
                return LoginError("Không xác minh được tài khoản Google.", returnUrl);
            }
            catch (Exception ex) when (ex is System.Net.Http.HttpRequestException ||
                ex is System.OperationCanceledException || ex is System.Net.WebException)
            {
                return LoginError("Chưa kết nối được với Google. Hãy thử lại sau.", returnUrl);
            }
            if (token.Nonce != nonce || !token.EmailVerified || string.IsNullOrWhiteSpace(token.Subject) ||
                token.Subject.Length > 255 || string.IsNullOrEmpty(token.Email) || token.Email.Length > 100)
                return LoginError("Google chưa xác nhận được email hoặc phiên đăng nhập.", returnUrl);

            try
            {
                if (!db.Database.SqlQuery<int>("SELECT CASE WHEN OBJECT_ID('dbo.tblGoogleLogin','U') IS NULL THEN 0 ELSE 1 END").Single().Equals(1))
                    db.Database.ExecuteSqlCommand(@"CREATE TABLE dbo.tblGoogleLogin (
                        MaND int PRIMARY KEY REFERENCES dbo.tblNguoiDung(MaND) ON DELETE CASCADE,
                        GoogleSubject varchar(255) COLLATE Latin1_General_100_BIN2 NOT NULL UNIQUE)");
                int id = db.Database.SqlQuery<int>("SELECT MaND FROM dbo.tblGoogleLogin WHERE GoogleSubject=@p0", token.Subject).SingleOrDefault();
                if (id != 0)
                {
                    var linked = db.tblNguoiDungs.SingleOrDefault(u => u.MaND == id && u.TrangThai && u.MaVaiTro == 3);
                    if (linked == null) return LoginError("Tài khoản không thể đăng nhập bằng Google.", returnUrl);
                    return FinishLogin(linked, returnUrl);
                }
            }
            catch (SqlException)
            {
                return LoginError("Không thể truy cập bảng liên kết Google. Hãy kiểm tra quyền SQL Server.", returnUrl);
            }

            var pending = new PendingGoogle { Subject = token.Subject, Email = token.Email, ReturnUrl = returnUrl };
            if (db.tblNguoiDungs.Any(u => u.Email == token.Email))
            {
                Session["GooglePending"] = pending;
                ViewBag.GoogleKey = pending.Key;
                ViewBag.Email = token.Email;
                return View("Login");
            }

            string name = string.IsNullOrWhiteSpace(token.Name) ? token.Email.Split('@')[0] : token.Name.Trim();
            string avatar = "Content/img/Logo.jpg";
            if (Uri.TryCreate(token.Picture, UriKind.Absolute, out var picture) &&
                picture.Scheme == Uri.UriSchemeHttps && picture.Host.EndsWith(".googleusercontent.com", StringComparison.OrdinalIgnoreCase)
                && picture.AbsoluteUri.Length <= 255)
                avatar = picture.AbsoluteUri;

            var customer = new tblNguoiDung
            {
                TenDangNhap = "gg_" + Guid.NewGuid().ToString("N").Substring(0, 24),
                Email = token.Email,
                HoTen = name.Length > 100 ? name.Substring(0, 100) : name,
                MatKhau = PasswordHasher.HashPassword(Guid.NewGuid().ToString("N")),
                AnhDaiDien = avatar,
                GioiTinh = "Khác",
                DiaChi = "Việt Nam",
                MaVaiTro = 3,
                NgayTao = DateTime.Now,
                TrangThai = true
            };
            try
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    db.tblNguoiDungs.Add(customer);
                    db.SaveChanges();
                    LinkGoogle(customer.MaND, pending);
                    transaction.Commit();
                }
            }
            catch (DbUpdateException ex) when (LaLoiTrungKhoaUnique(ex))
            {
                return LoginError("Tài khoản vừa được tạo. Vui lòng đăng nhập Google lại.", returnUrl);
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return LoginError("Google đã được liên kết. Vui lòng đăng nhập lại.", returnUrl);
            }
            return FinishLogin(customer, returnUrl);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult GoogleLink(string googleKey, string password)
        {
            var pending = Pending(googleKey);
            if (pending == null) return LoginError("Phiên liên kết hết hạn. Hãy đăng nhập Google lại.");
            var user = db.tblNguoiDungs.SingleOrDefault(u => u.Email == pending.Email && u.TrangThai && u.MaVaiTro == 3);
            if (user == null || string.IsNullOrEmpty(password) || password.Length > 100 ||
                !PasswordHasher.VerifyPassword(user.MatKhau, password, out bool needsRehash))
            {
                ViewBag.GoogleKey = pending.Key;
                ViewBag.Email = pending.Email;
                return LoginError("Sai mật khẩu hoặc tài khoản không đủ điều kiện liên kết.", pending.ReturnUrl);
            }
            try { LinkGoogle(user.MaND, pending); }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                return LoginError("Tài khoản đã có liên kết Google. Hãy dùng cách đăng nhập cũ.", pending.ReturnUrl);
            }
            return FinishLogin(user, pending.ReturnUrl);
        }

        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register_Save(string TenDangNhap, string Email, string MatKhau, string NhapLaiMatKhau, string HoTen, string SoDienThoai, string CCCD, string DiaChi, bool DongYDieuKhoan = false)
        {
            string username = (TenDangNhap ?? "").Trim();
            string email = (Email ?? "").Trim();
            string hoTen = (HoTen ?? "").Trim();
            string sdt = (SoDienThoai ?? "").Trim();
            string cccd = (CCCD ?? "").Trim();
            string diaChi = (DiaChi ?? "").Trim();
            LuuFormDangKy(username, email, hoTen, sdt, cccd, diaChi);

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(MatKhau) || string.IsNullOrEmpty(hoTen) || string.IsNullOrEmpty(sdt) || string.IsNullOrEmpty(cccd))
            {
                ViewBag.Loi = "Vui lòng điền đầy đủ các thông tin bắt buộc (bao gồm SĐT và CCCD/CMND).";
                return View("Register");
            }

            if (!DongYDieuKhoan)
            {
                ViewBag.Loi = "Vui lòng đồng ý với Điều khoản dịch vụ và Chính sách bảo mật để đăng ký.";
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

            if (string.IsNullOrWhiteSpace(MatKhau) || MatKhau.Trim().Length < 6 || MatKhau.Length > 100)
            {
                ViewBag.Loi = "Mật khẩu phải từ 6 đến 100 ký tự và không được chỉ gồm khoảng trắng.";
                return View("Register");
            }

            if (!string.Equals(MatKhau, NhapLaiMatKhau ?? "", StringComparison.Ordinal))
            {
                ViewBag.Loi = "Mật khẩu xác nhận không khớp.";
                return View("Register");
            }

            if (!VnValidation.IsValidPhone(sdt))
            {
                ViewBag.Loi = "Số điện thoại phải thuộc đầu số hợp pháp tại Việt Nam (10-11 chữ số).";
                return View("Register");
            }

            if (!VnValidation.IsValidCccd(cccd))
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

            if (db.tblNguoiDungs.Any(u => u.SoDienThoai == sdt))
            {
                ViewBag.Loi = "Số điện thoại này đã được liên kết với tài khoản khác.";
                return View("Register");
            }

            if (db.tblNguoiDungs.Any(u => u.CCCD == cccd))
            {
                ViewBag.Loi = "Số CCCD này đã được đăng ký trước đó.";
                return View("Register");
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

            try
            {
                db.tblNguoiDungs.Add(uMoi);
                db.SaveChanges();
            }
            catch (DbUpdateException ex) when (LaLoiTrungKhoaUnique(ex))
            {
                ViewBag.Loi = "Tên đăng nhập, email, số điện thoại hoặc CCCD vừa được tài khoản khác đăng ký.";
                return View("Register");
            }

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
            ViewBag.FormHoTen = hoTen;
            ViewBag.FormSoDienThoai = sdt;
            ViewBag.FormCCCD = cccd;
            ViewBag.FormDiaChi = diaChi;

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

            bool coNhapDoiMatKhau = !string.IsNullOrEmpty(MatKhauMoi) || !string.IsNullOrEmpty(XacNhanMatKhauMoi) || !string.IsNullOrEmpty(MatKhauCu);
            if (coNhapDoiMatKhau)
            {
                if (string.IsNullOrEmpty(MatKhauMoi))
                {
                    ViewBag.Loi = "Vui lòng nhập mật khẩu mới nếu muốn đổi mật khẩu.";
                    return View("Profile", user);
                }
                if (!PasswordHasher.VerifyPassword(user.MatKhau, MatKhauCu ?? "", out _))
                {
                    ViewBag.Loi = "Mật khẩu cũ không chính xác.";
                    return View("Profile", user);
                }
                if (string.IsNullOrWhiteSpace(MatKhauMoi) || MatKhauMoi.Trim().Length < 6 || MatKhauMoi.Length > 100)
                {
                    ViewBag.Loi = "Mật khẩu mới phải từ 6 đến 100 ký tự và không được chỉ gồm khoảng trắng.";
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
            user.DiaChi = diaChi;

            try
            {
                db.SaveChanges();
            }
            catch (DbUpdateException ex) when (LaLoiTrungKhoaUnique(ex))
            {
                ViewBag.Loi = "Số điện thoại hoặc CCCD vừa được tài khoản khác sử dụng.";
                return View("Profile", user);
            }
            Session["TaiKhoan"] = user;
            Session["HoTen"] = user.HoTen;
            ViewBag.ThanhCong = "Cập nhật thông tin thành công!";
            ViewBag.FormHoTen = null;
            ViewBag.FormSoDienThoai = null;
            ViewBag.FormCCCD = null;
            ViewBag.FormDiaChi = null;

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
            DonHangService.XuLyDonHetHan(db);
            var hd = db.tblHoaDons.Include(h => h.tblGiaoDichThanhToans).FirstOrDefault(h => h.MaDonHang == ma);
            if (hd == null || !DonHangService.LaChuDon(db, hd, current))
            {
                TempData["Loi"] = "Không tìm thấy đơn hàng hoặc bạn không có quyền huỷ đơn này.";
                return RedirectToAction("LichSuDatVe");
            }

            VnpayClient client = VnpayClient.TuCauHinh();
            if (client != null && hd.MaTinhTrang == TinhTrangDon.ChoThanhToan)
            {
                new ThanhToanService(db, client, LayIpKhach()).KiemLaiDon(hd, false);
                db.Entry(hd).Reload();
            }

            if (hd.MaTinhTrang == TinhTrangDon.DaThanhToan)
            {
                TempData["Loi"] = "Đơn đã thanh toán không huỷ trực tiếp được. Dùng nút Yêu cầu hoàn tiền ở hoá đơn.";
                return RedirectToAction("LichSuDatVe");
            }

            bool coGiaoDichDangXuLy = db.tblGiaoDichThanhToans.Any(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY" && g.TrangThai == "KHOI_TAO");
            if (hd.MaTinhTrang == TinhTrangDon.ChoThanhToan && coGiaoDichDangXuLy)
            {
                TempData["Loi"] = "Đơn đang có giao dịch VNPAY chưa xác nhận xong kết quả. Vui lòng đợi đối soát trước khi huỷ.";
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
