using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class ThongTinCho
    {
        public bool HopLe { get; set; }
        public string Hang { get; set; }
        public decimal Gia { get; set; }
        public int MaHangVe { get; set; }
    }

    public static class SoDoCho
    {
        public static string LayMaCho(string thongTinChoNgoi)
        {
            if (string.IsNullOrEmpty(thongTinChoNgoi))
            {
                return null;
            }
            string phanDau = thongTinChoNgoi.Split(new[] { '|', '·' })[0];
            return phanDau.Replace("Chỗ:", "").Trim();
        }

        public static string LamSachTuyen(string tuyenDuong)
        {
            return (tuyenDuong ?? "").Replace("→", "-").Trim();
        }

        public static string LamSachMoTaCho(string thongTinChoNgoi)
        {
            return (thongTinChoNgoi ?? "").Replace(" · ", " | ").Replace("·", " | ").Trim();
        }

        public static string XacDinhMauMayBay(tblChuyenDi chuyen)
        {
            string pt = ((chuyen != null ? chuyen.PhuongTien : "") ?? "").ToLowerInvariant();
            if (pt.Contains("a350"))
            {
                return "A350";
            }
            if (pt.Contains("787-10"))
            {
                return "B787-10";
            }
            if (pt.Contains("787"))
            {
                return "B787-9";
            }
            if (pt.Contains("e190") || pt.Contains("embraer"))
            {
                return "E190";
            }
            if (pt.Contains("a321"))
            {
                return "A321";
            }
            return "A320";
        }

        public static string XacDinhMauXeKhach(tblChuyenDi chuyen)
        {
            if (chuyen == null)
            {
                return "SLEEPER_40";
            }
            string txt = (((chuyen.PhuongTien ?? "") + " " + (chuyen.LoaiChuyen ?? "") + " " + (chuyen.TenChuyenDi ?? "")).ToLowerInvariant());
            if (txt.Contains("11 chỗ") || txt.Contains("massage"))
            {
                return "LIMO_11";
            }
            if (txt.Contains("tràng an") || (txt.Contains("ghế vip") && !txt.Contains("giường") && !txt.Contains("cabin")))
            {
                return "LIMO_20";
            }
            if (txt.Contains("cabin đôi") || (txt.Contains("cabin") && txt.Contains("24")) || txt.Contains("cao tốc"))
            {
                return "CABIN_24";
            }
            if (txt.Contains("cabin"))
            {
                return "CABIN_22";
            }
            if (txt.Contains("34") || txt.Contains("vip") || txt.Contains("limo"))
            {
                return "LIMO_34";
            }
            return "SLEEPER_40";
        }

        public static string XacDinhCauHinhTau(tblChuyenDi chuyen)
        {
            if (chuyen == null)
            {
                return "SE";
            }
            string sh = (chuyen.SoHieuChuyen ?? "").ToUpperInvariant();
            string pt = (chuyen.PhuongTien ?? "").ToLowerInvariant();
            if (sh.StartsWith("HP") || sh.StartsWith("SPT") || pt.Contains("hoa phượng") || pt.Contains("spt"))
            {
                return "HP";
            }
            if (sh.StartsWith("SP") || pt.Contains("sapa"))
            {
                return "SAPAVIP";
            }
            return "SE";
        }

        public static int TongSoChoTheoSoDo(tblChuyenDi chuyen)
        {
            if (chuyen == null)
            {
                return 0;
            }

            if (chuyen.MaLoaiPT == 1)
            {
                switch (XacDinhMauMayBay(chuyen))
                {
                    case "A350": return 261;
                    case "B787-10": return 267;
                    case "B787-9": return 262;
                    case "E190": return 98;
                    case "A321": return 201;
                    default: return chuyen.MaHang == 2 ? 180 : 176;
                }
            }

            if (chuyen.MaLoaiPT == 2)
            {
                switch (XacDinhCauHinhTau(chuyen))
                {
                    case "HP": return 162;
                    case "SAPAVIP": return 176;
                    default: return 240;
                }
            }

            switch (XacDinhMauXeKhach(chuyen))
            {
                case "LIMO_11": return 11;
                case "LIMO_20": return 20;
                case "CABIN_22": return 22;
                case "CABIN_24": return 24;
                case "LIMO_34": return 34;
                default: return 40;
            }
        }

        public static string MoTaCauHinhTau(tblChuyenDi chuyen)
        {
            switch (XacDinhCauHinhTau(chuyen))
            {
                case "HP": return "3 Toa (Ngồi mềm 64 & VIP 34)";
                case "SAPAVIP": return "5 Toa (Ngồi mềm, K6, K4, Cabin VIP)";
                default: return "5 Toa (Ngồi mềm, K6, K4)";
            }
        }

        public static int TinhSoChoTrongThucTe(tblChuyenDi chuyen, IEnumerable<string> ghesDaDat)
        {
            int tongCho = TongSoChoTheoSoDo(chuyen);
            if (tongCho <= 0 || ghesDaDat == null)
            {
                return tongCho;
            }

            int daDatHopLe = ghesDaDat
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(s => Tinh(chuyen, s).HopLe);

            return Math.Max(0, tongCho - daDatHopLe);
        }

        public static void DongBoDanhSach(QLBanVePTDLEntities db, IEnumerable<tblChuyenDi> danhSach)
        {
            if (db == null || danhSach == null)
            {
                return;
            }

            var list = danhSach.Where(c => c != null).ToList();
            if (list.Count == 0)
            {
                return;
            }

            var ids = list.Select(c => c.MaChuyenDi).Distinct().ToList();
            var gheDaDat = db.tblGhes
                .Where(g => ids.Contains(g.MaChuyenDi) && g.DaDat)
                .Select(g => new { g.MaChuyenDi, g.SoGhe })
                .ToList()
                .GroupBy(g => g.MaChuyenDi)
                .ToDictionary(gr => gr.Key, gr => gr.Select(x => x.SoGhe).ToList());

            foreach (var c in list)
            {
                List<string> daDat;
                if (!gheDaDat.TryGetValue(c.MaChuyenDi, out daDat))
                {
                    daDat = new List<string>();
                }
                c.SoChoTrong = TinhSoChoTrongThucTe(c, daDat);
            }
        }

        public static ThongTinCho Tinh(tblChuyenDi chuyen, string soCho)
        {
            ThongTinCho ketQua = new ThongTinCho { HopLe = false };
            if (chuyen == null || string.IsNullOrWhiteSpace(soCho))
            {
                return ketQua;
            }

            string maCho = soCho.Trim().ToUpperInvariant();
            if (chuyen.MaLoaiPT == 1)
            {
                return TinhMayBay(chuyen, maCho);
            }
            if (chuyen.MaLoaiPT == 2)
            {
                return TinhTauHoa(chuyen, maCho);
            }
            return TinhXeKhach(chuyen, maCho);
        }

        private static ThongTinCho TinhMayBay(tblChuyenDi chuyen, string soCho)
        {
            ThongTinCho ketQua = new ThongTinCho();
            if (soCho.Length < 2)
            {
                return ketQua;
            }

            string chu = soCho.Substring(soCho.Length - 1).ToUpperInvariant();
            int hang;
            if (!int.TryParse(soCho.Substring(0, soCho.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out hang) || hang < 1)
            {
                return ketQua;
            }

            string mau = XacDinhMauMayBay(chuyen);
            if (mau == "A350")
            {
                if (hang >= 1 && hang <= 8 && "ADGK".Contains(chu))
                {
                    return TaoCho(true, "Hạng Thương Gia", chuyen.GiaCoBan + 800000m, 2);
                }
                if (hang >= 10 && hang <= 14 && "ACDEFGHK".Contains(chu))
                {
                    return TaoCho(true, "Phổ Thông Đặc Biệt", chuyen.GiaCoBan + 350000m, 1);
                }
                if (hang >= 18 && hang <= 38 && "ABCDEGHJK".Contains(chu))
                {
                    return TaoCho(true, "Hạng Phổ Thông", chuyen.GiaCoBan, 1);
                }
                return ketQua;
            }

            if (mau == "B787-10" || mau == "B787-9")
            {
                int maxBiz = mau == "B787-10" ? 6 : 7;
                int maxRow = mau == "B787-10" ? 36 : 35;
                if (hang >= 1 && hang <= maxBiz && "ADGK".Contains(chu))
                {
                    return TaoCho(true, "Hạng Thương Gia", chuyen.GiaCoBan + 800000m, 2);
                }
                if (hang >= 10 && hang <= maxRow && "ABCDEGHJK".Contains(chu))
                {
                    return TaoCho(true, "Hạng Phổ Thông", chuyen.GiaCoBan, 1);
                }
                return ketQua;
            }

            if (mau == "E190")
            {
                if (hang >= 1 && hang <= 2 && "ADF".Contains(chu))
                {
                    return TaoCho(true, "Hạng Thương Gia", chuyen.GiaCoBan + 800000m, 2);
                }
                if (hang >= 3 && hang <= 25 && "ACDF".Contains(chu))
                {
                    return TaoCho(true, "Hạng Phổ Thông", chuyen.GiaCoBan, 1);
                }
                return ketQua;
            }

            if (mau == "A321")
            {
                if (hang >= 1 && hang <= 4 && "ACDF".Contains(chu))
                {
                    return TaoCho(true, "Hạng Thương Gia", chuyen.GiaCoBan + 800000m, 2);
                }
                if (hang >= 5 && hang <= 34 && "ABCDEF".Contains(chu))
                {
                    return TaoCho(true, "Hạng Phổ Thông", chuyen.GiaCoBan, 1);
                }
                if (hang == 35 && "ABCDE".Contains(chu))
                {
                    return TaoCho(true, "Hạng Phổ Thông", chuyen.GiaCoBan, 1);
                }
                return ketQua;
            }

            bool laVietjet = chuyen.MaHang == 2;
            if (laVietjet)
            {
                if (hang >= 1 && hang <= 2 && "ABCDEF".Contains(chu))
                {
                    return TaoCho(true, "Hạng Thương Gia", chuyen.GiaCoBan + 800000m, 2);
                }
                if (hang >= 3 && hang <= 30 && "ABCDEF".Contains(chu))
                {
                    return TaoCho(true, "Hạng Phổ Thông", chuyen.GiaCoBan, 1);
                }
                return ketQua;
            }

            if (hang >= 1 && hang <= 2 && "ACDF".Contains(chu))
            {
                return TaoCho(true, "Hạng Thương Gia", chuyen.GiaCoBan + 800000m, 2);
            }
            if (hang >= 3 && hang <= 30 && "ABCDEF".Contains(chu))
            {
                return TaoCho(true, "Hạng Phổ Thông", chuyen.GiaCoBan, 1);
            }
            return ketQua;
        }

        private static ThongTinCho TinhTauHoa(tblChuyenDi chuyen, string soCho)
        {
            ThongTinCho ketQua = new ThongTinCho();
            string[] phan = soCho.Split('-');
            if (phan.Length < 2 || !phan[0].StartsWith("T"))
            {
                return ketQua;
            }

            int toa;
            if (!int.TryParse(phan[0].Substring(1), out toa) || toa < 1 || toa > 5)
            {
                return ketQua;
            }

            string cauHinh = XacDinhCauHinhTau(chuyen);

            if (cauHinh == "HP")
            {
                int so;
                if (phan.Length != 2 || toa > 3 || !int.TryParse(phan[1], out so))
                {
                    return ketQua;
                }
                if (toa <= 2 && so >= 1 && so <= 64)
                {
                    return TaoCho(true, "Ngồi mềm điều hòa", chuyen.GiaCoBan, 3);
                }
                if (toa == 3 && so >= 1 && so <= 34)
                {
                    return TaoCho(true, "Toa VIP 2-1 Hoa Phượng", Math.Round(chuyen.GiaCoBan * 1.35m / 1000m) * 1000m, 3);
                }
                return ketQua;
            }

            if (cauHinh == "SAPAVIP")
            {
                if (toa == 1)
                {
                    int so;
                    if (phan.Length != 2 || !int.TryParse(phan[1], out so) || so < 1 || so > 64)
                    {
                        return ketQua;
                    }
                    return TaoCho(true, "Ngồi mềm điều hòa", chuyen.GiaCoBan, 3);
                }
                int khoang;
                int giuong;
                if (phan.Length != 3 || !phan[1].StartsWith("K") || !phan[2].StartsWith("G")
                    || !int.TryParse(phan[1].Substring(1), out khoang) || !int.TryParse(phan[2].Substring(1), out giuong)
                    || khoang < 1 || khoang > 7)
                {
                    return ketQua;
                }
                if (toa == 2 && giuong >= 1 && giuong <= 6)
                {
                    int tang = (giuong + 1) / 2;
                    decimal heSo = tang == 1 ? 1.4m : (tang == 2 ? 1.3m : 1.25m);
                    return TaoCho(true, "Giường khoang 6 tầng " + tang, Math.Round(chuyen.GiaCoBan * heSo / 1000m) * 1000m, 4);
                }
                if ((toa == 3 || toa == 4) && giuong >= 1 && giuong <= 4)
                {
                    int tang = (giuong + 1) / 2;
                    decimal heSo = tang == 1 ? 1.65m : 1.5m;
                    return TaoCho(true, "Giường khoang 4 ốp gỗ tầng " + tang, Math.Round(chuyen.GiaCoBan * heSo / 1000m) * 1000m, 4);
                }
                if (toa == 5 && giuong >= 1 && giuong <= 2)
                {
                    return TaoCho(true, "Cabin 2 Giường VIP Sapa", Math.Round(chuyen.GiaCoBan * 2.1m / 1000m) * 1000m, 4);
                }
                return ketQua;
            }

            if (toa <= 2)
            {
                int so;
                if (phan.Length != 2 || !int.TryParse(phan[1], out so) || so < 1 || so > 64)
                {
                    return ketQua;
                }
                return TaoCho(true, "Ngồi mềm điều hòa", chuyen.GiaCoBan, 3);
            }

            int k;
            int g;
            if (phan.Length != 3 || !phan[1].StartsWith("K") || !phan[2].StartsWith("G")
                || !int.TryParse(phan[1].Substring(1), out k) || !int.TryParse(phan[2].Substring(1), out g)
                || k < 1 || k > 7)
            {
                return ketQua;
            }

            int soGiuong = toa == 5 ? 4 : 6;
            if (g < 1 || g > soGiuong)
            {
                return ketQua;
            }

            int tangGiuong = (g + 1) / 2;
            decimal hs;
            if (toa == 5)
            {
                hs = tangGiuong == 1 ? 1.65m : 1.5m;
            }
            else
            {
                hs = tangGiuong == 1 ? 1.4m : (tangGiuong == 2 ? 1.3m : 1.25m);
            }

            string hangTen = (toa == 5 ? "Giường khoang 4 tầng " : "Giường khoang 6 tầng ") + tangGiuong;
            return TaoCho(true, hangTen, Math.Round(chuyen.GiaCoBan * hs / 1000m) * 1000m, 4);
        }

        private static ThongTinCho TinhXeKhach(tblChuyenDi chuyen, string soCho)
        {
            ThongTinCho ketQua = new ThongTinCho();
            if (soCho.Length != 3 || (soCho[0] != 'A' && soCho[0] != 'B'))
            {
                return ketQua;
            }

            int so;
            if (!int.TryParse(soCho.Substring(1), out so) || so < 1)
            {
                return ketQua;
            }

            string mau = XacDinhMauXeKhach(chuyen);
            bool tangDuoi = soCho[0] == 'A';

            if (mau == "LIMO_11")
            {
                if (!tangDuoi || so > 11)
                {
                    return ketQua;
                }
                string h = so <= 2 ? "Ghế Khoang Lái Limousine" : (so <= 8 ? "Ghế Massage VIP Giữa Xe" : "Ghế Thương Gia Băng Sau");
                return TaoCho(true, h, chuyen.GiaCoBan, 7);
            }

            if (mau == "LIMO_20")
            {
                if (!tangDuoi || so > 20)
                {
                    return ketQua;
                }
                return TaoCho(true, "Ghế VIP Cao Tốc 2-1", chuyen.GiaCoBan, 7);
            }

            if (mau == "CABIN_22")
            {
                if (so > 11)
                {
                    return ketQua;
                }
                return TaoCho(true, tangDuoi ? "Cabin Royal Tầng Dưới" : "Cabin Royal Tầng Trên", chuyen.GiaCoBan, 7);
            }

            if (mau == "CABIN_24")
            {
                if (so > 12)
                {
                    return ketQua;
                }
                return TaoCho(true, tangDuoi ? "Cabin VIP Tầng Dưới" : "Cabin VIP Tầng Trên", chuyen.GiaCoBan, 7);
            }

            if (mau == "LIMO_34")
            {
                if (so > 17)
                {
                    return ketQua;
                }
                return TaoCho(true, tangDuoi ? "Giường Limousine Tầng Dưới" : "Giường Limousine Tầng Trên", chuyen.GiaCoBan, tangDuoi ? 5 : 6);
            }

            if (so > 20)
            {
                return ketQua;
            }
            return TaoCho(true, tangDuoi ? "Giường tầng dưới" : "Giường tầng trên", chuyen.GiaCoBan, tangDuoi ? 5 : 6);
        }

        private static ThongTinCho TaoCho(bool hopLe, string hang, decimal gia, int maHangVe)
        {
            return new ThongTinCho
            {
                HopLe = hopLe,
                Hang = hang,
                Gia = gia,
                MaHangVe = maHangVe
            };
        }
    }
}
