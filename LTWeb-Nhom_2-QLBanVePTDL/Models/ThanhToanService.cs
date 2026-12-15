using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public enum KetQuaXacNhan
    {
        DaThanhToan,
        DaXacNhanTruoc,
        ThatBai,
        ChuaThanhToan,
        SaiSoTien,
        KhongTimThay,
        DaHoanVeMuon,
        LoiHoanVeMuon,
        KhongRo
    }

    public class ThanhToanService
    {
        private readonly QLBanVePTDLEntities _db;
        private readonly IVnpayApi _api;
        private readonly string _ip;

        public ThanhToanService(QLBanVePTDLEntities db, IVnpayApi api, string ip)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
            _api = api;
            _ip = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
        }

        public tblGiaoDichThanhToan LayHoacTaoGiaoDich(
            tblHoaDon hd,
            DateTime now,
            bool batBuocTaoMoi,
            Func<tblGiaoDichThanhToan, string> taoUrl)
        {
            if (hd == null)
            {
                throw new ArgumentNullException(nameof(hd));
            }
            if (taoUrl == null)
            {
                throw new ArgumentNullException(nameof(taoUrl));
            }

            using (DbContextTransaction tx = _db.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                int maTinhTrang = _db.Database.SqlQuery<int>(
                    "SELECT MaTinhTrang FROM tblHoaDon WITH (UPDLOCK, ROWLOCK) WHERE MaHD = @p0",
                    hd.MaHD).Single();

                if (maTinhTrang != TinhTrangDon.ChoThanhToan)
                {
                    tx.Rollback();
                    throw new InvalidOperationException("Đơn hàng không còn ở trạng thái chờ thanh toán.");
                }

                if (!hd.HanThanhToan.HasValue || now >= hd.HanThanhToan.Value.AddMinutes(-1))
                {
                    tx.Rollback();
                    throw new InvalidOperationException("Đơn hàng đã hết hoặc sắp hết hạn thanh toán.");
                }

                if (!batBuocTaoMoi)
                {
                    tblGiaoDichThanhToan dangMo = GiaoDichDangMo(hd.MaHD);
                    if (dangMo != null)
                    {
                        tx.Commit();
                        return dangMo;
                    }
                }

                DateTime thoiDiemTao = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, now.Kind);
                string maThamChieu = hd.MaHD.ToString(CultureInfo.InvariantCulture)
                    + "T"
                    + thoiDiemTao.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)
                    + Tao4ChuSoNgauNhien();

                var gd = new tblGiaoDichThanhToan
                {
                    MaHD = hd.MaHD,
                    LoaiGD = "PAY",
                    MaThamChieu = maThamChieu,
                    SoTien = hd.TongTien,
                    TrangThai = "KHOI_TAO",
                    ThoiDiemTao = thoiDiemTao
                };
                gd.UrlThanhToan = taoUrl(gd);

                _db.tblGiaoDichThanhToans.Add(gd);
                _db.SaveChanges();
                tx.Commit();
                return gd;
            }
        }

        public tblGiaoDichThanhToan GiaoDichDangMo(int maHD)
        {
            return _db.tblGiaoDichThanhToans
                .Where(g => g.MaHD == maHD
                    && g.LoaiGD == "PAY"
                    && g.TrangThai == "KHOI_TAO"
                    && g.UrlThanhToan != null
                    && g.UrlThanhToan != "")
                .OrderByDescending(g => g.ThoiDiemTao)
                .ThenByDescending(g => g.MaGD)
                .FirstOrDefault();
        }

        public KetQuaXacNhan XuLyKetQua(string maThamChieu, KetQuaTruyVan kq)
        {
            if (kq == null)
            {
                throw new ArgumentNullException(nameof(kq));
            }
            if (string.IsNullOrWhiteSpace(maThamChieu))
            {
                return KetQuaXacNhan.KhongTimThay;
            }

            tblGiaoDichThanhToan gd = _db.tblGiaoDichThanhToans
                .FirstOrDefault(g => g.LoaiGD == "PAY" && g.MaThamChieu == maThamChieu);
            if (gd == null)
            {
                return KetQuaXacNhan.KhongTimThay;
            }

            if (gd.TrangThai != "THANH_CONG")
            {
                if (!string.IsNullOrEmpty(kq.DuLieuTho))
                {
                    gd.DuLieuTho = string.IsNullOrEmpty(gd.DuLieuTho)
                        ? kq.DuLieuTho
                        : gd.DuLieuTho + "\n" + kq.DuLieuTho;
                }
                if (kq.MaPhanHoi != null)
                {
                    gd.MaPhanHoi = CatChuoi(kq.MaPhanHoi, 10);
                }
                gd.ThoiDiemCapNhat = DateTime.Now;
                _db.SaveChanges();
            }

            switch (kq.TrangThai)
            {
                case TrangThaiTruyVan.ThanhCong:
                    if (kq.SoTien != gd.SoTien)
                    {
                        return KetQuaXacNhan.SaiSoTien;
                    }

                    int soDong = _db.Database.ExecuteSqlCommand(
                        "UPDATE tblGiaoDichThanhToan SET TrangThai = 'THANH_CONG', MaGDCong = @gdCong, MaNganHang = @nganHang WHERE MaGD = @id AND TrangThai <> 'THANH_CONG'",
                        new SqlParameter("@gdCong", (object)CatChuoi(kq.MaGDCong, 50) ?? DBNull.Value),
                        new SqlParameter("@nganHang", (object)CatChuoi(kq.MaNganHang, 20) ?? DBNull.Value),
                        new SqlParameter("@id", gd.MaGD));
                    _db.Entry(gd).Reload();

                    if (soDong == 0)
                    {
                        DonHangService.ChuyenTrangThai(_db, gd.MaHD, TinhTrangDon.ChoThanhToan, TinhTrangDon.DaThanhToan);
                        return KetQuaXacNhan.DaXacNhanTruoc;
                    }

                    if (DonHangService.ChuyenTrangThai(_db, gd.MaHD, TinhTrangDon.ChoThanhToan, TinhTrangDon.DaThanhToan))
                    {
                        return KetQuaXacNhan.DaThanhToan;
                    }

                    tblHoaDon hd = TaiLaiHoaDon(gd.MaHD);
                    return XuLyTienVeMuon(hd, gd);

                case TrangThaiTruyVan.ThatBai:
                    _db.Database.ExecuteSqlCommand(
                        "UPDATE tblGiaoDichThanhToan SET TrangThai = 'THAT_BAI' WHERE MaGD = @id AND TrangThai = 'KHOI_TAO'",
                        new SqlParameter("@id", gd.MaGD));
                    _db.Entry(gd).Reload();
                    return KetQuaXacNhan.ThatBai;

                case TrangThaiTruyVan.ChuaThanhToan:
                    return KetQuaXacNhan.ChuaThanhToan;

                default:
                    return KetQuaXacNhan.KhongRo;
            }
        }

        public KetQuaXacNhan KiemLaiQuaVnpay(string maThamChieu)
        {
            if (string.IsNullOrWhiteSpace(maThamChieu))
            {
                return KetQuaXacNhan.KhongTimThay;
            }

            tblGiaoDichThanhToan gd = _db.tblGiaoDichThanhToans
                .Include(g => g.tblHoaDon)
                .FirstOrDefault(g => g.LoaiGD == "PAY" && g.MaThamChieu == maThamChieu);
            if (gd == null)
            {
                return KetQuaXacNhan.KhongTimThay;
            }

            if (_api == null)
            {
                throw new InvalidOperationException("Chưa cấu hình cổng VNPAY.");
            }

            tblHoaDon hd = gd.tblHoaDon ?? _db.tblHoaDons.Single(h => h.MaHD == gd.MaHD);
            KetQuaTruyVan kq = _api.TruyVan(gd.MaThamChieu, gd.ThoiDiemTao, OrderInfo(hd), _ip);
            if (kq == null)
            {
                return KetQuaXacNhan.KhongRo;
            }

            return XuLyKetQua(gd.MaThamChieu, kq);
        }

        public KetQuaXacNhan XacNhanTuReturn(
            string maThamChieu,
            KetQuaTruyVan kqReturn,
            bool choPhepDuPhongKhiQueryKhongRo,
            out bool daDungDuPhong)
        {
            daDungDuPhong = false;
            if (kqReturn == null)
            {
                throw new ArgumentNullException(nameof(kqReturn));
            }

            if (kqReturn.TrangThai != TrangThaiTruyVan.ThanhCong)
            {
                return XuLyKetQua(maThamChieu, kqReturn);
            }

            KetQuaXacNhan ketQua = KiemLaiQuaVnpay(maThamChieu);
            if (ketQua == KetQuaXacNhan.KhongRo && choPhepDuPhongKhiQueryKhongRo)
            {
                ketQua = XuLyKetQua(maThamChieu, kqReturn);
                daDungDuPhong = ketQua == KetQuaXacNhan.DaThanhToan
                    || ketQua == KetQuaXacNhan.DaXacNhanTruoc
                    || ketQua == KetQuaXacNhan.DaHoanVeMuon
                    || ketQua == KetQuaXacNhan.LoiHoanVeMuon;
            }

            return ketQua;
        }

        public bool KiemLaiDon(tblHoaDon hd, bool truocKhiHetHan)
        {
            if (hd == null)
            {
                throw new ArgumentNullException(nameof(hd));
            }

            List<tblGiaoDichThanhToan> gdKhoiTaos = _db.tblGiaoDichThanhToans
                .Where(g => g.MaHD == hd.MaHD && g.LoaiGD == "PAY" && g.TrangThai == "KHOI_TAO")
                .OrderBy(g => g.ThoiDiemTao)
                .ThenBy(g => g.MaGD)
                .ToList();

            var daKiemLai = new HashSet<int>();
            bool choPhepHetHan = true;
            foreach (tblGiaoDichThanhToan gd in gdKhoiTaos)
            {
                daKiemLai.Add(gd.MaGD);
                KetQuaXacNhan kq = KiemLaiQuaVnpay(gd.MaThamChieu);
                if (truocKhiHetHan)
                {
                    if (kq == KetQuaXacNhan.ChuaThanhToan)
                    {
                        _db.Database.ExecuteSqlCommand(
                            "UPDATE tblGiaoDichThanhToan SET TrangThai = 'HET_HAN', ThoiDiemCapNhat = @now WHERE MaGD = @id AND TrangThai = 'KHOI_TAO'",
                            new SqlParameter("@now", DateTime.Now),
                            new SqlParameter("@id", gd.MaGD));
                        _db.Entry(gd).Reload();
                    }
                    else if (kq == KetQuaXacNhan.KhongRo
                        || kq == KetQuaXacNhan.DaThanhToan
                        || kq == KetQuaXacNhan.DaXacNhanTruoc)
                    {
                        choPhepHetHan = false;
                    }
                }
            }

            tblHoaDon hdMoiNhat = TaiLaiHoaDon(hd.MaHD);
            if (hdMoiNhat.MaTinhTrang == TinhTrangDon.DaHuy)
            {
                List<tblGiaoDichThanhToan> gdThanhCongs = _db.tblGiaoDichThanhToans
                    .Where(g => g.MaHD == hdMoiNhat.MaHD && g.LoaiGD == "PAY" && g.TrangThai == "THANH_CONG")
                    .OrderBy(g => g.ThoiDiemTao)
                    .ThenBy(g => g.MaGD)
                    .ToList();

                foreach (tblGiaoDichThanhToan payGd in gdThanhCongs)
                {
                    if (daKiemLai.Contains(payGd.MaGD))
                    {
                        continue;
                    }

                    string prefix = payGd.MaThamChieu + "R";
                    bool daHoan = _db.tblGiaoDichThanhToans.Any(r =>
                        r.MaHD == hdMoiNhat.MaHD &&
                        r.LoaiGD == "REFUND" &&
                        r.TrangThai == "THANH_CONG" &&
                        r.MaThamChieu.StartsWith(prefix));

                    if (!daHoan)
                    {
                        XuLyTienVeMuon(hdMoiNhat, payGd);
                        hdMoiNhat = TaiLaiHoaDon(hd.MaHD);
                    }
                }
            }

            return choPhepHetHan;
        }

        public static string OrderInfo(tblHoaDon hd)
        {
            return "Thanh toan don " + (hd != null ? hd.MaDonHang : string.Empty);
        }

        public static string BankCode(string maDinhDanhPTTT)
        {
            if (string.IsNullOrWhiteSpace(maDinhDanhPTTT))
            {
                return string.Empty;
            }

            switch (maDinhDanhPTTT.Trim().ToLowerInvariant())
            {
                case "vnpayqr":
                    return "VNPAYQR";
                case "bank":
                    return "VNBANK";
                case "card":
                    return "INTCARD";
                default:
                    return string.Empty;
            }
        }

        private tblHoaDon TaiLaiHoaDon(int maHD)
        {
            tblHoaDon hd = _db.tblHoaDons.Single(h => h.MaHD == maHD);
            var entry = _db.Entry(hd);
            if (entry.State != EntityState.Detached)
            {
                entry.Reload();
            }
            return hd;
        }

        private KetQuaXacNhan XuLyTienVeMuon(tblHoaDon hd, tblGiaoDichThanhToan gd)
        {
            if (_api == null)
            {
                throw new InvalidOperationException("Chưa cấu hình cổng VNPAY.");
            }

            string prefix = gd.MaThamChieu + "R";
            tblGiaoDichThanhToan gdHoan;
            using (DbContextTransaction tx = _db.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                _db.Database.SqlQuery<int>(
                    "SELECT MaTinhTrang FROM tblHoaDon WITH (UPDLOCK, ROWLOCK) WHERE MaHD = @p0",
                    gd.MaHD).Single();

                List<tblGiaoDichThanhToan> cacDongHoan = _db.tblGiaoDichThanhToans
                    .Where(g => g.MaHD == gd.MaHD && g.LoaiGD == "REFUND" && g.MaThamChieu.StartsWith(prefix))
                    .ToList();

                if (cacDongHoan.Any(g => g.TrangThai == "THANH_CONG"))
                {
                    tx.Commit();
                    return KetQuaXacNhan.DaHoanVeMuon;
                }

                if (cacDongHoan.Any(g => g.TrangThai == "KHOI_TAO"))
                {
                    tx.Commit();
                    return KetQuaXacNhan.KhongRo;
                }

                DateTime now = DateTime.Now;
                gdHoan = new tblGiaoDichThanhToan
                {
                    MaHD = gd.MaHD,
                    LoaiGD = "REFUND",
                    MaThamChieu = prefix + (cacDongHoan.Count + 1).ToString(CultureInfo.InvariantCulture),
                    SoTien = gd.SoTien,
                    TrangThai = "KHOI_TAO",
                    ThoiDiemTao = now,
                    ThoiDiemCapNhat = now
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
                    gd.MaThamChieu,
                    gd.SoTien,
                    true,
                    gd.MaGDCong,
                    gd.ThoiDiemTao,
                    "he-thong",
                    OrderInfo(hd),
                    _ip);
            }
            catch (Exception ex)
            {
                loiNgoaiLe = ex.Message;
            }

            bool thanhCong = loiNgoaiLe == null && kqHoan != null && kqHoan.ThanhCong;
            bool khongRo = !thanhCong && (loiNgoaiLe != null || kqHoan == null || kqHoan.KhongRo);
            int soDong = _db.Database.ExecuteSqlCommand(
                @"UPDATE tblGiaoDichThanhToan
                  SET TrangThai = @tt, MaGDCong = @gdCong, MaPhanHoi = @ph, DuLieuTho = @raw, ThoiDiemCapNhat = @now
                  WHERE MaGD = @id AND TrangThai = 'KHOI_TAO'",
                new SqlParameter("@tt", thanhCong ? "THANH_CONG" : (khongRo ? "KHOI_TAO" : "THAT_BAI")),
                new SqlParameter("@gdCong", (object)(kqHoan != null ? CatChuoi(kqHoan.MaGDCong, 50) : null) ?? DBNull.Value),
                new SqlParameter("@ph", (object)(kqHoan != null ? CatChuoi(kqHoan.MaPhanHoi, 10) : null) ?? DBNull.Value),
                new SqlParameter("@raw", (object)(loiNgoaiLe ?? (kqHoan != null ? kqHoan.DuLieuTho : null)) ?? DBNull.Value),
                new SqlParameter("@now", DateTime.Now),
                new SqlParameter("@id", gdHoan.MaGD));
            _db.Entry(gdHoan).Reload();
            if (soDong == 0)
            {
                return KetQuaXacNhan.LoiHoanVeMuon;
            }

            if (!thanhCong)
            {
                return KetQuaXacNhan.LoiHoanVeMuon;
            }

            if (hd.MaTinhTrang == TinhTrangDon.DaHuy)
            {
                const string hauTo = "tiền về sau khi đơn đã huỷ, đã hoàn đủ";
                string lyDoMoi = string.IsNullOrWhiteSpace(hd.LyDoHuy)
                    ? hauTo
                    : hd.LyDoHuy + "; " + hauTo;

                DonHangService.ChuyenTrangThai(
                    _db,
                    hd.MaHD,
                    TinhTrangDon.DaHuy,
                    TinhTrangDon.DaHoanTien,
                    CatChuoi(lyDoMoi, 255));
            }

            return KetQuaXacNhan.DaHoanVeMuon;
        }

        public static List<tblGiaoDichThanhToan> GiaoDichCanHoanLai(QLBanVePTDLEntities db)
        {
            var cacDon = db.tblHoaDons.AsNoTracking()
                .Where(h => h.MaTinhTrang != TinhTrangDon.ChoThanhToan
                    && h.tblGiaoDichThanhToans.Any(g => g.LoaiGD == "PAY" && g.TrangThai == "THANH_CONG")
                    && (h.MaTinhTrang == TinhTrangDon.DaHuy
                        || h.MaTinhTrang == TinhTrangDon.DaHoanTien
                        || h.tblGiaoDichThanhToans.Count(g => g.LoaiGD == "PAY" && g.TrangThai == "THANH_CONG") > 1))
                .Select(h => new
                {
                    h.MaHD,
                    h.MaTinhTrang,
                    GiaoDichs = h.tblGiaoDichThanhToans.Where(g => g.TrangThai == "THANH_CONG" || (g.LoaiGD == "REFUND" && g.TrangThai == "KHOI_TAO")),
                    DaDuyetHoan = h.tblYeuCauHoanTiens.Any(y => y.TrangThai == HoanTienService.DaHoan)
                })
                .ToList();

            var ketQua = new List<tblGiaoDichThanhToan>();
            foreach (var don in cacDon)
            {
                var hoans = don.GiaoDichs.Where(g => g.LoaiGD == "REFUND").Select(g => g.MaThamChieu).ToList();
                var chuaHoan = don.GiaoDichs
                    .Where(g => g.LoaiGD == "PAY")
                    .Where(g => !hoans.Any(m => m.StartsWith(g.MaThamChieu + "R", StringComparison.Ordinal)
                        || m.StartsWith(g.MaThamChieu + "H", StringComparison.Ordinal)))
                    .OrderBy(g => g.ThoiDiemTao)
                    .ThenBy(g => g.MaGD)
                    .ToList();
                bool coKhoanThanhToan = don.MaTinhTrang == TinhTrangDon.DaThanhToan
                    || don.MaTinhTrang == TinhTrangDon.ChoDuyetHoan
                    || (don.MaTinhTrang == TinhTrangDon.DaHoanTien && don.DaDuyetHoan);
                bool daCoLenhHoanH = hoans.Any(m => System.Text.RegularExpressions.Regex.IsMatch(m, "H[0-9]+$"));
                int giuLai = coKhoanThanhToan && !daCoLenhHoanH ? 1 : 0;
                ketQua.AddRange(chuaHoan.Skip(giuLai));
            }
            return ketQua;
        }

        public KetQuaXacNhan HoanLaiTienThua(int maGDPay, tblNguoiDung quanTri, out string thongBao)
        {
            tblNguoiDung qt = quanTri == null
                ? null
                : _db.tblNguoiDungs.AsNoTracking().FirstOrDefault(u => u.MaND == quanTri.MaND && u.TrangThai);
            if (qt == null || qt.MaVaiTro != 1)
            {
                throw new UnauthorizedAccessException("Chỉ Quản trị viên được gửi lệnh hoàn tiền thừa.");
            }

            tblGiaoDichThanhToan gd = GiaoDichCanHoanLai(_db).FirstOrDefault(g => g.MaGD == maGDPay);
            if (gd == null)
            {
                thongBao = "Giao dịch này không còn nằm trong danh sách cần hoàn.";
                return KetQuaXacNhan.KhongTimThay;
            }
            if (_api == null)
            {
                throw new InvalidOperationException("Chưa cấu hình cổng VNPAY.");
            }

            KetQuaXacNhan kq = XuLyTienVeMuon(TaiLaiHoaDon(gd.MaHD), _db.tblGiaoDichThanhToans.Single(g => g.MaGD == maGDPay));
            tblGiaoDichThanhToan dongMoi = _db.tblGiaoDichThanhToans.AsNoTracking()
                .Where(g => g.LoaiGD == "REFUND" && g.MaThamChieu.StartsWith(gd.MaThamChieu + "R"))
                .OrderByDescending(g => g.MaGD)
                .FirstOrDefault();
            if (kq == KetQuaXacNhan.DaHoanVeMuon)
            {
                thongBao = $"Đã hoàn {gd.SoTien:N0} đ của giao dịch {gd.MaThamChieu}.";
            }
            else if (dongMoi != null && dongMoi.TrangThai == "KHOI_TAO")
            {
                thongBao = $"Chưa rõ VNPAY đã hoàn giao dịch {gd.MaThamChieu} hay chưa. Đối soát ở mục Chờ đối soát.";
            }
            else
            {
                thongBao = $"VNPAY chưa hoàn được giao dịch {gd.MaThamChieu}"
                    + (dongMoi != null && !string.IsNullOrEmpty(dongMoi.MaPhanHoi) ? " (mã " + dongMoi.MaPhanHoi + ")" : "")
                    + ". Có thể thử lại sau.";
            }
            return kq;
        }

        private static string Tao4ChuSoNgauNhien()
        {
            char[] chars = new char[4];
            byte[] buf = new byte[8];
            using (var rng = new RNGCryptoServiceProvider())
            {
                int idx = 0;
                while (idx < chars.Length)
                {
                    rng.GetBytes(buf);
                    for (int i = 0; i < buf.Length && idx < chars.Length; i++)
                    {
                        if (buf[i] < 250)
                        {
                            chars[idx++] = (char)('0' + (buf[i] % 10));
                        }
                    }
                }
            }
            return new string(chars);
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
