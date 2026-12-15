using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class VeTinhHoan
    {
        public int MaCTHD { get; set; }
        public int MaLoaiPT { get; set; }
        public DateTime NgayKhoiHanh { get; set; }
        public decimal GiaVe { get; set; }
    }

    public class DongTinhHoan
    {
        public int MaCTHD { get; set; }
        public DateTime NgayKhoiHanh { get; set; }
        public double SoGioConLai { get; set; }
        public decimal ThucTra { get; set; }
        public decimal TyLe { get; set; }
        public decimal SoHoan { get; set; }
    }

    public static partial class DonHangService
    {
        public const string LyDoHetHan = "Hết hạn giữ chỗ";

        private const int MacDinhGiuChoPhut = 15;
        private const string KyTuMaDon = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static int ThoiGianGiuChoPhut
        {
            get
            {
                string raw = ConfigurationManager.AppSettings["ThoiGianGiuChoPhut"];
                if (int.TryParse(raw, out int phut) && phut > 0)
                {
                    return phut;
                }
                return MacDinhGiuChoPhut;
            }
        }

        public static string TaoMaNgauNhien()
        {
            byte[] bytes = new byte[16];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            return BitConverter.ToString(bytes).Replace("-", "");
        }

        public static string TaoMaDonHang(DateTime now)
        {
            byte[] bytes = new byte[4];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }

            char[] hauTo = new char[4];
            for (int i = 0; i < hauTo.Length; i++)
            {
                hauTo[i] = KyTuMaDon[bytes[i] % KyTuMaDon.Length];
            }

            return "VTH" + now.ToString("yyMMddHHmmss", CultureInfo.InvariantCulture) + new string(hauTo);
        }

        public static bool SoSanhAnToan(string a, string b)
        {
            if (a == null || b == null)
            {
                return false;
            }

            byte[] bytesA = Encoding.UTF8.GetBytes(a);
            byte[] bytesB = Encoding.UTF8.GetBytes(b);

            uint diff = (uint)bytesA.Length ^ (uint)bytesB.Length;
            int len = Math.Min(bytesA.Length, bytesB.Length);
            for (int i = 0; i < len; i++)
            {
                diff |= (uint)(bytesA[i] ^ bytesB[i]);
            }
            return diff == 0;
        }

        public static bool TryDocNgayDi(string thongTinChoNgoi, out DateTime ngayDi)
        {
            ngayDi = default(DateTime);
            if (string.IsNullOrWhiteSpace(thongTinChoNgoi))
            {
                return false;
            }

            const string nhan = "Ngày đi: ";
            int viTri = thongTinChoNgoi.IndexOf(nhan, StringComparison.Ordinal);
            if (viTri < 0)
            {
                return false;
            }

            string phanConLai = thongTinChoNgoi.Substring(viTri + nhan.Length).Trim();
            int dauNgan = phanConLai.IndexOf('|');
            if (dauNgan >= 0)
            {
                phanConLai = phanConLai.Substring(0, dauNgan).Trim();
            }

            return DateTime.TryParseExact(
                phanConLai,
                new[] { "yyyy-MM-dd", "dd/MM/yyyy" },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out ngayDi);
        }

        public static bool TryGhepNgayKhoiHanh(DateTime ngayDi, string gioKhoiHanh, out DateTime ngayKhoiHanh)
        {
            ngayKhoiHanh = default(DateTime);
            if (string.IsNullOrWhiteSpace(gioKhoiHanh))
            {
                return false;
            }

            if (!TimeSpan.TryParseExact(
                gioKhoiHanh.Trim(),
                new[] { @"hh\:mm", @"h\:mm" },
                CultureInfo.InvariantCulture,
                out TimeSpan gio))
            {
                return false;
            }

            ngayKhoiHanh = ngayDi.Date.Add(gio);
            return true;
        }

        public static decimal[] PhanBoThucTra(IList<decimal> giaVe, decimal tamTinh, decimal giamGia, decimal tongTien)
        {
            if (giaVe == null || giaVe.Count == 0)
            {
                return new decimal[0];
            }

            decimal[] ketQua = new decimal[giaVe.Count];
            if (tamTinh == 0m)
            {
                return ketQua;
            }

            decimal tongTruoc = 0m;
            int cuoi = giaVe.Count - 1;
            for (int i = 0; i < cuoi; i++)
            {
                decimal thucTra = Math.Round(giaVe[i] - giamGia * giaVe[i] / tamTinh, 0, MidpointRounding.AwayFromZero);
                ketQua[i] = thucTra;
                tongTruoc += thucTra;
            }
            ketQua[cuoi] = tongTien - tongTruoc;
            return ketQua;
        }

        public static decimal LayTyLeHoan(IEnumerable<tblChinhSachHoan> chinhSachCuaLoai, double soGioConLai)
        {
            if (chinhSachCuaLoai == null || soGioConLai <= 0d)
            {
                return 0m;
            }

            tblChinhSachHoan muc = chinhSachCuaLoai
                .Where(c => c != null && soGioConLai >= c.SoGioToiThieu)
                .OrderByDescending(c => c.SoGioToiThieu)
                .FirstOrDefault();

            return muc != null ? muc.TyLeHoan : 0m;
        }

        public static List<DongTinhHoan> TinhTienHoan(
            IList<VeTinhHoan> ves,
            decimal tamTinh,
            decimal giamGia,
            decimal tongTien,
            IEnumerable<tblChinhSachHoan> chinhSach,
            DateTime now)
        {
            var ketQua = new List<DongTinhHoan>();
            if (ves == null || ves.Count == 0)
            {
                return ketQua;
            }

            List<tblChinhSachHoan> danhSachCs = chinhSach != null
                ? chinhSach.Where(c => c != null).ToList()
                : new List<tblChinhSachHoan>();

            decimal[] thucTras = PhanBoThucTra(ves.Select(v => v.GiaVe).ToArray(), tamTinh, giamGia, tongTien);
            decimal conLaiToiDa = Math.Max(0m, tongTien);

            for (int i = 0; i < ves.Count; i++)
            {
                VeTinhHoan ve = ves[i];
                double soGioConLai = (ve.NgayKhoiHanh - now).TotalHours;
                decimal tyLe = LayTyLeHoan(danhSachCs.Where(c => c.MaLoaiPT == ve.MaLoaiPT), soGioConLai);
                decimal thucTra = thucTras[i];
                decimal soHoan = Math.Round(thucTra * tyLe, 0, MidpointRounding.AwayFromZero);
                if (soHoan < 0m)
                {
                    soHoan = 0m;
                }
                if (soHoan > conLaiToiDa)
                {
                    soHoan = conLaiToiDa;
                }
                conLaiToiDa -= soHoan;

                ketQua.Add(new DongTinhHoan
                {
                    MaCTHD = ve.MaCTHD,
                    NgayKhoiHanh = ve.NgayKhoiHanh,
                    SoGioConLai = soGioConLai,
                    ThucTra = thucTra,
                    TyLe = tyLe,
                    SoHoan = soHoan
                });
            }

            return ketQua;
        }

        private sealed class ChoTrongDon
        {
            public int MaChuyenDi { get; set; }
            public string SoGhe { get; set; }
        }

        private sealed class KetQuaNhaGhe
        {
            public List<ChoTrongDon> ChoDaNha { get; set; }
            public List<int> MaChuyens { get; set; }
        }

        public static bool ChuyenTrangThai(QLBanVePTDLEntities db, int maHD, int tu, int sang, string lyDoHuy = null)
        {
            if (db == null)
            {
                throw new ArgumentNullException(nameof(db));
            }

            DbContextTransaction tuMoTx = db.Database.CurrentTransaction == null
                ? db.Database.BeginTransaction(IsolationLevel.Serializable)
                : null;

            KetQuaNhaGhe ketQuaNhaGhe = null;

            using (tuMoTx)
            {
                int soDong = db.Database.ExecuteSqlCommand(
                    "UPDATE tblHoaDon SET MaTinhTrang = @sang, LyDoHuy = COALESCE(@lyDo, LyDoHuy) WHERE MaHD = @id AND MaTinhTrang = @tu",
                    new SqlParameter("@sang", sang),
                    new SqlParameter("@lyDo", (object)lyDoHuy ?? DBNull.Value),
                    new SqlParameter("@id", maHD),
                    new SqlParameter("@tu", tu));

                if (soDong == 0)
                {
                    return false;
                }

                if (TinhTrangDon.GiuGhe(tu) && !TinhTrangDon.GiuGhe(sang))
                {
                    ketQuaNhaGhe = NhaGheCuaDonNoiBo(db, maHD);
                    CapNhatSoChoTrong(db, ketQuaNhaGhe.MaChuyens);
                }

                if (tuMoTx != null)
                {
                    tuMoTx.Commit();
                }
            }

            ReloadEntries<tblHoaDon>(db, h => h.MaHD == maHD);
            if (ketQuaNhaGhe != null)
            {
                ReloadGheTheoDanhSach(db, ketQuaNhaGhe.ChoDaNha);
                if (ketQuaNhaGhe.MaChuyens.Count > 0)
                {
                    ReloadEntries<tblChuyenDi>(db, c => ketQuaNhaGhe.MaChuyens.Contains(c.MaChuyenDi));
                }
            }

            return true;
        }

        public static bool GiuGhe(QLBanVePTDLEntities db, int maChuyenDi, string soGhe, int maHangVe)
        {
            if (db == null)
            {
                throw new ArgumentNullException(nameof(db));
            }

            if (string.IsNullOrWhiteSpace(soGhe))
            {
                return false;
            }

            tblGhe ghe = db.tblGhes.Local.FirstOrDefault(
                    g => g.MaChuyenDi == maChuyenDi && string.Equals(g.SoGhe, soGhe, StringComparison.OrdinalIgnoreCase))
                ?? db.tblGhes.FirstOrDefault(g => g.MaChuyenDi == maChuyenDi && g.SoGhe == soGhe);

            if (ghe == null)
            {
                db.tblGhes.Add(new tblGhe
                {
                    MaChuyenDi = maChuyenDi,
                    SoGhe = soGhe,
                    MaHangVe = maHangVe,
                    DaDat = true
                });
                return true;
            }

            if (ghe.DaDat)
            {
                return false;
            }

            ghe.DaDat = true;
            return true;
        }

        public static void NhaGheCuaDon(QLBanVePTDLEntities db, int maHD)
        {
            if (db == null)
            {
                throw new ArgumentNullException(nameof(db));
            }

            KetQuaNhaGhe ketQua = NhaGheCuaDonNoiBo(db, maHD);
            ReloadGheTheoDanhSach(db, ketQua.ChoDaNha);
        }

        private static KetQuaNhaGhe NhaGheCuaDonNoiBo(QLBanVePTDLEntities db, int maHD)
        {
            var chiTiets = db.tblChiTietHoaDons
                .AsNoTracking()
                .Where(ct => ct.MaHD == maHD && ct.MaChuyenDi != null)
                .Select(ct => new { MaChuyenDi = ct.MaChuyenDi.Value, ct.ThongTinChoNgoi })
                .ToList();

            var choDaNha = new List<ChoTrongDon>();
            var maChuyens = new List<int>();

            foreach (var ct in chiTiets)
            {
                if (!maChuyens.Contains(ct.MaChuyenDi))
                {
                    maChuyens.Add(ct.MaChuyenDi);
                }

                string soGhe = SoDoCho.LayMaCho(ct.ThongTinChoNgoi);
                if (string.IsNullOrWhiteSpace(soGhe))
                {
                    continue;
                }

                db.Database.ExecuteSqlCommand(
                    "UPDATE tblGhe SET DaDat = 0 WHERE MaChuyenDi = @c AND SoGhe = @s AND DaDat = 1",
                    new SqlParameter("@c", ct.MaChuyenDi),
                    new SqlParameter("@s", soGhe));

                choDaNha.Add(new ChoTrongDon
                {
                    MaChuyenDi = ct.MaChuyenDi,
                    SoGhe = soGhe
                });
            }

            return new KetQuaNhaGhe
            {
                ChoDaNha = choDaNha,
                MaChuyens = maChuyens
            };
        }

        private static void CapNhatSoChoTrong(QLBanVePTDLEntities db, List<int> maChuyens)
        {
            if (maChuyens == null || maChuyens.Count == 0)
            {
                return;
            }

            List<tblChuyenDi> chuyens = db.tblChuyenDis
                .AsNoTracking()
                .Where(c => maChuyens.Contains(c.MaChuyenDi))
                .ToList();

            if (chuyens.Count == 0)
            {
                return;
            }

            Dictionary<int, List<string>> gheDaDatTheoChuyen = db.tblGhes
                .AsNoTracking()
                .Where(g => maChuyens.Contains(g.MaChuyenDi) && g.DaDat)
                .Select(g => new { g.MaChuyenDi, g.SoGhe })
                .ToList()
                .GroupBy(g => g.MaChuyenDi)
                .ToDictionary(gr => gr.Key, gr => gr.Select(x => x.SoGhe).ToList());

            foreach (tblChuyenDi chuyen in chuyens)
            {
                List<string> danhSach;
                if (!gheDaDatTheoChuyen.TryGetValue(chuyen.MaChuyenDi, out danhSach))
                {
                    danhSach = new List<string>();
                }

                int soChoTrong = SoDoCho.TinhSoChoTrongThucTe(chuyen, danhSach);
                db.Database.ExecuteSqlCommand(
                    "UPDATE tblChuyenDi SET SoChoTrong = @n WHERE MaChuyenDi = @c",
                    new SqlParameter("@n", soChoTrong),
                    new SqlParameter("@c", chuyen.MaChuyenDi));
            }
        }

        private static void ReloadGheTheoDanhSach(QLBanVePTDLEntities db, List<ChoTrongDon> choDaNha)
        {
            if (choDaNha == null || choDaNha.Count == 0)
            {
                return;
            }

            ReloadEntries<tblGhe>(db, g => choDaNha.Any(
                c => c.MaChuyenDi == g.MaChuyenDi
                    && string.Equals(c.SoGhe, g.SoGhe, StringComparison.OrdinalIgnoreCase)));
        }

        private static void ReloadEntries<TEntity>(QLBanVePTDLEntities db, Func<TEntity, bool> match)
            where TEntity : class
        {
            foreach (var entry in db.ChangeTracker.Entries<TEntity>().ToList())
            {
                if (entry.State != EntityState.Detached
                    && entry.State != EntityState.Added
                    && match(entry.Entity))
                {
                    entry.Reload();
                }
            }
        }

        public const int SoPhutChoKetQuaSauHetHan = 30;

        public static int XuLyDonHetHan(QLBanVePTDLEntities db)
        {
            var api = VnpayClient.TuCauHinh();
            return XuLyDonHetHan(db, api == null ? (Func<tblHoaDon, bool>)null : hd => new ThanhToanService(db, api, "127.0.0.1").KiemLaiDon(hd, true));
        }

        public static int XuLyDonHetHan(QLBanVePTDLEntities db, Func<tblHoaDon, bool> kiemLaiVnpay)
        {
            if (db == null)
            {
                throw new ArgumentNullException(nameof(db));
            }

            DateTime now = DateTime.Now;
            List<tblHoaDon> donHetHans = db.tblHoaDons
                .Include(h => h.tblGiaoDichThanhToans)
                .Where(h => h.MaTinhTrang == TinhTrangDon.ChoThanhToan
                    && h.HanThanhToan != null
                    && h.HanThanhToan < now)
                .ToList();

            int soDaChuyen = 0;
            foreach (tblHoaDon hd in donHetHans)
            {
                if (hd.tblGiaoDichThanhToans.Any(g => g.LoaiGD == "PAY" && g.TrangThai == "THANH_CONG"))
                {
                    ChuyenTrangThai(db, hd.MaHD, TinhTrangDon.ChoThanhToan, TinhTrangDon.DaThanhToan);
                    continue;
                }

                bool coGiaoDichKhoiTao = hd.tblGiaoDichThanhToans.Any(
                    g => g.LoaiGD == "PAY" && g.TrangThai == "KHOI_TAO");
                if (coGiaoDichKhoiTao)
                {
                    bool quaHanCho = hd.HanThanhToan.Value.AddMinutes(SoPhutChoKetQuaSauHetHan) < now;
                    if (!quaHanCho && (kiemLaiVnpay == null || !kiemLaiVnpay(hd)))
                    {
                        continue;
                    }
                }

                if (ChuyenTrangThai(db, hd.MaHD, TinhTrangDon.ChoThanhToan, TinhTrangDon.DaHuy, LyDoHetHan))
                {
                    soDaChuyen++;
                }
            }

            return soDaChuyen;
        }

        public static bool LaChuDon(QLBanVePTDLEntities db, tblHoaDon hd, tblNguoiDung sessionUser)
        {
            if (db == null || hd == null || sessionUser == null)
            {
                return false;
            }

            tblNguoiDung user = db.tblNguoiDungs
                .FirstOrDefault(u => u.MaND == sessionUser.MaND && u.TrangThai);
            return user != null && hd.MaND == user.MaND;
        }

        public static bool LaNhanVien(QLBanVePTDLEntities db, tblNguoiDung sessionUser)
        {
            if (db == null || sessionUser == null)
            {
                return false;
            }

            tblNguoiDung user = db.tblNguoiDungs
                .FirstOrDefault(u => u.MaND == sessionUser.MaND && u.TrangThai);
            return user != null && (user.MaVaiTro == 1 || user.MaVaiTro == 2);
        }

        public static bool CoQuyenXem(QLBanVePTDLEntities db, tblHoaDon hd, tblNguoiDung sessionUser, string token)
        {
            if (hd == null)
            {
                return false;
            }

            return LaNhanVien(db, sessionUser)
                || LaChuDon(db, hd, sessionUser)
                || (!string.IsNullOrEmpty(hd.MaTruyCap) && SoSanhAnToan(token, hd.MaTruyCap));
        }
    }
}
