using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class HoanTienController : Controller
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

        private string LayIp()
        {
            string ip = Request != null ? Request.UserHostAddress : null;
            if (string.IsNullOrWhiteSpace(ip) || string.Equals(ip.Trim(), "::1", StringComparison.Ordinal))
            {
                return "127.0.0.1";
            }
            return ip.Trim();
        }

        private ActionResult VeDangNhap()
        {
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "HoanTien") });
        }

        public ActionResult Index()
        {
            tblNguoiDung nv = NhanVienHienTai();
            if (nv == null)
            {
                return VeDangNhap();
            }

            var choXuLy = db.tblYeuCauHoanTiens
                .Include(y => y.tblHoaDon.tblChiTietHoaDons)
                .Where(y => y.TrangThai == HoanTienService.ChoDuyet || y.TrangThai == HoanTienService.LoiCong)
                .OrderBy(y => y.ThoiDiemGui)
                .ToList();

            var daXuLy = db.tblYeuCauHoanTiens
                .Include(y => y.tblHoaDon)
                .Include(y => y.tblNguoiDung)
                .Where(y => y.TrangThai == HoanTienService.DaHoan || y.TrangThai == HoanTienService.TrangThaiTuChoi)
                .OrderByDescending(y => y.ThoiDiemXuLy)
                .Take(50)
                .ToList();

            var maHDs = choXuLy.Select(y => y.MaHD).Concat(daXuLy.Select(y => y.MaHD)).Distinct().ToList();
            var dongHoans = db.tblGiaoDichThanhToans
                .Where(g => maHDs.Contains(g.MaHD) && g.LoaiGD == "REFUND" && g.MaThamChieu.Contains("H"))
                .ToList();

            ViewBag.LoiCongGanNhat = dongHoans
                .Where(g => g.TrangThai == "THAT_BAI")
                .GroupBy(g => g.MaHD)
                .ToDictionary(gr => gr.Key, gr => gr.OrderByDescending(g => g.MaGD).First());
            ViewBag.HoanThanhCong = dongHoans
                .Where(g => g.TrangThai == "THANH_CONG")
                .GroupBy(g => g.MaHD)
                .ToDictionary(gr => gr.Key, gr => gr.First());
            var choDoiSoat = db.tblGiaoDichThanhToans
                .Include(g => g.tblHoaDon)
                .Where(g => g.LoaiGD == "REFUND" && g.TrangThai == "KHOI_TAO")
                .OrderBy(g => g.ThoiDiemTao)
                .ToList();
            ViewBag.ChoDoiSoat = choDoiSoat;
            ViewBag.MaHDChoDoiSoat = new HashSet<int>(choDoiSoat.Where(g => g.MaThamChieu.Contains("H")).Select(g => g.MaHD));
            var canHoanLai = ThanhToanService.GiaoDichCanHoanLai(db);
            var maHDCanHoan = canHoanLai.Select(g => g.MaHD).Distinct().ToList();
            ViewBag.CanHoanLai = canHoanLai;
            ViewBag.DonCanHoan = db.tblHoaDons.Where(h => maHDCanHoan.Contains(h.MaHD)).ToDictionary(h => h.MaHD);
            ViewBag.ChinhSach = db.tblChinhSachHoans
                .Include(c => c.tblLoaiPhuongTien)
                .OrderBy(c => c.MaLoaiPT)
                .ThenByDescending(c => c.SoGioToiThieu)
                .ToList();
            ViewBag.LaQuanTri = nv.MaVaiTro == 1;
            ViewBag.DaXuLy = daXuLy;
            return View(choXuLy);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Duyet(int maYC)
        {
            tblNguoiDung nv = NhanVienHienTai();
            if (nv == null)
            {
                return VeDangNhap();
            }

            tblYeuCauHoanTien yc = db.tblYeuCauHoanTiens.Include(y => y.tblHoaDon).FirstOrDefault(y => y.MaYC == maYC);
            if (yc == null)
            {
                TempData["Loi"] = "Không tìm thấy yêu cầu hoàn tiền.";
                return RedirectToAction("Index");
            }

            VnpayClient client = VnpayClient.TuCauHinh();
            if (client == null && yc.SoTienHoan > 0)
            {
                TempData["Loi"] = "Chưa cấu hình VNPAY (Vnpay.secret.config) nên chưa gọi được API hoàn tiền.";
                return RedirectToAction("Index");
            }

            string thongBao;
            KetQuaDuyetHoan kq = new HoanTienService(db, client, LayIp()).Duyet(maYC, nv, out thongBao);
            string maDon = yc.tblHoaDon != null ? yc.tblHoaDon.MaDonHang : "";
            switch (kq)
            {
                case KetQuaDuyetHoan.DaHoan:
                    TempData["ThongBao"] = string.IsNullOrEmpty(thongBao)
                        ? $"Đã hoàn {yc.SoTienHoan:N0} đ cho đơn {maDon}. Ghế đã nhả, vé đã vô hiệu."
                        : thongBao;
                    break;
                case KetQuaDuyetHoan.DangXuLy:
                    TempData["Loi"] = string.IsNullOrEmpty(thongBao) ? "Yêu cầu đang được gửi tới VNPAY, tải lại sau ít phút." : thongBao;
                    break;
                default:
                    TempData["Loi"] = string.IsNullOrEmpty(thongBao) ? $"Không duyệt được yêu cầu của đơn {maDon}." : thongBao;
                    break;
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TuChoi(int maYC, string lyDoTuChoi)
        {
            tblNguoiDung nv = NhanVienHienTai();
            if (nv == null)
            {
                return VeDangNhap();
            }

            string thongBao;
            bool ok = new HoanTienService(db, VnpayClient.TuCauHinh(), LayIp()).TuChoi(maYC, nv, lyDoTuChoi, out thongBao);
            if (ok)
            {
                TempData["ThongBao"] = string.IsNullOrEmpty(thongBao) ? "Đã từ chối yêu cầu hoàn tiền. Đơn quay về Đã thanh toán." : thongBao;
            }
            else
            {
                TempData["Loi"] = thongBao;
                int doDai = (lyDoTuChoi ?? string.Empty).Trim().Length;
                if (doDai < 5 || doDai > 255)
                {
                    TempData["TuChoiLoiMaYC"] = maYC;
                    TempData["TuChoiLyDoNhap"] = lyDoTuChoi;
                }
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DoiSoat(int maGD, bool daHoan)
        {
            tblNguoiDung nv = NhanVienHienTai();
            if (nv == null)
            {
                return VeDangNhap();
            }
            if (nv.MaVaiTro != 1)
            {
                TempData["Loi"] = "Chỉ Quản trị viên được xác nhận kết quả hoàn tiền.";
                return RedirectToAction("Index");
            }

            string thongBao;
            bool ok = new HoanTienService(db, null, LayIp()).DoiSoatHoanThuCong(maGD, nv, daHoan, DateTime.Now, out thongBao);
            TempData[ok ? "ThongBao" : "Loi"] = thongBao;
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HoanTienThua(int maGD)
        {
            tblNguoiDung nv = NhanVienHienTai();
            if (nv == null)
            {
                return VeDangNhap();
            }
            if (nv.MaVaiTro != 1)
            {
                TempData["Loi"] = "Chỉ Quản trị viên được gửi lệnh hoàn tiền thừa.";
                return RedirectToAction("Index");
            }

            VnpayClient client = VnpayClient.TuCauHinh();
            if (client == null)
            {
                TempData["Loi"] = "Chưa cấu hình VNPAY (Vnpay.secret.config) nên chưa gọi được API hoàn tiền.";
                return RedirectToAction("Index");
            }

            string thongBao;
            KetQuaXacNhan kq = new ThanhToanService(db, client, LayIp()).HoanLaiTienThua(maGD, nv, out thongBao);
            TempData[kq == KetQuaXacNhan.DaHoanVeMuon ? "ThongBao" : "Loi"] = thongBao;
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatChinhSach(int maCS, int? soGioToiThieu, decimal? tyLePhanTram)
        {
            tblNguoiDung nv = NhanVienHienTai();
            if (nv == null)
            {
                return VeDangNhap();
            }
            if (nv.MaVaiTro != 1)
            {
                TempData["Loi"] = "Chỉ Quản trị viên được sửa chính sách hoàn tiền.";
                return RedirectToAction("Index");
            }

            tblChinhSachHoan cs = db.tblChinhSachHoans.Find(maCS);
            if (cs == null)
            {
                TempData["Loi"] = "Không tìm thấy mức chính sách.";
                return RedirectToAction("Index");
            }
            if (!soGioToiThieu.HasValue || soGioToiThieu.Value < 0 || soGioToiThieu.Value > 720
                || !tyLePhanTram.HasValue || tyLePhanTram.Value < 0 || tyLePhanTram.Value > 100)
            {
                TempData["Loi"] = "Số giờ phải từ 0 đến 720, tỷ lệ phải từ 0 đến 100%.";
                return RedirectToAction("Index");
            }

            decimal tyLeMoi = Math.Round(tyLePhanTram.Value / 100m, 2, MidpointRounding.AwayFromZero);
            var cungLoai = db.tblChinhSachHoans
                .Where(c => c.MaLoaiPT == cs.MaLoaiPT && c.MaCS != cs.MaCS)
                .ToList();
            if (cungLoai.Any(c => c.SoGioToiThieu == soGioToiThieu.Value))
            {
                TempData["Loi"] = "Loại phương tiện này đã có một mức với cùng số giờ.";
                return RedirectToAction("Index");
            }
            bool nguocThuTu = cungLoai.Any(c =>
                (c.SoGioToiThieu > soGioToiThieu.Value && c.TyLeHoan < tyLeMoi) ||
                (c.SoGioToiThieu < soGioToiThieu.Value && c.TyLeHoan > tyLeMoi));
            if (nguocThuTu)
            {
                TempData["Loi"] = "Tỷ lệ hoàn phải không giảm khi số giờ trước khởi hành tăng lên.";
                return RedirectToAction("Index");
            }

            cs.SoGioToiThieu = soGioToiThieu.Value;
            cs.TyLeHoan = tyLeMoi;
            try
            {
                db.SaveChanges();
                TempData["ThongBao"] = "Đã cập nhật chính sách hoàn tiền.";
            }
            catch (DbUpdateException)
            {
                TempData["Loi"] = "Loại phương tiện này đã có một mức với cùng số giờ.";
            }
            return RedirectToAction("Index");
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
