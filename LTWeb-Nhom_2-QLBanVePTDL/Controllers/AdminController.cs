using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class AdminController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        private bool KiemTraQuyenAdmin()
        {
            var sessionUser = Session["TaiKhoan"] as tblNguoiDung;
            if (sessionUser == null)
            {
                return false;
            }
            var liveUser = db.tblNguoiDungs.FirstOrDefault(u => u.MaND == sessionUser.MaND && u.TrangThai);
            if (liveUser == null)
            {
                Session.Remove("TaiKhoan");
                Session.Remove("HoTen");
                Session.Remove("VaiTro");
                return false;
            }
            Session["TaiKhoan"] = liveUser;
            Session["HoTen"] = liveUser.HoTen;
            Session["VaiTro"] = liveUser.MaVaiTro;
            return liveUser.MaVaiTro == 1 || liveUser.MaVaiTro == 2;
        }

        public ActionResult Index()
        {
            if (!KiemTraQuyenAdmin())
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Admin") });
            }

            ViewBag.TongDoanhThu = db.tblHoaDons.Where(h => h.MaTinhTrang == 1).Sum(h => (decimal?)h.TongTien) ?? 0;
            ViewBag.TongDonHang = db.tblHoaDons.Count();
            ViewBag.TongVeMayBay = db.tblChiTietHoaDons.Count(c => c.LoaiPT == "flight");
            ViewBag.TongVeTau = db.tblChiTietHoaDons.Count(c => c.LoaiPT == "train");
            ViewBag.TongVeXe = db.tblChiTietHoaDons.Count(c => c.LoaiPT == "bus");
            ViewBag.TongNguoiDung = db.tblNguoiDungs.Count(u => u.MaVaiTro == 3);
            ViewBag.LienHeChuaXuLy = db.tblLienHes.Count(l => !l.DaXuLy);

            ViewBag.DonHangMoi = db.tblHoaDons.OrderByDescending(h => h.NgayDat).Take(6).ToList();
            ViewBag.LienHeMoi = db.tblLienHes.OrderByDescending(l => l.NgayGui).Take(4).ToList();

            return View();
        }

        public ActionResult TuyenDuong_Index()
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var list = db.tblTuyenDuongs.OrderBy(t => t.MaLoaiPT).ThenBy(t => t.MaTuyenCode).ToList();
            ViewBag.DiaDiems = db.tblDiaDiems.OrderBy(d => d.TenDiaDiem).ToList();
            ViewBag.LoaiPTs = db.tblLoaiPhuongTiens.ToList();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TuyenDuong_Create(tblTuyenDuong tuyen)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            string code = (tuyen.MaTuyenCode ?? "").Trim().ToUpper();
            string tg = (tuyen.ThoiGianChay ?? "").Trim();
            string khoang = (tuyen.KhoangThoiGian ?? "").Trim();
            if (string.IsNullOrEmpty(khoang)) khoang = tg;

            if (string.IsNullOrEmpty(code) || code.Length > 20 || string.IsNullOrEmpty(tg) || tg.Length > 50 || khoang.Length > 50)
            {
                TempData["Loi"] = "Mã tuyến (tối đa 20 ký tự) hoặc thời gian chạy không hợp lệ.";
                return RedirectToAction("TuyenDuong_Index");
            }
            if (!db.tblLoaiPhuongTiens.Any(l => l.MaLoaiPT == tuyen.MaLoaiPT) ||
                !db.tblDiaDiems.Any(d => d.MaDiaDiem == tuyen.MaDiemDi) ||
                !db.tblDiaDiems.Any(d => d.MaDiaDiem == tuyen.MaDiemDen))
            {
                TempData["Loi"] = "Loại phương tiện hoặc điểm đi/đến không tồn tại.";
                return RedirectToAction("TuyenDuong_Index");
            }
            if (tuyen.MaDiemDi == tuyen.MaDiemDen)
            {
                TempData["Loi"] = "Điểm đi và điểm đến không thể trùng nhau.";
                return RedirectToAction("TuyenDuong_Index");
            }
            if (tuyen.GiaTu < 10000 || tuyen.GiaTu > 100000000m)
            {
                TempData["Loi"] = "Giá khởi điểm phải từ 10.000 đ đến 100.000.000 đ.";
                return RedirectToAction("TuyenDuong_Index");
            }
            if (db.tblTuyenDuongs.Any(t => t.MaTuyenCode.ToUpper() == code))
            {
                TempData["Loi"] = $"Mã tuyến {code} đã tồn tại trong hệ thống.";
                return RedirectToAction("TuyenDuong_Index");
            }

            try
            {
                tuyen.MaTuyenCode = code;
                tuyen.ThoiGianChay = tg;
                tuyen.KhoangThoiGian = khoang;
                tuyen.TrangThai = true;
                db.tblTuyenDuongs.Add(tuyen);
                db.SaveChanges();
                TempData["ThongBao"] = "Thêm tuyến đường mới thành công!";
            }
            catch (Exception)
            {
                TempData["Loi"] = "Không thể lưu tuyến đường. Vui lòng kiểm tra lại dữ liệu.";
            }
            return RedirectToAction("TuyenDuong_Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TuyenDuong_Edit(tblTuyenDuong tuyen)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var found = db.tblTuyenDuongs.FirstOrDefault(t => t.MaTuyen == tuyen.MaTuyen);
            if (found != null)
            {
                string code = (tuyen.MaTuyenCode ?? "").Trim().ToUpper();
                string tg = (tuyen.ThoiGianChay ?? "").Trim();
                string khoang = (tuyen.KhoangThoiGian ?? "").Trim();
                if (string.IsNullOrEmpty(khoang)) khoang = tg;

                if (string.IsNullOrEmpty(code) || code.Length > 20 || string.IsNullOrEmpty(tg) || tg.Length > 50 || khoang.Length > 50 || tuyen.MaDiemDi == tuyen.MaDiemDen || tuyen.GiaTu < 10000 || tuyen.GiaTu > 100000000m)
                {
                    TempData["Loi"] = "Dữ liệu cập nhật không hợp lệ (kiểm tra mã tuyến, điểm đi/đến và giá vé).";
                    return RedirectToAction("TuyenDuong_Index");
                }
                if (!db.tblLoaiPhuongTiens.Any(l => l.MaLoaiPT == tuyen.MaLoaiPT) ||
                    !db.tblDiaDiems.Any(d => d.MaDiaDiem == tuyen.MaDiemDi) ||
                    !db.tblDiaDiems.Any(d => d.MaDiaDiem == tuyen.MaDiemDen))
                {
                    TempData["Loi"] = "Loại phương tiện hoặc điểm đi/đến không hợp lệ.";
                    return RedirectToAction("TuyenDuong_Index");
                }
                if (db.tblTuyenDuongs.Any(t => t.MaTuyenCode.ToUpper() == code && t.MaTuyen != tuyen.MaTuyen))
                {
                    TempData["Loi"] = $"Mã tuyến {code} đã được dùng cho tuyến khác.";
                    return RedirectToAction("TuyenDuong_Index");
                }

                try
                {
                    found.MaTuyenCode = code;
                    found.MaDiemDi = tuyen.MaDiemDi;
                    found.MaDiemDen = tuyen.MaDiemDen;
                    found.MaLoaiPT = tuyen.MaLoaiPT;
                    found.ThoiGianChay = tg;
                    found.KhoangThoiGian = khoang;
                    found.GiaTu = tuyen.GiaTu;
                    found.TrangThai = tuyen.TrangThai;
                    db.SaveChanges();
                    TempData["ThongBao"] = "Cập nhật tuyến đường thành công!";
                }
                catch (Exception)
                {
                    TempData["Loi"] = "Không thể cập nhật tuyến đường.";
                }
            }
            return RedirectToAction("TuyenDuong_Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TuyenDuong_Delete(int id)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var found = db.tblTuyenDuongs.FirstOrDefault(t => t.MaTuyen == id);
            if (found != null)
            {
                bool coChuyen = db.tblChuyenDis.Any(c => c.MaDiemDi == found.MaDiemDi && c.MaDiemDen == found.MaDiemDen && c.MaLoaiPT == found.MaLoaiPT);
                if (coChuyen)
                {
                    TempData["Loi"] = $"Tuyến {found.MaTuyenCode} đang có chuyến đi liên kết nên không thể xóa. Hãy tắt trạng thái thay thế.";
                    return RedirectToAction("TuyenDuong_Index");
                }

                try
                {
                    db.tblTuyenDuongs.Remove(found);
                    db.SaveChanges();
                    TempData["ThongBao"] = "Đã xóa tuyến đường!";
                }
                catch (Exception)
                {
                    TempData["Loi"] = "Không thể xóa tuyến đường vì vẫn còn dữ liệu liên quan.";
                }
            }
            return RedirectToAction("TuyenDuong_Index");
        }

        public ActionResult ChuyenDi_Index(int? loaiPT)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var query = db.tblChuyenDis.AsQueryable();
            if (loaiPT.HasValue && loaiPT.Value > 0)
            {
                query = query.Where(c => c.MaLoaiPT == loaiPT.Value);
            }
            var list = query.OrderBy(c => c.MaLoaiPT).ThenBy(c => c.GioKhoiHanh).ToList();
            SoDoCho.DongBoDanhSach(db, list);

            ViewBag.LoaiPT = loaiPT;
            ViewBag.DiaDiems = db.tblDiaDiems.OrderBy(d => d.TenDiaDiem).ToList();
            ViewBag.Hangs = db.tblHangVanChuyens.ToList();
            ViewBag.LoaiPTs = db.tblLoaiPhuongTiens.ToList();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChuyenDi_Create(tblChuyenDi chuyen)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            string soHieu = (chuyen.SoHieuChuyen ?? "").Trim().ToUpper();
            string ten = (chuyen.TenChuyenDi ?? "").Trim();
            string pt = (chuyen.PhuongTien ?? "").Trim();
            string gioDi = (chuyen.GioKhoiHanh ?? "").Trim();
            string gioDen = (chuyen.GioDen ?? "").Trim();
            string tgChuyen = (chuyen.ThoiGianDiChuyen ?? "").Trim();
            string loai = string.IsNullOrWhiteSpace(chuyen.LoaiChuyen) ? "Tiêu chuẩn" : chuyen.LoaiChuyen.Trim();
            string tienNghi = (chuyen.TienNghi ?? "").Trim();

            if (string.IsNullOrEmpty(soHieu) || soHieu.Length > 50 || string.IsNullOrEmpty(ten) || ten.Length > 200 ||
                string.IsNullOrEmpty(pt) || pt.Length > 100 || !Regex.IsMatch(gioDi, @"^([01]\d|2[0-3]):[0-5]\d$") ||
                !Regex.IsMatch(gioDen, @"^([01]\d|2[0-3]):[0-5]\d$") || string.IsNullOrEmpty(tgChuyen) || tgChuyen.Length > 50 ||
                loai.Length > 100 || tienNghi.Length > 255)
            {
                TempData["Loi"] = "Dữ liệu chuyến đi thiếu, giờ chạy sai định dạng HH:mm hoặc vượt độ dài cho phép.";
                return RedirectToAction("ChuyenDi_Index", new { loaiPT = chuyen.MaLoaiPT });
            }
            if (chuyen.MaDiemDi == chuyen.MaDiemDen ||
                !db.tblDiaDiems.Any(d => d.MaDiaDiem == chuyen.MaDiemDi) ||
                !db.tblDiaDiems.Any(d => d.MaDiaDiem == chuyen.MaDiemDen))
            {
                TempData["Loi"] = "Điểm đi và điểm đến không hợp lệ hoặc bị trùng.";
                return RedirectToAction("ChuyenDi_Index", new { loaiPT = chuyen.MaLoaiPT });
            }
            var hang = db.tblHangVanChuyens.FirstOrDefault(h => h.MaHang == chuyen.MaHang && h.MaLoaiPT == chuyen.MaLoaiPT);
            if (hang == null)
            {
                TempData["Loi"] = "Hãng vận chuyển không phù hợp với loại phương tiện đã chọn.";
                return RedirectToAction("ChuyenDi_Index", new { loaiPT = chuyen.MaLoaiPT });
            }
            if (chuyen.GiaCoBan < 10000 || chuyen.GiaCoBan > 100000000m || chuyen.SoChoTrong < 1 || chuyen.SoChoTrong > 1000)
            {
                TempData["Loi"] = "Giá cơ bản phải trong khoảng 10.000 đ - 100.000.000 đ và số chỗ trống từ 1 - 1.000.";
                return RedirectToAction("ChuyenDi_Index", new { loaiPT = chuyen.MaLoaiPT });
            }

            try
            {
                string prefix = chuyen.MaLoaiPT == 1 ? "MB" : (chuyen.MaLoaiPT == 2 ? "TH" : "XK");
                string maChuyen;
                do
                {
                    maChuyen = prefix + "-" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
                } while (db.tblChuyenDis.Any(c => c.MaChuyen == maChuyen));

                chuyen.MaChuyen = maChuyen;
                chuyen.SoHieuChuyen = soHieu;
                chuyen.TenChuyenDi = ten;
                chuyen.PhuongTien = pt;
                chuyen.GioKhoiHanh = gioDi;
                chuyen.GioDen = gioDen;
                chuyen.ThoiGianDiChuyen = tgChuyen;
                chuyen.LoaiChuyen = loai;
                chuyen.TienNghi = tienNghi;
                chuyen.SoDiemDung = Math.Max(0, Math.Min(20, chuyen.SoDiemDung));
                chuyen.TrangThai = true;

                string rawImg = (chuyen.HinhAnh ?? "").Trim();
                bool imgAnToan = rawImg.StartsWith("Content/img/", StringComparison.OrdinalIgnoreCase) && !rawImg.Contains("..");
                if (!imgAnToan)
                {
                    if (!string.IsNullOrEmpty(hang.Logo)) chuyen.HinhAnh = hang.Logo;
                    else if (chuyen.MaLoaiPT == 1) chuyen.HinhAnh = "Content/img/Vietnam-Airlines.jpg";
                    else if (chuyen.MaLoaiPT == 2) chuyen.HinhAnh = "Content/img/vnr.png";
                    else chuyen.HinhAnh = "Content/img/Phuong-Trang.png";
                }
                else
                {
                    chuyen.HinhAnh = rawImg;
                }

                string rawColor = (chuyen.MauSac ?? "").Trim();
                if (!Regex.IsMatch(rawColor, @"^#[0-9a-fA-F]{6}$"))
                {
                    chuyen.MauSac = chuyen.MaLoaiPT == 1 ? "#0284c7" : (chuyen.MaLoaiPT == 2 ? "#10b981" : "#f59e0b");
                }
                else
                {
                    chuyen.MauSac = rawColor;
                }
                chuyen.SoChoTrong = SoDoCho.TongSoChoTheoSoDo(chuyen);
                db.tblChuyenDis.Add(chuyen);
                db.SaveChanges();
                TempData["ThongBao"] = "Thêm chuyến đi mới thành công!";
            }
            catch (Exception)
            {
                TempData["Loi"] = "Không thể lưu chuyến đi. Vui lòng kiểm tra lại dữ liệu.";
            }
            return RedirectToAction("ChuyenDi_Index", new { loaiPT = chuyen.MaLoaiPT });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChuyenDi_Edit(tblChuyenDi chuyen)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var found = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == chuyen.MaChuyenDi);
            if (found != null)
            {
                string soHieu = (chuyen.SoHieuChuyen ?? "").Trim().ToUpper();
                string ten = (chuyen.TenChuyenDi ?? "").Trim();
                string pt = (chuyen.PhuongTien ?? "").Trim();
                string gioDi = (chuyen.GioKhoiHanh ?? "").Trim();
                string gioDen = (chuyen.GioDen ?? "").Trim();
                string tgChuyen = (chuyen.ThoiGianDiChuyen ?? "").Trim();
                string loai = string.IsNullOrWhiteSpace(chuyen.LoaiChuyen) ? "Tiêu chuẩn" : chuyen.LoaiChuyen.Trim();
                string tienNghi = (chuyen.TienNghi ?? "").Trim();

                if (string.IsNullOrEmpty(soHieu) || soHieu.Length > 50 || string.IsNullOrEmpty(ten) || ten.Length > 200 ||
                    string.IsNullOrEmpty(pt) || pt.Length > 100 || !Regex.IsMatch(gioDi, @"^([01]\d|2[0-3]):[0-5]\d$") ||
                    !Regex.IsMatch(gioDen, @"^([01]\d|2[0-3]):[0-5]\d$") || string.IsNullOrEmpty(tgChuyen) || tgChuyen.Length > 50 ||
                    loai.Length > 100 || tienNghi.Length > 255 ||
                    chuyen.MaDiemDi == chuyen.MaDiemDen || chuyen.GiaCoBan < 10000 || chuyen.GiaCoBan > 100000000m ||
                    chuyen.SoChoTrong < 0 || chuyen.SoChoTrong > 1000 ||
                    !db.tblDiaDiems.Any(d => d.MaDiaDiem == chuyen.MaDiemDi) ||
                    !db.tblDiaDiems.Any(d => d.MaDiaDiem == chuyen.MaDiemDen))
                {
                    TempData["Loi"] = "Thông tin cập nhật chuyến đi không hợp lệ.";
                    return RedirectToAction("ChuyenDi_Index", new { loaiPT = found.MaLoaiPT });
                }

                try
                {
                    found.SoHieuChuyen = soHieu;
                    found.TenChuyenDi = ten;
                    found.PhuongTien = pt;
                    found.LoaiChuyen = loai;
                    found.MaDiemDi = chuyen.MaDiemDi;
                    found.MaDiemDen = chuyen.MaDiemDen;
                    found.GioKhoiHanh = gioDi;
                    found.GioDen = gioDen;
                    found.ThoiGianDiChuyen = tgChuyen;
                    found.GiaCoBan = chuyen.GiaCoBan;
                    found.TienNghi = tienNghi;
                    found.TrangThai = chuyen.TrangThai;
                    SoDoCho.DongBoDanhSach(db, new[] { found });
                    db.SaveChanges();
                    TempData["ThongBao"] = "Cập nhật chuyến đi thành công!";
                }
                catch (Exception)
                {
                    TempData["Loi"] = "Không thể cập nhật chuyến đi.";
                }
            }
            return RedirectToAction("ChuyenDi_Index", new { loaiPT = found != null ? found.MaLoaiPT : 1 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChuyenDi_Delete(int id)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var found = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == id);
            if (found != null)
            {
                int loai = found.MaLoaiPT;
                bool coDon = db.tblChiTietHoaDons.Any(ct => ct.MaChuyenDi == id) || db.tblGhes.Any(g => g.MaChuyenDi == id && g.DaDat);
                if (coDon)
                {
                    TempData["Loi"] = $"Chuyến {found.SoHieuChuyen} đã phát sinh vé đặt nên không thể xóa. Hãy tắt trạng thái mở bán.";
                    return RedirectToAction("ChuyenDi_Index", new { loaiPT = loai });
                }

                try
                {
                    var ghes = db.tblGhes.Where(g => g.MaChuyenDi == id).ToList();
                    if (ghes.Any())
                    {
                        db.tblGhes.RemoveRange(ghes);
                    }
                    db.tblChuyenDis.Remove(found);
                    db.SaveChanges();
                    TempData["ThongBao"] = "Đã xóa chuyến đi!";
                }
                catch (Exception)
                {
                    TempData["Loi"] = "Không thể xóa chuyến đi vì vẫn còn dữ liệu liên kết.";
                }
                return RedirectToAction("ChuyenDi_Index", new { loaiPT = loai });
            }
            return RedirectToAction("ChuyenDi_Index");
        }

        public ActionResult HoaDon_Index(int? tinhTrang, string tuKhoa)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var query = db.tblHoaDons.AsQueryable();

            if (tinhTrang.HasValue && tinhTrang.Value > 0)
            {
                query = query.Where(h => h.MaTinhTrang == tinhTrang.Value);
            }
            if (!string.IsNullOrEmpty(tuKhoa))
            {
                string kw = tuKhoa.Trim();
                query = query.Where(h => h.MaDonHang.Contains(kw) || h.HoTenNguoiDat.Contains(kw) || h.SoDienThoai.Contains(kw));
            }

            var list = query.OrderByDescending(h => h.NgayDat).ToList();
            ViewBag.TinhTrang = tinhTrang;
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.TinhTrangs = db.tblTinhTrangs.ToList();
            return View(list);
        }

        public ActionResult HoaDon_Details(int? id)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            if (!id.HasValue) return RedirectToAction("HoaDon_Index");
            var hd = db.tblHoaDons.FirstOrDefault(h => h.MaHD == id.Value);
            if (hd == null) return RedirectToAction("HoaDon_Index");
            ViewBag.TinhTrangs = db.tblTinhTrangs.ToList();
            return View(hd);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HoaDon_CapNhatTrangThai(int id, int maTinhTrangMoi)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            using (var trans = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    var hd = db.tblHoaDons.FirstOrDefault(h => h.MaHD == id);
                    if (hd != null && db.tblTinhTrangs.Any(t => t.MaTinhTrang == maTinhTrangMoi))
                    {
                        int trangThaiCu = hd.MaTinhTrang;
                        bool giuChoCu = trangThaiCu == 1 || trangThaiCu == 2;
                        bool giuChoMoi = maTinhTrangMoi == 1 || maTinhTrangMoi == 2;
                        var touchedIds = new HashSet<int>();
                        if (giuChoCu && !giuChoMoi)
                        {
                            foreach (var ct in hd.tblChiTietHoaDons)
                            {
                                if (!ct.MaChuyenDi.HasValue) continue;
                                int maChuyen = ct.MaChuyenDi.Value;
                                string soCho = SoDoCho.LayMaCho(ct.ThongTinChoNgoi);
                                var ghe = db.tblGhes.FirstOrDefault(g => g.MaChuyenDi == maChuyen && g.SoGhe == soCho);
                                if (ghe != null && ghe.DaDat)
                                {
                                    ghe.DaDat = false;
                                    touchedIds.Add(maChuyen);
                                }
                            }
                        }
                        else if (!giuChoCu && giuChoMoi)
                        {
                            var seenSeats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            foreach (var ct in hd.tblChiTietHoaDons)
                            {
                                if (!ct.MaChuyenDi.HasValue) continue;
                                int maChuyen = ct.MaChuyenDi.Value;
                                string soCho = SoDoCho.LayMaCho(ct.ThongTinChoNgoi);
                                var chuyen = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == maChuyen);
                                int conTrong = chuyen == null ? 0 : SoDoCho.TinhSoChoTrongThucTe(
                                    chuyen,
                                    db.tblGhes.Where(g => g.MaChuyenDi == maChuyen && g.DaDat).Select(g => g.SoGhe).ToList());
                                int daGiuTrongPhien = seenSeats.Count(k => k.StartsWith(maChuyen + ":"));
                                if (chuyen == null || (conTrong - daGiuTrongPhien) < ct.SoLuong)
                                {
                                    trans.Rollback();
                                    TempData["Loi"] = $"Không thể mở lại đơn {hd.MaDonHang} vì chuyến đi đã hết chỗ trống.";
                                    return RedirectToAction("HoaDon_Details", new { id = id });
                                }
                                string seatKey = $"{maChuyen}:{soCho}";
                                var ghe = db.tblGhes.FirstOrDefault(g => g.MaChuyenDi == maChuyen && g.SoGhe == soCho);
                                if (!seenSeats.Add(seatKey) || (ghe != null && ghe.DaDat))
                                {
                                    trans.Rollback();
                                    TempData["Loi"] = $"Không thể mở lại đơn {hd.MaDonHang} vì ghế {soCho} đã được khách khác đặt.";
                                    return RedirectToAction("HoaDon_Details", new { id = id });
                                }
                                ThongTinCho ttCho = SoDoCho.Tinh(chuyen, soCho);
                                if (ghe == null)
                                {
                                    db.tblGhes.Add(new tblGhe { MaChuyenDi = maChuyen, SoGhe = soCho, MaHangVe = ttCho.HopLe ? ttCho.MaHangVe : 1, DaDat = true });
                                }
                                else
                                {
                                    ghe.DaDat = true;
                                }
                                touchedIds.Add(maChuyen);
                            }
                        }

                        hd.MaTinhTrang = maTinhTrangMoi;
                        db.SaveChanges();
                        if (touchedIds.Count > 0)
                        {
                            var touched = db.tblChuyenDis.Where(c => touchedIds.Contains(c.MaChuyenDi)).ToList();
                            SoDoCho.DongBoDanhSach(db, touched);
                            db.SaveChanges();
                        }
                        trans.Commit();
                        TempData["ThongBao"] = $"Đã cập nhật trạng thái đơn {hd.MaDonHang}!";
                    }
                    else
                    {
                        trans.Rollback();
                    }
                }
                catch (Exception)
                {
                    trans.Rollback();
                    TempData["Loi"] = "Không thể cập nhật trạng thái đơn hàng.";
                }
            }
            return RedirectToAction("HoaDon_Details", new { id = id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HoaDon_Delete(int id)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            using (var trans = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    var hd = db.tblHoaDons.FirstOrDefault(h => h.MaHD == id);
                    if (hd != null)
                    {
                        var touchedIds = new HashSet<int>();
                        if (hd.MaTinhTrang == 1 || hd.MaTinhTrang == 2)
                        {
                            foreach (var ct in hd.tblChiTietHoaDons)
                            {
                                if (!ct.MaChuyenDi.HasValue) continue;
                                int maChuyen = ct.MaChuyenDi.Value;
                                string soCho = SoDoCho.LayMaCho(ct.ThongTinChoNgoi);
                                var ghe = db.tblGhes.FirstOrDefault(g => g.MaChuyenDi == maChuyen && g.SoGhe == soCho);
                                if (ghe != null && ghe.DaDat)
                                {
                                    ghe.DaDat = false;
                                    touchedIds.Add(maChuyen);
                                }
                            }
                        }
                        var details = db.tblChiTietHoaDons.Where(c => c.MaHD == id).ToList();
                        db.tblChiTietHoaDons.RemoveRange(details);
                        db.tblHoaDons.Remove(hd);
                        db.SaveChanges();
                        if (touchedIds.Count > 0)
                        {
                            var touched = db.tblChuyenDis.Where(c => touchedIds.Contains(c.MaChuyenDi)).ToList();
                            SoDoCho.DongBoDanhSach(db, touched);
                            db.SaveChanges();
                        }
                        trans.Commit();
                        TempData["ThongBao"] = "Đã xóa đơn hàng!";
                    }
                    else
                    {
                        trans.Rollback();
                    }
                }
                catch (Exception)
                {
                    trans.Rollback();
                    TempData["Loi"] = "Không thể xóa đơn hàng vì có lỗi ràng buộc dữ liệu.";
                }
            }
            return RedirectToAction("HoaDon_Index");
        }

        public ActionResult NguoiDung_Index(int? vaiTro)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var query = db.tblNguoiDungs.AsQueryable();
            if (vaiTro.HasValue && vaiTro.Value > 0)
            {
                query = query.Where(u => u.MaVaiTro == vaiTro.Value);
            }
            var list = query.OrderBy(u => u.MaVaiTro).ThenByDescending(u => u.NgayTao).ToList();
            ViewBag.VaiTro = vaiTro;
            ViewBag.VaiTroes = db.tblVaiTroes.ToList();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult NguoiDung_ToggleTrangThai(int id)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var current = Session["TaiKhoan"] as tblNguoiDung;
            var user = db.tblNguoiDungs.FirstOrDefault(u => u.MaND == id);
            if (user != null)
            {
                if (current != null && current.MaND == user.MaND)
                {
                    TempData["Loi"] = "Không thể tự khóa tài khoản đang đăng nhập.";
                    return RedirectToAction("NguoiDung_Index");
                }
                if (user.MaVaiTro == 1)
                {
                    TempData["Loi"] = "Không thể khóa tài khoản Quản trị viên hệ thống.";
                    return RedirectToAction("NguoiDung_Index");
                }
                if (current != null && current.MaVaiTro == 2 && user.MaVaiTro != 3)
                {
                    TempData["Loi"] = "Nhân viên chỉ được phép thay đổi trạng thái tài khoản Khách hàng.";
                    return RedirectToAction("NguoiDung_Index");
                }
                user.TrangThai = !user.TrangThai;
                db.SaveChanges();
                TempData["ThongBao"] = $"Đã cập nhật trạng thái người dùng {user.HoTen}!";
            }
            return RedirectToAction("NguoiDung_Index");
        }

        public ActionResult KhuyenMai_Index()
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var list = db.tblKhuyenMais.OrderByDescending(k => k.NgayBatDau).ToList();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult KhuyenMai_Create(tblKhuyenMai km)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            string code = (km.CodeKM ?? "").Trim().ToUpper();
            string ten = (km.TenKM ?? "").Trim();

            if (string.IsNullOrEmpty(code) || code.Length > 50 || string.IsNullOrEmpty(ten) || ten.Length > 100)
            {
                TempData["Loi"] = "Mã code (tối đa 50 ký tự) và tên chương trình (tối đa 100 ký tự) không hợp lệ.";
                return RedirectToAction("KhuyenMai_Index");
            }
            if (db.tblKhuyenMais.Any(k => k.CodeKM.ToUpper() == code))
            {
                TempData["Loi"] = $"Mã khuyến mãi {code} đã tồn tại.";
                return RedirectToAction("KhuyenMai_Index");
            }
            if (km.TyLeGiam > 1m)
            {
                km.TyLeGiam = km.TyLeGiam / 100m;
            }
            if (km.TyLeGiam < 0m || km.TyLeGiam > 1m || km.SoTienGiamToiDa < 0m || km.DonHangToiThieu < 0m)
            {
                TempData["Loi"] = "Giá trị tỷ lệ giảm hoặc mức tiền giảm không hợp lệ.";
                return RedirectToAction("KhuyenMai_Index");
            }
            if (km.TyLeGiam == 0m && km.SoTienGiamToiDa == 0m)
            {
                TempData["Loi"] = "Cần nhập tỷ lệ giảm (%) hoặc số tiền giảm tối đa (> 0).";
                return RedirectToAction("KhuyenMai_Index");
            }
            if (km.NgayBatDau.Year < 2000 || km.NgayKetThuc.Year > 2100 || km.NgayKetThuc < km.NgayBatDau)
            {
                TempData["Loi"] = "Khoảng thời gian khuyến mãi không hợp lệ (năm 2000 - 2100 và ngày kết thúc >= ngày bắt đầu).";
                return RedirectToAction("KhuyenMai_Index");
            }

            try
            {
                km.CodeKM = code;
                km.TenKM = ten;
                km.TrangThai = true;
                db.tblKhuyenMais.Add(km);
                db.SaveChanges();
                TempData["ThongBao"] = "Thêm mã khuyến mãi thành công!";
            }
            catch (Exception)
            {
                TempData["Loi"] = "Không thể lưu khuyến mãi. Vui lòng kiểm tra lại dữ liệu.";
            }
            return RedirectToAction("KhuyenMai_Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult KhuyenMai_Delete(int id)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var km = db.tblKhuyenMais.FirstOrDefault(k => k.MaKM == id);
            if (km != null)
            {
                try
                {
                    db.tblKhuyenMais.Remove(km);
                    db.SaveChanges();
                    TempData["ThongBao"] = "Đã xóa mã khuyến mãi!";
                }
                catch (Exception)
                {
                    TempData["Loi"] = "Không thể xóa mã khuyến mãi đang được tham chiếu.";
                }
            }
            return RedirectToAction("KhuyenMai_Index");
        }

        public ActionResult LienHe_Index()
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var list = db.tblLienHes.OrderBy(l => l.DaXuLy).ThenByDescending(l => l.NgayGui).ToList();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LienHe_XuLy(int id)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var lh = db.tblLienHes.FirstOrDefault(l => l.MaLienHe == id);
            if (lh != null)
            {
                lh.DaXuLy = !lh.DaXuLy;
                db.SaveChanges();
                TempData["ThongBao"] = "Đã cập nhật trạng thái xử lý liên hệ!";
            }
            return RedirectToAction("LienHe_Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LienHe_Delete(int id)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var lh = db.tblLienHes.FirstOrDefault(l => l.MaLienHe == id);
            if (lh != null)
            {
                db.tblLienHes.Remove(lh);
                db.SaveChanges();
                TempData["ThongBao"] = "Đã xóa tin nhắn liên hệ!";
            }
            return RedirectToAction("LienHe_Index");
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
