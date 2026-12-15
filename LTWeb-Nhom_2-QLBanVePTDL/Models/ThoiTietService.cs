using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class ToaDoDiaDiem
    {
        public double ViDo { get; set; }
        public double KinhDo { get; set; }
        public string Ten { get; set; }

        public ToaDoDiaDiem(double viDo, double kinhDo, string ten)
        {
            ViDo = viDo;
            KinhDo = kinhDo;
            Ten = ten;
        }
    }

    public class ThoiTietItem
    {
        public string MaDiaDiem { get; set; }
        public string TenDiaDiem { get; set; }
        public double NhietDo { get; set; }
        public int NhietDoTron { get; set; }
        public int WeatherCode { get; set; }
        public bool LaBanNgay { get; set; }
        public string MoTa { get; set; }
        public string Icon { get; set; }
        public string Tone { get; set; }
        public string CapNhatLuc { get; set; }
    }

    public class ThoiTietService
    {
        private sealed class CacheEntry
        {
            public ThoiTietItem DuLieu { get; set; }
            public DateTime HetHanUtc { get; set; }
        }

        private const int SoLuongToiDaMoiLanGoi = 30;
        private const int SoMaToiDaMoiYeuCau = 70;
        private static readonly TimeSpan ThoiGianCacheThanhCong = TimeSpan.FromMinutes(20);
        private static readonly TimeSpan ThoiGianCacheLoi = TimeSpan.FromMinutes(2);
        private static readonly Regex CodePattern = new Regex("^[A-Z]{2,5}$", RegexOptions.Compiled);
        private static readonly HttpClient Http = TaoHttpClient();

        public static readonly ThoiTietService MacDinh = new ThoiTietService();

        public static readonly IReadOnlyDictionary<string, ToaDoDiaDiem> BanDoToaDo =
            new Dictionary<string, ToaDoDiaDiem>(StringComparer.OrdinalIgnoreCase)
            {
                { "AGI", new ToaDoDiaDiem(10.3864, 105.4352, "An Giang") },
                { "BDU", new ToaDoDiaDiem(10.9804, 106.6519, "Bình Dương") },
                { "BGI", new ToaDoDiaDiem(21.2731, 106.1946, "Bắc Giang") },
                { "BKA", new ToaDoDiaDiem(22.1470, 105.8348, "Bắc Kạn") },
                { "BLI", new ToaDoDiaDiem(9.2941, 105.7216, "Bạc Liêu") },
                { "BMV", new ToaDoDiaDiem(12.6667, 108.0500, "Đắk Lắk (Buôn Ma Thuột)") },
                { "BNI", new ToaDoDiaDiem(21.1861, 106.0763, "Bắc Ninh") },
                { "BPH", new ToaDoDiaDiem(11.5350, 106.8832, "Bình Phước") },
                { "BTR", new ToaDoDiaDiem(10.2434, 106.3756, "Bến Tre") },
                { "BVT", new ToaDoDiaDiem(10.3460, 107.0843, "Bà Rịa - Vũng Tàu") },
                { "CAH", new ToaDoDiaDiem(9.1768, 105.1524, "Cà Mau") },
                { "CBA", new ToaDoDiaDiem(22.6657, 106.2579, "Cao Bằng") },
                { "CXR", new ToaDoDiaDiem(12.2388, 109.1967, "Nha Trang (Khánh Hòa)") },
                { "DAD", new ToaDoDiaDiem(16.0544, 108.2022, "Đà Nẵng") },
                { "DIN", new ToaDoDiaDiem(21.3860, 103.0230, "Điện Biên") },
                { "DLI", new ToaDoDiaDiem(11.9404, 108.4583, "Đà Lạt (Lâm Đồng)") },
                { "DNA", new ToaDoDiaDiem(10.9574, 106.8427, "Đồng Nai (Biên Hòa)") },
                { "DNO", new ToaDoDiaDiem(12.0042, 107.6907, "Đắk Nông") },
                { "DTH", new ToaDoDiaDiem(10.4602, 105.6329, "Đồng Tháp") },
                { "HAN", new ToaDoDiaDiem(21.0285, 105.8542, "Hà Nội") },
                { "HBI", new ToaDoDiaDiem(20.8172, 105.3376, "Hòa Bình") },
                { "HDG", new ToaDoDiaDiem(20.9373, 106.3146, "Hải Dương") },
                { "HGA", new ToaDoDiaDiem(9.7845, 105.4701, "Hậu Giang") },
                { "HGI", new ToaDoDiaDiem(22.8233, 104.9836, "Hà Giang") },
                { "HNA", new ToaDoDiaDiem(20.5411, 105.9139, "Hà Nam") },
                { "HOI", new ToaDoDiaDiem(15.8801, 108.3380, "Hội An") },
                { "HPH", new ToaDoDiaDiem(20.8449, 106.6881, "Hải Phòng") },
                { "HTI", new ToaDoDiaDiem(18.3428, 105.9057, "Hà Tĩnh") },
                { "HUI", new ToaDoDiaDiem(16.4637, 107.5909, "Huế") },
                { "HYE", new ToaDoDiaDiem(20.6464, 106.0511, "Hưng Yên") },
                { "KTU", new ToaDoDiaDiem(14.3545, 108.0076, "Kon Tum") },
                { "LAN", new ToaDoDiaDiem(10.5359, 106.4137, "Long An") },
                { "LCA", new ToaDoDiaDiem(22.4856, 103.9707, "Lào Cai") },
                { "LCH", new ToaDoDiaDiem(22.3964, 103.4582, "Lai Châu") },
                { "LSN", new ToaDoDiaDiem(21.8537, 106.7615, "Lạng Sơn") },
                { "LTH", new ToaDoDiaDiem(10.7796, 106.9539, "Long Thành (Đồng Nai)") },
                { "NBI", new ToaDoDiaDiem(20.2506, 105.9745, "Ninh Bình") },
                { "NDI", new ToaDoDiaDiem(20.4388, 106.1621, "Nam Định") },
                { "NHA", new ToaDoDiaDiem(12.2481, 109.1869, "Nha Trang") },
                { "NTH", new ToaDoDiaDiem(11.5643, 108.9886, "Ninh Thuận") },
                { "PHT", new ToaDoDiaDiem(10.9289, 108.1021, "Phan Thiết (Bình Thuận)") },
                { "PQC", new ToaDoDiaDiem(10.2270, 103.9571, "Phú Quốc") },
                { "PTH", new ToaDoDiaDiem(21.3227, 105.4020, "Phú Thọ") },
                { "PXU", new ToaDoDiaDiem(13.9833, 108.0000, "Gia Lai (Pleiku)") },
                { "QNG", new ToaDoDiaDiem(15.1205, 108.7923, "Quảng Ngãi") },
                { "QNI", new ToaDoDiaDiem(20.9599, 107.0425, "Quảng Ninh (Hạ Long)") },
                { "QTR", new ToaDoDiaDiem(16.8163, 107.1003, "Quảng Trị") },
                { "SGN", new ToaDoDiaDiem(10.8231, 106.6297, "TP. Hồ Chí Minh") },
                { "SLA", new ToaDoDiaDiem(21.3256, 103.9188, "Sơn La") },
                { "STR", new ToaDoDiaDiem(9.6037, 105.9800, "Sóc Trăng") },
                { "TBB", new ToaDoDiaDiem(13.0955, 109.3209, "Phú Yên (Tuy Hòa)") },
                { "TBI", new ToaDoDiaDiem(20.4463, 106.3366, "Thái Bình") },
                { "TGI", new ToaDoDiaDiem(10.3600, 106.3600, "Tiền Giang") },
                { "THD", new ToaDoDiaDiem(19.8067, 105.7852, "Thanh Hóa") },
                { "TNG", new ToaDoDiaDiem(21.5942, 105.8482, "Thái Nguyên") },
                { "TNI", new ToaDoDiaDiem(11.3100, 106.0983, "Tây Ninh") },
                { "TQU", new ToaDoDiaDiem(21.8236, 105.2142, "Tuyên Quang") },
                { "TVI", new ToaDoDiaDiem(9.9347, 106.3453, "Trà Vinh") },
                { "UIH", new ToaDoDiaDiem(13.7820, 109.2197, "Quy Nhơn (Bình Định)") },
                { "VCA", new ToaDoDiaDiem(10.0452, 105.7469, "Cần Thơ") },
                { "VCL", new ToaDoDiaDiem(15.4060, 108.7056, "Quảng Nam (Chu Lai)") },
                { "VCS", new ToaDoDiaDiem(8.6833, 106.6000, "Côn Đảo") },
                { "VDH", new ToaDoDiaDiem(17.4689, 106.6223, "Quảng Bình (Đồng Hới)") },
                { "VDO", new ToaDoDiaDiem(21.1178, 107.4142, "Vân Đồn (Quảng Ninh)") },
                { "VII", new ToaDoDiaDiem(18.6796, 105.6813, "Nghệ An (Vinh)") },
                { "VKG", new ToaDoDiaDiem(10.0125, 105.0809, "Kiên Giang (Rạch Giá)") },
                { "VLO", new ToaDoDiaDiem(10.2537, 105.9722, "Vĩnh Long") },
                { "VPH", new ToaDoDiaDiem(21.3089, 105.6049, "Vĩnh Phúc") },
                { "YBA", new ToaDoDiaDiem(21.7168, 104.8986, "Yên Bái") }
            };

        private readonly object _cacheLock = new object();
        private readonly Dictionary<string, CacheEntry> _cache = new Dictionary<string, CacheEntry>(StringComparer.OrdinalIgnoreCase);
        private readonly Func<string, string> _taiJson;
        private readonly Func<DateTime> _bayGioUtc;

        public ThoiTietService() : this(TaiJsonMacDinh, () => DateTime.UtcNow)
        {
        }

        public ThoiTietService(Func<string, string> taiJson, Func<DateTime> bayGioUtc)
        {
            _taiJson = taiJson ?? TaiJsonMacDinh;
            _bayGioUtc = bayGioUtc ?? (() => DateTime.UtcNow);
        }

        private static HttpClient TaoHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(4)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("VietTravelHub/1.0");
            return client;
        }

        private static string TaiJsonMacDinh(string url)
        {
            return Http.GetStringAsync(url).ConfigureAwait(false).GetAwaiter().GetResult();
        }

        public Dictionary<string, ThoiTietItem> LayThoiTiet(IEnumerable<string> codes)
        {
            var ketQua = new Dictionary<string, ThoiTietItem>(StringComparer.OrdinalIgnoreCase);
            if (codes == null)
            {
                return ketQua;
            }

            var hopLe = codes
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c.Trim().ToUpperInvariant())
                .Where(c => CodePattern.IsMatch(c) && BanDoToaDo.ContainsKey(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(SoMaToiDaMoiYeuCau)
                .ToList();

            if (hopLe.Count == 0)
            {
                return ketQua;
            }

            DateTime nowUtc = _bayGioUtc();
            var canTai = new List<string>();

            lock (_cacheLock)
            {
                foreach (string ma in hopLe)
                {
                    CacheEntry entry;
                    if (_cache.TryGetValue(ma, out entry) && entry.HetHanUtc > nowUtc)
                    {
                        if (entry.DuLieu != null)
                        {
                            ketQua[ma] = entry.DuLieu;
                        }
                    }
                    else
                    {
                        canTai.Add(ma);
                    }
                }
            }

            for (int i = 0; i < canTai.Count; i += SoLuongToiDaMoiLanGoi)
            {
                var lo = canTai.Skip(i).Take(SoLuongToiDaMoiLanGoi).ToList();
                var vuaTai = TaiLoOpenMeteo(lo);

                DateTime hetHanThanhCong = _bayGioUtc().Add(ThoiGianCacheThanhCong);
                DateTime hetHanLoi = _bayGioUtc().Add(ThoiGianCacheLoi);

                lock (_cacheLock)
                {
                    foreach (string ma in lo)
                    {
                        ThoiTietItem item;
                        if (vuaTai.TryGetValue(ma, out item) && item != null)
                        {
                            _cache[ma] = new CacheEntry { DuLieu = item, HetHanUtc = hetHanThanhCong };
                            ketQua[ma] = item;
                        }
                        else
                        {
                            CacheEntry cu;
                            if (_cache.TryGetValue(ma, out cu) && cu.DuLieu != null)
                            {
                                cu.HetHanUtc = hetHanLoi;
                                ketQua[ma] = cu.DuLieu;
                            }
                            else
                            {
                                _cache[ma] = new CacheEntry { DuLieu = null, HetHanUtc = hetHanLoi };
                            }
                        }
                    }
                }
            }

            return ketQua;
        }

        private Dictionary<string, ThoiTietItem> TaiLoOpenMeteo(List<string> maList)
        {
            var ketQua = new Dictionary<string, ThoiTietItem>(StringComparer.OrdinalIgnoreCase);
            if (maList == null || maList.Count == 0)
            {
                return ketQua;
            }

            string url = TaoUrlOpenMeteo(maList);
            try
            {
                string json = _taiJson(url);
                return PhanTichPhanHoi(maList, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("ThoiTietService Open-Meteo error: " + ex.Message);
                return ketQua;
            }
        }

        public static string TaoUrlOpenMeteo(IList<string> maList)
        {
            string lats = string.Join(",", maList.Select(m => BanDoToaDo[m].ViDo.ToString("0.####", CultureInfo.InvariantCulture)));
            string lons = string.Join(",", maList.Select(m => BanDoToaDo[m].KinhDo.ToString("0.####", CultureInfo.InvariantCulture)));
            return "https://api.open-meteo.com/v1/forecast"
                + "?latitude=" + lats
                + "&longitude=" + lons
                + "&current=temperature_2m,weather_code,is_day"
                + "&timezone=Asia%2FBangkok";
        }

        public static Dictionary<string, ThoiTietItem> PhanTichPhanHoi(IList<string> maList, string json)
        {
            var ketQua = new Dictionary<string, ThoiTietItem>(StringComparer.OrdinalIgnoreCase);
            if (maList == null || maList.Count == 0 || string.IsNullOrWhiteSpace(json))
            {
                return ketQua;
            }

            JToken root = JToken.Parse(json);
            List<JObject> items = new List<JObject>();
            if (root is JArray arr)
            {
                foreach (JToken t in arr)
                {
                    if (t is JObject o) items.Add(o);
                }
            }
            else if (root is JObject single)
            {
                items.Add(single);
            }

            int count = Math.Min(maList.Count, items.Count);
            for (int i = 0; i < count; i++)
            {
                string ma = maList[i];
                JObject current = items[i]["current"] as JObject;
                if (current == null || current["temperature_2m"] == null)
                {
                    continue;
                }

                double temp = current["temperature_2m"].Value<double>();
                if (double.IsNaN(temp) || double.IsInfinity(temp) || temp < -30 || temp > 60)
                {
                    continue;
                }

                int wmo = current["weather_code"] != null ? current["weather_code"].Value<int>() : -1;
                bool laBanNgay = current["is_day"] == null || current["is_day"].Value<int>() == 1;
                string timeRaw = current["time"] != null ? current["time"].Value<string>() : "";
                string capNhat = DinhDangGioCapNhat(timeRaw);

                string moTa;
                string icon;
                string tone;
                GiaiMaWmo(wmo, laBanNgay, out moTa, out icon, out tone);

                ketQua[ma] = new ThoiTietItem
                {
                    MaDiaDiem = ma,
                    TenDiaDiem = BanDoToaDo.ContainsKey(ma) ? BanDoToaDo[ma].Ten : ma,
                    NhietDo = Math.Round(temp, 1, MidpointRounding.AwayFromZero),
                    NhietDoTron = (int)Math.Round(temp, 0, MidpointRounding.AwayFromZero),
                    WeatherCode = wmo,
                    LaBanNgay = laBanNgay,
                    MoTa = moTa,
                    Icon = icon,
                    Tone = tone,
                    CapNhatLuc = capNhat
                };
            }

            return ketQua;
        }

        private static string DinhDangGioCapNhat(string isoTime)
        {
            if (string.IsNullOrWhiteSpace(isoTime))
            {
                return "";
            }
            DateTime dt;
            if (DateTime.TryParse(isoTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            {
                return dt.ToString("HH:mm", CultureInfo.InvariantCulture);
            }
            return "";
        }

        public static void GiaiMaWmo(int code, bool laBanNgay, out string moTa, out string icon, out string tone)
        {
            switch (code)
            {
                case 0:
                    moTa = laBanNgay ? "Trời quang" : "Đêm quang đãng";
                    icon = laBanNgay ? "bi-sun-fill" : "bi-moon-stars-fill";
                    tone = laBanNgay ? "warm" : "night";
                    return;
                case 1:
                case 2:
                    moTa = "Ít mây";
                    icon = laBanNgay ? "bi-cloud-sun-fill" : "bi-cloud-moon-fill";
                    tone = laBanNgay ? "warm" : "night";
                    return;
                case 3:
                    moTa = "Nhiều mây";
                    icon = "bi-clouds-fill";
                    tone = "neutral";
                    return;
                case 45:
                case 48:
                    moTa = "Sương mù";
                    icon = "bi-cloud-fog2-fill";
                    tone = "cool";
                    return;
                case 51:
                case 53:
                case 55:
                case 56:
                case 57:
                    moTa = "Mưa phùn";
                    icon = "bi-cloud-drizzle-fill";
                    tone = "rain";
                    return;
                case 61:
                case 63:
                case 66:
                case 80:
                case 81:
                    moTa = "Có mưa";
                    icon = "bi-cloud-rain-fill";
                    tone = "rain";
                    return;
                case 65:
                case 67:
                case 82:
                    moTa = "Mưa lớn";
                    icon = "bi-cloud-rain-heavy-fill";
                    tone = "rain";
                    return;
                case 71:
                case 73:
                case 75:
                case 77:
                case 85:
                case 86:
                    moTa = "Có tuyết";
                    icon = "bi-snow2";
                    tone = "cool";
                    return;
                case 95:
                case 96:
                case 99:
                    moTa = "Dông sét";
                    icon = "bi-cloud-lightning-rain-fill";
                    tone = "storm";
                    return;
                default:
                    moTa = "Thời tiết ổn định";
                    icon = "bi-thermometer-half";
                    tone = "neutral";
                    return;
            }
        }
    }
}
