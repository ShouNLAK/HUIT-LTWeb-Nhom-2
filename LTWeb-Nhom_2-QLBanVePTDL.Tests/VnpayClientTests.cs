using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Net;
using System.Web;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class VnpayClientTests
    {
        private static VnpayConfig TaoCauHinhMau()
        {
            return new VnpayConfig
            {
                TmnCode = "TESTCODE",
                HashSecret = "SECRETKEY123",
                PayUrl = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html",
                ApiUrl = "https://sandbox.vnpayment.vn/merchant_webapi/api/transaction"
            };
        }

        [TestMethod]
        public void HmacSha512_GiaTriBiet()
        {
            string actual = VnpayClient.HmacSha512("key", "The quick brown fox jumps over the lazy dog");
            Assert.AreEqual(
                "b42af09057bac1e2d41708e48a902e09b5ff7f12ab428a4fe86653c73dd248fb82f948a549f7b791a5b41915ee4d1ec3935357e4e2317250d0372afa2ebeeb3a",
                actual);
        }

        [TestMethod]
        public void TaoUrlThanhToan_MaHoaDungQuyUoc()
        {
            var client = new VnpayClient(TaoCauHinhMau());
            var createDate = new DateTime(2026, 12, 14, 10, 0, 0);
            var expireDate = new DateTime(2026, 12, 14, 10, 15, 0);

            string url = client.TaoUrlThanhToan(
                "VTH1_001",
                150000m,
                "Thanh toan don VTH1 : x",
                "",
                "127.0.0.1",
                "https://localhost:44339/ThanhToan/VnpayReturn",
                createDate,
                expireDate);

            Assert.IsTrue(url.StartsWith("https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?", StringComparison.Ordinal));
            Assert.IsTrue(url.Contains("vnp_OrderInfo=Thanh+toan+don+VTH1+%3A+x"));
            Assert.IsTrue(url.Contains("vnp_Amount=15000000"));
            Assert.IsTrue(url.Contains("vnp_CreateDate=20261214100000"));
            Assert.IsTrue(url.Contains("vnp_ExpireDate=20261214101500"));
            Assert.IsFalse(url.Contains("vnp_BankCode="));
            Assert.IsTrue(url.Contains("&vnp_SecureHash="));
        }

        [TestMethod]
        public void TaoUrl_RoiKiemChuKy_True()
        {
            var client = new VnpayClient(TaoCauHinhMau());
            var createDate = new DateTime(2026, 12, 14, 10, 0, 0);
            var expireDate = createDate.AddMinutes(15);

            string url = client.TaoUrlThanhToan(
                "VTH1_002",
                250000m,
                "Thanh toan ve tau",
                "VNPAYQR",
                "127.0.0.1",
                "https://localhost:44339/ThanhToan/VnpayReturn",
                createDate,
                expireDate);

            NameValueCollection query = HttpUtility.ParseQueryString(new Uri(url).Query);
            Assert.IsTrue(client.KiemChuKy(query));
        }

        // Request.QueryString đọc không phân biệt hoa thường: tham số "VNP_..." chèn thêm phải làm sai chữ ký.
        [TestMethod]
        public void KiemChuKy_ChenThamSoVietHoa_False()
        {
            var client = new VnpayClient(TaoCauHinhMau());
            var createDate = new DateTime(2026, 12, 14, 10, 0, 0);
            string url = client.TaoUrlThanhToan("VTH1_004", 250000m, "Thanh toan", "", "127.0.0.1",
                "https://localhost:44339/ThanhToan/VnpayReturn", createDate, createDate.AddMinutes(15));
            NameValueCollection query = HttpUtility.ParseQueryString(new Uri(url).Query);
            Assert.IsTrue(client.KiemChuKy(query));

            query.Add("VNP_TransactionNo", "999999");
            Assert.AreEqual("999999", query["vnp_TransactionNo"]);
            Assert.IsFalse(client.KiemChuKy(query));
        }

        [TestMethod]
        public void KiemChuKy_SuaSoTien_False()
        {
            var client = new VnpayClient(TaoCauHinhMau());
            var createDate = new DateTime(2026, 12, 14, 10, 0, 0);
            string url = client.TaoUrlThanhToan(
                "VTH1_003",
                250000m,
                "Thanh toan don VTH1",
                "VNBANK",
                "127.0.0.1",
                "https://localhost:44339/ThanhToan/VnpayReturn",
                createDate,
                createDate.AddMinutes(15));

            NameValueCollection query = HttpUtility.ParseQueryString(new Uri(url).Query);
            query["vnp_Amount"] = "100";

            Assert.IsFalse(client.KiemChuKy(query));
        }

        [TestMethod]
        public void KiemChuKy_SuaResponseCode_False()
        {
            var cfg = TaoCauHinhMau();
            var client = new VnpayClient(cfg);

            var data = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                { "vnp_Amount", "25000000" },
                { "vnp_BankCode", "NCB" },
                { "vnp_OrderInfo", "Thanh toan don VTH1" },
                { "vnp_ResponseCode", "24" },
                { "vnp_TmnCode", cfg.TmnCode },
                { "vnp_TransactionNo", "0" },
                { "vnp_TransactionStatus", "02" },
                { "vnp_TxnRef", "VTH1_004" }
            };

            var pairs = new List<string>();
            var query = new NameValueCollection();
            foreach (var kv in data)
            {
                pairs.Add(WebUtility.UrlEncode(kv.Key) + "=" + WebUtility.UrlEncode(kv.Value));
                query[kv.Key] = kv.Value;
            }
            query["vnp_SecureHash"] = VnpayClient.HmacSha512(cfg.HashSecret, string.Join("&", pairs));

            Assert.IsTrue(client.KiemChuKy(query));

            query["vnp_ResponseCode"] = "00";
            query["vnp_TransactionStatus"] = "00";
            Assert.IsFalse(client.KiemChuKy(query));
        }

        [TestMethod]
        public void PhanTichPhanHoiTruyVan_ThanhCong()
        {
            var cfg = TaoCauHinhMau();
            var client = new VnpayClient(cfg);

            string rawSign = string.Join("|",
                "RES001", "querydr", "00", "Success", cfg.TmnCode, "TXN123",
                "25000000", "NCB", "20261214101500", "14123456", "01", "00",
                "Thanh toan don VTH1", "", "");
            string hash = VnpayClient.HmacSha512(cfg.HashSecret, rawSign);

            string json = JsonConvert.SerializeObject(new
            {
                vnp_ResponseId = "RES001",
                vnp_Command = "querydr",
                vnp_ResponseCode = "00",
                vnp_Message = "Success",
                vnp_TmnCode = cfg.TmnCode,
                vnp_TxnRef = "TXN123",
                vnp_Amount = "25000000",
                vnp_BankCode = "NCB",
                vnp_PayDate = "20261214101500",
                vnp_TransactionNo = "14123456",
                vnp_TransactionType = "01",
                vnp_TransactionStatus = "00",
                vnp_OrderInfo = "Thanh toan don VTH1",
                vnp_SecureHash = hash
            });

            KetQuaTruyVan kq = client.PhanTichPhanHoiTruyVan(json);
            Assert.AreEqual(TrangThaiTruyVan.ThanhCong, kq.TrangThai);
            Assert.AreEqual(250000m, kq.SoTien);
            Assert.AreEqual("14123456", kq.MaGDCong);
            Assert.AreEqual("NCB", kq.MaNganHang);
            Assert.AreEqual("00", kq.MaPhanHoi);
        }

        [TestMethod]
        public void PhanTichPhanHoiTruyVan_SaiChuKy_KhongRo()
        {
            var cfg = TaoCauHinhMau();
            var client = new VnpayClient(cfg);

            string json = JsonConvert.SerializeObject(new
            {
                vnp_ResponseId = "RES002",
                vnp_Command = "querydr",
                vnp_ResponseCode = "00",
                vnp_Message = "Success",
                vnp_TmnCode = cfg.TmnCode,
                vnp_TxnRef = "TXN123",
                vnp_Amount = "25000000",
                vnp_TransactionNo = "14123456",
                vnp_TransactionStatus = "00",
                vnp_SecureHash = "0000deadbeef"
            });

            KetQuaTruyVan kq = client.PhanTichPhanHoiTruyVan(json);
            Assert.AreEqual(TrangThaiTruyVan.KhongRo, kq.TrangThai);
        }

        [TestMethod]
        public void PhanTichPhanHoiTruyVan_Ma91_ChuaThanhToan()
        {
            var cfg = TaoCauHinhMau();
            var client = new VnpayClient(cfg);

            string rawSign = string.Join("|",
                "RES003", "querydr", "91", "Transaction not found", cfg.TmnCode, "TXN91",
                "", "", "", "", "", "", "", "", "");
            string hash = VnpayClient.HmacSha512(cfg.HashSecret, rawSign);

            string json = JsonConvert.SerializeObject(new
            {
                vnp_ResponseId = "RES003",
                vnp_Command = "querydr",
                vnp_ResponseCode = "91",
                vnp_Message = "Transaction not found",
                vnp_TmnCode = cfg.TmnCode,
                vnp_TxnRef = "TXN91",
                vnp_SecureHash = hash
            });

            KetQuaTruyVan kq = client.PhanTichPhanHoiTruyVan(json);
            Assert.AreEqual(TrangThaiTruyVan.ChuaThanhToan, kq.TrangThai);
        }

        [TestMethod]
        public void PhanTichPhanHoiTruyVan_JsonHong_KhongRo()
        {
            var client = new VnpayClient(TaoCauHinhMau());
            KetQuaTruyVan kq = client.PhanTichPhanHoiTruyVan("{khong phai json");
            Assert.AreEqual(TrangThaiTruyVan.KhongRo, kq.TrangThai);
        }

        [TestMethod]
        public void DocKetQuaTuQuery_Ma00_ThanhCong()
        {
            var client = new VnpayClient(TaoCauHinhMau());
            var query = new NameValueCollection
            {
                { "vnp_ResponseCode", "00" },
                { "vnp_TransactionStatus", "00" },
                { "vnp_Amount", "30000000" },
                { "vnp_TransactionNo", "14999888" },
                { "vnp_BankCode", "VNBANK" }
            };

            KetQuaTruyVan kq = client.DocKetQuaTuQuery(query);
            Assert.AreEqual(TrangThaiTruyVan.ThanhCong, kq.TrangThai);
            Assert.AreEqual(300000m, kq.SoTien);
            Assert.AreEqual("14999888", kq.MaGDCong);
            Assert.AreEqual("VNBANK", kq.MaNganHang);
            Assert.AreEqual("00", kq.MaPhanHoi);
        }

        [TestMethod]
        public void DocKetQuaTuQuery_Ma24_ThatBai()
        {
            var client = new VnpayClient(TaoCauHinhMau());
            var query = new NameValueCollection
            {
                { "vnp_ResponseCode", "24" },
                { "vnp_TransactionStatus", "02" },
                { "vnp_Amount", "30000000" }
            };

            KetQuaTruyVan kq = client.DocKetQuaTuQuery(query);
            Assert.AreEqual(TrangThaiTruyVan.ThatBai, kq.TrangThai);
            Assert.AreEqual("24", kq.MaPhanHoi);
        }

        [TestMethod]
        public void DocKetQuaTuQuery_Ma51_ThatBai()
        {
            var client = new VnpayClient(TaoCauHinhMau());
            var query = new NameValueCollection
            {
                { "vnp_ResponseCode", "51" },
                { "vnp_TransactionStatus", "02" },
                { "vnp_Amount", "30000000" }
            };

            KetQuaTruyVan kq = client.DocKetQuaTuQuery(query);
            Assert.AreEqual(TrangThaiTruyVan.ThatBai, kq.TrangThai);
            Assert.AreEqual("51", kq.MaPhanHoi);
        }

        [TestMethod]
        public void TruyVan_LoiMang_KhongRo()
        {
            var client = new VnpayClient(TaoCauHinhMau(), (url, body) =>
            {
                throw new WebException("Khong ket noi duoc VNPAY");
            });

            KetQuaTruyVan kq = client.TruyVan("TXN1", new DateTime(2026, 12, 14, 10, 0, 0), "Kiem tra", "127.0.0.1");
            Assert.AreEqual(TrangThaiTruyVan.KhongRo, kq.TrangThai);
            Assert.IsFalse(string.IsNullOrWhiteSpace(kq.ThongBao));
        }

        [TestMethod]
        public void TruyVan_GuiDungChuoiKy()
        {
            var cfg = TaoCauHinhMau();
            string capturedUrl = null;
            string capturedBody = null;

            var client = new VnpayClient(cfg, (url, body) =>
            {
                capturedUrl = url;
                capturedBody = body;

                string rawRes = string.Join("|",
                    "RES010", "querydr", "00", "Success", cfg.TmnCode, "TXN_Q",
                    "10000000", "NCB", "20261214100500", "14000111", "01", "00",
                    "Truy van don", "", "");
                return JsonConvert.SerializeObject(new
                {
                    vnp_ResponseId = "RES010",
                    vnp_Command = "querydr",
                    vnp_ResponseCode = "00",
                    vnp_Message = "Success",
                    vnp_TmnCode = cfg.TmnCode,
                    vnp_TxnRef = "TXN_Q",
                    vnp_Amount = "10000000",
                    vnp_BankCode = "NCB",
                    vnp_PayDate = "20261214100500",
                    vnp_TransactionNo = "14000111",
                    vnp_TransactionType = "01",
                    vnp_TransactionStatus = "00",
                    vnp_OrderInfo = "Truy van don",
                    vnp_SecureHash = VnpayClient.HmacSha512(cfg.HashSecret, rawRes)
                });
            });

            KetQuaTruyVan kq = client.TruyVan("TXN_Q", new DateTime(2026, 12, 14, 10, 0, 0), "Truy van don", "127.0.0.1");
            Assert.AreEqual(TrangThaiTruyVan.ThanhCong, kq.TrangThai);
            Assert.AreEqual(cfg.ApiUrl, capturedUrl);

            JObject req = JObject.Parse(capturedBody);
            string requestId = req["vnp_RequestId"].ToString();
            Assert.IsTrue(requestId.Length > 0 && requestId.Length <= 32);
            Assert.AreEqual("querydr", req["vnp_Command"].ToString());

            string expectedSignData = string.Join("|",
                requestId,
                req["vnp_Version"].ToString(),
                req["vnp_Command"].ToString(),
                req["vnp_TmnCode"].ToString(),
                req["vnp_TxnRef"].ToString(),
                req["vnp_TransactionDate"].ToString(),
                req["vnp_CreateDate"].ToString(),
                req["vnp_IpAddr"].ToString(),
                req["vnp_OrderInfo"].ToString());

            Assert.AreEqual(
                VnpayClient.HmacSha512(cfg.HashSecret, expectedSignData),
                req["vnp_SecureHash"].ToString());
        }

        [TestMethod]
        public void HoanTien_ToanPhan_GuiLoai02()
        {
            var cfg = TaoCauHinhMau();
            string capturedBody = null;

            var client = new VnpayClient(cfg, (url, body) =>
            {
                capturedBody = body;
                string rawRes = string.Join("|",
                    "RES_REF1", "refund", "00", "Success", cfg.TmnCode, "TXN_R1",
                    "15000000", "NCB", "20261214110000", "14999001", "02", "00", "Hoan tien toan phan");
                return JsonConvert.SerializeObject(new
                {
                    vnp_ResponseId = "RES_REF1",
                    vnp_Command = "refund",
                    vnp_ResponseCode = "00",
                    vnp_Message = "Success",
                    vnp_TmnCode = cfg.TmnCode,
                    vnp_TxnRef = "TXN_R1",
                    vnp_Amount = "15000000",
                    vnp_BankCode = "NCB",
                    vnp_PayDate = "20261214110000",
                    vnp_TransactionNo = "14999001",
                    vnp_TransactionType = "02",
                    vnp_TransactionStatus = "00",
                    vnp_OrderInfo = "Hoan tien toan phan",
                    vnp_SecureHash = VnpayClient.HmacSha512(cfg.HashSecret, rawRes)
                });
            });

            KetQuaHoan kq = client.HoanTien(
                "TXN_R1", 150000m, true, "14123456",
                new DateTime(2026, 12, 14, 10, 0, 0), "admin@vth.vn", "Hoan tien toan phan", "127.0.0.1");

            Assert.IsTrue(kq.ThanhCong);
            Assert.AreEqual("14999001", kq.MaGDCong);

            JObject req = JObject.Parse(capturedBody);
            Assert.AreEqual("02", req["vnp_TransactionType"].ToString());
            Assert.AreEqual("refund", req["vnp_Command"].ToString());
            Assert.AreEqual("15000000", req["vnp_Amount"].ToString());

            string expectedSignData = string.Join("|",
                req["vnp_RequestId"].ToString(),
                req["vnp_Version"].ToString(),
                req["vnp_Command"].ToString(),
                req["vnp_TmnCode"].ToString(),
                req["vnp_TransactionType"].ToString(),
                req["vnp_TxnRef"].ToString(),
                req["vnp_Amount"].ToString(),
                req["vnp_TransactionNo"].ToString(),
                req["vnp_TransactionDate"].ToString(),
                req["vnp_CreateBy"].ToString(),
                req["vnp_CreateDate"].ToString(),
                req["vnp_IpAddr"].ToString(),
                req["vnp_OrderInfo"].ToString());

            Assert.AreEqual(
                VnpayClient.HmacSha512(cfg.HashSecret, expectedSignData),
                req["vnp_SecureHash"].ToString());
        }

        private static string PhanHoiHoanCoKy(VnpayConfig cfg, string maPhanHoi, bool kySai = false)
        {
            string raw = string.Join("|",
                "RES_X", "refund", maPhanHoi, "msg", cfg.TmnCode, "TXN_X",
                "7500000", "NCB", "20261214110000", "14999009", "03", "00", "Hoan tien");
            return JsonConvert.SerializeObject(new
            {
                vnp_ResponseId = "RES_X",
                vnp_Command = "refund",
                vnp_ResponseCode = maPhanHoi,
                vnp_Message = "msg",
                vnp_TmnCode = cfg.TmnCode,
                vnp_TxnRef = "TXN_X",
                vnp_Amount = "7500000",
                vnp_BankCode = "NCB",
                vnp_PayDate = "20261214110000",
                vnp_TransactionNo = "14999009",
                vnp_TransactionType = "03",
                vnp_TransactionStatus = "00",
                vnp_OrderInfo = "Hoan tien",
                vnp_SecureHash = VnpayClient.HmacSha512(kySai ? "KHOA_KHAC" : cfg.HashSecret, raw)
            });
        }

        // Không biết VNPAY đã hoàn hay chưa thì không được coi là thất bại, để tránh hoàn hai lần khi thử lại.
        [TestMethod]
        public void HoanTien_LoiMang_KhongRo()
        {
            var client = new VnpayClient(TaoCauHinhMau(), (url, body) => { throw new System.Net.WebException("timeout"); });
            KetQuaHoan kq = client.HoanTien("TXN_X", 75000m, false, "1", DateTime.Now, "nv", "x", "127.0.0.1");
            Assert.IsFalse(kq.ThanhCong);
            Assert.IsTrue(kq.KhongRo);
        }

        [TestMethod]
        public void PhanTichPhanHoiHoan_SaiChuKy_KhongRo()
        {
            var cfg = TaoCauHinhMau();
            KetQuaHoan kq = new VnpayClient(cfg).PhanTichPhanHoiHoan(PhanHoiHoanCoKy(cfg, "00", kySai: true));
            Assert.IsFalse(kq.ThanhCong);
            Assert.IsTrue(kq.KhongRo);
        }

        [TestMethod]
        public void PhanTichPhanHoiHoan_JsonHong_KhongRo()
        {
            KetQuaHoan kq = new VnpayClient(TaoCauHinhMau()).PhanTichPhanHoiHoan("<html>");
            Assert.IsFalse(kq.ThanhCong);
            Assert.IsTrue(kq.KhongRo);
        }

        [TestMethod]
        public void PhanTichPhanHoiHoan_Ma94Va99_KhongRo()
        {
            var cfg = TaoCauHinhMau();
            Assert.IsTrue(new VnpayClient(cfg).PhanTichPhanHoiHoan(PhanHoiHoanCoKy(cfg, "94")).KhongRo);
            Assert.IsTrue(new VnpayClient(cfg).PhanTichPhanHoiHoan(PhanHoiHoanCoKy(cfg, "99")).KhongRo);
        }

        [TestMethod]
        public void PhanTichPhanHoiHoan_Ma95_ThatBaiRo()
        {
            var cfg = TaoCauHinhMau();
            KetQuaHoan kq = new VnpayClient(cfg).PhanTichPhanHoiHoan(PhanHoiHoanCoKy(cfg, "95"));
            Assert.IsFalse(kq.ThanhCong);
            Assert.IsFalse(kq.KhongRo);
        }

        [TestMethod]
        public void HoanTien_MotPhan_GuiLoai03()
        {
            var cfg = TaoCauHinhMau();
            string capturedBody = null;

            var client = new VnpayClient(cfg, (url, body) =>
            {
                capturedBody = body;
                string rawRes = string.Join("|",
                    "RES_REF2", "refund", "00", "Success", cfg.TmnCode, "TXN_R2",
                    "7500000", "NCB", "20261214110000", "14999002", "03", "00", "Hoan tien mot phan");
                return JsonConvert.SerializeObject(new
                {
                    vnp_ResponseId = "RES_REF2",
                    vnp_Command = "refund",
                    vnp_ResponseCode = "00",
                    vnp_Message = "Success",
                    vnp_TmnCode = cfg.TmnCode,
                    vnp_TxnRef = "TXN_R2",
                    vnp_Amount = "7500000",
                    vnp_BankCode = "NCB",
                    vnp_PayDate = "20261214110000",
                    vnp_TransactionNo = "14999002",
                    vnp_TransactionType = "03",
                    vnp_TransactionStatus = "00",
                    vnp_OrderInfo = "Hoan tien mot phan",
                    vnp_SecureHash = VnpayClient.HmacSha512(cfg.HashSecret, rawRes)
                });
            });

            KetQuaHoan kq = client.HoanTien(
                "TXN_R2", 75000m, false, "14123456",
                new DateTime(2026, 12, 14, 10, 0, 0), "admin@vth.vn", "Hoan tien mot phan", "127.0.0.1");

            Assert.IsTrue(kq.ThanhCong);
            JObject req = JObject.Parse(capturedBody);
            Assert.AreEqual("03", req["vnp_TransactionType"].ToString());
            Assert.AreEqual("7500000", req["vnp_Amount"].ToString());
        }

        [TestMethod]
        public void VnpayConfig_Doc_ThieuKhoa()
        {
            var appSettings = new NameValueCollection
            {
                { "VnpTmnCode", "TESTCODE" },
                { "VnpUrl", "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html" },
                { "VnpApiUrl", "https://sandbox.vnpayment.vn/merchant_webapi/api/transaction" }
            };

            List<string> khoaThieu;
            VnpayConfig cfg = VnpayConfig.Doc(appSettings, out khoaThieu);

            Assert.IsNull(cfg);
            CollectionAssert.Contains(khoaThieu, "VnpHashSecret");
        }

        [TestMethod]
        public void VnpayConfig_Doc_DuKhoa_ThanhCong()
        {
            var appSettings = new NameValueCollection
            {
                { "VnpTmnCode", "TESTCODE" },
                { "VnpHashSecret", "SECRETKEY123" },
                { "VnpUrl", "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html" },
                { "VnpApiUrl", "https://sandbox.vnpayment.vn/merchant_webapi/api/transaction" }
            };

            List<string> khoaThieu;
            VnpayConfig cfg = VnpayConfig.Doc(appSettings, out khoaThieu);

            Assert.IsNotNull(cfg);
            Assert.AreEqual(0, khoaThieu.Count);
            Assert.AreEqual("TESTCODE", cfg.TmnCode);
            Assert.AreEqual("SECRETKEY123", cfg.HashSecret);
        }

        [TestMethod]
        public void TuCauHinh_ThieuKhoa_TraNull()
        {
            Assert.IsNull(VnpayClient.TuCauHinh());
        }

        [TestMethod]
        public void PhanLoai_Va_MoTaMaPhanHoi_DungBangMa()
        {
            Assert.AreEqual(TrangThaiTruyVan.ThanhCong, VnpayClient.PhanLoai("00", "00"));
            Assert.AreEqual(TrangThaiTruyVan.ThatBai, VnpayClient.PhanLoai("00", "02"));
            Assert.AreEqual(TrangThaiTruyVan.ChuaThanhToan, VnpayClient.PhanLoai("00", "01"));
            Assert.AreEqual(TrangThaiTruyVan.ChuaThanhToan, VnpayClient.PhanLoai("91", ""));
            Assert.AreEqual(TrangThaiTruyVan.KhongRo, VnpayClient.PhanLoai("00", "04"));
            Assert.AreEqual(TrangThaiTruyVan.KhongRo, VnpayClient.PhanLoai("97", "00"));
            Assert.AreEqual(TrangThaiTruyVan.KhongRo, VnpayClient.PhanLoai("99", ""));

            Assert.AreEqual("Giao dịch thành công", VnpayClient.MoTaMaPhanHoi("00"));
            Assert.AreEqual("Bạn đã huỷ giao dịch", VnpayClient.MoTaMaPhanHoi("24"));
            Assert.AreEqual("Tài khoản không đủ số dư", VnpayClient.MoTaMaPhanHoi("51"));
            Assert.AreEqual("Lỗi không xác định", VnpayClient.MoTaMaPhanHoi("88"));
        }

        [TestMethod]
        public void PhanTichPhanHoiHoan_SaiChuKy_False()
        {
            var client = new VnpayClient(TaoCauHinhMau());
            string json = JsonConvert.SerializeObject(new
            {
                vnp_ResponseId = "RES_REF_BAD",
                vnp_Command = "refund",
                vnp_ResponseCode = "00",
                vnp_Message = "Success",
                vnp_SecureHash = "badhash"
            });

            KetQuaHoan kq = client.PhanTichPhanHoiHoan(json);
            Assert.IsFalse(kq.ThanhCong);
        }
    }
}
