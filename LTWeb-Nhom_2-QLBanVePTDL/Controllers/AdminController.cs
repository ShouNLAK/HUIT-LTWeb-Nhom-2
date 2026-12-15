using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net.Configuration;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Web;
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

        private bool KiemTraQuyenQuanTri()
        {
            if (!KiemTraQuyenAdmin())
            {
                return false;
            }
            var liveUser = Session["TaiKhoan"] as tblNguoiDung;
            return liveUser != null && liveUser.MaVaiTro == 1;
        }

        private ActionResult YeuCauQuanTri(string returnUrl = null)
        {
            if (!KiemTraQuyenAdmin())
            {
                return RedirectToAction("Login", "Account", string.IsNullOrEmpty(returnUrl) ? null : new { returnUrl = returnUrl });
            }
            TempData["Loi"] = "Chức năng này chỉ dành cho Quản trị viên.";
            return RedirectToAction("Index", "Admin");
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

        public ActionResult Index()
        {
            if (!KiemTraQuyenAdmin())
            {
                return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Index", "Admin") });
            }

            var liveUser = Session["TaiKhoan"] as tblNguoiDung;
            bool laQuanTri = liveUser != null && liveUser.MaVaiTro == 1;
            ViewBag.LaQuanTri = laQuanTri;
            ViewBag.TongDoanhThu = laQuanTri
                ? (db.tblHoaDons.Where(h => h.MaTinhTrang == TinhTrangDon.DaThanhToan).Sum(h => (decimal?)h.TongTien) ?? 0)
                : 0m;
            ViewBag.TongDonHang = db.tblHoaDons.Count();
            ViewBag.TongVeMayBay = db.tblChiTietHoaDons.Count(c => c.LoaiPT == "flight" && c.tblHoaDon.MaTinhTrang == TinhTrangDon.DaThanhToan);
            ViewBag.TongVeTau = db.tblChiTietHoaDons.Count(c => c.LoaiPT == "train" && c.tblHoaDon.MaTinhTrang == TinhTrangDon.DaThanhToan);
            ViewBag.TongVeXe = db.tblChiTietHoaDons.Count(c => c.LoaiPT == "bus" && c.tblHoaDon.MaTinhTrang == TinhTrangDon.DaThanhToan);
            ViewBag.TongNguoiDung = db.tblNguoiDungs.Count(u => u.MaVaiTro == 3);
            ViewBag.LienHeChuaXuLy = db.tblLienHes.Count(l => !l.DaXuLy);

            ViewBag.DonHangMoi = db.tblHoaDons.OrderByDescending(h => h.NgayDat).Take(6).ToList();
            ViewBag.LienHeMoi = db.tblLienHes.OrderByDescending(l => l.NgayGui).Take(4).ToList();

            return View();
        }

        private string GhepTienNghi(string[] tienNghiChon, string tienNghiThem, string rawTienNghi)
        {
            bool hasCheckboxInput = (tienNghiChon != null && tienNghiChon.Length > 0) || !string.IsNullOrWhiteSpace(tienNghiThem);
            if (!hasCheckboxInput)
            {
                return (rawTienNghi ?? "").Trim();
            }

            var tokens = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (tienNghiChon != null)
            {
                foreach (var item in tienNghiChon)
                {
                    string clean = (item ?? "").Trim();
                    if (!string.IsNullOrEmpty(clean) && seen.Add(clean))
                    {
                        tokens.Add(clean);
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(tienNghiThem))
            {
                foreach (var part in tienNghiThem.Split(','))
                {
                    string clean = part.Trim();
                    if (!string.IsNullOrEmpty(clean) && seen.Add(clean))
                    {
                        tokens.Add(clean);
                    }
                }
            }

            return string.Join(", ", tokens);
        }

        private bool KiemTraMagicBytesAnh(HttpPostedFileBase file, string ext)
        {
            if (file == null || file.InputStream == null || file.ContentLength < 12)
            {
                return false;
            }
            byte[] header = new byte[12];
            long prevPos = file.InputStream.CanSeek ? file.InputStream.Position : 0;
            try
            {
                if (file.InputStream.CanSeek) file.InputStream.Position = 0;
                int read = file.InputStream.Read(header, 0, header.Length);
                if (read < 12) return false;
            }
            finally
            {
                if (file.InputStream.CanSeek) file.InputStream.Position = prevPos;
            }

            if (ext == ".jpg" || ext == ".jpeg")
            {
                return header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            }
            if (ext == ".png")
            {
                return header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                    && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
            }
            if (ext == ".webp")
            {
                return header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                    && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
            }
            return false;
        }

        private string XuLyAnhChuyenDi(HttpPostedFileBase file, string rawImg, string fallbackImg, out string errorMsg)
        {
            errorMsg = null;
            if (file != null && file.ContentLength > 0)
            {
                if (file.ContentLength > 2 * 1024 * 1024)
                {
                    errorMsg = "Ảnh tải lên vượt quá dung lượng tối đa 2 MB.";
                    return null;
                }
                string ext = (Path.GetExtension(file.FileName) ?? "").ToLowerInvariant();
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".webp")
                {
                    errorMsg = "Chỉ chấp nhận tệp ảnh định dạng JPG, JPEG, PNG hoặc WEBP.";
                    return null;
                }
                if (!KiemTraMagicBytesAnh(file, ext))
                {
                    errorMsg = "Nội dung tệp ảnh không hợp lệ hoặc sai chữ ký định dạng.";
                    return null;
                }
                if (Server == null)
                {
                    errorMsg = "Không xác định được thư mục lưu trữ ảnh.";
                    return null;
                }
                string uploadDir = Server.MapPath("~/Content/img/uploads");
                Directory.CreateDirectory(uploadDir);
                string fileName = "trip-" + Guid.NewGuid().ToString("N").Substring(0, 12) + ext;
                file.SaveAs(Path.Combine(uploadDir, fileName));
                return "Content/img/uploads/" + fileName;
            }

            string cleanImg = (rawImg ?? "").Trim().Replace("\\", "/");
            bool formatHopLe = Regex.IsMatch(cleanImg, @"^Content/img/[a-zA-Z0-9_/\-\.]+\.(jpg|jpeg|png|webp)$", RegexOptions.IgnoreCase)
                               && !cleanImg.Contains("..");
            if (formatHopLe && (Server == null || System.IO.File.Exists(Server.MapPath("~/" + cleanImg))))
            {
                return cleanImg;
            }
            return fallbackImg;
        }

        private List<string> LayDanhSachAnhMau()
        {
            var result = new List<string>();
            if (Server == null) return result;

            var excludedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Vi-Momo.jpg", "Vi-VNPay.jpg", "Vi-ZaloPay.jpg", "Visa-Mastercard.png", "QR.jpg", "Logo.jpg"
            };

            string baseDir = Server.MapPath("~/Content/img");
            if (Directory.Exists(baseDir))
            {
                var files = Directory.GetFiles(baseDir)
                    .Where(f => {
                        string name = Path.GetFileName(f) ?? "";
                        string ext = (Path.GetExtension(f) ?? "").ToLowerInvariant();
                        return !excludedFiles.Contains(name)
                            && (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".webp");
                    })
                    .OrderBy(f => Path.GetFileName(f))
                    .Select(f => "Content/img/" + Path.GetFileName(f));
                result.AddRange(files);
            }
            string uploadDir = Server.MapPath("~/Content/img/uploads");
            if (Directory.Exists(uploadDir))
            {
                var uploaded = Directory.GetFiles(uploadDir)
                    .Where(f => {
                        string ext = (Path.GetExtension(f) ?? "").ToLowerInvariant();
                        return ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".webp";
                    })
                    .OrderByDescending(f => System.IO.File.GetCreationTimeUtc(f))
                    .Select(f => "Content/img/uploads/" + Path.GetFileName(f));
                result.AddRange(uploaded);
            }
            return result;
        }

        private static bool KiemTraDiaDiemPhuHopLoai(int maLoaiPT, tblDiaDiem diemDi, tblDiaDiem diemDen, out string errorMsg)
        {
            errorMsg = null;
            if (diemDi == null || diemDen == null)
            {
                errorMsg = "Điểm đi hoặc điểm đến không tồn tại.";
                return false;
            }
            if (maLoaiPT == 1 && (string.IsNullOrWhiteSpace(diemDi.TenSanBay) || string.IsNullOrWhiteSpace(diemDen.TenSanBay)))
            {
                errorMsg = "Tuyến Máy Bay chỉ hỗ trợ các địa điểm có sân bay.";
                return false;
            }
            if (maLoaiPT == 2 && (string.IsNullOrWhiteSpace(diemDi.TenGaTau) || string.IsNullOrWhiteSpace(diemDen.TenGaTau)))
            {
                errorMsg = "Tuyến Tàu Hỏa chỉ hỗ trợ các địa điểm có ga tàu.";
                return false;
            }
            if (maLoaiPT == 3 && (string.IsNullOrWhiteSpace(diemDi.TenBenXe) || string.IsNullOrWhiteSpace(diemDen.TenBenXe)))
            {
                errorMsg = "Tuyến Xe Khách chỉ hỗ trợ các địa điểm có bến xe.";
                return false;
            }
            return true;
        }

        public ActionResult DoanhThu(DateTime? tuNgay, DateTime? denNgay, int? nam)
        {
            if (!KiemTraQuyenQuanTri())
            {
                return YeuCauQuanTri(Url.Action("DoanhThu", "Admin"));
            }

            if (tuNgay.HasValue && denNgay.HasValue && denNgay.Value.Date < tuNgay.Value.Date)
            {
                var temp = tuNgay;
                tuNgay = denNgay;
                denNgay = temp;
                TempData["Loi"] = "Khoảng ngày lọc đã được tự động hoán đổi cho đúng thứ tự Từ ngày <= Đến ngày.";
            }

            var vm = new DoanhThuViewModel
            {
                TuNgay = tuNgay,
                DenNgay = denNgay,
                Nam = nam,
                DanhSachNam = db.tblHoaDons.Select(h => h.NgayDat.Year).Distinct().OrderByDescending(y => y).ToList()
            };

            var query = db.tblHoaDons.AsQueryable();
            if (nam.HasValue && nam.Value > 0)
            {
                int targetYear = nam.Value;
                query = query.Where(h => h.NgayDat.Year == targetYear);
            }
            if (tuNgay.HasValue)
            {
                DateTime start = tuNgay.Value.Date;
                query = query.Where(h => h.NgayDat >= start);
            }
            if (denNgay.HasValue)
            {
                DateTime endExclusive = denNgay.Value.Date.AddDays(1);
                query = query.Where(h => h.NgayDat < endExclusive);
            }

            var allOrders = query.OrderByDescending(h => h.NgayDat).ToList();
            var paidOrders = allOrders.Where(h => h.MaTinhTrang == 1).ToList();

            vm.SoDonThanhToan = paidOrders.Count;
            vm.SoDonChoThanhToan = allOrders.Count(h => h.MaTinhTrang == TinhTrangDon.ChoThanhToan);
            vm.SoDonDaHuy = allOrders.Count(h => h.MaTinhTrang == TinhTrangDon.DaHuy);
            vm.SoDonHoanTien = allOrders.Count(h => h.MaTinhTrang == TinhTrangDon.DaHoanTien);
            vm.SoDonChoDuyetHoan = allOrders.Count(h => h.MaTinhTrang == TinhTrangDon.ChoDuyetHoan);

            vm.TongDoanhThu = paidOrders.Sum(h => h.TongTien);
            vm.TongTamTinh = paidOrders.Sum(h => h.TamTinh);
            vm.TongGiamGia = paidOrders.Sum(h => h.GiamGia);
            vm.TongPhiThue = paidOrders.Sum(h => h.PhiDichVu + h.ThueVAT);
            vm.GiaTriTrungBinhDon = vm.SoDonThanhToan > 0 ? Math.Round(vm.TongDoanhThu / vm.SoDonThanhToan, 0) : 0m;
            vm.HoaDonGanDay = paidOrders.Take(10).ToList();

            var paidIds = paidOrders.Select(h => h.MaHD).ToList();
            var paidDetails = paidIds.Count > 0
                ? db.tblChiTietHoaDons.Where(ct => paidIds.Contains(ct.MaHD)).ToList()
                : new List<tblChiTietHoaDon>();
            vm.TongSoVeBan = paidDetails.Sum(ct => ct.SoLuong);

            var thangGrouped = paidOrders
                .GroupBy(h => new { h.NgayDat.Year, h.NgayDat.Month })
                .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                .Select(g => new DoanhThuThangItem
                {
                    Nam = g.Key.Year,
                    Thang = g.Key.Month,
                    Nhan = string.Format("{0:D2}/{1}", g.Key.Month, g.Key.Year),
                    SoDon = g.Count(),
                    DoanhThu = g.Sum(x => x.TongTien)
                }).ToList();

            decimal maxThang = thangGrouped.Count > 0 ? thangGrouped.Max(t => t.DoanhThu) : 0m;
            foreach (var item in thangGrouped)
            {
                item.TyLeChieuCao = maxThang > 0 ? Math.Max(8, (int)Math.Round(item.DoanhThu * 100m / maxThang)) : 0;
            }
            vm.TheoThang = thangGrouped;

            var loaiDict = db.tblLoaiPhuongTiens.ToDictionary(l => l.MaLoaiPT, l => l);
            var chuyenLoaiLookup = db.tblChuyenDis.ToDictionary(c => c.MaChuyenDi, c => c.MaLoaiPT);
            Func<tblChiTietHoaDon, string> resolveLoai = ct =>
            {
                if (ct.MaChuyenDi.HasValue && chuyenLoaiLookup.ContainsKey(ct.MaChuyenDi.Value))
                {
                    int lid = chuyenLoaiLookup[ct.MaChuyenDi.Value];
                    if (loaiDict.ContainsKey(lid)) return loaiDict[lid].MaDinhDanh;
                }
                string raw = (ct.LoaiPT ?? "").Trim().ToLowerInvariant();
                if (raw.Contains("flight") || raw.Contains("máy bay")) return "flight";
                if (raw.Contains("train") || raw.Contains("tàu")) return "train";
                if (raw.Contains("bus") || raw.Contains("xe")) return "bus";
                return string.IsNullOrEmpty(raw) ? "other" : raw;
            };

            decimal tongTienChiTiet = paidDetails.Sum(ct => ct.ThanhTien);
            vm.TheoLoaiPhuongTien = paidDetails
                .GroupBy(resolveLoai)
                .Select(g =>
                {
                    var matchedLoai = loaiDict.Values.FirstOrDefault(l => string.Equals(l.MaDinhDanh, g.Key, StringComparison.OrdinalIgnoreCase));
                    decimal rev = g.Sum(x => x.ThanhTien);
                    string ten = matchedLoai != null ? matchedLoai.TenLoaiPT : (g.Key == "flight" ? "Máy Bay" : g.Key == "train" ? "Tàu Hỏa" : g.Key == "bus" ? "Xe Khách" : g.Key);
                    string icon = matchedLoai != null && !string.IsNullOrEmpty(matchedLoai.BieuTuong) ? matchedLoai.BieuTuong : (g.Key == "flight" ? "bi-airplane-fill" : g.Key == "train" ? "bi-train-front-fill" : "bi-bus-front-fill");
                    string mau = g.Key == "flight" ? "#38bdf8" : (g.Key == "train" ? "#34d399" : "#fbbf24");
                    return new DoanhThuNhomItem
                    {
                        TenNhom = ten,
                        BieuTuong = icon,
                        MauSac = mau,
                        SoLuong = g.Sum(x => x.SoLuong),
                        DoanhThu = rev,
                        TyLePhanTram = tongTienChiTiet > 0 ? Math.Round(rev * 100m / tongTienChiTiet, 1) : 0m
                    };
                })
                .OrderByDescending(x => x.DoanhThu)
                .ToList();

            var ptttDict = db.tblPhuongThucThanhToans.ToDictionary(p => p.MaPTTT, p => p.TenPTTT);
            vm.TheoPhuongThuc = paidOrders
                .GroupBy(h => h.MaPTTT)
                .Select(g =>
                {
                    decimal rev = g.Sum(x => x.TongTien);
                    string ten = ptttDict.ContainsKey(g.Key) ? ptttDict[g.Key] : ("Kênh #" + g.Key);
                    string icon = g.Key == 1 ? "bi-qr-code-scan" : (g.Key == 2 ? "bi-wallet2" : (g.Key == 3 ? "bi-credit-card-2-front" : "bi-phone"));
                    string mau = g.Key == 1 ? "#38bdf8" : (g.Key == 2 ? "#f472b6" : (g.Key == 3 ? "#fbbf24" : "#34d399"));
                    return new DoanhThuNhomItem
                    {
                        TenNhom = ten,
                        BieuTuong = icon,
                        MauSac = mau,
                        SoLuong = g.Count(),
                        DoanhThu = rev,
                        TyLePhanTram = vm.TongDoanhThu > 0 ? Math.Round(rev * 100m / vm.TongDoanhThu, 1) : 0m
                    };
                })
                .OrderByDescending(x => x.DoanhThu)
                .ToList();

            vm.TopTuyenDuong = paidDetails
                .Where(ct => !string.IsNullOrWhiteSpace(ct.TuyenDuong))
                .GroupBy(ct => new { Tuyen = SoDoCho.LamSachTuyen(ct.TuyenDuong), KeyLoai = resolveLoai(ct) })
                .Select(g => new DoanhThuTuyenItem
                {
                    TuyenDuong = g.Key.Tuyen,
                    LoaiPT = g.Key.KeyLoai == "flight" ? "Máy bay" : (g.Key.KeyLoai == "train" ? "Tàu hỏa" : "Xe khách"),
                    SoVe = g.Sum(x => x.SoLuong),
                    DoanhThu = g.Sum(x => x.ThanhTien)
                })
                .OrderByDescending(x => x.DoanhThu)
                .Take(8)
                .ToList();

            return View(vm);
        }

        public ActionResult LoaiPT_Index()
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri(Url.Action("LoaiPT_Index", "Admin"));

            var list = db.tblLoaiPhuongTiens.OrderBy(l => l.MaLoaiPT).ToList();
            ViewBag.SoChuyenDi = db.tblChuyenDis.GroupBy(c => c.MaLoaiPT).ToDictionary(g => g.Key, g => g.Count());
            ViewBag.SoHang = db.tblHangVanChuyens.GroupBy(h => h.MaLoaiPT).ToDictionary(g => g.Key, g => g.Count());
            ViewBag.SoTuyen = db.tblTuyenDuongs.GroupBy(t => t.MaLoaiPT).ToDictionary(g => g.Key, g => g.Count());
            ViewBag.SoHangVe = db.tblHangVes.GroupBy(v => v.MaLoaiPT).ToDictionary(g => g.Key, g => g.Count());
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LoaiPT_Create(tblLoaiPhuongTien loai)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
            string ten = (loai.TenLoaiPT ?? "").Trim();
            string slug = (loai.MaDinhDanh ?? "").Trim().ToLowerInvariant();
            string icon = string.IsNullOrWhiteSpace(loai.BieuTuong) ? "bi-truck-front-fill" : loai.BieuTuong.Trim();

            if (string.IsNullOrEmpty(ten) || ten.Length > 50)
            {
                TempData["Loi"] = "Tên loại phương tiện không được để trống và tối đa 50 ký tự.";
                return RedirectToAction("LoaiPT_Index");
            }
            if (!Regex.IsMatch(slug, @"^[a-z0-9_-]{2,20}$"))
            {
                TempData["Loi"] = "Mã định danh phải gồm 2-20 ký tự chữ thường không dấu, số, '-' hoặc '_'.";
                return RedirectToAction("LoaiPT_Index");
            }
            if (!Regex.IsMatch(icon, @"^bi-[a-z0-9-]{2,45}$"))
            {
                TempData["Loi"] = "Class biểu tượng Bootstrap Icons không hợp lệ (ví dụ: bi-airplane-fill).";
                return RedirectToAction("LoaiPT_Index");
            }
            if (db.tblLoaiPhuongTiens.Any(l => l.MaDinhDanh.ToLower() == slug))
            {
                TempData["Loi"] = $"Mã định danh '{slug}' đã tồn tại.";
                return RedirectToAction("LoaiPT_Index");
            }
            if (db.tblLoaiPhuongTiens.Any(l => l.TenLoaiPT.ToLower() == ten.ToLower()))
            {
                TempData["Loi"] = $"Tên loại phương tiện '{ten}' đã tồn tại.";
                return RedirectToAction("LoaiPT_Index");
            }

            try
            {
                int nextId;
                using (var trans = db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    nextId = (db.tblLoaiPhuongTiens.Any() ? db.tblLoaiPhuongTiens.Max(x => x.MaLoaiPT) : 0) + 1;
                    var entity = new tblLoaiPhuongTien
                    {
                        MaLoaiPT = nextId,
                        TenLoaiPT = ten,
                        MaDinhDanh = slug,
                        BieuTuong = icon
                    };
                    db.tblLoaiPhuongTiens.Add(entity);
                    db.SaveChanges();
                    trans.Commit();
                }
                TempData["ThongBao"] = $"Đã thêm loại phương tiện '{ten}' (Mã #{nextId}).";
            }
            catch (Exception)
            {
                TempData["Loi"] = "Không thể lưu loại phương tiện. Vui lòng kiểm tra lại dữ liệu.";
            }
            return RedirectToAction("LoaiPT_Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LoaiPT_Edit(tblLoaiPhuongTien loai)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
            var found = db.tblLoaiPhuongTiens.FirstOrDefault(l => l.MaLoaiPT == loai.MaLoaiPT);
            if (found == null)
            {
                TempData["Loi"] = "Không tìm thấy loại phương tiện cần cập nhật.";
                return RedirectToAction("LoaiPT_Index");
            }

            string ten = (loai.TenLoaiPT ?? "").Trim();
            string slug = (loai.MaDinhDanh ?? "").Trim().ToLowerInvariant();
            string icon = string.IsNullOrWhiteSpace(loai.BieuTuong) ? found.BieuTuong : loai.BieuTuong.Trim();

            if (string.IsNullOrEmpty(ten) || ten.Length > 50)
            {
                TempData["Loi"] = "Tên loại phương tiện không được để trống và tối đa 50 ký tự.";
                return RedirectToAction("LoaiPT_Index");
            }
            if (!Regex.IsMatch(slug, @"^[a-z0-9_-]{2,20}$"))
            {
                TempData["Loi"] = "Mã định danh phải gồm 2-20 ký tự chữ thường không dấu, số, '-' hoặc '_'.";
                return RedirectToAction("LoaiPT_Index");
            }
            if (!Regex.IsMatch(icon, @"^bi-[a-z0-9-]{2,45}$"))
            {
                TempData["Loi"] = "Class biểu tượng Bootstrap Icons không hợp lệ.";
                return RedirectToAction("LoaiPT_Index");
            }
            if (found.MaLoaiPT <= 3 && !string.Equals(slug, found.MaDinhDanh, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Loi"] = "Không thể đổi mã định danh ('flight'/'train'/'bus') của 3 loại phương tiện cốt lõi.";
                return RedirectToAction("LoaiPT_Index");
            }
            if (db.tblLoaiPhuongTiens.Any(l => l.MaLoaiPT != found.MaLoaiPT && l.MaDinhDanh.ToLower() == slug))
            {
                TempData["Loi"] = $"Mã định danh '{slug}' đã thuộc về loại phương tiện khác.";
                return RedirectToAction("LoaiPT_Index");
            }
            if (db.tblLoaiPhuongTiens.Any(l => l.MaLoaiPT != found.MaLoaiPT && l.TenLoaiPT.ToLower() == ten.ToLower()))
            {
                TempData["Loi"] = $"Tên loại phương tiện '{ten}' đã tồn tại.";
                return RedirectToAction("LoaiPT_Index");
            }

            try
            {
                found.TenLoaiPT = ten;
                if (found.MaLoaiPT > 3) found.MaDinhDanh = slug;
                found.BieuTuong = icon;
                db.SaveChanges();
                TempData["ThongBao"] = "Cập nhật loại phương tiện thành công!";
            }
            catch (Exception)
            {
                TempData["Loi"] = "Không thể cập nhật loại phương tiện.";
            }
            return RedirectToAction("LoaiPT_Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LoaiPT_Delete(int id)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
            if (id <= 3)
            {
                TempData["Loi"] = "Không thể xóa 3 loại phương tiện cốt lõi của hệ thống (Máy bay, Tàu hỏa, Xe khách).";
                return RedirectToAction("LoaiPT_Index");
            }
            var found = db.tblLoaiPhuongTiens.FirstOrDefault(l => l.MaLoaiPT == id);
            if (found == null)
            {
                TempData["Loi"] = "Không tìm thấy loại phương tiện.";
                return RedirectToAction("LoaiPT_Index");
            }
            bool dangSuDung = db.tblChuyenDis.Any(c => c.MaLoaiPT == id)
                || db.tblHangVanChuyens.Any(h => h.MaLoaiPT == id)
                || db.tblTuyenDuongs.Any(t => t.MaLoaiPT == id)
                || db.tblHangVes.Any(v => v.MaLoaiPT == id);
            if (dangSuDung)
            {
                TempData["Loi"] = "Không thể xóa vì loại phương tiện đang được sử dụng bởi tuyến đường, hãng, hạng vé hoặc chuyến đi.";
                return RedirectToAction("LoaiPT_Index");
            }

            try
            {
                db.tblLoaiPhuongTiens.Remove(found);
                db.SaveChanges();
                TempData["ThongBao"] = "Đã xóa loại phương tiện!";
            }
            catch (Exception)
            {
                TempData["Loi"] = "Không thể xóa loại phương tiện đang được tham chiếu.";
            }
            return RedirectToAction("LoaiPT_Index");
        }

        public ActionResult TuyenDuong_Index()
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri(Url.Action("TuyenDuong_Index", "Admin"));
            var list = db.tblTuyenDuongs.OrderBy(t => t.MaLoaiPT).ThenBy(t => t.MaTuyenCode).ToList();
            ViewBag.DiaDiems = db.tblDiaDiems.OrderBy(d => d.TenDiaDiem).ToList();
            ViewBag.LoaiPTs = db.tblLoaiPhuongTiens.ToList();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TuyenDuong_Create(tblTuyenDuong tuyen)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
            string code = (tuyen.MaTuyenCode ?? "").Trim().ToUpper();
            string tg = (tuyen.ThoiGianChay ?? "").Trim();
            string khoang = (tuyen.KhoangThoiGian ?? "").Trim();
            if (string.IsNullOrEmpty(khoang)) khoang = tg;

            if (string.IsNullOrEmpty(code) || code.Length > 20 || string.IsNullOrEmpty(tg) || tg.Length > 50 || khoang.Length > 50)
            {
                TempData["Loi"] = "Mã tuyến (tối đa 20 ký tự) hoặc thời gian chạy không hợp lệ.";
                return RedirectToAction("TuyenDuong_Index");
            }
            var diemDi = db.tblDiaDiems.FirstOrDefault(d => d.MaDiaDiem == tuyen.MaDiemDi);
            var diemDen = db.tblDiaDiems.FirstOrDefault(d => d.MaDiaDiem == tuyen.MaDiemDen);
            if (!db.tblLoaiPhuongTiens.Any(l => l.MaLoaiPT == tuyen.MaLoaiPT) || diemDi == null || diemDen == null)
            {
                TempData["Loi"] = "Loại phương tiện hoặc điểm đi/đến không tồn tại.";
                return RedirectToAction("TuyenDuong_Index");
            }
            if (tuyen.MaDiemDi == tuyen.MaDiemDen)
            {
                TempData["Loi"] = "Điểm đi và điểm đến không thể trùng nhau.";
                return RedirectToAction("TuyenDuong_Index");
            }
            string hubErr;
            if (!KiemTraDiaDiemPhuHopLoai(tuyen.MaLoaiPT, diemDi, diemDen, out hubErr))
            {
                TempData["Loi"] = hubErr;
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
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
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
                var diemDi = db.tblDiaDiems.FirstOrDefault(d => d.MaDiaDiem == tuyen.MaDiemDi);
                var diemDen = db.tblDiaDiems.FirstOrDefault(d => d.MaDiaDiem == tuyen.MaDiemDen);
                if (!db.tblLoaiPhuongTiens.Any(l => l.MaLoaiPT == tuyen.MaLoaiPT) || diemDi == null || diemDen == null)
                {
                    TempData["Loi"] = "Loại phương tiện hoặc điểm đi/đến không hợp lệ.";
                    return RedirectToAction("TuyenDuong_Index");
                }
                string hubErr;
                if (!KiemTraDiaDiemPhuHopLoai(tuyen.MaLoaiPT, diemDi, diemDen, out hubErr))
                {
                    TempData["Loi"] = hubErr;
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
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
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
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri(Url.Action("ChuyenDi_Index", "Admin", new { loaiPT = loaiPT }));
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
            ViewBag.LoaiPTs = db.tblLoaiPhuongTiens.OrderBy(l => l.MaLoaiPT).ToList();
            ViewBag.TuyenDuongs = db.tblTuyenDuongs
                .Include(t => t.tblDiaDiem)
                .Include(t => t.tblDiaDiem1)
                .OrderBy(t => t.MaLoaiPT)
                .ThenBy(t => t.MaTuyenCode)
                .ToList();
            ViewBag.AnhMau = LayDanhSachAnhMau();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChuyenDi_Create(tblChuyenDi chuyen, HttpPostedFileBase HinhAnhFile, string[] TienNghiChon, string TienNghiThem)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
            string soHieu = (chuyen.SoHieuChuyen ?? "").Trim().ToUpper();
            string ten = (chuyen.TenChuyenDi ?? "").Trim();
            string pt = (chuyen.PhuongTien ?? "").Trim();
            string gioDi = (chuyen.GioKhoiHanh ?? "").Trim();
            string gioDen = (chuyen.GioDen ?? "").Trim();
            string tgChuyen = (chuyen.ThoiGianDiChuyen ?? "").Trim();
            string loai = string.IsNullOrWhiteSpace(chuyen.LoaiChuyen) ? "Tiêu chuẩn" : chuyen.LoaiChuyen.Trim();
            string tienNghi = GhepTienNghi(TienNghiChon, TienNghiThem, chuyen.TienNghi);

            if (string.IsNullOrEmpty(soHieu) || soHieu.Length > 50 || string.IsNullOrEmpty(ten) || ten.Length > 200 ||
                string.IsNullOrEmpty(pt) || pt.Length > 100 || !Regex.IsMatch(gioDi, @"^([01]\d|2[0-3]):[0-5]\d$") ||
                !Regex.IsMatch(gioDen, @"^([01]\d|2[0-3]):[0-5]\d$") || string.IsNullOrEmpty(tgChuyen) || tgChuyen.Length > 50 ||
                loai.Length > 100 || tienNghi.Length > 255)
            {
                TempData["Loi"] = "Dữ liệu chuyến đi thiếu, giờ chạy sai định dạng HH:mm hoặc vượt độ dài cho phép (tiện nghi <= 255 ký tự).";
                return RedirectToAction("ChuyenDi_Index", new { loaiPT = chuyen.MaLoaiPT });
            }
            if (chuyen.MaDiemDi == chuyen.MaDiemDen ||
                !db.tblDiaDiems.Any(d => d.MaDiaDiem == chuyen.MaDiemDi) ||
                !db.tblDiaDiems.Any(d => d.MaDiaDiem == chuyen.MaDiemDen))
            {
                TempData["Loi"] = "Điểm đi và điểm đến không hợp lệ hoặc bị trùng.";
                return RedirectToAction("ChuyenDi_Index", new { loaiPT = chuyen.MaLoaiPT });
            }
            if (!db.tblLoaiPhuongTiens.Any(l => l.MaLoaiPT == chuyen.MaLoaiPT))
            {
                TempData["Loi"] = "Loại phương tiện không tồn tại.";
                return RedirectToAction("ChuyenDi_Index");
            }
            bool coTuyenHoatDong = db.tblTuyenDuongs.Any(t =>
                t.MaLoaiPT == chuyen.MaLoaiPT
                && t.MaDiemDi == chuyen.MaDiemDi
                && t.MaDiemDen == chuyen.MaDiemDen
                && t.TrangThai);
            if (!coTuyenHoatDong)
            {
                TempData["Loi"] = "Chưa có tuyến đường đang hoạt động cho hành trình và loại phương tiện này. Vui lòng tạo tuyến đường trước khi thêm chuyến đi.";
                return RedirectToAction("ChuyenDi_Index", new { loaiPT = chuyen.MaLoaiPT });
            }
            var hang = db.tblHangVanChuyens.FirstOrDefault(h => h.MaHang == chuyen.MaHang && h.MaLoaiPT == chuyen.MaLoaiPT);
            if (hang == null)
            {
                TempData["Loi"] = "Hãng vận chuyển không phù hợp với loại phương tiện đã chọn.";
                return RedirectToAction("ChuyenDi_Index", new { loaiPT = chuyen.MaLoaiPT });
            }
            if (chuyen.GiaCoBan < 10000 || chuyen.GiaCoBan > 100000000m)
            {
                TempData["Loi"] = "Giá cơ bản phải trong khoảng 10.000 đ - 100.000.000 đ.";
                return RedirectToAction("ChuyenDi_Index", new { loaiPT = chuyen.MaLoaiPT });
            }

            string fallbackImg = !string.IsNullOrEmpty(hang.Logo)
                ? hang.Logo
                : (chuyen.MaLoaiPT == 1 ? "Content/img/Vietnam-Airlines.jpg" : (chuyen.MaLoaiPT == 2 ? "Content/img/vnr.png" : "Content/img/Phuong-Trang.png"));
            string uploadErr;
            string resolvedImg = XuLyAnhChuyenDi(HinhAnhFile, chuyen.HinhAnh, fallbackImg, out uploadErr);
            if (!string.IsNullOrEmpty(uploadErr))
            {
                TempData["Loi"] = uploadErr;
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
                chuyen.TrangThai = Request.Form["TrangThai"] != null ? chuyen.TrangThai : true;
                chuyen.HinhAnh = resolvedImg;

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
        public ActionResult ChuyenDi_Edit(tblChuyenDi chuyen, HttpPostedFileBase HinhAnhFile, string[] TienNghiChon, string TienNghiThem)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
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
                string tienNghi = GhepTienNghi(TienNghiChon, TienNghiThem, chuyen.TienNghi);

                int targetLoaiPt = (Request.Form["MaLoaiPT"] != null && chuyen.MaLoaiPT > 0) ? chuyen.MaLoaiPT : found.MaLoaiPT;
                int targetHang = (Request.Form["MaHang"] != null && chuyen.MaHang > 0) ? chuyen.MaHang : found.MaHang;

                if (string.IsNullOrEmpty(soHieu) || soHieu.Length > 50 || string.IsNullOrEmpty(ten) || ten.Length > 200 ||
                    string.IsNullOrEmpty(pt) || pt.Length > 100 || !Regex.IsMatch(gioDi, @"^([01]\d|2[0-3]):[0-5]\d$") ||
                    !Regex.IsMatch(gioDen, @"^([01]\d|2[0-3]):[0-5]\d$") || string.IsNullOrEmpty(tgChuyen) || tgChuyen.Length > 50 ||
                    loai.Length > 100 || tienNghi.Length > 255 ||
                    chuyen.MaDiemDi == chuyen.MaDiemDen || chuyen.GiaCoBan < 10000 || chuyen.GiaCoBan > 100000000m ||
                    !db.tblDiaDiems.Any(d => d.MaDiaDiem == chuyen.MaDiemDi) ||
                    !db.tblDiaDiems.Any(d => d.MaDiaDiem == chuyen.MaDiemDen))
                {
                    TempData["Loi"] = "Thông tin cập nhật chuyến đi không hợp lệ.";
                    return RedirectToAction("ChuyenDi_Index", new { loaiPT = found.MaLoaiPT });
                }

                if (!db.tblLoaiPhuongTiens.Any(l => l.MaLoaiPT == targetLoaiPt))
                {
                    TempData["Loi"] = "Loại phương tiện đã chọn không hợp lệ.";
                    return RedirectToAction("ChuyenDi_Index", new { loaiPT = found.MaLoaiPT });
                }
                bool giuNguyenTuyen = targetLoaiPt == found.MaLoaiPT
                    && string.Equals(chuyen.MaDiemDi, found.MaDiemDi, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(chuyen.MaDiemDen, found.MaDiemDen, StringComparison.OrdinalIgnoreCase);
                bool coTuyenHopLe = giuNguyenTuyen
                    ? db.tblTuyenDuongs.Any(t => t.MaLoaiPT == targetLoaiPt && t.MaDiemDi == chuyen.MaDiemDi && t.MaDiemDen == chuyen.MaDiemDen)
                    : db.tblTuyenDuongs.Any(t => t.MaLoaiPT == targetLoaiPt && t.MaDiemDi == chuyen.MaDiemDi && t.MaDiemDen == chuyen.MaDiemDen && t.TrangThai);
                if (!coTuyenHopLe)
                {
                    TempData["Loi"] = "Hành trình đã chọn chưa có tuyến đường đang hoạt động. Vui lòng tạo tuyến đường trước.";
                    return RedirectToAction("ChuyenDi_Index", new { loaiPT = found.MaLoaiPT });
                }
                if (!db.tblHangVanChuyens.Any(h => h.MaHang == targetHang && h.MaLoaiPT == targetLoaiPt))
                {
                    TempData["Loi"] = "Hãng vận chuyển không phù hợp với loại phương tiện đã chọn.";
                    return RedirectToAction("ChuyenDi_Index", new { loaiPT = found.MaLoaiPT });
                }

                bool doiLoaiPt = targetLoaiPt != found.MaLoaiPT;
                if (doiLoaiPt)
                {
                    bool daCoGiaoDich = db.tblGhes.Any(g => g.MaChuyenDi == found.MaChuyenDi && g.DaDat)
                        || db.tblChiTietHoaDons.Any(ct => ct.MaChuyenDi == found.MaChuyenDi)
                        || db.tblLoTrinhXeKhaches.Any(lt => lt.MaChuyenDi == found.MaChuyenDi);
                    if (daCoGiaoDich)
                    {
                        TempData["Loi"] = "Không thể đổi loại phương tiện khi chuyến đi đã có ghế đặt, hóa đơn hoặc lộ trình xe khách.";
                        return RedirectToAction("ChuyenDi_Index", new { loaiPT = found.MaLoaiPT });
                    }
                }

                string uploadErr;
                string resolvedImg = XuLyAnhChuyenDi(
                    HinhAnhFile,
                    Request.Form["HinhAnh"] != null ? chuyen.HinhAnh : found.HinhAnh,
                    found.HinhAnh,
                    out uploadErr);
                if (!string.IsNullOrEmpty(uploadErr))
                {
                    TempData["Loi"] = uploadErr;
                    return RedirectToAction("ChuyenDi_Index", new { loaiPT = found.MaLoaiPT });
                }

                try
                {
                    if (doiLoaiPt)
                    {
                        var unbookedSeats = db.tblGhes.Where(g => g.MaChuyenDi == found.MaChuyenDi && !g.DaDat).ToList();
                        if (unbookedSeats.Count > 0)
                        {
                            db.tblGhes.RemoveRange(unbookedSeats);
                            db.SaveChanges();
                        }
                        found.MaLoaiPT = targetLoaiPt;
                        found.MauSac = targetLoaiPt == 1 ? "#0284c7" : (targetLoaiPt == 2 ? "#10b981" : "#f59e0b");
                    }

                    found.MaHang = targetHang;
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
                    found.HinhAnh = resolvedImg;
                    if (Request.Form["SoDiemDung"] != null)
                    {
                        found.SoDiemDung = Math.Max(0, Math.Min(20, chuyen.SoDiemDung));
                    }
                    string rawColor = (chuyen.MauSac ?? "").Trim();
                    if (Request.Form["MauSac"] != null && Regex.IsMatch(rawColor, @"^#[0-9a-fA-F]{6}$"))
                    {
                        found.MauSac = rawColor;
                    }
                    if (Request.Form["TrangThai"] != null)
                    {
                        found.TrangThai = chuyen.TrangThai;
                    }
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
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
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
                    var loTrinhs = db.tblLoTrinhXeKhaches.Where(lt => lt.MaChuyenDi == id).ToList();
                    if (loTrinhs.Any())
                    {
                        db.tblLoTrinhXeKhaches.RemoveRange(loTrinhs);
                    }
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
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("HoaDon_Index", "Admin") });
            DonHangService.XuLyDonHetHan(db);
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
            var liveUser = Session["TaiKhoan"] as tblNguoiDung;
            ViewBag.LaQuanTri = liveUser != null && liveUser.MaVaiTro == 1;
            ViewBag.MaHDCoRangBuoc = new HashSet<int>(
                db.tblGiaoDichThanhToans.Select(g => g.MaHD)
                    .Union(db.tblYeuCauHoanTiens.Select(y => y.MaHD))
                    .ToList());
            return View(list);
        }

        public ActionResult HoaDon_Details(int? id)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("HoaDon_Details", "Admin", new { id = id }) });
            if (!id.HasValue) return RedirectToAction("HoaDon_Index");
            var hd = db.tblHoaDons
                .Include(h => h.tblGiaoDichThanhToans)
                .Include(h => h.tblYeuCauHoanTiens.Select(y => y.tblNguoiDung))
                .FirstOrDefault(h => h.MaHD == id.Value);
            if (hd == null) return RedirectToAction("HoaDon_Index");
            return View(hd);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HoaDon_HuyHo(int id, string lyDoHuy)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");

            string lyDo = (lyDoHuy ?? "").Trim();
            if (lyDo.Length == 0 || lyDo.Length > 255)
            {
                TempData["Loi"] = "Nhập lý do huỷ (tối đa 255 ký tự).";
                return RedirectToAction("HoaDon_Details", new { id = id });
            }

            var hd = db.tblHoaDons.FirstOrDefault(h => h.MaHD == id);
            if (hd == null) return RedirectToAction("HoaDon_Index");

            if (hd.MaTinhTrang == TinhTrangDon.ChoThanhToan)
            {
                VnpayClient client = VnpayClient.TuCauHinh();
                if (client != null)
                {
                    new ThanhToanService(db, client, LayIpKhach()).KiemLaiDon(hd, false);
                    db.Entry(hd).Reload();
                }
                bool coGiaoDichDangXuLy = db.tblGiaoDichThanhToans.Any(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY" && g.TrangThai == "KHOI_TAO");
                if (coGiaoDichDangXuLy)
                {
                    TempData["Loi"] = $"Đơn {hd.MaDonHang} đang có giao dịch VNPAY chưa xác nhận xong kết quả nên chưa thể huỷ hộ.";
                    return RedirectToAction("HoaDon_Details", new { id = id });
                }
            }

            if (DonHangService.ChuyenTrangThai(db, hd.MaHD, TinhTrangDon.ChoThanhToan, TinhTrangDon.DaHuy, "Nhân viên huỷ hộ: " + lyDo))
            {
                TempData["ThongBao"] = $"Đã huỷ đơn {hd.MaDonHang} và nhả ghế.";
            }
            else
            {
                TempData["Loi"] = $"Đơn {hd.MaDonHang} không còn ở trạng thái chờ thanh toán nên không huỷ hộ được.";
            }
            return RedirectToAction("HoaDon_Details", new { id = id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HoaDon_Delete(int id)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
            using (var trans = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    var hd = db.tblHoaDons.FirstOrDefault(h => h.MaHD == id);
                    if (hd != null && hd.MaTinhTrang != TinhTrangDon.DaHuy)
                    {
                        trans.Rollback();
                        TempData["Loi"] = $"Chỉ được xoá đơn đã huỷ. Đơn {hd.MaDonHang} đang ở trạng thái khác nên không thể xoá.";
                    }
                    else if (hd != null && (hd.tblGiaoDichThanhToans.Any() || hd.tblYeuCauHoanTiens.Any()))
                    {
                        trans.Rollback();
                        TempData["Loi"] = $"Không xoá được đơn {hd.MaDonHang} vì đã có giao dịch thanh toán hoặc yêu cầu hoàn tiền.";
                    }
                    else if (hd != null)
                    {
                        var touchedIds = new HashSet<int>();
                        if (TinhTrangDon.GiuGhe(hd.MaTinhTrang))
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
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("NguoiDung_Index", "Admin") });
            var liveUser = Session["TaiKhoan"] as tblNguoiDung;
            ViewBag.LaQuanTri = liveUser != null && liveUser.MaVaiTro == 1;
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
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri(Url.Action("KhuyenMai_Index", "Admin"));
            var list = db.tblKhuyenMais.OrderByDescending(k => k.NgayBatDau).ToList();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult KhuyenMai_Create(tblKhuyenMai km)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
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
            if (!ModelState.IsValidField("TyLeGiam") || km.TyLeGiam < 0m || km.TyLeGiam > 99m || km.TyLeGiam != Math.Floor(km.TyLeGiam) ||
                !ModelState.IsValidField("SoTienGiamToiDa") || !ModelState.IsValidField("DonHangToiThieu") ||
                km.SoTienGiamToiDa < 0m || km.SoTienGiamToiDa > 100000000m || km.DonHangToiThieu < 0m || km.DonHangToiThieu > 100000000m)
            {
                TempData["Loi"] = "Tỷ lệ giảm phải là số nguyên từ 0 đến 99 (%) và mức tiền giảm/đơn tối thiểu từ 0 đến 100.000.000 đ.";
                return RedirectToAction("KhuyenMai_Index");
            }
            km.TyLeGiam = km.TyLeGiam / 100m;
            if (km.TyLeGiam == 0m && km.SoTienGiamToiDa == 0m)
            {
                TempData["Loi"] = "Cần nhập tỷ lệ giảm (%) hoặc số tiền giảm tối đa (> 0).";
                return RedirectToAction("KhuyenMai_Index");
            }
            if (km.NgayBatDau.Year < 2000 || km.NgayKetThuc.Year > 2100 || km.NgayKetThuc.Date < km.NgayBatDau.Date)
            {
                TempData["Loi"] = "Khoảng thời gian khuyến mãi không hợp lệ (năm 2000 - 2100 và ngày kết thúc >= ngày bắt đầu).";
                return RedirectToAction("KhuyenMai_Index");
            }

            try
            {
                km.CodeKM = code;
                km.TenKM = ten;
                km.NgayBatDau = km.NgayBatDau.Date;
                km.NgayKetThuc = km.NgayKetThuc.Date.AddDays(1).AddSeconds(-1);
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
        public ActionResult KhuyenMai_Edit(tblKhuyenMai km)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
            var found = db.tblKhuyenMais.FirstOrDefault(k => k.MaKM == km.MaKM);
            if (found == null)
            {
                TempData["Loi"] = "Không tìm thấy mã khuyến mãi cần cập nhật.";
                return RedirectToAction("KhuyenMai_Index");
            }

            string code = (km.CodeKM ?? "").Trim().ToUpper();
            string ten = (km.TenKM ?? "").Trim();

            if (string.IsNullOrEmpty(code) || code.Length > 50 || string.IsNullOrEmpty(ten) || ten.Length > 100)
            {
                TempData["Loi"] = "Mã code (tối đa 50 ký tự) và tên chương trình (tối đa 100 ký tự) không hợp lệ.";
                return RedirectToAction("KhuyenMai_Index");
            }
            if (db.tblKhuyenMais.Any(k => k.MaKM != found.MaKM && k.CodeKM.ToUpper() == code))
            {
                TempData["Loi"] = $"Mã khuyến mãi {code} đã được sử dụng ở chương trình khác.";
                return RedirectToAction("KhuyenMai_Index");
            }
            if (!ModelState.IsValidField("TyLeGiam") || km.TyLeGiam < 0m || km.TyLeGiam > 99m || km.TyLeGiam != Math.Floor(km.TyLeGiam) ||
                !ModelState.IsValidField("SoTienGiamToiDa") || !ModelState.IsValidField("DonHangToiThieu") ||
                km.SoTienGiamToiDa < 0m || km.SoTienGiamToiDa > 100000000m || km.DonHangToiThieu < 0m || km.DonHangToiThieu > 100000000m)
            {
                TempData["Loi"] = "Tỷ lệ giảm phải là số nguyên từ 0 đến 99 (%) và mức tiền giảm/đơn tối thiểu từ 0 đến 100.000.000 đ.";
                return RedirectToAction("KhuyenMai_Index");
            }
            km.TyLeGiam = km.TyLeGiam / 100m;
            if (km.TyLeGiam == 0m && km.SoTienGiamToiDa == 0m)
            {
                TempData["Loi"] = "Cần nhập tỷ lệ giảm (%) hoặc số tiền giảm tối đa (> 0).";
                return RedirectToAction("KhuyenMai_Index");
            }
            if (km.NgayBatDau.Year < 2000 || km.NgayKetThuc.Year > 2100 || km.NgayKetThuc.Date < km.NgayBatDau.Date)
            {
                TempData["Loi"] = "Khoảng thời gian khuyến mãi không hợp lệ (năm 2000 - 2100 và ngày kết thúc >= ngày bắt đầu).";
                return RedirectToAction("KhuyenMai_Index");
            }

            try
            {
                found.CodeKM = code;
                found.TenKM = ten;
                found.TyLeGiam = km.TyLeGiam;
                found.SoTienGiamToiDa = km.SoTienGiamToiDa;
                found.DonHangToiThieu = km.DonHangToiThieu;
                found.NgayBatDau = km.NgayBatDau.Date;
                found.NgayKetThuc = km.NgayKetThuc.Date.AddDays(1).AddSeconds(-1);
                if (Request.Form["TrangThai"] != null)
                {
                    found.TrangThai = km.TrangThai;
                }
                db.SaveChanges();
                TempData["ThongBao"] = $"Đã cập nhật mã khuyến mãi {code}!";
            }
            catch (Exception)
            {
                TempData["Loi"] = "Không thể cập nhật khuyến mãi. Vui lòng kiểm tra lại dữ liệu.";
            }
            return RedirectToAction("KhuyenMai_Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult KhuyenMai_Delete(int id)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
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

        private static bool KiemTraSmtpSanSang(out SmtpSection smtpSection)
        {
            smtpSection = ConfigurationManager.GetSection("system.net/mailSettings/smtp") as SmtpSection;
            return smtpSection != null
                && smtpSection.Network != null
                && !string.IsNullOrWhiteSpace(smtpSection.Network.Host);
        }

        public ActionResult LienHe_Index()
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("LienHe_Index", "Admin") });
            var liveUser = Session["TaiKhoan"] as tblNguoiDung;
            ViewBag.LaQuanTri = liveUser != null && liveUser.MaVaiTro == 1;
            ViewBag.CurrentUserEmail = liveUser != null ? liveUser.Email : "";
            ViewBag.NhanVienEmails = db.tblNguoiDungs
                .Where(u => u.TrangThai && (u.MaVaiTro == 1 || u.MaVaiTro == 2) && u.Email != null && u.Email != "")
                .OrderBy(u => u.MaVaiTro)
                .ThenBy(u => u.HoTen)
                .Select(u => new NhanVienEmailItem
                {
                    MaND = u.MaND,
                    HoTen = u.HoTen,
                    Email = u.Email,
                    MaVaiTro = u.MaVaiTro
                })
                .ToList();
            SmtpSection smtp;
            ViewBag.SmtpConfigured = KiemTraSmtpSanSang(out smtp);
            var list = db.tblLienHes.OrderBy(l => l.DaXuLy).ThenByDescending(l => l.NgayGui).ToList();
            return View(list);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LienHe_ChuyenTiep(int id, string EmailNhan, string TieuDeGui, string NoiDungGui, bool? DanhDauDaXuLy)
        {
            if (!KiemTraQuyenAdmin()) return RedirectToAction("Login", "Account");
            var lh = db.tblLienHes.FirstOrDefault(l => l.MaLienHe == id);
            if (lh == null)
            {
                TempData["Loi"] = "Không tìm thấy thư liên hệ cần chuyển tiếp.";
                return RedirectToAction("LienHe_Index");
            }
            string email = (EmailNhan ?? "").Trim();
            if (!VnValidation.IsValidEmail(email))
            {
                TempData["Loi"] = "Địa chỉ email người nhận không đúng định dạng.";
                return RedirectToAction("LienHe_Index");
            }
            string subject = string.IsNullOrWhiteSpace(TieuDeGui)
                ? ("[Viet Travel Hub - Chuyển tiếp #" + lh.MaLienHe + "] " + lh.TieuDe)
                : TieuDeGui.Trim();
            if (subject.Length > 200) subject = subject.Substring(0, 200);
            string body = string.IsNullOrWhiteSpace(NoiDungGui)
                ? string.Format("Khách hàng: {0}\nEmail: {1}\nSĐT: {2}\nThời gian gửi: {3:dd/MM/yyyy HH:mm}\n\nNội dung:\n{4}",
                    lh.HoTen, lh.Email, lh.SoDienThoai, lh.NgayGui, lh.NoiDung)
                : NoiDungGui.Trim();

            SmtpSection smtp;
            if (!KiemTraSmtpSanSang(out smtp))
            {
                TempData["Loi"] = "Máy chủ chưa cấu hình SMTP. Vui lòng dùng nút 'Mở ứng dụng Email' hoặc 'Mở qua Gmail' trong hộp thoại chuyển tiếp.";
                return RedirectToAction("LienHe_Index");
            }

            try
            {
                string fromAddress = !string.IsNullOrWhiteSpace(smtp.From) ? smtp.From : smtp.Network.UserName;
                if (!VnValidation.IsValidEmail(fromAddress))
                {
                    TempData["Loi"] = "Email người gửi trong cấu hình SMTP chưa hợp lệ.";
                    return RedirectToAction("LienHe_Index");
                }
                using (var msg = new MailMessage(fromAddress, email, subject, body))
                {
                    if (VnValidation.IsValidEmail(lh.Email))
                    {
                        msg.ReplyToList.Add(new MailAddress(lh.Email, lh.HoTen));
                    }
                    using (var client = new SmtpClient())
                    {
                        client.Send(msg);
                    }
                }
                if (DanhDauDaXuLy == true && !lh.DaXuLy)
                {
                    lh.DaXuLy = true;
                    db.SaveChanges();
                }
                TempData["ThongBao"] = $"Đã chuyển tiếp thư #{lh.MaLienHe} tới {email}!";
            }
            catch (Exception)
            {
                TempData["Loi"] = "Không thể gửi qua SMTP lúc này. Vui lòng dùng 'Mở ứng dụng Email' hoặc 'Mở qua Gmail'.";
            }
            return RedirectToAction("LienHe_Index");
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
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();
            var lh = db.tblLienHes.FirstOrDefault(l => l.MaLienHe == id);
            if (lh != null)
            {
                db.tblLienHes.Remove(lh);
                db.SaveChanges();
                TempData["ThongBao"] = "Đã xóa tin nhắn liên hệ!";
            }
            return RedirectToAction("LienHe_Index");
        }

        [HttpGet]
        public ActionResult LoTrinhXeKhach(int? maChuyenDi)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();

            if (maChuyenDi.HasValue && maChuyenDi.Value > 0)
            {
                var chuyenYeuCau = db.tblChuyenDis.AsNoTracking().FirstOrDefault(c => c.MaChuyenDi == maChuyenDi.Value);
                if (chuyenYeuCau == null)
                {
                    TempData["Loi"] = "Chuyến đi được chọn không tồn tại.";
                    return RedirectToAction("LoTrinhXeKhach");
                }
                if (chuyenYeuCau.MaLoaiPT != LoTrinhXeKhachService.MaLoaiPhuongTienXeKhach)
                {
                    TempData["Loi"] = "Chức năng quản lý lộ trình chỉ áp dụng cho chuyến xe khách, không áp dụng cho máy bay hoặc tàu hỏa.";
                    return RedirectToAction("LoTrinhXeKhach");
                }
            }

            var dsChuyenXe = db.tblChuyenDis
                .AsNoTracking()
                .Include(c => c.tblHangVanChuyen)
                .Include(c => c.tblDiaDiem)
                .Include(c => c.tblDiaDiem1)
                .Where(c => c.MaLoaiPT == LoTrinhXeKhachService.MaLoaiPhuongTienXeKhach)
                .OrderBy(c => c.MaDiemDi)
                .ThenBy(c => c.MaDiemDen)
                .ThenBy(c => c.GioKhoiHanh)
                .ToList();

            var chuyenChon = (maChuyenDi.HasValue && maChuyenDi.Value > 0)
                ? dsChuyenXe.FirstOrDefault(c => c.MaChuyenDi == maChuyenDi.Value)
                : dsChuyenXe.FirstOrDefault();

            var dsDiemDung = db.tblDiemDungXeKhaches
                .AsNoTracking()
                .OrderByDescending(d => d.TrangThai)
                .ThenBy(d => d.TenDiemDung)
                .ToList();

            var soChuyenSuDung = db.tblLoTrinhXeKhaches
                .AsNoTracking()
                .GroupBy(l => l.MaDiemDung)
                .Select(g => new { MaDiemDung = g.Key, SoChuyen = g.Select(x => x.MaChuyenDi).Distinct().Count() })
                .ToDictionary(x => x.MaDiemDung, x => x.SoChuyen);

            var soDiemTheoChuyen = db.tblLoTrinhXeKhaches
                .AsNoTracking()
                .GroupBy(l => l.MaChuyenDi)
                .Select(g => new { MaChuyenDi = g.Key, SoDiem = g.Count() })
                .ToDictionary(x => x.MaChuyenDi, x => x.SoDiem);

            var vm = new AdminLoTrinhPageViewModel
            {
                DanhSachChuyenXeKhach = dsChuyenXe,
                ChuyenDangChon = chuyenChon,
                DanhSachDiemDung = dsDiemDung,
                SoChuyenSuDungDiemDung = soChuyenSuDung,
                SoDiemTheoChuyen = soDiemTheoChuyen,
                LoTrinhHienTai = chuyenChon != null
                    ? LoTrinhXeKhachService.LayLoTrinhHienThi(db, chuyenChon.MaChuyenDi, DateTime.Today.ToString("yyyy-MM-dd"), chiChuyenDangMo: false)
                    : null
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DiemDung_Create(string tenDiemDung, string diaChi, string viDo, string kinhDo, bool? trangThai, int? returnMaChuyenDi)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();

            var ketQua = LoTrinhXeKhachService.ThemDiemDung(db, new DiemDungInputModel
            {
                TenDiemDung = tenDiemDung,
                DiaChi = diaChi,
                ViDoRaw = viDo,
                KinhDoRaw = kinhDo,
                TrangThai = trangThai ?? true
            });

            TempData[ketQua.ThanhCong ? "ThongBao" : "Loi"] = ketQua.ThongBao;
            return RedirectToAction("LoTrinhXeKhach", new { maChuyenDi = returnMaChuyenDi });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DiemDung_Edit(int maDiemDung, string tenDiemDung, string diaChi, string viDo, string kinhDo, bool? trangThai, int? returnMaChuyenDi)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();

            var ketQua = LoTrinhXeKhachService.SuaDiemDung(db, new DiemDungInputModel
            {
                MaDiemDung = maDiemDung,
                TenDiemDung = tenDiemDung,
                DiaChi = diaChi,
                ViDoRaw = viDo,
                KinhDoRaw = kinhDo,
                TrangThai = trangThai ?? false
            });

            TempData[ketQua.ThanhCong ? "ThongBao" : "Loi"] = ketQua.ThongBao;
            return RedirectToAction("LoTrinhXeKhach", new { maChuyenDi = returnMaChuyenDi });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DiemDung_Delete(int id, int? returnMaChuyenDi)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();

            var ketQua = LoTrinhXeKhachService.XoaDiemDung(db, id);
            TempData[ketQua.ThanhCong ? "ThongBao" : "Loi"] = ketQua.ThongBao;
            return RedirectToAction("LoTrinhXeKhach", new { maChuyenDi = returnMaChuyenDi });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LoTrinh_Luu(
            int maChuyenDi,
            int[] maDiemDung,
            int[] thuTu,
            int[] phutTuLucKhoiHanh,
            int[] thoiGianDungPhut,
            string[] loaiDiem,
            string[] ghiChu)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();

            int len = maDiemDung != null ? maDiemDung.Length : 0;
            if (thuTu == null || phutTuLucKhoiHanh == null || thoiGianDungPhut == null || loaiDiem == null
                || thuTu.Length != len || phutTuLucKhoiHanh.Length != len || thoiGianDungPhut.Length != len || loaiDiem.Length != len)
            {
                TempData["Loi"] = "Dữ liệu bảng lộ trình gửi lên không đồng bộ, vui lòng thử lại.";
                return RedirectToAction("LoTrinhXeKhach", new { maChuyenDi = maChuyenDi > 0 ? (int?)maChuyenDi : null });
            }

            var items = new List<LoTrinhItemInputModel>(len);
            for (int i = 0; i < len; i++)
            {
                items.Add(new LoTrinhItemInputModel
                {
                    MaDiemDung = maDiemDung[i],
                    ThuTu = thuTu[i],
                    PhutTuLucKhoiHanh = phutTuLucKhoiHanh[i],
                    ThoiGianDungPhut = thoiGianDungPhut[i],
                    LoaiDiem = loaiDiem[i],
                    GhiChu = (ghiChu != null && i < ghiChu.Length) ? ghiChu[i] : null
                });
            }

            var ketQua = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, maChuyenDi, items);
            if (ketQua.ThanhCong)
            {
                TempData["ThongBao"] = ketQua.ThongBao;
                if (ketQua.DanhSachCanhBao != null && ketQua.DanhSachCanhBao.Count > 0)
                {
                    TempData["CanhBao"] = string.Join(" ", ketQua.DanhSachCanhBao);
                }
            }
            else
            {
                TempData["Loi"] = ketQua.ThongBao;
            }

            var chuyenCheck = db.tblChuyenDis.AsNoTracking().FirstOrDefault(c => c.MaChuyenDi == maChuyenDi);
            int? targetRedirect = (chuyenCheck != null && chuyenCheck.MaLoaiPT == LoTrinhXeKhachService.MaLoaiPhuongTienXeKhach)
                ? (int?)maChuyenDi
                : null;
            return RedirectToAction("LoTrinhXeKhach", new { maChuyenDi = targetRedirect });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LoTrinh_XoaTatCa(int maChuyenDi)
        {
            if (!KiemTraQuyenQuanTri()) return YeuCauQuanTri();

            var ketQua = LoTrinhXeKhachService.XoaTatCaLoTrinhChuyen(db, maChuyenDi);
            TempData[ketQua.ThanhCong ? "ThongBao" : "Loi"] = ketQua.ThongBao;

            var chuyenCheck = db.tblChuyenDis.AsNoTracking().FirstOrDefault(c => c.MaChuyenDi == maChuyenDi);
            int? targetRedirect = (chuyenCheck != null && chuyenCheck.MaLoaiPT == LoTrinhXeKhachService.MaLoaiPhuongTienXeKhach)
                ? (int?)maChuyenDi
                : null;
            return RedirectToAction("LoTrinhXeKhach", new { maChuyenDi = targetRedirect });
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
