using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public static class SoSanhXeKhachService
    {
        public const int SoChuyenToiThieu = 2;
        public const int SoChuyenToiDa = 3;
        public const int MaLoaiPhuongTienXeKhach = 3;

        private static readonly Regex RegexGioPhut = new Regex(
            @"(?:(?<h>\d+)\s*(?:h|giờ|gio)(?:\s*(?<m1>\d+)\s*(?:p|phút|phut|m)?)?|(?<m2>\d+)\s*(?:p|phút|phut|m))",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex RegexHaiCham = new Regex(
            @"^\s*(?<h>\d{1,2})\s*:\s*(?<m>\d{1,2})\s*$",
            RegexOptions.Compiled);

        public static bool TryPhanTichDanhSachId(
            string idsRaw,
            out List<int> ids,
            out string maLoi,
            out string thongBaoLoi)
        {
            ids = new List<int>();
            if (string.IsNullOrWhiteSpace(idsRaw))
            {
                maLoi = "CHUA_CHON";
                thongBaoLoi = "Vui lòng chọn từ 2 đến 3 chuyến xe khách để so sánh.";
                return false;
            }

            string[] tokens = idsRaw.Split(new[] { ',', ';', '|' }, StringSplitOptions.None);
            var parsed = new List<int>(tokens.Length);
            foreach (string raw in tokens)
            {
                string trimmed = (raw ?? string.Empty).Trim();
                int id;
                if (string.IsNullOrEmpty(trimmed)
                    || !int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out id)
                    || id <= 0)
                {
                    maLoi = "ID_KHONG_HOP_LE";
                    thongBaoLoi = "Danh sách mã chuyến xe không hợp lệ.";
                    return false;
                }
                parsed.Add(id);
            }

            return KiemTraDanhSachId(parsed, out ids, out maLoi, out thongBaoLoi);
        }

        public static bool TryPhanTichDanhSachId(
            IEnumerable<int> idsInput,
            out List<int> ids,
            out string maLoi,
            out string thongBaoLoi)
        {
            ids = new List<int>();
            if (idsInput == null)
            {
                maLoi = "CHUA_CHON";
                thongBaoLoi = "Vui lòng chọn từ 2 đến 3 chuyến xe khách để so sánh.";
                return false;
            }

            List<int> parsed = idsInput.ToList();
            if (parsed.Count == 0)
            {
                maLoi = "CHUA_CHON";
                thongBaoLoi = "Vui lòng chọn từ 2 đến 3 chuyến xe khách để so sánh.";
                return false;
            }

            if (parsed.Any(id => id <= 0))
            {
                maLoi = "ID_KHONG_HOP_LE";
                thongBaoLoi = "Danh sách mã chuyến xe không hợp lệ.";
                return false;
            }

            return KiemTraDanhSachId(parsed, out ids, out maLoi, out thongBaoLoi);
        }

        private static bool KiemTraDanhSachId(
            List<int> parsed,
            out List<int> ids,
            out string maLoi,
            out string thongBaoLoi)
        {
            ids = new List<int>();

            if (parsed.Distinct().Count() != parsed.Count)
            {
                maLoi = "TRUNG_LAP";
                thongBaoLoi = "Không thể so sánh trùng cùng một chuyến xe. Vui lòng chọn các chuyến khác nhau.";
                return false;
            }

            if (parsed.Count < SoChuyenToiThieu)
            {
                maLoi = "QUA_IT";
                thongBaoLoi = "Vui lòng chọn ít nhất 2 chuyến xe khách để so sánh.";
                return false;
            }

            if (parsed.Count > SoChuyenToiDa)
            {
                maLoi = "QUA_NHIEU";
                thongBaoLoi = "Chỉ được so sánh tối đa 3 chuyến xe khách cùng lúc.";
                return false;
            }

            ids = parsed;
            maLoi = null;
            thongBaoLoi = null;
            return true;
        }

        public static int? PhanTichThoiGianPhut(string thoiGianDiChuyen, string gioKhoiHanh, string gioDen)
        {
            if (!string.IsNullOrWhiteSpace(thoiGianDiChuyen))
            {
                string raw = thoiGianDiChuyen.Trim();
                Match mColon = RegexHaiCham.Match(raw);
                if (mColon.Success)
                {
                    int hColon;
                    int pColon;
                    if (int.TryParse(mColon.Groups["h"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out hColon)
                        && int.TryParse(mColon.Groups["m"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out pColon)
                        && pColon < 60)
                    {
                        int totalColon = hColon * 60 + pColon;
                        if (totalColon > 0)
                        {
                            return totalColon;
                        }
                    }
                }

                // Tách riêng phần giờ và phút để tránh khớp nhầm chuỗi rỗng ở đầu
                Match m = RegexGioPhut.Match(raw);
                if (m.Success)
                {
                    int gio = 0;
                    int phut = 0;
                    if (m.Groups["h"].Success)
                    {
                        int.TryParse(m.Groups["h"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out gio);
                    }
                    if (m.Groups["m1"].Success)
                    {
                        int.TryParse(m.Groups["m1"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out phut);
                    }
                    else if (m.Groups["m2"].Success)
                    {
                        int.TryParse(m.Groups["m2"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out phut);
                    }
                    int total = gio * 60 + phut;
                    if (total > 0)
                    {
                        return total;
                    }
                }
            }

            TimeSpan start;
            TimeSpan end;
            if (TryParseGio(gioKhoiHanh, out start) && TryParseGio(gioDen, out end))
            {
                int diff = (int)Math.Round((end - start).TotalMinutes);
                if (diff <= 0)
                {
                    diff += 24 * 60;
                }
                if (diff > 0)
                {
                    return diff;
                }
            }

            return null;
        }

        private static bool TryParseGio(string raw, out TimeSpan result)
        {
            result = TimeSpan.Zero;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }
            string cleaned = raw.Trim();
            string[] formats = { @"h\:mm", @"hh\:mm" };
            return TimeSpan.TryParseExact(cleaned, formats, CultureInfo.InvariantCulture, out result);
        }

        public static string LayTenLoaiXe(string mauXe)
        {
            switch (mauXe)
            {
                case "LIMO_11":
                    return "Ghế VIP Limousine 11 chỗ";
                case "LIMO_20":
                    return "Ghế VIP Limousine 20 chỗ";
                case "CABIN_22":
                    return "Cabin VIP 22 phòng";
                case "CABIN_24":
                    return "Cabin Đôi 24 phòng";
                case "LIMO_34":
                    return "Limousine 34 giường";
                default:
                    return "Giường nằm 40 chỗ";
            }
        }

        public static int LaySoTang(string mauXe)
        {
            return (mauXe == "LIMO_11" || mauXe == "LIMO_20") ? 1 : 2;
        }

        public static List<string> TachTienNghi(string tienNghi)
        {
            if (string.IsNullOrWhiteSpace(tienNghi))
            {
                return new List<string>();
            }

            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] parts = tienNghi.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                string item = part.Trim();
                if (!string.IsNullOrEmpty(item) && seen.Add(item))
                {
                    result.Add(item);
                }
            }
            return result;
        }

        public static void TinhNoiBat(List<ChuyenXeKhachSoSanhItem> items)
        {
            if (items == null || items.Count < SoChuyenToiThieu)
            {
                return;
            }

            foreach (var item in items)
            {
                item.LaGiaThapNhat = false;
                item.DongHangGiaThapNhat = false;
                item.LaThoiGianNganNhat = false;
                item.DongHangThoiGianNganNhat = false;
                item.LaNhieuChoTrongNhat = false;
                item.DongHangNhieuChoTrongNhat = false;
            }

            // 1. Giá thấp nhất
            decimal minGia = items.Min(x => x.GiaCoBan);
            int countMinGia = items.Count(x => x.GiaCoBan == minGia);
            foreach (var item in items)
            {
                if (item.GiaCoBan == minGia)
                {
                    item.LaGiaThapNhat = true;
                    item.DongHangGiaThapNhat = countMinGia > 1;
                }
            }

            // 2. Thời gian di chuyển ngắn nhất (chỉ tính khi toàn bộ chuyến có dữ liệu thời gian hợp lệ)
            if (items.All(x => x.ThoiGianPhut.HasValue && x.ThoiGianPhut.Value > 0))
            {
                int minPhut = items.Min(x => x.ThoiGianPhut.Value);
                int countMinPhut = items.Count(x => x.ThoiGianPhut.Value == minPhut);
                foreach (var item in items)
                {
                    if (item.ThoiGianPhut.Value == minPhut)
                    {
                        item.LaThoiGianNganNhat = true;
                        item.DongHangThoiGianNganNhat = countMinPhut > 1;
                    }
                }
            }

            // 3. Nhiều chỗ trống nhất (chỉ đánh dấu khi có ít nhất 1 chuyến còn chỗ > 0)
            int maxCho = items.Max(x => x.SoChoTrong);
            if (maxCho > 0)
            {
                int countMaxCho = items.Count(x => x.SoChoTrong == maxCho);
                foreach (var item in items)
                {
                    if (item.SoChoTrong == maxCho)
                    {
                        item.LaNhieuChoTrongNhat = true;
                        item.DongHangNhieuChoTrongNhat = countMaxCho > 1;
                    }
                }
            }
        }

        public static SoSanhXeKhachViewModel LayDuLieuSoSanh(
            QLBanVePTDLEntities db,
            string idsRaw,
            string dateRaw,
            bool xuLyDonHetHan = true)
        {
            var kqNgay = VnValidation.PhanTichNgayKhoiHanh(dateRaw, batBuoc: false);
            if (!kqNgay.HopLe)
            {
                return TaoViewModelLoi(kqNgay.MaLoi, kqNgay.ThongBaoLoi, string.Empty, false);
            }

            List<int> ids;
            string maLoi;
            string thongBaoLoi;
            if (!TryPhanTichDanhSachId(idsRaw, out ids, out maLoi, out thongBaoLoi))
            {
                return TaoViewModelLoi(maLoi, thongBaoLoi, kqNgay.NgayChuanHoa, false);
            }

            return LayDuLieuSoSanhNoiBo(db, ids, kqNgay.NgayChuanHoa, false, xuLyDonHetHan);
        }

        public static SoSanhXeKhachViewModel LayDuLieuSoSanh(
            QLBanVePTDLEntities db,
            IEnumerable<int> idsInput,
            string dateRaw,
            bool xuLyDonHetHan = true)
        {
            var kqNgay = VnValidation.PhanTichNgayKhoiHanh(dateRaw, batBuoc: false);
            if (!kqNgay.HopLe)
            {
                return TaoViewModelLoi(kqNgay.MaLoi, kqNgay.ThongBaoLoi, string.Empty, false);
            }

            List<int> ids;
            string maLoi;
            string thongBaoLoi;
            if (!TryPhanTichDanhSachId(idsInput, out ids, out maLoi, out thongBaoLoi))
            {
                return TaoViewModelLoi(maLoi, thongBaoLoi, kqNgay.NgayChuanHoa, false);
            }

            return LayDuLieuSoSanhNoiBo(db, ids, kqNgay.NgayChuanHoa, false, xuLyDonHetHan);
        }

        private static SoSanhXeKhachViewModel LayDuLieuSoSanhNoiBo(
            QLBanVePTDLEntities db,
            List<int> ids,
            string ngayHopLe,
            bool ngayDuocChuanHoa,
            bool xuLyDonHetHan)
        {
            if (db == null)
            {
                throw new ArgumentNullException(nameof(db));
            }

            if (xuLyDonHetHan)
            {
                DonHangService.XuLyDonHetHan(db);
            }

            // Truy vấn 1: nạp đủ hãng vận chuyển và địa điểm đi/đến để tránh N+1
            List<tblChuyenDi> chuyenList = db.tblChuyenDis
                .AsNoTracking()
                .Include(c => c.tblHangVanChuyen)
                .Include(c => c.tblDiaDiem)
                .Include(c => c.tblDiaDiem1)
                .Where(c => ids.Contains(c.MaChuyenDi)
                    && c.MaLoaiPT == MaLoaiPhuongTienXeKhach
                    && c.TrangThai)
                .ToList();

            if (chuyenList.Count != ids.Count)
            {
                return TaoViewModelLoi(
                    "KHONG_TON_TAI_HOAC_NGUNG",
                    "Một hoặc nhiều chuyến xe không tồn tại, đã ngừng hoạt động hoặc không thuộc loại xe khách.",
                    ngayHopLe,
                    ngayDuocChuanHoa);
            }

            Dictionary<int, tblChuyenDi> theoId = chuyenList.ToDictionary(c => c.MaChuyenDi);
            var orderedList = new List<tblChuyenDi>(ids.Count);
            foreach (int id in ids)
            {
                tblChuyenDi found;
                if (!theoId.TryGetValue(id, out found))
                {
                    return TaoViewModelLoi(
                        "KHONG_TON_TAI_HOAC_NGUNG",
                        "Một hoặc nhiều chuyến xe không tồn tại, đã ngừng hoạt động hoặc không thuộc loại xe khách.",
                        ngayHopLe,
                        ngayDuocChuanHoa);
                }
                orderedList.Add(found);
            }

            string diemDiDau = (orderedList[0].MaDiemDi ?? string.Empty).Trim();
            string diemDenDau = (orderedList[0].MaDiemDen ?? string.Empty).Trim();
            bool cungTuyen = orderedList.All(c =>
                string.Equals((c.MaDiemDi ?? string.Empty).Trim(), diemDiDau, StringComparison.OrdinalIgnoreCase)
                && string.Equals((c.MaDiemDen ?? string.Empty).Trim(), diemDenDau, StringComparison.OrdinalIgnoreCase));

            if (!cungTuyen)
            {
                return TaoViewModelLoi(
                    "KHAC_TUYEN",
                    "Chỉ có thể so sánh các chuyến xe cùng điểm đi và điểm đến.",
                    ngayHopLe,
                    ngayDuocChuanHoa);
            }

            // Truy vấn 2: gom toàn bộ ghế đã đặt theo danh sách mã chuyến trong 1 câu truy vấn
            Dictionary<int, List<string>> gheDaDatTheoChuyen = db.tblGhes
                .AsNoTracking()
                .Where(g => ids.Contains(g.MaChuyenDi) && g.DaDat)
                .Select(g => new { g.MaChuyenDi, g.SoGhe })
                .ToList()
                .GroupBy(g => g.MaChuyenDi)
                .ToDictionary(gr => gr.Key, gr => gr.Select(x => x.SoGhe).ToList());

            var items = new List<ChuyenXeKhachSoSanhItem>(orderedList.Count);
            foreach (tblChuyenDi c in orderedList)
            {
                List<string> daDat;
                if (!gheDaDatTheoChuyen.TryGetValue(c.MaChuyenDi, out daDat))
                {
                    daDat = new List<string>();
                }

                string mauXe = SoDoCho.XacDinhMauXeKhach(c);
                int tongSoCho = SoDoCho.TongSoChoTheoSoDo(c);
                int soChoTrong = SoDoCho.TinhSoChoTrongThucTe(c, daDat);
                int soTang = LaySoTang(mauXe);

                string tenHang = c.tblHangVanChuyen != null && !string.IsNullOrWhiteSpace(c.tblHangVanChuyen.TenHang)
                    ? c.tblHangVanChuyen.TenHang
                    : c.TenChuyenDi;

                string logoHang = c.tblHangVanChuyen != null && !string.IsNullOrWhiteSpace(c.tblHangVanChuyen.Logo)
                    ? c.tblHangVanChuyen.Logo
                    : (!string.IsNullOrWhiteSpace(c.HinhAnh) ? c.HinhAnh : "Content/img/Phuong-Trang.png");

                // Lưu ý EDMX: tblDiaDiem1 là FK_tblChuyenDi_DiemDi (Điểm đi), tblDiaDiem là FK_tblChuyenDi_DiemDen (Điểm đến)
                string tenDiemDi = c.tblDiaDiem1 != null && !string.IsNullOrWhiteSpace(c.tblDiaDiem1.TenDiaDiem)
                    ? c.tblDiaDiem1.TenDiaDiem
                    : c.MaDiemDi;
                string tenBenXeDi = c.tblDiaDiem1 != null ? c.tblDiaDiem1.TenBenXe : null;

                string tenDiemDen = c.tblDiaDiem != null && !string.IsNullOrWhiteSpace(c.tblDiaDiem.TenDiaDiem)
                    ? c.tblDiaDiem.TenDiaDiem
                    : c.MaDiemDen;
                string tenBenXeDen = c.tblDiaDiem != null ? c.tblDiaDiem.TenBenXe : null;

                string tienNghi = (c.TienNghi ?? string.Empty).Trim();
                List<string> dsTienNghi = TachTienNghi(tienNghi);

                items.Add(new ChuyenXeKhachSoSanhItem
                {
                    MaChuyenDi = c.MaChuyenDi,
                    MaChuyen = c.MaChuyen,
                    SoHieuChuyen = c.SoHieuChuyen,
                    TenChuyenDi = c.TenChuyenDi,
                    TenHang = tenHang,
                    LogoHang = logoHang,
                    MaDiemDi = c.MaDiemDi,
                    TenDiemDi = tenDiemDi,
                    TenBenXeDi = tenBenXeDi,
                    MaDiemDen = c.MaDiemDen,
                    TenDiemDen = tenDiemDen,
                    TenBenXeDen = tenBenXeDen,
                    GioKhoiHanh = c.GioKhoiHanh,
                    GioDen = c.GioDen,
                    ThoiGianDiChuyen = c.ThoiGianDiChuyen,
                    ThoiGianPhut = PhanTichThoiGianPhut(c.ThoiGianDiChuyen, c.GioKhoiHanh, c.GioDen),
                    GiaCoBan = c.GiaCoBan,
                    MauXe = mauXe,
                    LoaiXe = LayTenLoaiXe(mauXe),
                    PhuongTien = c.PhuongTien,
                    LoaiChuyen = c.LoaiChuyen,
                    SoTang = soTang,
                    MoTaSoTang = soTang == 1 ? "1 tầng" : "2 tầng",
                    TongSoCho = tongSoCho,
                    SoChoTrong = soChoTrong,
                    HetCho = soChoTrong <= 0,
                    TienNghi = tienNghi,
                    DanhSachTienNghi = dsTienNghi
                });
            }

            TinhNoiBat(items);

            return new SoSanhXeKhachViewModel
            {
                HopLe = true,
                NgayDaChon = ngayHopLe,
                NgayDaChonHienThi = DinhDangNgayHienThi(ngayHopLe),
                NgayDuocChuanHoa = ngayDuocChuanHoa,
                MaDiemDi = items[0].MaDiemDi,
                TenDiemDi = items[0].TenDiemDi,
                MaDiemDen = items[0].MaDiemDen,
                TenDiemDen = items[0].TenDiemDen,
                CoDuLieuTienNghi = items.Any(i => i.DanhSachTienNghi.Count > 0),
                DanhSachChuyen = items
            };
        }

        private static SoSanhXeKhachViewModel TaoViewModelLoi(
            string maLoi,
            string thongBaoLoi,
            string ngayHopLe,
            bool ngayDuocChuanHoa)
        {
            string ngayAnToan = ngayHopLe ?? string.Empty;
            return new SoSanhXeKhachViewModel
            {
                HopLe = false,
                MaLoi = maLoi,
                ThongBaoLoi = thongBaoLoi,
                NgayDaChon = ngayAnToan,
                NgayDaChonHienThi = string.IsNullOrWhiteSpace(ngayAnToan) ? string.Empty : DinhDangNgayHienThi(ngayAnToan),
                NgayDuocChuanHoa = ngayDuocChuanHoa
            };
        }

        private static string DinhDangNgayHienThi(string yyyyMmDd)
        {
            DateTime parsed;
            if (DateTime.TryParseExact(yyyyMmDd, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return parsed.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }
            return yyyyMmDd;
        }
    }
}
