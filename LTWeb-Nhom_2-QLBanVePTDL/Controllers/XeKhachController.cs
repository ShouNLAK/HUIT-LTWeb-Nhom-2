using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class XeKhachController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        public ActionResult Index(string from, string to, string date, string nhaXe, string gia, string gio, string loaiXe, string sort, string q)
        {
            var query = db.tblChuyenDis
                .Include(c => c.tblHangVanChuyen)
                .Include(c => c.tblDiaDiem)
                .Include(c => c.tblDiaDiem1)
                .Where(c => c.MaLoaiPT == 3 && c.TrangThai);

            string keyword = (q ?? "").Trim();
            if (keyword.Length > 100) keyword = keyword.Substring(0, 100);
            if (!string.IsNullOrEmpty(keyword))
            {
                query = query.Where(c =>
                    c.SoHieuChuyen.Contains(keyword) ||
                    c.TenChuyenDi.Contains(keyword) ||
                    c.PhuongTien.Contains(keyword) ||
                    c.LoaiChuyen.Contains(keyword) ||
                    (c.tblHangVanChuyen != null && c.tblHangVanChuyen.TenHang.Contains(keyword)));
            }

            if (!string.IsNullOrEmpty(from))
            {
                query = query.Where(c => c.MaDiemDi == from);
            }
            if (!string.IsNullOrEmpty(to))
            {
                query = query.Where(c => c.MaDiemDen == to);
            }
            if (!string.IsNullOrEmpty(nhaXe) && int.TryParse(nhaXe, out int hangId))
            {
                query = query.Where(c => c.MaHang == hangId);
            }
            if (!string.IsNullOrEmpty(gia))
            {
                switch (gia)
                {
                    case "1":
                        query = query.Where(c => c.GiaCoBan < 300000);
                        break;
                    case "2":
                        query = query.Where(c => c.GiaCoBan >= 300000 && c.GiaCoBan <= 450000);
                        break;
                    case "3":
                        query = query.Where(c => c.GiaCoBan > 450000);
                        break;
                }
            }

            // Lọc theo giờ khởi hành
            if (!string.IsNullOrEmpty(gio))
            {
                switch (gio)
                {
                    case "sang": // 00:00 - 11:59
                        query = query.Where(c => string.Compare(c.GioKhoiHanh, "12:00") < 0);
                        break;
                    case "chieu": // 12:00 - 17:59
                        query = query.Where(c => string.Compare(c.GioKhoiHanh, "12:00") >= 0 && string.Compare(c.GioKhoiHanh, "18:00") < 0);
                        break;
                    case "toi": // 18:00 - 23:59
                        query = query.Where(c => string.Compare(c.GioKhoiHanh, "18:00") >= 0);
                        break;
                }
            }

            if (sort == "price_asc")
            {
                query = query.OrderBy(c => c.GiaCoBan);
            }
            else if (sort == "price_desc")
            {
                query = query.OrderByDescending(c => c.GiaCoBan);
            }
            else
            {
                query = query.OrderBy(c => c.GioKhoiHanh);
            }

            var kqNgay = VnValidation.PhanTichNgayKhoiHanh(date, batBuoc: false);
            if (!kqNgay.HopLe)
            {
                ViewBag.CanhBaoNgay = kqNgay.ThongBaoLoi;
            }
            if (!string.IsNullOrEmpty(from) && !string.IsNullOrEmpty(to) && string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.CanhBaoTuyen = "Điểm đi và điểm đến không thể trùng nhau. Vui lòng chọn hai địa điểm khác nhau.";
            }
            ViewBag.From = from;
            ViewBag.To = to;
            ViewBag.Date = kqNgay.HopLe ? kqNgay.NgayChuanHoa : string.Empty;
            ViewBag.DateRaw = (date ?? string.Empty).Trim();
            ViewBag.DateInvalid = !kqNgay.HopLe;
            ViewBag.DateError = kqNgay.HopLe ? null : kqNgay.ThongBaoLoi;
            ViewBag.NhaXe = nhaXe;
            ViewBag.Gia = gia;
            ViewBag.Gio = gio;
            ViewBag.LoaiXe = loaiXe;
            ViewBag.Sort = sort;
            ViewBag.Q = keyword;

            ViewBag.DiaDiems = db.tblDiaDiems
                .Where(d => d.TenBenXe != null && d.TenBenXe != "")
                .OrderBy(d => d.TenDiaDiem)
                .ToList();
            ViewBag.NhaXes = db.tblHangVanChuyens.Where(h => h.MaLoaiPT == 3).ToList();

            var list = query.ToList();
            if (!string.IsNullOrEmpty(loaiXe))
            {
                switch (loaiXe)
                {
                    case "giuong40":
                        list = list.Where(c => SoDoCho.XacDinhMauXeKhach(c) == "SLEEPER_40").ToList();
                        break;
                    case "limo34":
                        list = list.Where(c => SoDoCho.XacDinhMauXeKhach(c) == "LIMO_34").ToList();
                        break;
                    case "cabin":
                        list = list.Where(c => {
                            var m = SoDoCho.XacDinhMauXeKhach(c);
                            return m == "CABIN_22" || m == "CABIN_24";
                        }).ToList();
                        break;
                    case "ghevip":
                        list = list.Where(c => {
                            var m = SoDoCho.XacDinhMauXeKhach(c);
                            return m == "LIMO_11" || m == "LIMO_20";
                        }).ToList();
                        break;
                }
            }
            SoDoCho.DongBoDanhSach(db, list);
            return View(list);
        }

        public ActionResult Details(int? id, string date = null)
        {
            if (!id.HasValue || id.Value <= 0)
            {
                return RedirectToAction("Index");
            }

            var chuyen = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == id.Value && c.MaLoaiPT == 3 && c.TrangThai);
            if (chuyen == null)
            {
                return RedirectToAction("Index");
            }

            var kqNgay = VnValidation.PhanTichNgayKhoiHanh(date, batBuoc: false);
            string ngayHopLe = kqNgay.HopLe ? kqNgay.NgayChuanHoa : string.Empty;
            ViewBag.Date = ngayHopLe;
            ViewBag.DateRaw = (date ?? string.Empty).Trim();
            ViewBag.DateInvalid = !kqNgay.HopLe;
            ViewBag.DateError = kqNgay.HopLe ? null : kqNgay.ThongBaoLoi;

            var lienQuan = db.tblChuyenDis
                .Where(c => c.MaLoaiPT == 3 && c.MaDiemDi == chuyen.MaDiemDi && c.MaDiemDen == chuyen.MaDiemDen && c.MaChuyenDi != id.Value && c.TrangThai)
                .Take(3).ToList();
            if (lienQuan.Count < 3)
            {
                var daChon = lienQuan.Select(x => x.MaChuyenDi).Concat(new[] { id.Value }).ToList();
                var cungDiemDi = db.tblChuyenDis
                    .Where(c => c.MaLoaiPT == 3 && c.MaDiemDi == chuyen.MaDiemDi && !daChon.Contains(c.MaChuyenDi) && c.TrangThai)
                    .OrderBy(c => c.GioKhoiHanh)
                    .Take(3 - lienQuan.Count).ToList();
                lienQuan.AddRange(cungDiemDi);
            }
            if (lienQuan.Count < 3)
            {
                var daChon = lienQuan.Select(x => x.MaChuyenDi).Concat(new[] { id.Value }).ToList();
                var cungLoai = db.tblChuyenDis
                    .Where(c => c.MaLoaiPT == 3 && !daChon.Contains(c.MaChuyenDi) && c.TrangThai)
                    .OrderBy(c => c.GioKhoiHanh)
                    .Take(3 - lienQuan.Count).ToList();
                lienQuan.AddRange(cungLoai);
            }
            SoDoCho.DongBoDanhSach(db, lienQuan.Concat(new[] { chuyen }));
            ViewBag.ChuyenLienQuan = lienQuan;
            ViewBag.LoTrinh = LoTrinhXeKhachService.LayLoTrinhHienThi(db, chuyen.MaChuyenDi, kqNgay.HopLe ? ngayHopLe : date);

            return View(chuyen);
        }

        [HttpGet]
        public JsonResult LoTrinh(int id, string date = null)
        {
            var vm = LoTrinhXeKhachService.LayLoTrinhHienThi(db, id, date);
            return Json(vm, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult SoSanh(string ids, string date)
        {
            ViewBag.IdsRaw = (ids ?? string.Empty).Trim();
            ViewBag.DateRaw = (date ?? string.Empty).Trim();
            var vm = SoSanhXeKhachService.LayDuLieuSoSanh(db, ids, date);
            return View(vm);
        }

        [HttpGet]
        public JsonResult DuLieuSoSanh(string ids, string date)
        {
            var vm = SoSanhXeKhachService.LayDuLieuSoSanh(db, ids, date);
            if (!vm.HopLe)
            {
                return Json(new
                {
                    success = false,
                    maLoi = vm.MaLoi,
                    message = vm.ThongBaoLoi,
                    ngayDaChon = vm.NgayDaChon
                }, JsonRequestBehavior.AllowGet);
            }

            var data = vm.DanhSachChuyen.Select(x => new
            {
                maChuyenDi = x.MaChuyenDi,
                maChuyen = x.MaChuyen,
                soHieuChuyen = x.SoHieuChuyen,
                tenChuyenDi = x.TenChuyenDi,
                tenHang = x.TenHang,
                logoHang = string.IsNullOrWhiteSpace(x.LogoHang) ? "" : Url.Content("~/" + x.LogoHang.TrimStart('~', '/')),
                maDiemDi = x.MaDiemDi,
                tenDiemDi = x.TenDiemDi,
                tenBenXeDi = x.TenBenXeDi,
                maDiemDen = x.MaDiemDen,
                tenDiemDen = x.TenDiemDen,
                tenBenXeDen = x.TenBenXeDen,
                gioKhoiHanh = x.GioKhoiHanh,
                gioDen = x.GioDen,
                thoiGianDiChuyen = x.ThoiGianDiChuyen,
                thoiGianPhut = x.ThoiGianPhut,
                giaCoBan = x.GiaCoBan,
                mauXe = x.MauXe,
                loaiXe = x.LoaiXe,
                phuongTien = x.PhuongTien,
                loaiChuyen = x.LoaiChuyen,
                soTang = x.SoTang,
                moTaSoTang = x.MoTaSoTang,
                tongSoCho = x.TongSoCho,
                soChoTrong = x.SoChoTrong,
                hetCho = x.HetCho,
                tienNghi = x.TienNghi,
                danhSachTienNghi = x.DanhSachTienNghi,
                laGiaThapNhat = x.LaGiaThapNhat,
                dongHangGiaThapNhat = x.DongHangGiaThapNhat,
                laThoiGianNganNhat = x.LaThoiGianNganNhat,
                dongHangThoiGianNganNhat = x.DongHangThoiGianNganNhat,
                laNhieuChoTrongNhat = x.LaNhieuChoTrongNhat,
                dongHangNhieuChoTrongNhat = x.DongHangNhieuChoTrongNhat,
                urlChiTiet = Url.Action("Details", "XeKhach", new { id = x.MaChuyenDi, date = vm.NgayDaChon })
            }).ToList();

            return Json(new
            {
                success = true,
                ngayDaChon = vm.NgayDaChon,
                ngayDaChonHienThi = vm.NgayDaChonHienThi,
                maDiemDi = vm.MaDiemDi,
                tenDiemDi = vm.TenDiemDi,
                maDiemDen = vm.MaDiemDen,
                tenDiemDen = vm.TenDiemDen,
                coDuLieuTienNghi = vm.CoDuLieuTienNghi,
                danhSachChuyen = data
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult GoiY(
            NhuCauHanhKhachViewModel nhuCau,
            string from = null,
            string to = null,
            string date = null,
            string nhaXe = null,
            string gio = null,
            string loaiXe = null)
        {
            var modelNhuCau = nhuCau ?? new NhuCauHanhKhachViewModel();

            if (string.IsNullOrWhiteSpace(modelNhuCau.MaDiemDi) && !string.IsNullOrWhiteSpace(from))
            {
                modelNhuCau.MaDiemDi = from;
            }
            if (string.IsNullOrWhiteSpace(modelNhuCau.MaDiemDen) && !string.IsNullOrWhiteSpace(to))
            {
                modelNhuCau.MaDiemDen = to;
            }
            if (string.IsNullOrWhiteSpace(modelNhuCau.NgayKhoiHanh) && !string.IsNullOrWhiteSpace(date))
            {
                modelNhuCau.NgayKhoiHanh = date;
            }
            if (!modelNhuCau.MaHangUuTien.HasValue && int.TryParse(nhaXe, out int hangId) && hangId > 0)
            {
                modelNhuCau.MaHangUuTien = hangId;
            }
            if (string.IsNullOrWhiteSpace(modelNhuCau.KhungGio) && !string.IsNullOrWhiteSpace(gio))
            {
                modelNhuCau.KhungGio = gio;
            }
            if (string.IsNullOrWhiteSpace(modelNhuCau.LoaiXeMongMuon) && !string.IsNullOrWhiteSpace(loaiXe))
            {
                modelNhuCau.LoaiXeMongMuon = loaiXe;
            }
            if (modelNhuCau.SoHanhKhach <= 0)
            {
                modelNhuCau.SoHanhKhach = 1;
            }

            ViewBag.DiaDiems = db.tblDiaDiems
                .Where(d => d.TenBenXe != null && d.TenBenXe != "")
                .OrderBy(d => d.TenDiaDiem)
                .ToList();
            ViewBag.NhaXes = db.tblHangVanChuyens
                .Where(h => h.MaLoaiPT == 3)
                .OrderBy(h => h.TenHang)
                .ToList();
            ViewBag.BangTrongSo = GoiYChuyenXeService.LayTatCaBoTrongSo();

            var ketQua = GoiYChuyenXeService.GoiYChuyenXe(db, modelNhuCau);
            return View(ketQua);
        }

        [HttpGet]
        public JsonResult DuLieuGoiY(NhuCauHanhKhachViewModel nhuCau, string date = null)
        {
            var modelNhuCau = nhuCau ?? new NhuCauHanhKhachViewModel();
            if (string.IsNullOrWhiteSpace(modelNhuCau.NgayKhoiHanh) && !string.IsNullOrWhiteSpace(date))
            {
                modelNhuCau.NgayKhoiHanh = date;
            }
            if (modelNhuCau.SoHanhKhach <= 0)
            {
                modelNhuCau.SoHanhKhach = 1;
            }

            var ketQua = GoiYChuyenXeService.GoiYChuyenXe(db, modelNhuCau);
            if (!ketQua.HopLe)
            {
                return Json(new
                {
                    success = false,
                    maLoi = ketQua.MaLoi,
                    message = ketQua.ThongBaoLoi
                }, JsonRequestBehavior.AllowGet);
            }

            var items = ketQua.DanhSachGoiY.Select(x => new
            {
                hang = x.Hang,
                maChuyenDi = x.MaChuyenDi,
                maChuyen = x.MaChuyen,
                soHieuChuyen = x.SoHieuChuyen,
                tenChuyenDi = x.TenChuyenDi,
                maHang = x.MaHang,
                tenHang = x.TenHang,
                logoHang = string.IsNullOrWhiteSpace(x.LogoHang) ? "" : Url.Content("~/" + x.LogoHang.TrimStart('~', '/')),
                maDiemDi = x.MaDiemDi,
                tenDiemDi = x.TenDiemDi,
                maDiemDen = x.MaDiemDen,
                tenDiemDen = x.TenDiemDen,
                gioKhoiHanh = x.GioKhoiHanh,
                gioDen = x.GioDen,
                thoiGianDiChuyen = x.ThoiGianDiChuyen,
                thoiGianPhut = x.ThoiGianPhut,
                giaCoBan = x.GiaCoBan,
                mauXe = x.MauXe,
                nhomLoaiXe = x.NhomLoaiXe,
                loaiXe = x.LoaiXe,
                phuongTien = x.PhuongTien,
                loaiChuyen = x.LoaiChuyen,
                soTang = x.SoTang,
                tongSoCho = x.TongSoCho,
                soChoTrong = x.SoChoTrong,
                coLoTrinh = x.CoLoTrinh,
                soDiemLoTrinh = x.SoDiemLoTrinh,
                khopKhungGio = x.KhopKhungGio,
                khopNhaXeUuTien = x.KhopNhaXeUuTien,
                khopLoaiXe = x.KhopLoaiXe,
                vuotNganSachMem = x.VuotNganSachMem,
                diemTong = x.DiemTong,
                chiTietDiem = x.ChiTietDiem,
                lyDoDeXuat = x.LyDoDeXuat,
                canhBaoDuLieu = x.CanhBaoDuLieu,
                urlChiTiet = Url.Action("Details", "XeKhach", new { id = x.MaChuyenDi, date = ketQua.NgayDaChon }),
                urlLoTrinh = Url.Action("Details", "XeKhach", new { id = x.MaChuyenDi, date = ketQua.NgayDaChon }) + "#busItinerarySection"
            }).ToList();

            return Json(new
            {
                success = true,
                ngayDaChon = ketQua.NgayDaChon,
                ngayDaChonHienThi = ketQua.NgayDaChonHienThi,
                tongChuyenCungTuyen = ketQua.TongChuyenCungTuyen,
                tongUngVienDatDieuKien = ketQua.TongUngVienDatDieuKien,
                boTrongSoApDung = ketQua.BoTrongSoApDung,
                ghiChuMinhBach = ketQua.GhiChuMinhBach,
                danhSachGoiY = items,
                goiYDieuChinh = ketQua.GoiYDieuChinh
            }, JsonRequestBehavior.AllowGet);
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
