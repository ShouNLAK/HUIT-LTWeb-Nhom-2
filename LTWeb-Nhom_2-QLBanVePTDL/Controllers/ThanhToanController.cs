using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class ThanhToanController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        private tblNguoiDung NguoiDungPhien()
        {
            return Session != null ? Session["TaiKhoan"] as tblNguoiDung : null;
        }

        private tblHoaDon TimDon(string maDon)
        {
            string ma = (maDon ?? "").Trim();
            if (string.IsNullOrEmpty(ma))
            {
                return null;
            }

            return db.tblHoaDons
                .Include(h => h.tblChiTietHoaDons)
                .Include(h => h.tblTinhTrang)
                .Include(h => h.tblKhuyenMai)
                .Include(h => h.tblPhuongThucThanhToan)
                .Include(h => h.tblGiaoDichThanhToans)
                .FirstOrDefault(h => h.MaDonHang == ma);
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

        private string TaoReturnUrl()
        {
            string scheme = Request != null && Request.Url != null ? Request.Url.Scheme : "https";
            return Url.Action("VnpayReturn", "ThanhToan", null, scheme);
        }

        private bool CoQuyenTokenTrongPhien(tblHoaDon hd)
        {
            if (hd == null)
            {
                return false;
            }
            if (Session != null)
            {
                string donVuaDat = Session["DonVuaDat"] as string;
                if (!string.IsNullOrEmpty(donVuaDat) && string.Equals(donVuaDat, hd.MaDonHang, StringComparison.Ordinal))
                {
                    return true;
                }
                var recent = Session["RecentOrders"] as HashSet<string>;
                if (recent != null && recent.Contains(hd.MaDonHang))
                {
                    return true;
                }
            }
            return false;
        }

        public ActionResult DonCho(string maDon, string token)
        {
            DonHangService.XuLyDonHetHan(db);

            tblHoaDon hd = TimDon(maDon);
            tblNguoiDung nguoiDung = NguoiDungPhien();

            if (hd == null || !DonHangService.CoQuyenXem(db, hd, nguoiDung, token))
            {
                ViewBag.Loi = "Không tìm thấy đơn hoặc bạn không có quyền xem";
                return View();
            }

            bool tokenHopLe = !string.IsNullOrEmpty(hd.MaTruyCap) && DonHangService.SoSanhAnToan(token, hd.MaTruyCap);

            List<string> khoaThieu;
            VnpayConfig cfg = VnpayConfig.Doc(ConfigurationManager.AppSettings, out khoaThieu);
            ThanhToanService thanhToanSvc = null;
            if (cfg != null)
            {
                var client = new VnpayClient(cfg);
                thanhToanSvc = new ThanhToanService(db, client, LayIpKhach());
                if (hd.MaTinhTrang == TinhTrangDon.ChoThanhToan || hd.MaTinhTrang == TinhTrangDon.DaHuy)
                {
                    thanhToanSvc.KiemLaiDon(hd, false);
                    hd = TimDon(maDon);
                }
            }

            if (hd.MaTinhTrang == TinhTrangDon.DaThanhToan || hd.MaTinhTrang == TinhTrangDon.ChoDuyetHoan)
            {
                if (tokenHopLe)
                {
                    return RedirectToAction("ChiTiet", "HoaDon", new { maDon = hd.MaDonHang, token = token });
                }
                return RedirectToAction("ChiTiet", "HoaDon", new { maDon = hd.MaDonHang });
            }

            int tongGiay = DonHangService.ThoiGianGiuChoPhut * 60;
            int giayConLai = 0;
            if (hd.MaTinhTrang == TinhTrangDon.ChoThanhToan && hd.HanThanhToan.HasValue)
            {
                double diff = (hd.HanThanhToan.Value - DateTime.Now).TotalSeconds;
                giayConLai = diff > 0 ? (int)Math.Ceiling(diff) : 0;
            }

            bool coTheHuy = hd.MaTinhTrang == TinhTrangDon.ChoThanhToan
                && DonHangService.LaChuDon(db, hd, nguoiDung);

            string linkQuayLai = null;
            if (hd.MaND == null && tokenHopLe && !string.IsNullOrEmpty(hd.MaTruyCap))
            {
                string scheme = Request != null && Request.Url != null ? Request.Url.Scheme : "https";
                linkQuayLai = Url.Action("DonCho", "ThanhToan", new { maDon = hd.MaDonHang, token = hd.MaTruyCap }, scheme);
            }

            ViewBag.GiayConLai = giayConLai;
            ViewBag.TongGiay = tongGiay;
            ViewBag.CoTheHuy = coTheHuy;
            ViewBag.TokenHopLe = tokenHopLe;
            ViewBag.TokenTruyen = tokenHopLe ? hd.MaTruyCap : null;
            ViewBag.LinkQuayLai = linkQuayLai;
            ViewBag.KhoaThieuVnpay = khoaThieu;
            ViewBag.GiaoDichDangMo = (hd.MaTinhTrang == TinhTrangDon.ChoThanhToan && thanhToanSvc != null)
                ? thanhToanSvc.GiaoDichDangMo(hd.MaHD)
                : null;

            return View(hd);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TaoGiaoDich(string maDon, string token, bool taoMoi = false)
        {
            DonHangService.XuLyDonHetHan(db);

            tblHoaDon hd = TimDon(maDon);
            tblNguoiDung nguoiDung = NguoiDungPhien();
            if (hd == null || !DonHangService.CoQuyenXem(db, hd, nguoiDung, token))
            {
                return RedirectToAction("DonCho", new { maDon = maDon, token = token });
            }

            bool tokenHopLe = !string.IsNullOrEmpty(hd.MaTruyCap) && DonHangService.SoSanhAnToan(token, hd.MaTruyCap);
            string tokenRedirect = tokenHopLe ? hd.MaTruyCap : null;
            if (tokenHopLe && Session != null)
            {
                var recent = Session["RecentOrders"] as HashSet<string> ?? new HashSet<string>();
                recent.Add(hd.MaDonHang);
                Session["RecentOrders"] = recent;
            }

            List<string> khoaThieu;
            VnpayConfig cfg = VnpayConfig.Doc(ConfigurationManager.AppSettings, out khoaThieu);
            if (cfg == null)
            {
                TempData["LoiThanhToan"] = "Chưa cấu hình đầy đủ khoá VNPAY: " + string.Join(", ", khoaThieu) + ".";
                return RedirectToAction("DonCho", new { maDon = hd.MaDonHang, token = tokenRedirect });
            }

            string ip = LayIpKhach();
            var client = new VnpayClient(cfg);
            var svc = new ThanhToanService(db, client, ip);

            svc.KiemLaiDon(hd, false);
            hd = TimDon(maDon);

            if (hd.MaTinhTrang == TinhTrangDon.DaThanhToan || hd.MaTinhTrang == TinhTrangDon.ChoDuyetHoan)
            {
                if (tokenHopLe)
                {
                    return RedirectToAction("ChiTiet", "HoaDon", new { maDon = hd.MaDonHang, token = tokenRedirect });
                }
                return RedirectToAction("ChiTiet", "HoaDon", new { maDon = hd.MaDonHang });
            }

            string returnUrl = TaoReturnUrl();
            string bankCode = ThanhToanService.BankCode(hd.tblPhuongThucThanhToan != null ? hd.tblPhuongThucThanhToan.MaDinhDanh : null);
            if (string.Equals(bankCode, "VNPAYQR", StringComparison.OrdinalIgnoreCase)
                && cfg.PayUrl.IndexOf("sandbox.", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                bankCode = string.Empty;
            }
            string orderInfo = ThanhToanService.OrderInfo(hd);

            try
            {
                tblGiaoDichThanhToan gd = svc.LayHoacTaoGiaoDich(
                    hd,
                    DateTime.Now,
                    taoMoi,
                    g => client.TaoUrlThanhToan(
                        g.MaThamChieu,
                        g.SoTien,
                        orderInfo,
                        bankCode,
                        ip,
                        returnUrl,
                        g.ThoiDiemTao,
                        hd.HanThanhToan.Value.AddMinutes(-1)));

                return Redirect(gd.UrlThanhToan);
            }
            catch (InvalidOperationException ex)
            {
                TempData["LoiThanhToan"] = ex.Message;
                return RedirectToAction("DonCho", new { maDon = hd.MaDonHang, token = tokenRedirect });
            }
        }

        [HttpGet]
        public ActionResult VnpayReturn()
        {
            var vm = new KetQuaThanhToanViewModel();
            List<string> khoaThieu;
            VnpayConfig cfg = VnpayConfig.Doc(ConfigurationManager.AppSettings, out khoaThieu);
            if (cfg == null)
            {
                vm.CacBuoc.Add(new BuocKiemTraViewModel
                {
                    TieuDe = "Kiểm tra chữ ký VNPAY",
                    TrangThai = "fail",
                    ChiTiet = "Hệ thống chưa cấu hình đủ thông số VNPAY."
                });
                vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Đối chiếu kết quả với VNPAY", TrangThai = "skip", ChiTiet = "Bỏ qua do thiếu cấu hình." });
                vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Cập nhật trạng thái đơn hàng", TrangThai = "skip", ChiTiet = "Không thay đổi trạng thái đơn." });
                vm.LoaiThongBao = "danger";
                vm.TieuDeKetQua = "Thiếu cấu hình cổng thanh toán";
                vm.ThongBaoChinh = "Không thể xác minh dữ liệu trả về vì thiếu cấu hình VNPAY.";
                return View("KetQua", vm);
            }

            var client = new VnpayClient(cfg);
            if (!client.KiemChuKy(Request.QueryString))
            {
                vm.CacBuoc.Add(new BuocKiemTraViewModel
                {
                    TieuDe = "Kiểm tra chữ ký VNPAY",
                    TrangThai = "fail",
                    ChiTiet = "Chữ ký xác thực từ trình duyệt không khớp."
                });
                vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Đối chiếu kết quả với VNPAY", TrangThai = "skip", ChiTiet = "Không đối chiếu khi chữ ký không hợp lệ." });
                vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Cập nhật trạng thái đơn hàng", TrangThai = "skip", ChiTiet = "Không thay đổi dữ liệu đơn hàng." });
                vm.LoaiThongBao = "danger";
                vm.TieuDeKetQua = "Dữ liệu trả về không hợp lệ";
                vm.ThongBaoChinh = "Dữ liệu trả về không hợp lệ";
                vm.ThongBaoPhu = "Nếu bạn đã bị trừ tiền, hãy mở lại đơn hàng để hệ thống đối chiếu trực tiếp với VNPAY.";
                return View("KetQua", vm);
            }

            vm.CacBuoc.Add(new BuocKiemTraViewModel
            {
                TieuDe = "Kiểm tra chữ ký VNPAY",
                TrangThai = "ok",
                ChiTiet = "Chữ ký phản hồi hợp lệ."
            });

            KetQuaTruyVan kqQuery = client.DocKetQuaTuQuery(Request.QueryString);
            string txnRef = Request.QueryString["vnp_TxnRef"];
            string responseCode = Request.QueryString["vnp_ResponseCode"];
            vm.MaPhanHoi = responseCode;

            var svc = new ThanhToanService(db, client, LayIpKhach());
            bool laSandbox = cfg.ApiUrl.IndexOf("sandbox.", StringComparison.OrdinalIgnoreCase) >= 0;
            bool daDungFallbackReturn;
            KetQuaXacNhan ketQua = svc.XacNhanTuReturn(txnRef, kqQuery, laSandbox, out daDungFallbackReturn);

            tblGiaoDichThanhToan gd = string.IsNullOrWhiteSpace(txnRef)
                ? null
                : db.tblGiaoDichThanhToans.FirstOrDefault(g => g.LoaiGD == "PAY" && g.MaThamChieu == txnRef);
            tblHoaDon hd = gd != null
                ? db.tblHoaDons.Include(h => h.tblTinhTrang).FirstOrDefault(h => h.MaHD == gd.MaHD)
                : null;

            if (hd != null)
            {
                vm.MaDonHang = hd.MaDonHang;
                vm.HanThanhToan = hd.HanThanhToan;
                vm.SoTien = hd.TongTien;
                if (hd.MaND == null && CoQuyenTokenTrongPhien(hd) && !string.IsNullOrEmpty(hd.MaTruyCap))
                {
                    vm.Token = hd.MaTruyCap;
                }
            }
            else if (kqQuery.SoTien > 0)
            {
                vm.SoTien = kqQuery.SoTien;
            }

            switch (ketQua)
            {
                case KetQuaXacNhan.DaThanhToan:
                case KetQuaXacNhan.DaXacNhanTruoc:
                    string chiTietBuoc2 = daDungFallbackReturn
                        ? "API truy vấn sandbox VNPAY tạm phản hồi lỗi 99; đã xác nhận qua chữ ký Return URL hợp lệ."
                        : "VNPAY xác nhận giao dịch đã thanh toán.";
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Đối chiếu kết quả với VNPAY", TrangThai = "ok", ChiTiet = chiTietBuoc2 });
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Cập nhật trạng thái đơn hàng", TrangThai = "ok", ChiTiet = "Đơn hàng đã chuyển sang Đã thanh toán và sẵn sàng xuất vé." });
                    vm.LoaiThongBao = "success";
                    vm.TieuDeKetQua = "Thanh toán thành công";
                    vm.ThongBaoChinh = "Đơn hàng của bạn đã được xác nhận thanh toán.";
                    vm.CoTheXemVe = hd != null;
                    break;

                case KetQuaXacNhan.ThatBai:
                case KetQuaXacNhan.ChuaThanhToan:
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Đối chiếu kết quả với VNPAY", TrangThai = "fail", ChiTiet = VnpayClient.MoTaMaPhanHoi(responseCode) });
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Cập nhật trạng thái đơn hàng", TrangThai = "skip", ChiTiet = "Đơn vẫn giữ chỗ trong thời gian chờ thanh toán." });
                    vm.LoaiThongBao = "danger";
                    vm.TieuDeKetQua = "Thanh toán chưa hoàn tất";
                    vm.ThongBaoChinh = VnpayClient.MoTaMaPhanHoi(responseCode);
                    if (hd != null && hd.MaTinhTrang == TinhTrangDon.ChoThanhToan && hd.HanThanhToan.HasValue)
                    {
                        vm.ThongBaoPhu = $"Ghế vẫn được giữ đến {hd.HanThanhToan.Value:HH:mm}.";
                        vm.CoTheThuLai = true;
                    }
                    vm.CoLinkDonCho = hd != null;
                    break;

                case KetQuaXacNhan.DaHoanVeMuon:
                    decimal soTienHoan = gd != null ? gd.SoTien : (vm.SoTien ?? 0m);
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Đối chiếu kết quả với VNPAY", TrangThai = "ok", ChiTiet = "VNPAY đã nhận tiền nhưng đơn đã hết hạn trước đó." });
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Cập nhật trạng thái đơn hàng", TrangThai = "warn", ChiTiet = $"Hệ thống đã tự động hoàn đủ {soTienHoan:N0} đ." });
                    vm.LoaiThongBao = "warning";
                    vm.TieuDeKetQua = "Đã hoàn tiền do đơn hết hạn";
                    vm.ThongBaoChinh = $"Đơn đã hết hạn trước khi tiền về, hệ thống đã hoàn đủ {soTienHoan:N0} đ.";
                    vm.CoLinkDonCho = hd != null;
                    break;

                case KetQuaXacNhan.LoiHoanVeMuon:
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Đối chiếu kết quả với VNPAY", TrangThai = "ok", ChiTiet = "VNPAY đã nhận tiền sau khi đơn hết hạn." });
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Cập nhật trạng thái đơn hàng", TrangThai = "fail", ChiTiet = "Yêu cầu hoàn tự động chưa thành công, cần admin đối soát." });
                    vm.LoaiThongBao = "warning";
                    vm.TieuDeKetQua = "Đơn đã hết hạn — chờ đối soát hoàn tiền";
                    vm.ThongBaoChinh = "Đơn đã hết hạn trước khi tiền về, hệ thống đã ghi nhận để hoàn tiền thủ công cho bạn.";
                    vm.CoLinkDonCho = hd != null;
                    break;

                case KetQuaXacNhan.SaiSoTien:
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Đối chiếu kết quả với VNPAY", TrangThai = "fail", ChiTiet = "Số tiền giao dịch không khớp giá trị đơn hàng." });
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Cập nhật trạng thái đơn hàng", TrangThai = "fail", ChiTiet = "Chưa thể xác nhận đơn, cần đối soát." });
                    vm.LoaiThongBao = "danger";
                    vm.TieuDeKetQua = "Số tiền giao dịch không khớp";
                    vm.ThongBaoChinh = "Số tiền trả về không khớp với số tiền đơn hàng.";
                    vm.CoLinkDonCho = hd != null;
                    break;

                case KetQuaXacNhan.KhongTimThay:
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Đối chiếu kết quả với VNPAY", TrangThai = "fail", ChiTiet = "Không tìm thấy mã giao dịch trong hệ thống." });
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Cập nhật trạng thái đơn hàng", TrangThai = "skip", ChiTiet = "Không có thay đổi." });
                    vm.LoaiThongBao = "danger";
                    vm.TieuDeKetQua = "Không tìm thấy giao dịch";
                    vm.ThongBaoChinh = "Không tìm thấy giao dịch tương ứng trên hệ thống.";
                    break;

                default:
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Đối chiếu kết quả với VNPAY", TrangThai = "warn", ChiTiet = "Chưa nhận được kết quả xác minh từ máy chủ VNPAY." });
                    vm.CacBuoc.Add(new BuocKiemTraViewModel { TieuDe = "Cập nhật trạng thái đơn hàng", TrangThai = "skip", ChiTiet = "Hệ thống sẽ kiểm lại khi bạn mở lại đơn." });
                    vm.LoaiThongBao = "warning";
                    vm.TieuDeKetQua = "Chưa xác nhận được kết quả";
                    vm.ThongBaoChinh = "Chưa xác nhận được kết quả với VNPAY, hệ thống sẽ kiểm lại khi bạn mở lại đơn.";
                    vm.CoLinkDonCho = hd != null;
                    break;
            }

            return View("KetQua", vm);
        }

        [HttpGet]
        public ActionResult VnpayIpn()
        {
            try
            {
                List<string> khoaThieu;
                VnpayConfig cfg = VnpayConfig.Doc(ConfigurationManager.AppSettings, out khoaThieu);
                if (cfg == null)
                {
                    return Json(new { RspCode = "99", Message = "Unknow error" }, JsonRequestBehavior.AllowGet);
                }

                var client = new VnpayClient(cfg);
                if (!client.KiemChuKy(Request.QueryString))
                {
                    return Json(new { RspCode = "97", Message = "Invalid signature" }, JsonRequestBehavior.AllowGet);
                }

                KetQuaTruyVan kq = client.DocKetQuaTuQuery(Request.QueryString);
                string txnRef = Request.QueryString["vnp_TxnRef"];
                var svc = new ThanhToanService(db, client, LayIpKhach());
                KetQuaXacNhan ketQua = svc.XuLyKetQua(txnRef, kq);

                switch (ketQua)
                {
                    case KetQuaXacNhan.KhongTimThay:
                        return Json(new { RspCode = "01", Message = "Order not found" }, JsonRequestBehavior.AllowGet);
                    case KetQuaXacNhan.DaXacNhanTruoc:
                        return Json(new { RspCode = "02", Message = "Order already confirmed" }, JsonRequestBehavior.AllowGet);
                    case KetQuaXacNhan.SaiSoTien:
                        return Json(new { RspCode = "04", Message = "Invalid amount" }, JsonRequestBehavior.AllowGet);
                    case KetQuaXacNhan.DaThanhToan:
                    case KetQuaXacNhan.ThatBai:
                    case KetQuaXacNhan.ChuaThanhToan:
                    case KetQuaXacNhan.DaHoanVeMuon:
                    case KetQuaXacNhan.LoiHoanVeMuon:
                        return Json(new { RspCode = "00", Message = "Confirm Success" }, JsonRequestBehavior.AllowGet);
                    default:
                        return Json(new { RspCode = "99", Message = "Unknow error" }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception)
            {
                return Json(new { RspCode = "99", Message = "Unknow error" }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public ActionResult YeuCauHoan(string maDon)
        {
            tblNguoiDung nguoiDung = NguoiDungPhien();
            if (nguoiDung == null)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("YeuCauHoan", "ThanhToan", new { maDon }) });
            }

            tblHoaDon hd = TimDon(maDon);
            if (hd == null || !DonHangService.LaChuDon(db, hd, nguoiDung))
            {
                ViewBag.Loi = "Không tìm thấy đơn hoặc bạn không có quyền xem";
                return View();
            }

            return HienFormHoan(hd, null, null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult YeuCauHoan(string maDon, string lyDo, bool xacNhan = false)
        {
            tblNguoiDung nguoiDung = NguoiDungPhien();
            if (nguoiDung == null)
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("YeuCauHoan", "ThanhToan", new { maDon }) });
            }

            tblHoaDon hd = TimDon(maDon);
            if (hd == null || !DonHangService.LaChuDon(db, hd, nguoiDung))
            {
                ViewBag.Loi = "Không tìm thấy đơn hoặc bạn không có quyền xem";
                return View();
            }

            if (!xacNhan)
            {
                return HienFormHoan(hd, lyDo, "Đánh dấu ô xác nhận trước khi gửi yêu cầu.");
            }

            try
            {
                tblYeuCauHoanTien yc = new HoanTienService(db, null, LayIpKhach()).GuiYeuCau(hd.MaHD, nguoiDung, lyDo, DateTime.Now);
                TempData["ThongBao"] = $"Đã gửi yêu cầu hoàn {yc.SoTienHoan:N0} đ cho đơn {hd.MaDonHang}. Nhân viên sẽ duyệt trong 24 giờ. Trong lúc chờ duyệt, vé tạm thời không soát được.";
                return RedirectToAction("ChiTiet", "HoaDon", new { maDon = hd.MaDonHang });
            }
            catch (InvalidOperationException ex)
            {
                return HienFormHoan(TimDon(maDon), lyDo, ex.Message);
            }
        }

        private ActionResult HienFormHoan(tblHoaDon hd, string lyDoDaChon, string loi)
        {
            DateTime now = DateTime.Now;
            string khongDu = HoanTienService.LyDoKhongDuDieuKien(hd, true, now);
            ViewBag.KhongDuDieuKien = khongDu;
            ViewBag.BangHoan = khongDu == null
                ? new HoanTienService(db, null, LayIpKhach()).TinhBangHoan(hd, now)
                : new List<DongTinhHoan>();
            ViewBag.LyDoDaChon = lyDoDaChon;
            ViewBag.LoiGui = loi;
            ViewBag.Now = now;
            return View("YeuCauHoan", hd);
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
