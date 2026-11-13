using System;
using System.Collections.Generic;
using System.Data;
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
            var pttt = db.tblPhuongThucThanhToans.FirstOrDefault(p => p.MaPTTT == cart.MaPTTT);
            cart.TyLeGiamPTTT = pttt != null ? pttt.TyLeGiam : 0m;

            if (cart.Items.Count == 0)
            {
                cart.MaKhuyenMai = null;
                cart.TyLeGiamGia = 0;
                cart.SoTienGiamToiDa = 0;
                cart.DonHangToiThieu = 0;
            }
        }

        public ActionResult Index()
        {
            Cart cart = LayGioHang();
            DongBoGioHang(cart);
            DateTime now = DateTime.Now;
            ViewBag.PhuongThucThanhToan = db.tblPhuongThucThanhToans.ToList();
            ViewBag.KhuyenMais = db.tblKhuyenMais.Where(k => k.TrangThai && k.NgayBatDau <= now && k.NgayKetThuc >= now).ToList();
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemVe(int maChuyen, string soGhe, string ngayDi)
        {
            string maCho = (soGhe ?? "").Trim();
            if (string.IsNullOrEmpty(maCho) || maCho.Length > 20)
            {
                return Json(new { success = false, message = "Vui lòng chọn mã ghế hợp lệ." });
            }

            if (!VnValidation.TryNormalizeFutureDate(ngayDi, out string ngay))
            {
                return Json(new { success = false, message = "Ngày khởi hành không hợp lệ hoặc đã ở quá khứ." });
            }

            var chuyen = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == maChuyen && c.TrangThai);
            if (chuyen == null)
            {
                return Json(new { success = false, message = "Chuyến đi không tồn tại, đã ngừng bán hoặc hết chỗ." });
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
            bool daTrongGio = cart.Items.Any(x => x.MaChuyenDi == maChuyen && SoDoCho.LayMaCho(x.ThongTinChoNgoi) == maCho);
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
            cart.Them(item);

            return Json(new { success = true, totalCount = cart.Items.Sum(x => x.SoLuong), message = $"Đã thêm vé {maCho} vào giỏ hàng!" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaVe(string id)
        {
            Cart cart = LayGioHang();
            cart.Xoa(id);
            DongBoGioHang(cart);
            if (!string.IsNullOrEmpty(cart.MaKhuyenMai) && cart.DonHangToiThieu > 0 && cart.TamTinh < cart.DonHangToiThieu)
            {
                TempData["LoiVoucher"] = $"Đơn hàng hiện dưới mức tối thiểu {cart.DonHangToiThieu:N0} đ nên ưu đãi mã {cart.MaKhuyenMai} tạm chưa được áp dụng.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaHet()
        {
            Cart cart = LayGioHang();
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
            var pt = db.tblPhuongThucThanhToans.FirstOrDefault(p => p.MaPTTT == maPTTT);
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
        public ActionResult ThanhToan(string HoTen, string SoDienThoai, string Email, string CCCD, string GhiChu, int? MaPTTT)
        {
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

            string hoTen = (HoTen ?? (currentUser != null ? currentUser.HoTen : "")).Trim();
            string sdt = (SoDienThoai ?? (currentUser != null ? currentUser.SoDienThoai : "")).Trim();
            string email = (Email ?? (currentUser != null ? currentUser.Email : "")).Trim();
            string cccd = (CCCD ?? (currentUser != null ? currentUser.CCCD : "")).Trim();
            string ghiChu = (GhiChu ?? "").Trim();

            if (string.IsNullOrEmpty(hoTen) || hoTen.Length < 2 || hoTen.Length > 100)
            {
                TempData["LoiVoucher"] = "Vui lòng nhập họ tên hành khách hợp lệ (2 đến 100 ký tự).";
                return RedirectToAction("Index");
            }
            if (!VnValidation.IsValidPhone(sdt) || sdt.Length > 20)
            {
                TempData["LoiVoucher"] = "Số điện thoại phải thuộc đầu số hợp pháp tại Việt Nam (10-11 chữ số).";
                return RedirectToAction("Index");
            }
            if (!VnValidation.IsValidEmail(email))
            {
                TempData["LoiVoucher"] = "Địa chỉ email nhận vé không đúng định dạng.";
                return RedirectToAction("Index");
            }
            if (!VnValidation.IsValidCccd(cccd) || cccd.Length > 20)
            {
                TempData["LoiVoucher"] = "Số CCCD (12 số theo mã 63 tỉnh thành) hoặc CMND (9 số) không hợp lệ.";
                return RedirectToAction("Index");
            }

            if (MaPTTT.HasValue)
            {
                var ptChon = db.tblPhuongThucThanhToans.FirstOrDefault(p => p.MaPTTT == MaPTTT.Value);
                if (ptChon == null)
                {
                    TempData["LoiVoucher"] = "Phương thức thanh toán không hợp lệ.";
                    return RedirectToAction("Index");
                }
                cart.MaPTTT = ptChon.MaPTTT;
                cart.TyLeGiamPTTT = ptChon.TyLeGiam;
            }
            else
            {
                DongBoGioHang(cart);
            }

            string maDon = null;

            using (var trans = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    var seenSeats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var touchedChuyens = new List<tblChuyenDi>();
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
                            TempData["LoiVoucher"] = "Chuyến đi " + item.LoaiDichVu + " đã hết chỗ hoặc ngừng khai thác nên đã được gỡ khỏi giỏ.";
                            return RedirectToAction("Index");
                        }

                        string soCho = SoDoCho.LayMaCho(item.ThongTinChoNgoi);
                        ThongTinCho thongTin = SoDoCho.Tinh(chuyenKiemTra, soCho);
                        if (!thongTin.HopLe)
                        {
                            trans.Rollback();
                            cart.Xoa(item.Id);
                            TempData["LoiVoucher"] = "Thông tin ghế không hợp lệ nên đã được gỡ khỏi giỏ.";
                            return RedirectToAction("Index");
                        }

                        string seatKey = $"{maChuyenKiemTra}:{soCho}";
                        if (!seenSeats.Add(seatKey))
                        {
                            trans.Rollback();
                            cart.Xoa(item.Id);
                            TempData["LoiVoucher"] = "Ghế " + soCho + " bị trùng trong giỏ hàng và đã được tự động điều chỉnh.";
                            return RedirectToAction("Index");
                        }

                        var ghe = db.tblGhes.FirstOrDefault(g => g.MaChuyenDi == maChuyenKiemTra && g.SoGhe == soCho);
                        if (ghe != null && ghe.DaDat)
                        {
                            trans.Rollback();
                            cart.Xoa(item.Id);
                            TempData["LoiVoucher"] = "Chỗ " + soCho + " vừa có người khác đặt nên đã được gỡ khỏi giỏ vé của bạn.";
                            return RedirectToAction("Index");
                        }

                        item.DonGia = thongTin.Gia;
                        item.SoLuong = soLuongCan;

                        if (ghe == null)
                        {
                            ghe = new tblGhe { MaChuyenDi = maChuyenKiemTra, SoGhe = soCho, MaHangVe = thongTin.MaHangVe, DaDat = true };
                            db.tblGhes.Add(ghe);
                        }
                        else
                        {
                            ghe.DaDat = true;
                        }
                        if (!touchedChuyens.Contains(chuyenKiemTra)) touchedChuyens.Add(chuyenKiemTra);
                        chuyenKiemTra.SoChoTrong = Math.Max(0, conTrong - daGiuTrongPhien - soLuongCan);
                    }

                    if (!string.IsNullOrEmpty(cart.MaKhuyenMai))
                    {
                        DateTime now = DateTime.Now;
                        var kmHienTai = db.tblKhuyenMais.FirstOrDefault(k => k.CodeKM == cart.MaKhuyenMai && k.TrangThai && k.NgayBatDau <= now && k.NgayKetThuc >= now);
                        if (kmHienTai == null || cart.TamTinh < kmHienTai.DonHangToiThieu)
                        {
                            cart.MaKhuyenMai = null;
                            cart.TyLeGiamGia = 0;
                            cart.SoTienGiamToiDa = 0;
                            cart.DonHangToiThieu = 0;
                        }
                        else
                        {
                            cart.TyLeGiamGia = kmHienTai.TyLeGiam;
                            cart.SoTienGiamToiDa = kmHienTai.SoTienGiamToiDa;
                            cart.DonHangToiThieu = kmHienTai.DonHangToiThieu;
                        }
                    }

                    maDon = "VTH" + DateTime.Now.ToString("yyMMddHHmmss");
                    Random rnd = new Random();
                    while (db.tblHoaDons.Any(h => h.MaDonHang == maDon))
                    {
                        maDon = "VTH" + DateTime.Now.ToString("yyMMddHHmmss") + rnd.Next(10, 99);
                    }

                    tblHoaDon hd = new tblHoaDon
                    {
                        MaDonHang = maDon,
                        MaND = currentUser != null ? (int?)currentUser.MaND : null,
                        HoTenNguoiDat = hoTen,
                        SoDienThoai = sdt,
                        Email = email,
                        CCCD = cccd,
                        NgayDat = DateTime.Now,
                        TamTinh = cart.TamTinh,
                        GiamGia = cart.TongGiamGia,
                        PhiDichVu = 0,
                        ThueVAT = 0,
                        TongTien = cart.TongThanhToan,
                        MaPTTT = cart.MaPTTT,
                        MaTinhTrang = 1,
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
                            Logo = (item.Logo ?? "").Length > 255 ? item.Logo.Substring(0, 255) : (item.Logo ?? "")
                        };
                        db.tblChiTietHoaDons.Add(cthd);
                    }

                    db.SaveChanges();
                    SoDoCho.DongBoDanhSach(db, touchedChuyens);
                    db.SaveChanges();
                    trans.Commit();

                    var recent = Session["RecentOrders"] as HashSet<string> ?? new HashSet<string>();
                    recent.Add(maDon);
                    Session["RecentOrders"] = recent;

                    cart.XoaHet();
                }
                catch (Exception)
                {
                    trans.Rollback();
                    TempData["LoiVoucher"] = "Có lỗi xảy ra khi xử lý thanh toán hoặc ghế vừa được đặt. Vui lòng thử lại.";
                    return RedirectToAction("Index");
                }
            }

            return RedirectToAction("ChiTiet", "HoaDon", new { maDon = maDon });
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
