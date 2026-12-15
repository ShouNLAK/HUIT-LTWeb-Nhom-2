using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public enum KetQuaSoatVe
    {
        HopLe,
        KhongTimThay,
        DonChoHoan,
        DonKhongHopLe,
        SaiChuyen,
        SaiNgay,
        ChuaToiGio,
        DaKhoiHanh,
        DaCheckIn
    }

    public class KetQuaKiemVe
    {
        public KetQuaSoatVe KetQua { get; set; }
        public string ThongBao { get; set; }
        public string SoGhe { get; set; }
        public string HoTen { get; set; }
        public string MaDonHang { get; set; }
        public DateTime? NgayKhoiHanh { get; set; }
        public DateTime? ThoiDiemCheckIn { get; set; }
        public string NguoiCheckIn { get; set; }
        public bool NgoaiKhungGio { get; set; }
    }

    public class HanhKhachSoat
    {
        public string SoGhe { get; set; }
        public string HoTen { get; set; }
        public string MaDonHang { get; set; }
        public int MaTinhTrang { get; set; }
        public DateTime? NgayKhoiHanh { get; set; }
        public DateTime? ThoiDiemCheckIn { get; set; }
        public string NguoiCheckIn { get; set; }
    }

    public static class SoatVeService
    {
        public const int SoGioMoSoat = 3;

        public static KetQuaKiemVe KiemVaCheckIn(
            QLBanVePTDLEntities db,
            string maVe,
            int maChuyenDi,
            DateTime ngay,
            tblNguoiDung nhanVien,
            bool boQuaKhungGio,
            DateTime now)
        {
            if (db == null)
            {
                throw new ArgumentNullException(nameof(db));
            }

            tblNguoiDung userDb = nhanVien != null
                ? db.tblNguoiDungs.AsNoTracking().FirstOrDefault(u => u.MaND == nhanVien.MaND && u.TrangThai)
                : null;
            if (userDb == null || (userDb.MaVaiTro != 1 && userDb.MaVaiTro != 2))
            {
                throw new UnauthorizedAccessException("Chỉ nhân viên hoặc quản trị viên mới được soát vé.");
            }

            string ma = (maVe ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(ma))
            {
                return new KetQuaKiemVe
                {
                    KetQua = KetQuaSoatVe.KhongTimThay,
                    ThongBao = "Không tìm thấy vé có mã này."
                };
            }

            tblChiTietHoaDon ct = TaiChiTietVe(db, ma);
            if (ct == null)
            {
                return new KetQuaKiemVe
                {
                    KetQua = KetQuaSoatVe.KhongTimThay,
                    ThongBao = "Không tìm thấy vé có mã này."
                };
            }

            KetQuaKiemVe loiTrangThai = KiemTraTrangThaiDon(ct);
            if (loiTrangThai != null)
            {
                return loiTrangThai;
            }

            if (!ct.MaChuyenDi.HasValue || ct.MaChuyenDi.Value != maChuyenDi)
            {
                string soHieu = ct.tblChuyenDi != null && !string.IsNullOrWhiteSpace(ct.tblChuyenDi.SoHieuChuyen)
                    ? ct.tblChuyenDi.SoHieuChuyen
                    : (ct.MaChuyenDi.HasValue ? ct.MaChuyenDi.Value.ToString(CultureInfo.InvariantCulture) : "khác");
                return TaoKetQua(
                    KetQuaSoatVe.SaiChuyen,
                    $"Vé thuộc chuyến {soHieu}, không phải chuyến đang soát.",
                    ct);
            }

            if (!ct.NgayKhoiHanh.HasValue || ct.NgayKhoiHanh.Value.Date != ngay.Date)
            {
                string ngayVe = ct.NgayKhoiHanh.HasValue
                    ? ct.NgayKhoiHanh.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                    : "không xác định";
                return TaoKetQua(
                    KetQuaSoatVe.SaiNgay,
                    $"Vé đi ngày {ngayVe}, không phải ngày đang soát.",
                    ct);
            }

            if (ct.ThoiDiemCheckIn.HasValue)
            {
                return TaoKetQuaDaCheckIn(ct);
            }

            DateTime ngayKhoiHanh = ct.NgayKhoiHanh.Value;
            DateTime gioMoSoat = ngayKhoiHanh.AddHours(-SoGioMoSoat);
            bool namTrongKhung = now >= gioMoSoat && now <= ngayKhoiHanh;
            bool ngoaiKhungGio = !namTrongKhung;
            bool duocBoQua = boQuaKhungGio && userDb.MaVaiTro == 1;

            if (ngoaiKhungGio && !duocBoQua)
            {
                if (now < gioMoSoat)
                {
                    return TaoKetQua(
                        KetQuaSoatVe.ChuaToiGio,
                        $"Chưa tới giờ soát. Mở soát từ {gioMoSoat.ToString("HH:mm dd/MM", CultureInfo.InvariantCulture)}.",
                        ct);
                }

                return TaoKetQua(
                    KetQuaSoatVe.DaKhoiHanh,
                    $"Chuyến đã khởi hành lúc {ngayKhoiHanh.ToString("HH:mm dd/MM", CultureInfo.InvariantCulture)}.",
                    ct);
            }

            int soDong;
            DbContextTransaction tuMoTx = db.Database.CurrentTransaction == null
                ? db.Database.BeginTransaction(IsolationLevel.Serializable)
                : null;
            using (tuMoTx)
            {
                db.Database.SqlQuery<int>(
                    "SELECT MaTinhTrang FROM tblHoaDon WITH (UPDLOCK, ROWLOCK) WHERE MaHD = @p0",
                    ct.MaHD).Single();

                soDong = db.Database.ExecuteSqlCommand(
                    @"UPDATE tblChiTietHoaDon
                      SET ThoiDiemCheckIn = @now, MaNDCheckIn = @nd
                      WHERE MaCTHD = @id
                        AND ThoiDiemCheckIn IS NULL
                        AND EXISTS (SELECT 1 FROM tblHoaDon WHERE MaHD = @hd AND MaTinhTrang = 1)",
                    new SqlParameter("@now", now),
                    new SqlParameter("@nd", userDb.MaND),
                    new SqlParameter("@id", ct.MaCTHD),
                    new SqlParameter("@hd", ct.MaHD));

                if (tuMoTx != null)
                {
                    tuMoTx.Commit();
                }
            }

            ReloadChiTietIfTracked(db, ct.MaCTHD);

            if (soDong == 1)
            {
                string soGhe = SoDoCho.LayMaCho(ct.ThongTinChoNgoi) ?? string.Empty;
                string hoTen = ct.tblHoaDon != null ? ct.tblHoaDon.HoTenNguoiDat : string.Empty;
                return new KetQuaKiemVe
                {
                    KetQua = KetQuaSoatVe.HopLe,
                    ThongBao = $"Hợp lệ: ghế {soGhe}, {hoTen}.",
                    SoGhe = soGhe,
                    HoTen = hoTen,
                    MaDonHang = ct.tblHoaDon != null ? ct.tblHoaDon.MaDonHang : null,
                    NgayKhoiHanh = ct.NgayKhoiHanh,
                    ThoiDiemCheckIn = now,
                    NguoiCheckIn = userDb.HoTen,
                    NgoaiKhungGio = ngoaiKhungGio
                };
            }

            tblChiTietHoaDon ctMoi = TaiChiTietVe(db, ma);
            if (ctMoi == null)
            {
                return new KetQuaKiemVe
                {
                    KetQua = KetQuaSoatVe.KhongTimThay,
                    ThongBao = "Không tìm thấy vé có mã này."
                };
            }

            KetQuaKiemVe loiMoi = KiemTraTrangThaiDon(ctMoi);
            if (loiMoi != null)
            {
                return loiMoi;
            }

            if (ctMoi.ThoiDiemCheckIn.HasValue)
            {
                return TaoKetQuaDaCheckIn(ctMoi);
            }

            return TaoKetQua(KetQuaSoatVe.DonKhongHopLe, "Không thể check-in vé này.", ctMoi);
        }

        public static List<HanhKhachSoat> DanhSachHanhKhach(QLBanVePTDLEntities db, int maChuyenDi, DateTime ngay)
        {
            if (db == null)
            {
                throw new ArgumentNullException(nameof(db));
            }

            DateTime tuNgay = ngay.Date;
            DateTime denNgay = tuNgay.AddDays(1);

            var rows = db.tblChiTietHoaDons
                .AsNoTracking()
                .Where(ct => ct.MaChuyenDi == maChuyenDi
                    && ct.NgayKhoiHanh >= tuNgay
                    && ct.NgayKhoiHanh < denNgay
                    && (ct.tblHoaDon.MaTinhTrang == TinhTrangDon.DaThanhToan
                        || ct.tblHoaDon.MaTinhTrang == TinhTrangDon.ChoDuyetHoan))
                .Select(ct => new
                {
                    ct.ThongTinChoNgoi,
                    ct.tblHoaDon.HoTenNguoiDat,
                    ct.tblHoaDon.MaDonHang,
                    ct.tblHoaDon.MaTinhTrang,
                    ct.NgayKhoiHanh,
                    ct.ThoiDiemCheckIn,
                    NguoiCheckIn = ct.tblNguoiDung != null ? ct.tblNguoiDung.HoTen : null
                })
                .ToList();

            return rows
                .Select(r => new HanhKhachSoat
                {
                    SoGhe = SoDoCho.LayMaCho(r.ThongTinChoNgoi) ?? string.Empty,
                    HoTen = r.HoTenNguoiDat,
                    MaDonHang = r.MaDonHang,
                    MaTinhTrang = r.MaTinhTrang,
                    NgayKhoiHanh = r.NgayKhoiHanh,
                    ThoiDiemCheckIn = r.ThoiDiemCheckIn,
                    NguoiCheckIn = r.NguoiCheckIn
                })
                .OrderBy(h => h.SoGhe, StringComparer.OrdinalIgnoreCase)
                .ThenBy(h => h.MaDonHang, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static tblChiTietHoaDon TaiChiTietVe(QLBanVePTDLEntities db, string maVeChuan)
        {
            return db.tblChiTietHoaDons
                .AsNoTracking()
                .Include(c => c.tblHoaDon.tblTinhTrang)
                .Include(c => c.tblChuyenDi)
                .Include(c => c.tblNguoiDung)
                .FirstOrDefault(c => c.MaVe == maVeChuan);
        }

        private static KetQuaKiemVe KiemTraTrangThaiDon(tblChiTietHoaDon ct)
        {
            if (ct.tblHoaDon == null)
            {
                return TaoKetQua(KetQuaSoatVe.DonKhongHopLe, "Vé không gắn với đơn hàng hợp lệ.", ct);
            }

            int maTinhTrang = ct.tblHoaDon.MaTinhTrang;
            if (maTinhTrang == TinhTrangDon.ChoDuyetHoan)
            {
                return TaoKetQua(KetQuaSoatVe.DonChoHoan, "Vé đang chờ hoàn tiền, không soát được.", ct);
            }

            if (maTinhTrang == TinhTrangDon.ChoThanhToan)
            {
                return TaoKetQua(KetQuaSoatVe.DonKhongHopLe, "Đơn chưa thanh toán.", ct);
            }

            if (maTinhTrang != TinhTrangDon.DaThanhToan)
            {
                string tenTt = ct.tblHoaDon.tblTinhTrang != null
                    ? ct.tblHoaDon.tblTinhTrang.TenTinhTrang
                    : maTinhTrang.ToString(CultureInfo.InvariantCulture);
                return TaoKetQua(KetQuaSoatVe.DonKhongHopLe, $"Vé đã vô hiệu ({tenTt}).", ct);
            }

            return null;
        }

        private static KetQuaKiemVe TaoKetQuaDaCheckIn(tblChiTietHoaDon ct)
        {
            string thoiDiem = ct.ThoiDiemCheckIn.Value.ToString("HH:mm:ss dd/MM/yyyy", CultureInfo.InvariantCulture);
            string nguoiSoat = ct.tblNguoiDung != null && !string.IsNullOrWhiteSpace(ct.tblNguoiDung.HoTen)
                ? ct.tblNguoiDung.HoTen
                : "nhân viên";
            return TaoKetQua(
                KetQuaSoatVe.DaCheckIn,
                $"Vé đã check-in lúc {thoiDiem} bởi {nguoiSoat}.",
                ct);
        }

        private static KetQuaKiemVe TaoKetQua(KetQuaSoatVe ketQua, string thongBao, tblChiTietHoaDon ct)
        {
            return new KetQuaKiemVe
            {
                KetQua = ketQua,
                ThongBao = thongBao,
                SoGhe = SoDoCho.LayMaCho(ct.ThongTinChoNgoi),
                HoTen = ct.tblHoaDon != null ? ct.tblHoaDon.HoTenNguoiDat : null,
                MaDonHang = ct.tblHoaDon != null ? ct.tblHoaDon.MaDonHang : null,
                NgayKhoiHanh = ct.NgayKhoiHanh,
                ThoiDiemCheckIn = ct.ThoiDiemCheckIn,
                NguoiCheckIn = ct.tblNguoiDung != null ? ct.tblNguoiDung.HoTen : null
            };
        }

        private static void ReloadChiTietIfTracked(QLBanVePTDLEntities db, int maCTHD)
        {
            foreach (var entry in db.ChangeTracker.Entries<tblChiTietHoaDon>().ToList())
            {
                if (entry.State != EntityState.Detached
                    && entry.State != EntityState.Added
                    && entry.Entity.MaCTHD == maCTHD)
                {
                    entry.Reload();
                }
            }
        }
    }
}
