using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public enum KetQuaDuyetHoan
    {
        DaHoan,
        LoiCong,
        DangXuLy,
        KhongHopLe
    }

    public class HoanTienService
    {
        public const string ChoDuyet = "CHO_DUYET";
        public const string DaHoan = "DA_HOAN";
        public const string TrangThaiTuChoi = "TU_CHOI";
        public const string LoiCong = "LOI_CONG";

        public static readonly string[] CacLyDo = new[]
        {
            "Thay đổi kế hoạch",
            "Đặt nhầm chuyến hoặc ngày",
            "Chuyến bị thay đổi giờ",
            "Lý do khác"
        };

        private readonly QLBanVePTDLEntities _db;
        private readonly IVnpayApi _api;
        private readonly string _ip;

        public HoanTienService(QLBanVePTDLEntities db, IVnpayApi api, string ip)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _api = api;
            _ip = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
        }

        public static string LyDoKhongDuDieuKien(tblHoaDon hd, bool laChuDon, DateTime now)
        {
            if (hd == null || !laChuDon)
            {
                return "Chỉ tài khoản đã đặt đơn mới gửi được yêu cầu hoàn tiền.";
            }

            if (hd.MaTinhTrang != TinhTrangDon.DaThanhToan)
            {
                return "Chỉ đơn đã thanh toán mới yêu cầu hoàn tiền được.";
            }

            if (hd.tblYeuCauHoanTiens != null && hd.tblYeuCauHoanTiens.Any())
            {
                return "Đơn đã gửi yêu cầu hoàn một lần.";
            }

            if (hd.tblChiTietHoaDons == null
                || hd.tblChiTietHoaDons.Count == 0
                || hd.tblChiTietHoaDons.Any(ct => !ct.NgayKhoiHanh.HasValue || string.IsNullOrWhiteSpace(ct.MaVe) || !ct.MaChuyenDi.HasValue))
            {
                return "Đơn đặt trước khi có vé điện tử, vui lòng liên hệ tổng đài để hoàn tiền.";
            }

            if (hd.tblGiaoDichThanhToans == null
                || !hd.tblGiaoDichThanhToans.Any(g => g.LoaiGD == "PAY" && g.TrangThai == "THANH_CONG"))
            {
                return "Đơn không có giao dịch VNPAY thành công nên không hoàn qua hệ thống được.";
            }

            if (hd.tblChiTietHoaDons.Any(ct => ct.ThoiDiemCheckIn.HasValue))
            {
                return "Đã có vé check-in nên đơn không hoàn tiền được.";
            }

            if (hd.tblChiTietHoaDons.Min(ct => ct.NgayKhoiHanh.Value) <= now)
            {
                return "Đã qua giờ khởi hành nên không thể yêu cầu hoàn tiền.";
            }

            return null;
        }

        public List<DongTinhHoan> TinhBangHoan(tblHoaDon hd, DateTime now)
        {
            if (hd == null)
            {
                throw new ArgumentNullException(nameof(hd));
            }

            List<tblChiTietHoaDon> chiTiets = (hd.tblChiTietHoaDons ?? Enumerable.Empty<tblChiTietHoaDon>())
                .OrderBy(c => c.MaCTHD)
                .ToList();

            List<int> maChuyenCanTra = chiTiets
                .Where(c => c.tblChuyenDi == null && c.MaChuyenDi.HasValue)
                .Select(c => c.MaChuyenDi.Value)
                .Distinct()
                .ToList();

            Dictionary<int, int> loaiPtTheoChuyen = maChuyenCanTra.Count > 0
                ? _db.tblChuyenDis
                    .AsNoTracking()
                    .Where(c => maChuyenCanTra.Contains(c.MaChuyenDi))
                    .ToDictionary(c => c.MaChuyenDi, c => c.MaLoaiPT)
                : new Dictionary<int, int>();

            var ves = new List<VeTinhHoan>(chiTiets.Count);
            foreach (tblChiTietHoaDon ct in chiTiets)
            {
                int maLoaiPT = 0;
                if (ct.tblChuyenDi != null)
                {
                    maLoaiPT = ct.tblChuyenDi.MaLoaiPT;
                }
                else if (ct.MaChuyenDi.HasValue)
                {
                    loaiPtTheoChuyen.TryGetValue(ct.MaChuyenDi.Value, out maLoaiPT);
                }

                ves.Add(new VeTinhHoan
                {
                    MaCTHD = ct.MaCTHD,
                    MaLoaiPT = maLoaiPT,
                    NgayKhoiHanh = ct.NgayKhoiHanh ?? DateTime.MinValue,
                    GiaVe = ct.ThanhTien
                });
            }

            List<tblChinhSachHoan> chinhSach = _db.tblChinhSachHoans.AsNoTracking().ToList();
            return DonHangService.TinhTienHoan(ves, hd.TamTinh, hd.GiamGia, hd.TongTien, chinhSach, now);
        }

        public tblYeuCauHoanTien GuiYeuCau(int maHD, tblNguoiDung nguoiGui, string lyDo, DateTime now)
        {
            string lyDoChuan = (lyDo ?? string.Empty).Trim();
            if (!CacLyDo.Contains(lyDoChuan, StringComparer.Ordinal))
            {
                throw new InvalidOperationException("Vui lòng chọn lý do hoàn tiền hợp lệ.");
            }

            using (DbContextTransaction tx = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                int? maTinhTrang = _db.Database.SqlQuery<int?>(
                    "SELECT MaTinhTrang FROM tblHoaDon WITH (UPDLOCK, ROWLOCK) WHERE MaHD = @p0",
                    maHD).FirstOrDefault();

                tblHoaDon hd = maTinhTrang.HasValue
                    ? _db.tblHoaDons
                        .AsNoTracking()
                        .Include(h => h.tblChiTietHoaDons.Select(c => c.tblChuyenDi))
                        .Include(h => h.tblGiaoDichThanhToans)
                        .Include(h => h.tblYeuCauHoanTiens)
                        .FirstOrDefault(h => h.MaHD == maHD)
                    : null;

                bool laChuDon = DonHangService.LaChuDon(_db, hd, nguoiGui);
                string lyDoChan = LyDoKhongDuDieuKien(hd, laChuDon, now);
                if (lyDoChan != null)
                {
                    throw new InvalidOperationException(lyDoChan);
                }

                List<DongTinhHoan> bang = TinhBangHoan(hd, now);
                var yeuCau = new tblYeuCauHoanTien
                {
                    MaHD = maHD,
                    SoTienHoan = bang.Sum(d => d.SoHoan),
                    ChiTietTinh = JsonConvert.SerializeObject(bang),
                    LyDo = lyDoChuan,
                    TrangThai = ChoDuyet,
                    ThoiDiemGui = now
                };

                _db.tblYeuCauHoanTiens.Add(yeuCau);
                try
                {
                    _db.SaveChanges();
                }
                catch (DbUpdateException ex) when (LaLoiTrungKhoaUnique(ex))
                {
                    throw new InvalidOperationException("Đơn đã gửi yêu cầu hoàn một lần.", ex);
                }

                if (!DonHangService.ChuyenTrangThai(_db, maHD, TinhTrangDon.DaThanhToan, TinhTrangDon.ChoDuyetHoan))
                {
                    throw new InvalidOperationException("Chỉ đơn đã thanh toán mới yêu cầu hoàn tiền được.");
                }

                tx.Commit();
                return yeuCau;
            }
        }

        public KetQuaDuyetHoan Duyet(int maYC, tblNguoiDung nhanVien, out string thongBao)
        {
            if (!DonHangService.LaNhanVien(_db, nhanVien))
            {
                throw new UnauthorizedAccessException("Chỉ nhân viên hoặc quản trị viên mới được duyệt hoàn tiền.");
            }

            tblNguoiDung nhanVienDb = _db.tblNguoiDungs
                .AsNoTracking()
                .Single(u => u.MaND == nhanVien.MaND);

            tblYeuCauHoanTien yc = _db.tblYeuCauHoanTiens
                .AsNoTracking()
                .FirstOrDefault(y => y.MaYC == maYC);
            if (yc == null)
            {
                thongBao = "Không tìm thấy yêu cầu hoàn tiền.";
                return KetQuaDuyetHoan.KhongHopLe;
            }

            tblHoaDon hd = _db.tblHoaDons
                .AsNoTracking()
                .FirstOrDefault(h => h.MaHD == yc.MaHD);
            if (hd == null
                || (yc.TrangThai != ChoDuyet && yc.TrangThai != LoiCong)
                || hd.MaTinhTrang != TinhTrangDon.ChoDuyetHoan)
            {
                thongBao = "Yêu cầu không còn ở trạng thái chờ duyệt.";
                return KetQuaDuyetHoan.KhongHopLe;
            }

            List<string> maDaHoanTuDong = _db.tblGiaoDichThanhToans
                .AsNoTracking()
                .Where(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND" && (g.TrangThai == "THANH_CONG" || g.TrangThai == "KHOI_TAO"))
                .Select(g => g.MaThamChieu)
                .ToList();
            tblGiaoDichThanhToan gdGoc = _db.tblGiaoDichThanhToans
                .AsNoTracking()
                .Where(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY" && g.TrangThai == "THANH_CONG")
                .OrderBy(g => g.ThoiDiemTao)
                .ThenBy(g => g.MaGD)
                .ToList()
                .FirstOrDefault(g => !maDaHoanTuDong.Any(m => m.StartsWith(g.MaThamChieu + "R", StringComparison.Ordinal)));

            if (yc.SoTienHoan == 0m)
            {
                return HoanTatDuyet(maYC, hd.MaHD, yc.SoTienHoan, nhanVienDb.MaND, out thongBao);
            }

            if (gdGoc == null)
            {
                thongBao = "Không tìm thấy giao dịch thanh toán gốc để hoàn tiền (hoặc giao dịch đó đang chờ đối soát hoàn tự động).";
                return KetQuaDuyetHoan.KhongHopLe;
            }

            if (_api == null)
            {
                throw new InvalidOperationException("Chưa cấu hình cổng VNPAY.");
            }

            string prefix = gdGoc.MaThamChieu + "H";
            tblGiaoDichThanhToan gdHoan;
            using (DbContextTransaction tx = _db.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                int maTinhTrang = _db.Database.SqlQuery<int>(
                    "SELECT MaTinhTrang FROM tblHoaDon WITH (UPDLOCK, ROWLOCK) WHERE MaHD = @p0",
                    hd.MaHD).Single();

                tblYeuCauHoanTien ycHienTai = _db.tblYeuCauHoanTiens
                    .AsNoTracking()
                    .FirstOrDefault(y => y.MaYC == maYC);

                if (ycHienTai == null
                    || (ycHienTai.TrangThai != ChoDuyet && ycHienTai.TrangThai != LoiCong)
                    || maTinhTrang != TinhTrangDon.ChoDuyetHoan)
                {
                    tx.Commit();
                    thongBao = "Yêu cầu không còn ở trạng thái chờ duyệt.";
                    return KetQuaDuyetHoan.KhongHopLe;
                }

                List<tblGiaoDichThanhToan> cacDongHoan = _db.tblGiaoDichThanhToans
                    .AsNoTracking()
                    .Where(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND" && g.MaThamChieu.StartsWith(prefix))
                    .ToList();

                string prefixTuDong = gdGoc.MaThamChieu + "R";
                if (_db.tblGiaoDichThanhToans.AsNoTracking().Any(g => g.MaHD == hd.MaHD && g.LoaiGD == "REFUND"
                    && g.MaThamChieu.StartsWith(prefixTuDong) && (g.TrangThai == "THANH_CONG" || g.TrangThai == "KHOI_TAO")))
                {
                    tx.Commit();
                    thongBao = "Giao dịch gốc vừa được hoàn tự động. Tải lại trang rồi duyệt lại.";
                    return KetQuaDuyetHoan.DangXuLy;
                }

                if (cacDongHoan.Any(g => g.TrangThai == "THANH_CONG"))
                {
                    tx.Commit();
                    return HoanTatDuyet(maYC, hd.MaHD, ycHienTai.SoTienHoan, nhanVienDb.MaND, out thongBao);
                }

                tblGiaoDichThanhToan dongDangCho = cacDongHoan.FirstOrDefault(g => g.TrangThai == "KHOI_TAO");
                if (dongDangCho != null)
                {
                    tx.Commit();
                    bool daCoPhanHoi = dongDangCho.ThoiDiemCapNhat.HasValue && dongDangCho.ThoiDiemCapNhat.Value > dongDangCho.ThoiDiemTao;
                    thongBao = daCoPhanHoi
                        ? "Lần hoàn trước chưa rõ kết quả. Quản trị viên đối chiếu với VNPAY rồi xác nhận ở mục Chờ đối soát."
                        : "Yêu cầu đang được gửi tới VNPAY. Sau vài phút vẫn chưa xong thì Quản trị viên đối soát ở mục Chờ đối soát.";
                    return KetQuaDuyetHoan.DangXuLy;
                }

                DateTime thoiDiemTao = DateTime.Now;
                gdHoan = new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD,
                    LoaiGD = "REFUND",
                    MaThamChieu = prefix + (cacDongHoan.Count + 1).ToString(CultureInfo.InvariantCulture),
                    SoTien = ycHienTai.SoTienHoan,
                    TrangThai = "KHOI_TAO",
                    ThoiDiemTao = thoiDiemTao,
                    ThoiDiemCapNhat = thoiDiemTao
                };
                _db.tblGiaoDichThanhToans.Add(gdHoan);
                _db.SaveChanges();
                tx.Commit();
            }

            KetQuaHoan kqHoan = null;
            string loiNgoaiLe = null;
            try
            {
                kqHoan = _api.HoanTien(
                    gdGoc.MaThamChieu,
                    yc.SoTienHoan,
                    yc.SoTienHoan == gdGoc.SoTien,
                    gdGoc.MaGDCong,
                    gdGoc.ThoiDiemTao,
                    nhanVienDb.TenDangNhap,
                    ThanhToanService.OrderInfo(hd),
                    _ip);
            }
            catch (Exception ex)
            {
                loiNgoaiLe = ex.Message;
            }

            bool thanhCong = loiNgoaiLe == null && kqHoan != null && kqHoan.ThanhCong;
            bool khongRo = !thanhCong && (loiNgoaiLe != null || kqHoan == null || kqHoan.KhongRo);
            string duLieuTho = GhepDuLieuTho(loiNgoaiLe, kqHoan, thanhCong);
            if (!CapNhatKetQuaHoan(gdHoan.MaGD, thanhCong ? "THANH_CONG" : (khongRo ? "KHOI_TAO" : "THAT_BAI"), kqHoan, duLieuTho))
            {
                thongBao = $"Phản hồi của VNPAY cho lệnh hoàn {gdGoc.MaThamChieu} ({(thanhCong ? "thành công" : "không thành công")}) đến sau khi Quản trị viên đã đối soát. "
                    + "Hệ thống giữ kết quả đối soát; Quản trị viên kiểm tra lại trên cổng VNPAY.";
                return KetQuaDuyetHoan.KhongHopLe;
            }

            if (khongRo)
            {
                thongBao = $"Chưa xác định được VNPAY đã hoàn hay chưa ({loiNgoaiLe ?? (kqHoan != null ? kqHoan.ThongBao : "không có phản hồi")}). "
                    + $"Không bấm thử lại. Quản trị viên tra mã giao dịch {gdGoc.MaThamChieu} trên cổng VNPAY rồi xác nhận kết quả ở mục Chờ đối soát.";
                return KetQuaDuyetHoan.DangXuLy;
            }

            if (!thanhCong)
            {
                DateTime thoiDiemXuLy = DateTime.Now;
                _db.Database.ExecuteSqlCommand(
                    "UPDATE tblYeuCauHoanTien SET TrangThai = @tt, MaNDXuLy = @nd, ThoiDiemXuLy = @now WHERE MaYC = @id AND TrangThai IN (@cho, @loi)",
                    new SqlParameter("@tt", LoiCong),
                    new SqlParameter("@nd", nhanVienDb.MaND),
                    new SqlParameter("@now", thoiDiemXuLy),
                    new SqlParameter("@id", maYC),
                    new SqlParameter("@cho", ChoDuyet),
                    new SqlParameter("@loi", LoiCong));
                ReloadYeuCauIfTracked(maYC);

                string maPhanHoi = kqHoan != null && !string.IsNullOrWhiteSpace(kqHoan.MaPhanHoi)
                    ? kqHoan.MaPhanHoi
                    : "ERR";
                string chiTietLoi = kqHoan != null && !string.IsNullOrWhiteSpace(kqHoan.ThongBao)
                    ? kqHoan.ThongBao
                    : "VNPAY từ chối yêu cầu";
                thongBao = $"VNPAY chưa hoàn được tiền (mã {maPhanHoi}): {chiTietLoi}. Đơn vẫn chờ duyệt, có thể thử lại.";
                return KetQuaDuyetHoan.LoiCong;
            }

            return HoanTatDuyet(maYC, hd.MaHD, yc.SoTienHoan, nhanVienDb.MaND, out thongBao);
        }

        public bool TuChoi(int maYC, tblNguoiDung nhanVien, string lyDoTuChoi, out string thongBao)
        {
            if (!DonHangService.LaNhanVien(_db, nhanVien))
            {
                throw new UnauthorizedAccessException("Chỉ nhân viên hoặc quản trị viên mới được từ chối yêu cầu hoàn tiền.");
            }

            string lyDo = (lyDoTuChoi ?? string.Empty).Trim();
            if (lyDo.Length < 5 || lyDo.Length > 255)
            {
                thongBao = "Nhập lý do ít nhất 5 ký tự để khách hiểu vì sao bị từ chối.";
                return false;
            }

            int? maHDCuaYeuCau = _db.Database.SqlQuery<int?>(
                "SELECT MaHD FROM tblYeuCauHoanTien WHERE MaYC = @p0", maYC).FirstOrDefault();
            if (!maHDCuaYeuCau.HasValue)
            {
                thongBao = "Không tìm thấy yêu cầu hoàn tiền.";
                return false;
            }

            using (DbContextTransaction tx = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                _db.Database.SqlQuery<int>(
                    "SELECT MaTinhTrang FROM tblHoaDon WITH (UPDLOCK, ROWLOCK) WHERE MaHD = @p0",
                    maHDCuaYeuCau.Value).Single();

                DateTime now = DateTime.Now;
                int soDong = _db.Database.ExecuteSqlCommand(
                    @"UPDATE tblYeuCauHoanTien
                      SET TrangThai = @tuChoi, LyDoTuChoi = @lyDo, MaNDXuLy = @nd, ThoiDiemXuLy = @now
                      WHERE MaYC = @id
                        AND TrangThai IN (@choDuyet, @loiCong)
                        AND NOT EXISTS (
                            SELECT 1 FROM tblGiaoDichThanhToan g
                            WHERE g.MaHD = tblYeuCauHoanTien.MaHD
                              AND g.LoaiGD = 'REFUND'
                              AND g.TrangThai IN ('KHOI_TAO', 'THANH_CONG')
                              AND g.MaThamChieu LIKE '%H[0-9]%'
                        )",
                    new SqlParameter("@tuChoi", TrangThaiTuChoi),
                    new SqlParameter("@lyDo", lyDo),
                    new SqlParameter("@nd", nhanVien.MaND),
                    new SqlParameter("@now", now),
                    new SqlParameter("@id", maYC),
                    new SqlParameter("@choDuyet", ChoDuyet),
                    new SqlParameter("@loiCong", LoiCong));

                if (soDong == 0)
                {
                    tx.Rollback();
                    thongBao = "Yêu cầu đã được xử lý hoặc đang gửi tới VNPAY.";
                    return false;
                }

                int? maHD = _db.Database.SqlQuery<int?>(
                    "SELECT MaHD FROM tblYeuCauHoanTien WHERE MaYC = @p0",
                    maYC).FirstOrDefault();

                if (!maHD.HasValue || !DonHangService.ChuyenTrangThai(_db, maHD.Value, TinhTrangDon.ChoDuyetHoan, TinhTrangDon.DaThanhToan))
                {
                    tx.Rollback();
                    thongBao = "Yêu cầu đã được xử lý hoặc đang gửi tới VNPAY.";
                    return false;
                }

                tx.Commit();
            }

            ReloadYeuCauIfTracked(maYC);
            thongBao = "Đã từ chối yêu cầu hoàn tiền.";
            return true;
        }

        private KetQuaDuyetHoan HoanTatDuyet(int maYC, int maHD, decimal soTienHoan, int maNDXuLy, out string thongBao)
        {
            using (DbContextTransaction tx = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                if (!HoanTatTrongGiaoDich(maYC, maHD, maNDXuLy, DateTime.Now))
                {
                    tx.Rollback();
                    thongBao = "Yêu cầu không còn ở trạng thái chờ duyệt.";
                    return KetQuaDuyetHoan.KhongHopLe;
                }
                tx.Commit();
            }

            ReloadYeuCauIfTracked(maYC);
            thongBao = soTienHoan == 0m
                ? "Đã duyệt hoàn tiền (0 đ) và vô hiệu hoá vé."
                : $"Đã hoàn {soTienHoan:N0} đ qua VNPAY.";
            return KetQuaDuyetHoan.DaHoan;
        }

        private bool HoanTatTrongGiaoDich(int maYC, int maHD, int maNDXuLy, DateTime now)
        {
            if (!DonHangService.ChuyenTrangThai(_db, maHD, TinhTrangDon.ChoDuyetHoan, TinhTrangDon.DaHoanTien))
            {
                return false;
            }

            _db.Database.ExecuteSqlCommand(
                "UPDATE tblYeuCauHoanTien SET TrangThai = @tt, MaNDXuLy = @nd, ThoiDiemXuLy = @now WHERE MaYC = @id",
                new SqlParameter("@tt", DaHoan),
                new SqlParameter("@nd", maNDXuLy),
                new SqlParameter("@now", now),
                new SqlParameter("@id", maYC));
            return true;
        }

        public const int SoPhutChoDoiSoat = 10;

        public bool DoiSoatHoanThuCong(int maGD, tblNguoiDung quanTri, bool daHoan, DateTime now, out string thongBao)
        {
            tblNguoiDung qt = quanTri == null
                ? null
                : _db.tblNguoiDungs.AsNoTracking().FirstOrDefault(u => u.MaND == quanTri.MaND && u.TrangThai);
            if (qt == null || qt.MaVaiTro != 1)
            {
                throw new UnauthorizedAccessException("Chỉ Quản trị viên được đối soát hoàn tiền.");
            }

            tblGiaoDichThanhToan gd = _db.tblGiaoDichThanhToans
                .AsNoTracking()
                .FirstOrDefault(g => g.MaGD == maGD && g.LoaiGD == "REFUND" && g.TrangThai == "KHOI_TAO");
            if (gd == null)
            {
                thongBao = "Giao dịch hoàn không còn chờ đối soát.";
                return false;
            }
            if (now < gd.ThoiDiemTao.AddMinutes(SoPhutChoDoiSoat))
            {
                thongBao = $"Giao dịch vừa gửi tới VNPAY. Chờ ít nhất {SoPhutChoDoiSoat} phút rồi đối soát.";
                return false;
            }

            bool laHoanTheoYeuCau = System.Text.RegularExpressions.Regex.IsMatch(gd.MaThamChieu, "H[0-9]+$");
            using (DbContextTransaction tx = _db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                int maTinhTrang = _db.Database.SqlQuery<int>(
                    "SELECT MaTinhTrang FROM tblHoaDon WITH (UPDLOCK, ROWLOCK) WHERE MaHD = @p0",
                    gd.MaHD).Single();

                int soDong = _db.Database.ExecuteSqlCommand(
                    @"UPDATE tblGiaoDichThanhToan
                      SET TrangThai = @tt, ThoiDiemCapNhat = @now,
                          DuLieuTho = ISNULL(DuLieuTho + ' | ', '') + @ghiChu
                      WHERE MaGD = @id AND TrangThai = 'KHOI_TAO'",
                    new SqlParameter("@tt", daHoan ? "THANH_CONG" : "THAT_BAI"),
                    new SqlParameter("@now", now),
                    new SqlParameter("@ghiChu", "Đối soát tay bởi " + qt.TenDangNhap + ": " + (daHoan ? "VNPAY đã hoàn" : "VNPAY chưa hoàn")),
                    new SqlParameter("@id", maGD));
                if (soDong == 0)
                {
                    tx.Rollback();
                    thongBao = "Giao dịch hoàn không còn chờ đối soát.";
                    return false;
                }

                if (laHoanTheoYeuCau)
                {
                    tblYeuCauHoanTien yc = _db.tblYeuCauHoanTiens.AsNoTracking().FirstOrDefault(y => y.MaHD == gd.MaHD);
                    if (yc != null && daHoan)
                    {
                        HoanTatTrongGiaoDich(yc.MaYC, gd.MaHD, qt.MaND, now);
                    }
                    else if (yc != null)
                    {
                        _db.Database.ExecuteSqlCommand(
                            "UPDATE tblYeuCauHoanTien SET TrangThai = @tt, MaNDXuLy = @nd, ThoiDiemXuLy = @now WHERE MaYC = @id AND TrangThai IN (@cho, @loi)",
                            new SqlParameter("@tt", LoiCong),
                            new SqlParameter("@nd", qt.MaND),
                            new SqlParameter("@now", now),
                            new SqlParameter("@id", yc.MaYC),
                            new SqlParameter("@cho", ChoDuyet),
                            new SqlParameter("@loi", LoiCong));
                    }
                }
                else if (daHoan && maTinhTrang == TinhTrangDon.DaHuy)
                {
                    string lyDoCu = _db.Database.SqlQuery<string>("SELECT LyDoHuy FROM tblHoaDon WHERE MaHD = @p0", gd.MaHD).FirstOrDefault();
                    const string hauTo = "tiền về sau khi đơn đã huỷ, đã hoàn đủ";
                    DonHangService.ChuyenTrangThai(_db, gd.MaHD, TinhTrangDon.DaHuy, TinhTrangDon.DaHoanTien,
                        CatChuoi(string.IsNullOrWhiteSpace(lyDoCu) ? hauTo : lyDoCu + "; " + hauTo, 255));
                }

                tx.Commit();
            }

            foreach (var entry in _db.ChangeTracker.Entries<tblGiaoDichThanhToan>().Where(e => e.Entity.MaGD == maGD).ToList())
            {
                entry.Reload();
            }
            thongBao = daHoan
                ? $"Đã ghi nhận VNPAY hoàn {gd.SoTien:N0} đ cho giao dịch {gd.MaThamChieu}."
                : $"Đã ghi nhận VNPAY chưa hoàn giao dịch {gd.MaThamChieu}."
                    + (laHoanTheoYeuCau ? " Yêu cầu chuyển sang lỗi cổng, có thể thử hoàn lại." : " Giao dịch hiện ở mục Tiền khách trả thừa chưa hoàn để gửi lại lệnh hoàn.");
            return true;
        }

        private bool CapNhatKetQuaHoan(int maGD, string trangThai, KetQuaHoan kqHoan, string duLieuTho)
        {
            object maGDCong = (object)(kqHoan != null ? CatChuoi(kqHoan.MaGDCong, 50) : null) ?? DBNull.Value;
            object maPhanHoi = (object)(kqHoan != null ? CatChuoi(kqHoan.MaPhanHoi, 10) : null) ?? DBNull.Value;
            int soDong = _db.Database.ExecuteSqlCommand(
                @"UPDATE tblGiaoDichThanhToan
                  SET TrangThai = @tt, MaGDCong = @gdCong, MaPhanHoi = @ph, DuLieuTho = @raw, ThoiDiemCapNhat = @now
                  WHERE MaGD = @id AND TrangThai = 'KHOI_TAO'",
                new SqlParameter("@tt", trangThai),
                new SqlParameter("@gdCong", maGDCong),
                new SqlParameter("@ph", maPhanHoi),
                new SqlParameter("@raw", (object)duLieuTho ?? DBNull.Value),
                new SqlParameter("@now", DateTime.Now),
                new SqlParameter("@id", maGD));
            if (soDong == 0)
            {
                _db.Database.ExecuteSqlCommand(
                    "UPDATE tblGiaoDichThanhToan SET DuLieuTho = ISNULL(DuLieuTho + ' | ', '') + @ghiChu WHERE MaGD = @id",
                    new SqlParameter("@ghiChu", "Phản hồi đến sau đối soát (" + trangThai + "): " + (duLieuTho ?? "")),
                    new SqlParameter("@id", maGD));
            }
            foreach (var entry in _db.ChangeTracker.Entries<tblGiaoDichThanhToan>().Where(e => e.Entity.MaGD == maGD).ToList())
            {
                entry.Reload();
            }
            return soDong > 0;
        }

        private void ReloadYeuCauIfTracked(int maYC)
        {
            foreach (var entry in _db.ChangeTracker.Entries<tblYeuCauHoanTien>().ToList())
            {
                if (entry.State != EntityState.Detached
                    && entry.State != EntityState.Added
                    && entry.Entity.MaYC == maYC)
                {
                    entry.Reload();
                }
            }
        }

        private static string GhepDuLieuTho(string loiNgoaiLe, KetQuaHoan kqHoan, bool thanhCong)
        {
            if (loiNgoaiLe != null)
            {
                return loiNgoaiLe;
            }
            if (kqHoan == null)
            {
                return null;
            }
            if (!thanhCong && !string.IsNullOrWhiteSpace(kqHoan.ThongBao) && !string.IsNullOrWhiteSpace(kqHoan.DuLieuTho))
            {
                return kqHoan.ThongBao + " | " + kqHoan.DuLieuTho;
            }
            return !string.IsNullOrWhiteSpace(kqHoan.DuLieuTho) ? kqHoan.DuLieuTho : kqHoan.ThongBao;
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

        private static string CatChuoi(string giaTri, int toiDa)
        {
            if (giaTri == null || giaTri.Length <= toiDa)
            {
                return giaTri;
            }
            return giaTri.Substring(0, toiDa);
        }
    }
}
