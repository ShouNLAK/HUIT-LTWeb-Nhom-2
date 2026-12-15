using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class VnpayConfig
    {
        private static readonly string[] KhoaBatBuoc =
        {
            "VnpTmnCode",
            "VnpHashSecret",
            "VnpUrl",
            "VnpApiUrl"
        };

        public string TmnCode { get; set; }
        public string HashSecret { get; set; }
        public string PayUrl { get; set; }
        public string ApiUrl { get; set; }

        public static VnpayConfig Doc(NameValueCollection appSettings, out List<string> khoaThieu)
        {
            khoaThieu = new List<string>();
            foreach (string khoa in KhoaBatBuoc)
            {
                if (appSettings == null || string.IsNullOrWhiteSpace(appSettings[khoa]))
                {
                    khoaThieu.Add(khoa);
                }
            }

            if (khoaThieu.Count > 0)
            {
                return null;
            }

            return new VnpayConfig
            {
                TmnCode = appSettings["VnpTmnCode"].Trim(),
                HashSecret = appSettings["VnpHashSecret"].Trim(),
                PayUrl = appSettings["VnpUrl"].Trim(),
                ApiUrl = appSettings["VnpApiUrl"].Trim()
            };
        }
    }

    public class VnpayClient : IVnpayApi
    {
        private const string VnpayVersion = "2.1.0";
        private const string DinhDangNgay = "yyyyMMddHHmmss";
        private const int HttpTimeoutMs = 15000;

        private static readonly Dictionary<string, string> BangMaPhanHoi = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "00", "Giao dịch thành công" },
            { "07", "Trừ tiền thành công, giao dịch bị nghi ngờ" },
            { "09", "Thẻ/tài khoản chưa đăng ký Internet Banking" },
            { "10", "Xác thực thông tin thẻ sai quá 3 lần" },
            { "11", "Hết hạn chờ thanh toán" },
            { "12", "Thẻ/tài khoản bị khoá" },
            { "13", "Nhập sai OTP" },
            { "24", "Bạn đã huỷ giao dịch" },
            { "51", "Tài khoản không đủ số dư" },
            { "65", "Vượt hạn mức giao dịch trong ngày" },
            { "75", "Ngân hàng đang bảo trì" },
            { "79", "Nhập sai mật khẩu thanh toán quá số lần quy định" }
        };

        private readonly VnpayConfig _cfg;
        private readonly Func<string, string, string> _guiJson;

        public VnpayClient(VnpayConfig cfg, Func<string, string, string> guiJson = null)
        {
            if (cfg == null)
            {
                throw new ArgumentNullException(nameof(cfg));
            }

            _cfg = cfg;
            _guiJson = guiJson ?? GuiJsonMacDinh;
        }

        public static VnpayClient TuCauHinh()
        {
            List<string> khoaThieu;
            VnpayConfig cfg = VnpayConfig.Doc(ConfigurationManager.AppSettings, out khoaThieu);
            return cfg == null ? null : new VnpayClient(cfg);
        }

        public static string HmacSha512(string key, string data)
        {
            byte[] keyBytes = Encoding.UTF8.GetBytes(key ?? string.Empty);
            byte[] dataBytes = Encoding.UTF8.GetBytes(data ?? string.Empty);
            using (var hmac = new HMACSHA512(keyBytes))
            {
                byte[] hash = hmac.ComputeHash(dataBytes);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                }
                return sb.ToString();
            }
        }

        public string TaoUrlThanhToan(
            string txnRef,
            decimal soTien,
            string orderInfo,
            string bankCode,
            string ip,
            string returnUrl,
            DateTime createDate,
            DateTime expireDate)
        {
            var thamSo = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                { "vnp_Version", VnpayVersion },
                { "vnp_Command", "pay" },
                { "vnp_TmnCode", _cfg.TmnCode },
                { "vnp_Amount", DinhDangSoTien(soTien) },
                { "vnp_CurrCode", "VND" },
                { "vnp_TxnRef", txnRef ?? string.Empty },
                { "vnp_OrderInfo", BoDau(orderInfo) },
                { "vnp_OrderType", "other" },
                { "vnp_Locale", "vn" },
                { "vnp_ReturnUrl", returnUrl ?? string.Empty },
                { "vnp_IpAddr", string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim() },
                { "vnp_CreateDate", createDate.ToString(DinhDangNgay, CultureInfo.InvariantCulture) },
                { "vnp_ExpireDate", expireDate.ToString(DinhDangNgay, CultureInfo.InvariantCulture) }
            };

            if (!string.IsNullOrWhiteSpace(bankCode))
            {
                thamSo["vnp_BankCode"] = bankCode.Trim();
            }

            string queryString = NoiChuoiQuery(thamSo);
            string secureHash = HmacSha512(_cfg.HashSecret, queryString);
            string sep = _cfg.PayUrl.Contains("?") ? "&" : "?";
            return _cfg.PayUrl + sep + queryString + "&vnp_SecureHash=" + secureHash;
        }

        public bool KiemChuKy(NameValueCollection query)
        {
            if (query == null)
            {
                return false;
            }

            string chuKyNhan = query["vnp_SecureHash"];
            if (string.IsNullOrWhiteSpace(chuKyNhan))
            {
                return false;
            }

            var thamSo = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (string key in query.AllKeys)
            {
                if (key == null || !key.StartsWith("vnp_", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (string.Equals(key, "vnp_SecureHash", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(key, "vnp_SecureHashType", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string val = query[key];
                if (!string.IsNullOrEmpty(val))
                {
                    thamSo[key] = val;
                }
            }

            if (thamSo.Count == 0)
            {
                return false;
            }

            string signData = NoiChuoiQuery(thamSo);
            string chuKyKyVong = HmacSha512(_cfg.HashSecret, signData);
            return DonHangService.SoSanhAnToan(chuKyKyVong.ToLowerInvariant(), chuKyNhan.Trim().ToLowerInvariant());
        }

        public KetQuaTruyVan DocKetQuaTuQuery(NameValueCollection query)
        {
            if (query == null)
            {
                return new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.ThatBai,
                    ThongBao = MoTaMaPhanHoi(null)
                };
            }

            string responseCode = query["vnp_ResponseCode"] ?? string.Empty;
            string transactionStatus = query["vnp_TransactionStatus"] ?? string.Empty;
            bool thanhCong = string.Equals(responseCode, "00", StringComparison.Ordinal) &&
                             string.Equals(transactionStatus, "00", StringComparison.Ordinal);

            return new KetQuaTruyVan
            {
                TrangThai = thanhCong ? TrangThaiTruyVan.ThanhCong : TrangThaiTruyVan.ThatBai,
                SoTien = ParseSoTien(query["vnp_Amount"]),
                MaGDCong = query["vnp_TransactionNo"] ?? string.Empty,
                MaNganHang = query["vnp_BankCode"] ?? string.Empty,
                MaPhanHoi = responseCode,
                DuLieuTho = DinhDangQueryTho(query),
                ThongBao = thanhCong || responseCode != "00" ? MoTaMaPhanHoi(responseCode) : "Giao dịch không thành công"
            };
        }

        public KetQuaTruyVan TruyVan(string txnRef, DateTime ngayTaoGiaoDich, string orderInfo, string ip)
        {
            string requestId = Guid.NewGuid().ToString("N");
            string transactionDate = ngayTaoGiaoDich.ToString(DinhDangNgay, CultureInfo.InvariantCulture);
            string createDate = DateTime.Now.ToString(DinhDangNgay, CultureInfo.InvariantCulture);
            string ipAddr = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
            string cleanOrderInfo = BoDau(orderInfo);
            string safeTxnRef = txnRef ?? string.Empty;

            string signData = string.Join("|",
                requestId,
                VnpayVersion,
                "querydr",
                _cfg.TmnCode,
                safeTxnRef,
                transactionDate,
                createDate,
                ipAddr,
                cleanOrderInfo);

            string body = JsonConvert.SerializeObject(new
            {
                vnp_RequestId = requestId,
                vnp_Version = VnpayVersion,
                vnp_Command = "querydr",
                vnp_TmnCode = _cfg.TmnCode,
                vnp_TxnRef = safeTxnRef,
                vnp_OrderInfo = cleanOrderInfo,
                vnp_TransactionDate = transactionDate,
                vnp_CreateDate = createDate,
                vnp_IpAddr = ipAddr,
                vnp_SecureHash = HmacSha512(_cfg.HashSecret, signData)
            });

            string phanHoi;
            try
            {
                phanHoi = _guiJson(_cfg.ApiUrl, body);
            }
            catch (Exception ex)
            {
                return new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.KhongRo,
                    ThongBao = "Lỗi kết nối VNPAY: " + ex.Message
                };
            }

            return PhanTichPhanHoiTruyVan(phanHoi);
        }

        public KetQuaHoan HoanTien(
            string txnRef,
            decimal soTien,
            bool toanPhan,
            string maGDCong,
            DateTime ngayTaoGiaoDich,
            string nguoiTao,
            string orderInfo,
            string ip)
        {
            string requestId = Guid.NewGuid().ToString("N");
            string transactionType = toanPhan ? "02" : "03";
            string amount = DinhDangSoTien(soTien);
            string transactionDate = ngayTaoGiaoDich.ToString(DinhDangNgay, CultureInfo.InvariantCulture);
            string createDate = DateTime.Now.ToString(DinhDangNgay, CultureInfo.InvariantCulture);
            string ipAddr = string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip.Trim();
            string cleanOrderInfo = BoDau(orderInfo);
            string safeTxnRef = txnRef ?? string.Empty;
            string safeTransactionNo = maGDCong ?? string.Empty;
            string safeCreateBy = nguoiTao ?? string.Empty;

            string signData = string.Join("|",
                requestId,
                VnpayVersion,
                "refund",
                _cfg.TmnCode,
                transactionType,
                safeTxnRef,
                amount,
                safeTransactionNo,
                transactionDate,
                safeCreateBy,
                createDate,
                ipAddr,
                cleanOrderInfo);

            string body = JsonConvert.SerializeObject(new
            {
                vnp_RequestId = requestId,
                vnp_Version = VnpayVersion,
                vnp_Command = "refund",
                vnp_TmnCode = _cfg.TmnCode,
                vnp_TransactionType = transactionType,
                vnp_TxnRef = safeTxnRef,
                vnp_Amount = amount,
                vnp_TransactionNo = safeTransactionNo,
                vnp_TransactionDate = transactionDate,
                vnp_CreateBy = safeCreateBy,
                vnp_CreateDate = createDate,
                vnp_IpAddr = ipAddr,
                vnp_OrderInfo = cleanOrderInfo,
                vnp_SecureHash = HmacSha512(_cfg.HashSecret, signData)
            });

            string phanHoi;
            try
            {
                phanHoi = _guiJson(_cfg.ApiUrl, body);
            }
            catch (Exception ex)
            {
                return new KetQuaHoan
                {
                    ThanhCong = false,
                    KhongRo = true,
                    ThongBao = "Lỗi kết nối VNPAY: " + ex.Message
                };
            }

            return PhanTichPhanHoiHoan(phanHoi);
        }

        public KetQuaTruyVan PhanTichPhanHoiTruyVan(string json)
        {
            JObject obj = ParseJsonAnToan(json);
            if (obj == null)
            {
                return new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.KhongRo,
                    DuLieuTho = json,
                    ThongBao = "Phản hồi JSON từ VNPAY không hợp lệ"
                };
            }

            string responseCode = LayChuoi(obj, "vnp_ResponseCode");
            string transactionStatus = LayChuoi(obj, "vnp_TransactionStatus");
            string message = LayChuoi(obj, "vnp_Message");

            string signData = string.Join("|",
                LayChuoi(obj, "vnp_ResponseId"),
                LayChuoi(obj, "vnp_Command"),
                responseCode,
                message,
                LayChuoi(obj, "vnp_TmnCode"),
                LayChuoi(obj, "vnp_TxnRef"),
                LayChuoi(obj, "vnp_Amount"),
                LayChuoi(obj, "vnp_BankCode"),
                LayChuoi(obj, "vnp_PayDate"),
                LayChuoi(obj, "vnp_TransactionNo"),
                LayChuoi(obj, "vnp_TransactionType"),
                transactionStatus,
                LayChuoi(obj, "vnp_OrderInfo"),
                LayChuoi(obj, "vnp_PromotionCode"),
                LayChuoi(obj, "vnp_PromotionAmount"));

            if (!KiemChuKyJson(obj, signData))
            {
                return new KetQuaTruyVan
                {
                    TrangThai = TrangThaiTruyVan.KhongRo,
                    MaPhanHoi = responseCode,
                    DuLieuTho = json,
                    ThongBao = "Chữ ký phản hồi VNPAY không hợp lệ"
                };
            }

            return new KetQuaTruyVan
            {
                TrangThai = PhanLoai(responseCode, transactionStatus),
                SoTien = ParseSoTien(LayChuoi(obj, "vnp_Amount")),
                MaGDCong = LayChuoi(obj, "vnp_TransactionNo"),
                MaNganHang = LayChuoi(obj, "vnp_BankCode"),
                MaPhanHoi = responseCode,
                DuLieuTho = json,
                ThongBao = !string.IsNullOrEmpty(message) ? message : MoTaMaPhanHoi(responseCode)
            };
        }

        public KetQuaHoan PhanTichPhanHoiHoan(string json)
        {
            JObject obj = ParseJsonAnToan(json);
            if (obj == null)
            {
                return new KetQuaHoan
                {
                    ThanhCong = false,
                    KhongRo = true,
                    DuLieuTho = json,
                    ThongBao = "Phản hồi JSON từ VNPAY không hợp lệ"
                };
            }

            string responseCode = LayChuoi(obj, "vnp_ResponseCode");
            string message = LayChuoi(obj, "vnp_Message");

            string signData = string.Join("|",
                LayChuoi(obj, "vnp_ResponseId"),
                LayChuoi(obj, "vnp_Command"),
                responseCode,
                message,
                LayChuoi(obj, "vnp_TmnCode"),
                LayChuoi(obj, "vnp_TxnRef"),
                LayChuoi(obj, "vnp_Amount"),
                LayChuoi(obj, "vnp_BankCode"),
                LayChuoi(obj, "vnp_PayDate"),
                LayChuoi(obj, "vnp_TransactionNo"),
                LayChuoi(obj, "vnp_TransactionType"),
                LayChuoi(obj, "vnp_TransactionStatus"),
                LayChuoi(obj, "vnp_OrderInfo"));

            if (!KiemChuKyJson(obj, signData))
            {
                return new KetQuaHoan
                {
                    ThanhCong = false,
                    KhongRo = true,
                    MaPhanHoi = responseCode,
                    DuLieuTho = json,
                    ThongBao = "Chữ ký phản hồi VNPAY không hợp lệ"
                };
            }

            return new KetQuaHoan
            {
                ThanhCong = string.Equals(responseCode, "00", StringComparison.Ordinal),
                KhongRo = responseCode == "94" || responseCode == "99",
                MaGDCong = LayChuoi(obj, "vnp_TransactionNo"),
                MaPhanHoi = responseCode,
                DuLieuTho = json,
                ThongBao = !string.IsNullOrEmpty(message) ? message : MoTaMaPhanHoi(responseCode)
            };
        }

        public static TrangThaiTruyVan PhanLoai(string responseCode, string transactionStatus)
        {
            if (string.Equals(responseCode, "91", StringComparison.Ordinal))
            {
                return TrangThaiTruyVan.ChuaThanhToan;
            }

            if (string.Equals(responseCode, "00", StringComparison.Ordinal))
            {
                if (string.Equals(transactionStatus, "00", StringComparison.Ordinal))
                {
                    return TrangThaiTruyVan.ThanhCong;
                }
                if (string.Equals(transactionStatus, "02", StringComparison.Ordinal))
                {
                    return TrangThaiTruyVan.ThatBai;
                }
                if (string.Equals(transactionStatus, "01", StringComparison.Ordinal))
                {
                    return TrangThaiTruyVan.ChuaThanhToan;
                }
            }

            return TrangThaiTruyVan.KhongRo;
        }

        public static string MoTaMaPhanHoi(string responseCode)
        {
            if (!string.IsNullOrEmpty(responseCode) && BangMaPhanHoi.TryGetValue(responseCode, out string moTa))
            {
                return moTa;
            }
            return "Lỗi không xác định";
        }

        private bool KiemChuKyJson(JObject obj, string signData)
        {
            string chuKyNhan = LayChuoi(obj, "vnp_SecureHash");
            if (string.IsNullOrWhiteSpace(chuKyNhan))
            {
                return false;
            }
            string chuKyKyVong = HmacSha512(_cfg.HashSecret, signData);
            return DonHangService.SoSanhAnToan(chuKyKyVong.ToLowerInvariant(), chuKyNhan.Trim().ToLowerInvariant());
        }

        private static string NoiChuoiQuery(SortedDictionary<string, string> thamSo)
        {
            var pairs = new List<string>(thamSo.Count);
            foreach (KeyValuePair<string, string> kv in thamSo)
            {
                if (!string.IsNullOrEmpty(kv.Value))
                {
                    pairs.Add(WebUtility.UrlEncode(kv.Key) + "=" + WebUtility.UrlEncode(kv.Value));
                }
            }
            return string.Join("&", pairs);
        }

        private static string DinhDangSoTien(decimal soTien)
        {
            long amount = (long)Math.Round(soTien * 100m, 0, MidpointRounding.AwayFromZero);
            return amount.ToString(CultureInfo.InvariantCulture);
        }

        private static decimal ParseSoTien(string rawAmount)
        {
            if (string.IsNullOrWhiteSpace(rawAmount))
            {
                return 0m;
            }
            if (decimal.TryParse(rawAmount.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
            {
                return amount / 100m;
            }
            return 0m;
        }

        private static string BoDau(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            string decomposed = input.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            for (int i = 0; i < decomposed.Length; i++)
            {
                char c = decomposed[i];
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    if (c == '\u0111')
                    {
                        sb.Append('d');
                    }
                    else if (c == '\u0110')
                    {
                        sb.Append('D');
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        private static JObject ParseJsonAnToan(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }
            try
            {
                return JObject.Parse(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static string LayChuoi(JObject obj, string key)
        {
            JToken token = obj[key];
            if (token == null || token.Type == JTokenType.Null)
            {
                return string.Empty;
            }
            if (token.Type == JTokenType.String)
            {
                return (string)token ?? string.Empty;
            }
            var jValue = token as JValue;
            if (jValue != null && jValue.Value != null)
            {
                return Convert.ToString(jValue.Value, CultureInfo.InvariantCulture) ?? string.Empty;
            }
            return token.ToString();
        }

        private static string DinhDangQueryTho(NameValueCollection query)
        {
            return string.Join("&", query.AllKeys
                .Where(k => k != null)
                .Select(k => k + "=" + (query[k] ?? string.Empty)));
        }

        private static string GuiJsonMacDinh(string url, string body)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            request.ContentType = "application/json; charset=utf-8";
            request.Accept = "application/json";
            request.UserAgent = "VietTravelHub/1.0";
            request.Timeout = HttpTimeoutMs;
            request.ReadWriteTimeout = HttpTimeoutMs;

            byte[] bytes = Encoding.UTF8.GetBytes(body ?? string.Empty);
            request.ContentLength = bytes.Length;
            using (Stream reqStream = request.GetRequestStream())
            {
                reqStream.Write(bytes, 0, bytes.Length);
            }

            using (var response = (HttpWebResponse)request.GetResponse())
            using (Stream respStream = response.GetResponseStream())
            {
                if (respStream == null)
                {
                    return string.Empty;
                }
                using (var reader = new StreamReader(respStream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
        }
    }
}
