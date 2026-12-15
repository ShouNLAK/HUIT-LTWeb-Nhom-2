using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class CartController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        private Cart LayGioHang()
        {
            Cart cart = Session["Cart"] as Cart;
            if (cart == null)
            {
                cart = new Cart();
                Session["Cart"] = cart;
            }
            return cart;
        }

        private void DongBoGioHang(Cart cart)
        {
            foreach (var item in cart.Items.ToList())
            {
                if (item.NgayDi == default(DateTime))
                {
                    if (DonHangService.TryDocNgayDi(item.ThongTinChoNgoi, out DateTime ngayDocDuoc))
                    {
                        item.NgayDi = ngayDocDuoc;
                    }
                    else
                    {
                        string maCho = SoDoCho.LayMaCho(item.ThongTinChoNgoi);
                        cart.Xoa(item.Id);
                        TempData["LoiVoucher"] = $"Vé {(string.IsNullOrEmpty(maCho) ? item.Id : maCho)} thiếu ngày đi nên đã được gỡ, vui lòng chọn lại.";
                    }
                }
            }

            var pttt = db.tblPhuongThucThanhToans.FirstOrDefault(p => p.MaPTTT == cart.MaPTTT && p.TrangThai);
            if (pttt == null)
            {
                pttt = db.tblPhuongThucThanhToans.Where(p => p.TrangThai).OrderBy(p => p.MaPTTT).FirstOrDefault();
                if (pttt != null)
                {
                    cart.MaPTTT = pttt.MaPTTT;
                }
            }
            cart.TyLeGiamPTTT = pttt != null ? pttt.TyLeGiam : 0m;

            if (cart.Items.Count == 0)
            {
                cart.MaKhuyenMai = null;
                cart.TyLeGiamGia = 0;
                cart.SoTienGiamToiDa = 0;
                cart.DonHangToiThieu = 0;
            }
        }

        private void ChuanBiViewBagGioHang(
            Cart cart,
            ThongTinDatCho formData = null,
            Dictionary<string, string> loiForm = null,
            string thongBaoGia = null)
        {
            DateTime now = DateTime.Now;
            ViewBag.PhuongThucThanhToan = db.tblPhuongThucThanhToans.Where(p => p.TrangThai).ToList();
            ViewBag.KhuyenMais = db.tblKhuyenMais
                .Where(k => k.TrangThai && k.NgayBatDau <= now && k.NgayKetThuc >= now)
                .ToList();
            ViewBag.ChinhSachHoan = db.tblChinhSachHoans
                .Include(c => c.tblLoaiPhuongTien)
                .OrderBy(c => c.MaLoaiPT)
                .ThenByDescending(c => c.SoGioToiThieu)
                .ToList();

            string maGuiForm = DonHangService.TaoMaNgauNhien();
            Session["MaGuiForm"] = maGuiForm;
            ViewBag.MaGuiForm = maGuiForm;

            ViewBag.ThongTinDatCho = formData;
            ViewBag.LoiForm = loiForm;
            ViewBag.ThongBaoGia = thongBaoGia;

            var veTam = Session["VeVuaGo"] as VeVuaGoTam;
            if (veTam != null && (now - veTam.ThoiDiemGo).TotalSeconds <= 15)
            {
                ViewBag.VeVuaGo = veTam;
            }
            else if (veTam != null)
            {
                Session.Remove("VeVuaGo");
            }
        }

        public ActionResult Index()
        {
            DonHangService.XuLyDonHetHan(db);
            Cart cart = LayGioHang();
            DongBoGioHang(cart);
            ChuanBiViewBagGioHang(cart);
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemVe(int maChuyen, string soGhe, string ngayDi)
        {
            string maCho = (soGhe ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(maCho) || maCho.Length > 20)
            {
                return Json(new { success = false, message = "Vui lòng chọn mã ghế hợp lệ." });
            }

            var kqNgay = VnValidation.PhanTichNgayKhoiHanh(ngayDi, batBuoc: true);
            if (!kqNgay.HopLe)
            {
                return Json(new { success = false, maLoi = kqNgay.MaLoi, message = kqNgay.ThongBaoLoi });
            }
            string ngay = kqNgay.NgayChuanHoa;

            var chuyen = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == maChuyen && c.TrangThai);
            if (chuyen == null)
            {
                return Json(new { success = false, message = "Chuyến đi không tồn tại, đã ngừng bán hoặc hết chỗ." });
            }

            DateTime ngayParsed = DateTime.ParseExact(ngay, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (!DonHangService.TryGhepNgayKhoiHanh(ngayParsed, chuyen.GioKhoiHanh, out DateTime ngayKhoiHanh)
                || ngayKhoiHanh <= DateTime.Now.AddMinutes(DonHangService.ThoiGianGiuChoPhut))
            {
                return Json(new { success = false, message = $"Chuyến {chuyen.SoHieuChuyen} ngày {ngay} đã khởi hành hoặc quá sát giờ đặt (tối thiểu trước {DonHangService.ThoiGianGiuChoPhut} phút)." });
            }

            var daDatChuyen = db.tblGhes.Where(g => g.MaChuyenDi == maChuyen && g.DaDat).Select(g => g.SoGhe).ToList();
            int choTrongThucTe = SoDoCho.TinhSoChoTrongThucTe(chuyen, daDatChuyen);
            if (choTrongThucTe <= 0)
            {
                return Json(new { success = false, message = "Chuyến đi không tồn tại, đã ngừng bán hoặc hết chỗ." });
            }

            ThongTinCho thongTin = SoDoCho.Tinh(chuyen, maCho);
            if (!thongTin.HopLe)
            {
                return Json(new { success = false, message = "Vị trí chỗ ngồi không hợp lệ." });
            }

            bool daBan = daDatChuyen.Any(g => string.Equals(g, maCho, StringComparison.OrdinalIgnoreCase));
            if (daBan)
            {
                return Json(new { success = false, message = "Chỗ " + maCho + " vừa có người đặt, vui lòng chọn chỗ khác." });
            }

            Cart cart = LayGioHang();
            if (cart.Items.Sum(x => x.SoLuong) >= 8)
            {
                return Json(new { success = false, message = "Mỗi đơn đặt tối đa 8 vé." });
            }

            bool daTrongGio = cart.Items.Any(x =>
                x.MaChuyenDi == maChuyen &&
                string.Equals(SoDoCho.LayMaCho(x.ThongTinChoNgoi), maCho, StringComparison.OrdinalIgnoreCase));
            if (daTrongGio)
            {
                return Json(new { success = false, message = "Chỗ " + maCho + " đã có trong giỏ vé của bạn." });
            }

            int soVeTrongGioChuyenNay = cart.Items.Where(x => x.MaChuyenDi == maChuyen).Sum(x => x.SoLuong);
            if (soVeTrongGioChuyenNay >= choTrongThucTe)
            {
                return Json(new { success = false, message = "Chuyến đi này không còn đủ chỗ trống." });
            }

            string loaiPT = chuyen.MaLoaiPT == 1 ? "flight" : (chuyen.MaLoaiPT == 2 ? "train" : "bus");
            string chiTiet = $"Chỗ: {maCho} | Hạng: {thongTin.Hang} | Chuyến: {chuyen.SoHieuChuyen} | Ngày đi: {ngay}";
            if (chiTiet.Length > 255) chiTiet = chiTiet.Substring(0, 255);
            string tuyenDuong = $"{chuyen.MaDiemDi} - {chuyen.MaDiemDen}";
            if (tuyenDuong.Length > 100) tuyenDuong = tuyenDuong.Substring(0, 100);
            string hangTen = chuyen.tblHangVanChuyen != null ? chuyen.tblHangVanChuyen.TenHang : "Đối tác";
            string tenDV = $"{hangTen} - {chuyen.SoHieuChuyen}";
            if (tenDV.Length > 150) tenDV = tenDV.Substring(0, 150);
            string logoHang = chuyen.tblHangVanChuyen != null && !string.IsNullOrEmpty(chuyen.tblHangVanChuyen.Logo) ? chuyen.tblHangVanChuyen.Logo : (chuyen.HinhAnh ?? "");
            if (logoHang.Length > 255) logoHang = logoHang.Substring(0, 255);

            CartItem item = new CartItem(maChuyen, tenDV, tuyenDuong, thongTin.Gia, chiTiet, loaiPT, logoHang, 1);
            item.NgayDi = ngayParsed;
            cart.Them(item);
            Session.Remove("DonVuaDat");
            Session.Remove("DonVuaDatToken");

            return Json(new { success = true, ngayDi = ngay, totalCount = cart.Items.Sum(x => x.SoLuong), message = $"Đã thêm vé {maCho} vào giỏ hàng!" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaVe(string id)
        {
            Cart cart = LayGioHang();
            CartItem item = cart.Items.FirstOrDefault(x => x.Id == id);
            if (item != null)
            {
                Session["VeVuaGo"] = new VeVuaGoTam
                {
                    Ve = item,
                    ThoiDiemGo = DateTime.Now
                };
                cart.Xoa(id);
            }
            DongBoGioHang(cart);
            if (!string.IsNullOrEmpty(cart.MaKhuyenMai) && cart.DonHangToiThieu > 0 && cart.TamTinh < cart.DonHangToiThieu)
            {
                TempData["LoiVoucher"] = $"Đơn hàng hiện dưới mức tối thiểu {cart.DonHangToiThieu:N0} đ nên ưu đãi mã {cart.MaKhuyenMai} tạm chưa được áp dụng.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HoanTacXoa()
        {
            Cart cart = LayGioHang();
            var tam = Session["VeVuaGo"] as VeVuaGoTam;
            Session.Remove("VeVuaGo");

            if (tam != null && tam.Ve != null && (DateTime.Now - tam.ThoiDiemGo).TotalSeconds <= 15)
            {
                string soGhe = (SoDoCho.LayMaCho(tam.Ve.ThongTinChoNgoi) ?? "").Trim().ToUpperInvariant();
                int maChuyen = tam.Ve.MaChuyenDi.GetValueOrDefault();
                var chuyen = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == maChuyen && c.TrangThai);
                if (chuyen == null)
                {
                    TempData["LoiVoucher"] = "Không thể khôi phục vé vì chuyến đi đã ngừng khai thác.";
                }
                else if (cart.Items.Sum(x => x.SoLuong) >= 8)
                {
                    TempData["LoiVoucher"] = "Không thể khôi phục vé vì mỗi đơn đặt tối đa 8 vé.";
                }
                else
                {
                    DateTime ngayDi = tam.Ve.NgayDi;
                    if (ngayDi == default(DateTime))
                    {
                        DonHangService.TryDocNgayDi(tam.Ve.ThongTinChoNgoi, out ngayDi);
                    }
                    var daDatChuyen = db.tblGhes.Where(g => g.MaChuyenDi == maChuyen && g.DaDat).Select(g => g.SoGhe).ToList();
                    int choTrongThucTe = SoDoCho.TinhSoChoTrongThucTe(chuyen, daDatChuyen);
                    int soVeTrongGioChuyenNay = cart.Items.Where(x => x.MaChuyenDi == maChuyen).Sum(x => x.SoLuong);
                    bool daBan = daDatChuyen.Any(g => string.Equals(g, soGhe, StringComparison.OrdinalIgnoreCase));
                    bool daCoTrongGio = cart.Items.Any(x =>
                        x.MaChuyenDi == maChuyen
                        && string.Equals(SoDoCho.LayMaCho(x.ThongTinChoNgoi), soGhe, StringComparison.OrdinalIgnoreCase));
                    ThongTinCho thongTin = SoDoCho.Tinh(chuyen, soGhe);
                    bool conHanGio = DonHangService.TryGhepNgayKhoiHanh(ngayDi, chuyen.GioKhoiHanh, out DateTime nkh)
                        && nkh > DateTime.Now.AddMinutes(DonHangService.ThoiGianGiuChoPhut);

                    if (!thongTin.HopLe || !conHanGio)
                    {
                        TempData["LoiVoucher"] = "Không thể khôi phục vé vì chỗ ngồi hoặc giờ khởi hành không còn hợp lệ.";
                    }
                    else if (daBan || soVeTrongGioChuyenNay >= choTrongThucTe)
                    {
                        TempData["LoiVoucher"] = $"Chỗ {soGhe} vừa có người khác đặt hoặc chuyến đã hết chỗ.";
                    }
                    else if (!daCoTrongGio)
                    {
                        tam.Ve.DonGia = thongTin.Gia;
                        tam.Ve.NgayDi = ngayDi;
                        cart.Them(tam.Ve);
                        TempData["ThanhCongVoucher"] = $"Đã khôi phục vé {(string.IsNullOrEmpty(soGhe) ? "" : soGhe + " ")}vào giỏ.";
                    }
                }
            }

            DongBoGioHang(cart);
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaHet()
        {
            Cart cart = LayGioHang();
            Session.Remove("VeVuaGo");
            cart.XoaHet();
            DongBoGioHang(cart);
            TempData["ThanhCongVoucher"] = "Đã xóa toàn bộ vé khỏi giỏ.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Tang(string id)
        {
            TempData["LoiVoucher"] = "Mỗi vé tương ứng với 1 vị trí chỗ ngồi cố định. Vui lòng chọn thêm ghế mới trên sơ đồ.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Giam(string id)
        {
            Cart cart = LayGioHang();
            cart.Giam(id);
            DongBoGioHang(cart);
            if (!string.IsNullOrEmpty(cart.MaKhuyenMai) && cart.DonHangToiThieu > 0 && cart.TamTinh < cart.DonHangToiThieu)
            {
                TempData["LoiVoucher"] = $"Đơn hàng hiện dưới mức tối thiểu {cart.DonHangToiThieu:N0} đ nên ưu đãi mã {cart.MaKhuyenMai} tạm chưa được áp dụng.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ApDungVoucher(string code)
        {
            Cart cart = LayGioHang();
            if (!cart.Items.Any())
            {
                TempData["LoiVoucher"] = "Vui lòng chọn vé trước khi áp dụng mã giảm giá.";
                return RedirectToAction("Index");
            }

            string maCode = (code ?? "").Trim().ToUpper();
            if (string.IsNullOrEmpty(maCode))
            {
                TempData["LoiVoucher"] = "Vui lòng nhập mã giảm giá.";
                return RedirectToAction("Index");
            }

            DateTime now = DateTime.Now;
            var km = db.tblKhuyenMais.FirstOrDefault(k => k.CodeKM.ToUpper() == maCode && k.TrangThai && k.NgayBatDau <= now && k.NgayKetThuc >= now);
            if (km == null)
            {
                TempData["LoiVoucher"] = "Mã giảm giá không hợp lệ, đã ngưng hoặc hết hạn sử dụng.";
                return RedirectToAction("Index");
            }

            if (cart.TamTinh < km.DonHangToiThieu)
            {
                TempData["LoiVoucher"] = $"Mã giảm giá này chỉ áp dụng cho đơn hàng từ {km.DonHangToiThieu:N0} đ trở lên.";
                return RedirectToAction("Index");
            }

            cart.MaKhuyenMai = km.CodeKM;
            cart.TyLeGiamGia = km.TyLeGiam;
            cart.SoTienGiamToiDa = km.SoTienGiamToiDa;
            cart.DonHangToiThieu = km.DonHangToiThieu;

            TempData["ThanhCongVoucher"] = $"Áp dụng mã {km.CodeKM} thành công!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChonPTTT(int maPTTT)
        {
            Cart cart = LayGioHang();
            var pt = db.tblPhuongThucThanhToans.FirstOrDefault(p => p.MaPTTT == maPTTT && p.TrangThai);
            if (pt != null)
            {
                cart.MaPTTT = pt.MaPTTT;
                cart.TyLeGiamPTTT = pt.TyLeGiam;
            }
            if (Request.IsAjaxRequest())
            {
                return Json(new
                {
                    success = pt != null,
                    maPTTT = cart.MaPTTT,
                    tamTinh = cart.TamTinh,
                    giamVoucher = cart.GiamGiaVoucher,
                    giamPTTT = cart.GiamGiaPTTT,
                    tongThanhToan = cart.TongThanhToan
                });
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatCho(ThongTinDatCho model)
        {
            string maSession = Session["MaGuiForm"] as string;
            Session.Remove("MaGuiForm");
            if (model == null || string.IsNullOrEmpty(maSession) || !DonHangService.SoSanhAnToan(model.MaGuiForm, maSession))
            {
                string donVuaDat = Session["DonVuaDat"] as string;
                if (!string.IsNullOrEmpty(donVuaDat))
                {
                    return RedirectToAction("DonCho", "ThanhToan", new
                    {
                        maDon = donVuaDat,
                        token = Session["DonVuaDatToken"] as string
                    });
                }

                TempData["LoiVoucher"] = "Phiên đặt chỗ đã cũ, vui lòng bấm đặt lại.";
                return RedirectToAction("Index");
            }

            Cart cart = LayGioHang();
            if (cart.Items.Count == 0)
            {
                return RedirectToAction("Index");
            }

            tblNguoiDung sessionUser = Session["TaiKhoan"] as tblNguoiDung;
            tblNguoiDung currentUser = null;
            if (sessionUser != null)
            {
                currentUser = db.tblNguoiDungs.FirstOrDefault(u => u.MaND == sessionUser.MaND && u.TrangThai);
                if (currentUser == null)
                {
                    Session.Remove("TaiKhoan");
                    Session.Remove("HoTen");
                    Session.Remove("VaiTro");
                    TempData["LoiVoucher"] = "Tài khoản của bạn đang bị tạm khóa, vui lòng đăng nhập lại.";
                    return RedirectToAction("Login", "Account");
                }
            }

            string hoTen = (model.HoTen ?? "").Trim();
            string sdt = (model.SoDienThoai ?? "").Trim();
            string email = (model.Email ?? "").Trim();
            string cccd = (model.CCCD ?? "").Trim();
            string ghiChu = (model.GhiChu ?? "").Trim();

            var loiForm = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(hoTen) || hoTen.Length < 2 || hoTen.Length > 100)
            {
                loiForm["HoTen"] = "Nhập họ tên hành khách từ 2 đến 100 ký tự.";
            }
            if (!VnValidation.IsValidPhone(sdt) || sdt.Length > 20)
            {
                loiForm["SoDienThoai"] = "Số điện thoại phải thuộc đầu số hợp pháp tại Việt Nam (10-11 chữ số).";
            }
            if (!VnValidation.IsValidEmail(email))
            {
                loiForm["Email"] = "Địa chỉ email nhận vé không đúng định dạng.";
            }
            if (!VnValidation.IsValidCccd(cccd) || cccd.Length > 20)
            {
                loiForm["CCCD"] = "Số CCCD (12 số theo mã tỉnh thành) hoặc CMND (9 số) không hợp lệ.";
            }

            tblPhuongThucThanhToan ptChon = model.MaPTTT.HasValue
                ? db.tblPhuongThucThanhToans.FirstOrDefault(p => p.MaPTTT == model.MaPTTT.Value && p.TrangThai)
                : null;
            if (ptChon == null)
            {
                loiForm["MaPTTT"] = "Phương thức thanh toán không hợp lệ.";
            }

            if (!model.DongYDieuKhoan)
            {
                loiForm["DongYDieuKhoan"] = "Cần đồng ý với điều khoản và chính sách huỷ, hoàn vé để tiếp tục.";
            }

            DongBoGioHang(cart);
            if (cart.Items.Count == 0)
            {
                return RedirectToAction("Index");
            }

            if (loiForm.Count > 0)
            {
                ChuanBiViewBagGioHang(cart, model, loiForm);
                return View("Index", cart);
            }

            cart.MaPTTT = ptChon.MaPTTT;
            cart.TyLeGiamPTTT = ptChon.TyLeGiam;

            if (cart.Items.Sum(x => x.SoLuong) > 8)
            {
                loiForm[""] = "Mỗi đơn đặt tối đa 8 vé.";
                ChuanBiViewBagGioHang(cart, model, loiForm);
                return View("Index", cart);
            }

            DonHangService.XuLyDonHetHan(db);

            string maDon = null;
            string maTruyCap = null;

            using (var trans = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    DateTime now = DateTime.Now;
                    tblNguoiDung dbUserCapNhatLienHe = null;
                    if (currentUser != null && model.LuuLienHe && (currentUser.SoDienThoai == null || currentUser.CCCD == null))
                    {
                        dbUserCapNhatLienHe = db.tblNguoiDungs.FirstOrDefault(u => u.MaND == currentUser.MaND);
                        if (dbUserCapNhatLienHe != null && (dbUserCapNhatLienHe.SoDienThoai == null || dbUserCapNhatLienHe.CCCD == null))
                        {
                            if (dbUserCapNhatLienHe.SoDienThoai == null && db.tblNguoiDungs.Any(u => u.SoDienThoai == sdt && u.MaND != dbUserCapNhatLienHe.MaND))
                                loiForm["SoDienThoai"] = "Số này đã có trong hồ sơ khác. Bỏ chọn lưu thông tin để tiếp tục.";
                            if (dbUserCapNhatLienHe.CCCD == null && db.tblNguoiDungs.Any(u => u.CCCD == cccd && u.MaND != dbUserCapNhatLienHe.MaND))
                                loiForm["CCCD"] = "Giấy tờ này đã có trong hồ sơ khác. Bỏ chọn lưu thông tin để tiếp tục.";
                            if (loiForm.Count > 0)
                            {
                                trans.Rollback();
                                ChuanBiViewBagGioHang(cart, model, loiForm);
                                return View("Index", cart);
                            }
                            dbUserCapNhatLienHe.SoDienThoai = dbUserCapNhatLienHe.SoDienThoai ?? sdt;
                            dbUserCapNhatLienHe.CCCD = dbUserCapNhatLienHe.CCCD ?? cccd;
                        }
                    }
                    int soDonDangCho = currentUser != null
                        ? db.tblHoaDons.Count(h => h.MaND == currentUser.MaND && h.MaTinhTrang == TinhTrangDon.ChoThanhToan && h.HanThanhToan != null && h.HanThanhToan > now)
                        : db.tblHoaDons.Count(h => h.SoDienThoai == sdt && h.MaTinhTrang == TinhTrangDon.ChoThanhToan && h.HanThanhToan != null && h.HanThanhToan > now);
                    if (soDonDangCho >= 2)
                    {
                        trans.Rollback();
                        loiForm[""] = "Bạn đang có 2 đơn chờ thanh toán. Thanh toán hoặc huỷ bớt trước khi đặt thêm.";
                        ChuanBiViewBagGioHang(cart, model, loiForm);
                        return View("Index", cart);
                    }

                    var seenSeats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var touchedChuyens = new List<tblChuyenDi>();
                    var ngayKhoiHanhTheoItem = new Dictionary<string, DateTime>();

                    foreach (var item in cart.Items.ToList())
                    {
                        int maChuyenKiemTra = item.MaChuyenDi.GetValueOrDefault();
                        var chuyenKiemTra = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == maChuyenKiemTra && c.TrangThai);
                        int soLuongCan = 1;
                        int conTrong = chuyenKiemTra == null ? 0 : SoDoCho.TinhSoChoTrongThucTe(
                            chuyenKiemTra,
                            db.tblGhes.Where(g => g.MaChuyenDi == maChuyenKiemTra && g.DaDat).Select(g => g.SoGhe).ToList());
                        int daGiuTrongPhien = seenSeats.Count(k => k.StartsWith(maChuyenKiemTra + ":"));
                        if (chuyenKiemTra == null || (conTrong - daGiuTrongPhien) < soLuongCan)
                        {
                            trans.Rollback();
                            cart.Xoa(item.Id);
                            DongBoGioHang(cart);
                            TempData["LoiVoucher"] = "Chuyến đi " + item.LoaiDichVu + " đã hết chỗ hoặc ngừng khai thác nên đã được gỡ khỏi giỏ.";
                            ChuanBiViewBagGioHang(cart, model);
                            return View("Index", cart);
                        }

                        string soCho = (SoDoCho.LayMaCho(item.ThongTinChoNgoi) ?? "").Trim().ToUpperInvariant();
                        ThongTinCho thongTin = SoDoCho.Tinh(chuyenKiemTra, soCho);
                        if (!thongTin.HopLe)
                        {
                            trans.Rollback();
                            cart.Xoa(item.Id);
                            DongBoGioHang(cart);
                            TempData["LoiVoucher"] = "Thông tin ghế không hợp lệ nên đã được gỡ khỏi giỏ.";
                            ChuanBiViewBagGioHang(cart, model);
                            return View("Index", cart);
                        }

                        string seatKey = $"{maChuyenKiemTra}:{soCho}";
                        if (!seenSeats.Add(seatKey))
                        {
                            trans.Rollback();
                            cart.Xoa(item.Id);
                            DongBoGioHang(cart);
                            TempData["LoiVoucher"] = "Ghế " + soCho + " bị trùng trong giỏ hàng và đã được tự động điều chỉnh.";
                            ChuanBiViewBagGioHang(cart, model);
                            return View("Index", cart);
                        }

                        DateTime ngayDi = item.NgayDi;
                        if (ngayDi == default(DateTime))
                        {
                            DonHangService.TryDocNgayDi(item.ThongTinChoNgoi, out ngayDi);
                        }
                        if (!DonHangService.TryGhepNgayKhoiHanh(ngayDi, chuyenKiemTra.GioKhoiHanh, out DateTime ngayKhoiHanh)
                            || ngayKhoiHanh <= now.AddMinutes(DonHangService.ThoiGianGiuChoPhut))
                        {
                            trans.Rollback();
                            cart.Xoa(item.Id);
                            DongBoGioHang(cart);
                            TempData["LoiVoucher"] = $"Vé {soCho} chuyến {chuyenKiemTra.SoHieuChuyen} đã quá giờ đặt.";
                            ChuanBiViewBagGioHang(cart, model);
                            return View("Index", cart);
                        }
                        ngayKhoiHanhTheoItem[item.Id] = ngayKhoiHanh;

                        if (!DonHangService.GiuGhe(db, maChuyenKiemTra, soCho, thongTin.MaHangVe))
                        {
                            trans.Rollback();
                            cart.Xoa(item.Id);
                            DongBoGioHang(cart);
                            TempData["LoiVoucher"] = "Chỗ " + soCho + " vừa có người khác đặt nên đã được gỡ khỏi giỏ vé của bạn.";
                            ChuanBiViewBagGioHang(cart, model);
                            return View("Index", cart);
                        }

                        item.DonGia = thongTin.Gia;
                        item.SoLuong = soLuongCan;

                        if (!touchedChuyens.Contains(chuyenKiemTra)) touchedChuyens.Add(chuyenKiemTra);
                        chuyenKiemTra.SoChoTrong = Math.Max(0, conTrong - daGiuTrongPhien - soLuongCan);
                    }

                    int? maKM = null;
                    string lyDoDoiGia = null;
                    if (!string.IsNullOrEmpty(cart.MaKhuyenMai))
                    {
                        var kmHienTai = db.tblKhuyenMais.FirstOrDefault(k =>
                            k.CodeKM == cart.MaKhuyenMai
                            && k.TrangThai
                            && k.NgayBatDau <= now
                            && k.NgayKetThuc >= now);
                        if (kmHienTai == null || cart.TamTinh < kmHienTai.DonHangToiThieu)
                        {
                            cart.MaKhuyenMai = null;
                            cart.TyLeGiamGia = 0;
                            cart.SoTienGiamToiDa = 0;
                            cart.DonHangToiThieu = 0;
                            lyDoDoiGia = "mã khuyến mãi không còn hiệu lực";
                        }
                        else
                        {
                            cart.TyLeGiamGia = kmHienTai.TyLeGiam;
                            cart.SoTienGiamToiDa = kmHienTai.SoTienGiamToiDa;
                            cart.DonHangToiThieu = kmHienTai.DonHangToiThieu;
                            maKM = kmHienTai.MaKM;
                        }
                    }

                    if (cart.TongThanhToan <= 0m)
                    {
                        trans.Rollback();
                        loiForm[""] = "Tổng tiền đơn hàng phải lớn hơn 0 đ để thanh toán qua VNPAY. Vui lòng gỡ hoặc đổi mã khuyến mãi.";
                        ChuanBiViewBagGioHang(cart, model, loiForm);
                        return View("Index", cart);
                    }

                    decimal tongHienThi = model.TongHienThi ?? 0m;
                    if (cart.TongThanhToan > tongHienThi)
                    {
                        trans.Rollback();
                        string thongBaoGia = $"Giá đã đổi từ {tongHienThi:N0} đ lên {cart.TongThanhToan:N0} đ (lý do: {lyDoDoiGia ?? "giá vé hoặc ưu đãi vừa thay đổi"}). Kiểm tra lại rồi bấm đặt chỗ lần nữa.";
                        ChuanBiViewBagGioHang(cart, model, null, thongBaoGia);
                        return View("Index", cart);
                    }

                    maDon = DonHangService.TaoMaDonHang(now);
                    while (db.tblHoaDons.Any(h => h.MaDonHang == maDon))
                    {
                        maDon = DonHangService.TaoMaDonHang(now);
                    }
                    maTruyCap = DonHangService.TaoMaNgauNhien();

                    tblHoaDon hd = new tblHoaDon
                    {
                        MaDonHang = maDon,
                        MaND = currentUser != null ? (int?)currentUser.MaND : null,
                        HoTenNguoiDat = hoTen,
                        SoDienThoai = sdt,
                        Email = email,
                        CCCD = cccd,
                        NgayDat = now,
                        HanThanhToan = now.AddMinutes(DonHangService.ThoiGianGiuChoPhut),
                        TamTinh = cart.TamTinh,
                        GiamGia = cart.TongGiamGia,
                        PhiDichVu = 0,
                        ThueVAT = 0,
                        TongTien = cart.TongThanhToan,
                        MaPTTT = cart.MaPTTT,
                        MaTinhTrang = TinhTrangDon.ChoThanhToan,
                        MaKM = maKM,
                        MaTruyCap = maTruyCap,
                        GhiChu = ghiChu.Length > 255 ? ghiChu.Substring(0, 255) : ghiChu
                    };

                    db.tblHoaDons.Add(hd);
                    db.SaveChanges();

                    foreach (var item in cart.Items)
                    {
                        tblChiTietHoaDon cthd = new tblChiTietHoaDon
                        {
                            MaHD = hd.MaHD,
                            MaChuyenDi = item.MaChuyenDi,
                            LoaiDichVu = (item.LoaiDichVu ?? "").Length > 150 ? item.LoaiDichVu.Substring(0, 150) : (item.LoaiDichVu ?? ""),
                            TuyenDuong = (item.TuyenDuong ?? "").Length > 100 ? item.TuyenDuong.Substring(0, 100) : (item.TuyenDuong ?? ""),
                            SoLuong = item.SoLuong,
                            DonGia = item.DonGia,
                            ThanhTien = item.ThanhTien,
                            ThongTinChoNgoi = (item.ThongTinChoNgoi ?? "").Length > 255 ? item.ThongTinChoNgoi.Substring(0, 255) : (item.ThongTinChoNgoi ?? ""),
                            LoaiPT = (item.LoaiPT ?? "").Length > 20 ? item.LoaiPT.Substring(0, 20) : (item.LoaiPT ?? ""),
                            Logo = (item.Logo ?? "").Length > 255 ? item.Logo.Substring(0, 255) : (item.Logo ?? ""),
                            NgayKhoiHanh = ngayKhoiHanhTheoItem[item.Id],
                            MaVe = DonHangService.TaoMaNgauNhien()
                        };
                        db.tblChiTietHoaDons.Add(cthd);
                    }

                    db.SaveChanges();
                    SoDoCho.DongBoDanhSach(db, touchedChuyens);
                    db.SaveChanges();
                    trans.Commit();
                    if (dbUserCapNhatLienHe != null) Session["TaiKhoan"] = dbUserCapNhatLienHe;

                    Session.Remove("VeVuaGo");
                    Session["DonVuaDat"] = maDon;
                    Session["DonVuaDatToken"] = currentUser == null ? maTruyCap : null;

                    var recent = Session["RecentOrders"] as HashSet<string> ?? new HashSet<string>();
                    recent.Add(maDon);
                    Session["RecentOrders"] = recent;

                    cart.XoaHet();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("DatCho error: " + ex);
                    try { trans.Rollback(); } catch { }
                    TempData["LoiVoucher"] = "Có lỗi xảy ra khi xử lý đặt chỗ hoặc ghế vừa được đặt. Vui lòng thử lại.";
                    ChuanBiViewBagGioHang(cart, model);
                    return View("Index", cart);
                }
            }

            if (currentUser == null)
            {
                return RedirectToAction("DonCho", "ThanhToan", new { maDon = maDon, token = maTruyCap });
            }
            return RedirectToAction("DonCho", "ThanhToan", new { maDon = maDon });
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
