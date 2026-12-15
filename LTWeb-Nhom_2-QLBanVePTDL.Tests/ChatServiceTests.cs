using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class ChatServiceTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 15, 14, 0, 0);

        private static tblChuyenDi Chuyen(int ma, int loai, decimal gia)
        {
            return new tblChuyenDi
            {
                MaChuyenDi = ma,
                MaLoaiPT = loai,
                MaHang = 5,
                SoHieuChuyen = "SH-" + ma,
                TenChuyenDi = "Chuyến " + ma,
                PhuongTien = "Limousine VIP 34 Giường",
                LoaiChuyen = "Giường nằm",
                MaDiemDi = "SGN",
                MaDiemDen = "DLI",
                GioKhoiHanh = "22:00",
                GioDen = "05:00",
                ThoiGianDiChuyen = "7h 00p",
                GiaCoBan = gia,
                TienNghi = "WiFi",
                TrangThai = true,
                tblHangVanChuyen = new tblHangVanChuyen { TenHang = "Phương Trang" },
                tblDiaDiem1 = new tblDiaDiem { MaDiaDiem = "SGN", TenDiaDiem = "TP. Hồ Chí Minh" },
                tblDiaDiem = new tblDiaDiem { MaDiaDiem = "DLI", TenDiaDiem = "Đà Lạt" }
            };
        }

        private static tblChinhSachHoan Muc(int loai, int gio, decimal tyLe)
        {
            return new tblChinhSachHoan { MaLoaiPT = loai, SoGioToiThieu = gio, TyLeHoan = tyLe };
        }

        private static ChatDuLieu DuLieuMau()
        {
            return new ChatDuLieu
            {
                Chuyen = Enumerable.Range(1, 4).Select(i => Chuyen(i, 3, 300000m)).ToList(),
                ChinhSach = new List<tblChinhSachHoan>
                {
                    Muc(2, 24, 0.90m), Muc(2, 4, 0.80m), Muc(2, 0, 0m),
                    Muc(3, 4, 0.90m), Muc(3, 2, 0.70m), Muc(3, 0, 0m),
                    Muc(1, 24, 0.70m), Muc(1, 3, 0.50m), Muc(1, 0, 0m)
                }
            };
        }

        private static string PhanHoi(string status, string text)
        {
            return JsonConvert.SerializeObject(new
            {
                status,
                steps = new object[]
                {
                    new { type = "thought" },
                    new { type = "model_output", content = new[] { new { type = "text", text } } }
                }
            });
        }

        private static ChatKetQua HoiVoi(string phanHoi)
        {
            return new ChatService("KEY", "model-x", (url, key, body) => phanHoi).Hoi("Có xe đi Đà Lạt không?", null, DuLieuMau(), Now);
        }

        private static JObject LayBody(string cauHoi, IList<ChatTin> lichSu, ChatDuLieu duLieu)
        {
            string body = null;
            new ChatService("KEY", "model-x", (url, key, b) =>
            {
                body = b;
                return PhanHoi("completed", "{\"traLoi\":\"ok\",\"maChuyen\":[]}");
            }).Hoi(cauHoi, lichSu, duLieu, Now);
            return JObject.Parse(body);
        }

        [TestMethod]
        public void Hoi_JsonDung_TraLoiVaChuyen()
        {
            ChatKetQua kq = HoiVoi(PhanHoi("completed", "{\"traLoi\":\"Có 2 chuyến\",\"maChuyen\":[2,1]}"));
            Assert.IsTrue(kq.ThanhCong);
            Assert.AreEqual("Có 2 chuyến", kq.TraLoi);
            CollectionAssert.AreEqual(new[] { 2, 1 }, kq.Chuyen.Select(c => c.MaChuyenDi).ToArray());
        }

        [TestMethod]
        public void Hoi_LoaiMaBiaVaTrung()
        {
            ChatKetQua kq = HoiVoi(PhanHoi("completed", "{\"traLoi\":\"x\",\"maChuyen\":[999,1,1]}"));
            CollectionAssert.AreEqual(new[] { 1 }, kq.Chuyen.Select(c => c.MaChuyenDi).ToArray());
        }

        [TestMethod]
        public void Hoi_ToiDaBaThe()
        {
            ChatKetQua kq = HoiVoi(PhanHoi("completed", "{\"traLoi\":\"x\",\"maChuyen\":[1,2,3,4]}"));
            Assert.AreEqual(3, kq.Chuyen.Count);
        }

        [TestMethod]
        public void Hoi_KhongCoMaChuyen_VanTraLoi()
        {
            ChatKetQua kq = HoiVoi(PhanHoi("completed", "{\"traLoi\":\"x\"}"));
            Assert.IsTrue(kq.ThanhCong);
            Assert.AreEqual(0, kq.Chuyen.Count);
        }

        [DataTestMethod]
        [DataRow("khong phai json")]
        [DataRow("")]
        [DataRow("[]")]
        [DataRow("{\"status\":\"completed\"}")]
        [DataRow("{\"status\":\"completed\",\"steps\":[null,5,{\"type\":\"model_output\",\"content\":\"x\"}]}")]
        public void Hoi_PhanHoiHong_KhongThanhCong(string phanHoi)
        {
            Assert.IsFalse(HoiVoi(phanHoi).ThanhCong);
        }

        [DataTestMethod]
        [DataRow("incomplete", "{\"traLoi\":\"x\",\"maChuyen\":[]}")]
        [DataRow("completed", "{\"traLoi\":\"  \",\"maChuyen\":[]}")]
        [DataRow("completed", "{\"traLoi\":\"cắt giữa ch")]
        [DataRow("completed", "{\"traLoi\":{\"a\":1},\"maChuyen\":\"x\"}")]
        public void Hoi_NoiDungHong_KhongThanhCong(string status, string text)
        {
            Assert.IsFalse(HoiVoi(PhanHoi(status, text)).ThanhCong);
        }

        [TestMethod]
        public void Hoi_LoiMang_KhongNemLoi()
        {
            var service = new ChatService("KEY", "model-x", (url, key, body) => { throw new WebException("mat mang"); });
            Assert.IsFalse(service.Hoi("x", null, DuLieuMau(), Now).ThanhCong);
        }

        private class PhanHoiLoi : HttpWebResponse
        {
            private HttpStatusCode _ma;

            // HttpWebResponse không cho tạo trực tiếp: constructor này chỉ để biên dịch, đối tượng tạo bằng Tao().
#pragma warning disable 618
            private PhanHoiLoi(SerializationInfo info, StreamingContext context) : base(info, context) { }
#pragma warning restore 618

            public static PhanHoiLoi Tao(HttpStatusCode ma)
            {
                var kq = (PhanHoiLoi)FormatterServices.GetUninitializedObject(typeof(PhanHoiLoi));
                kq._ma = ma;
                return kq;
            }

            public override HttpStatusCode StatusCode { get { return _ma; } }
            public override void Close() { }
            protected override void Dispose(bool disposing) { }
        }

        private static int DemLanGoi(HttpStatusCode ma, int soLanLoi, out ChatKetQua kq)
        {
            int dem = 0;
            kq = new ChatService("KEY", "model-x", (url, key, body) =>
            {
                dem++;
                if (dem <= soLanLoi)
                {
                    throw new WebException("loi", null, WebExceptionStatus.ProtocolError, PhanHoiLoi.Tao(ma));
                }
                return PhanHoi("completed", "{\"traLoi\":\"ok\",\"maChuyen\":[]}");
            }).Hoi("x", null, DuLieuMau(), Now);
            return dem;
        }

        [TestMethod]
        public void Hoi_503_ThuLaiMotLan()
        {
            ChatKetQua kq;
            Assert.AreEqual(2, DemLanGoi(HttpStatusCode.ServiceUnavailable, 1, out kq));
            Assert.IsTrue(kq.ThanhCong);
            Assert.AreEqual(2, DemLanGoi(HttpStatusCode.ServiceUnavailable, 9, out kq));
            Assert.IsFalse(kq.ThanhCong);
        }

        [TestMethod]
        public void Hoi_429_KhongThuLai()
        {
            ChatKetQua kq;
            Assert.AreEqual(1, DemLanGoi((HttpStatusCode)429, 1, out kq));
            Assert.IsFalse(kq.ThanhCong);
        }

        [TestMethod]
        public void Hoi_BodyDungDinhDang()
        {
            string u = null, k = null, b = null;
            new ChatService("KEY-BI-MAT", "model-x", (url, key, body) =>
            {
                u = url; k = key; b = body;
                return "";
            }).Hoi("x", null, DuLieuMau(), Now);

            Assert.AreEqual("https://generativelanguage.googleapis.com/v1beta/interactions", u);
            Assert.AreEqual("KEY-BI-MAT", k);
            Assert.IsFalse(b.Contains("KEY-BI-MAT"));
            JObject jo = JObject.Parse(b);
            Assert.AreEqual("model-x", (string)jo["model"]);
            Assert.IsFalse((bool)jo["store"]);
            Assert.AreEqual("application/json", (string)jo["response_format"]["mime_type"]);
            Assert.AreEqual("medium", (string)jo["generation_config"]["thinking_level"]);
            Assert.AreEqual(4096, (int)jo["generation_config"]["max_output_tokens"]);
            CollectionAssert.AreEquivalent(new[] { "traLoi", "maChuyen" }, jo["response_format"]["schema"]["required"].Select(x => (string)x).ToArray());
        }

        [TestMethod]
        public void Hoi_BodyCoChuyenVaChinhSach()
        {
            string chiDan = (string)LayBody("x", null, DuLieuMau())["system_instruction"];
            foreach (int ma in new[] { 1, 2, 3, 4 })
            {
                StringAssert.Contains(chiDan, "SH-" + ma);
            }
            StringAssert.Contains(chiDan, "TP. Hồ Chí Minh (SGN) → Đà Lạt (DLI)");
            StringAssert.Contains(chiDan, "300.000");
            foreach (string dong in new[]
            {
                "Tàu hỏa: còn từ 24 giờ trở lên hoàn 90%", "Tàu hỏa: còn từ 4 giờ đến dưới 24 giờ hoàn 80%", "Tàu hỏa: còn dưới 4 giờ không được hoàn",
                "Xe khách: còn từ 4 giờ trở lên hoàn 90%", "Xe khách: còn từ 2 giờ đến dưới 4 giờ hoàn 70%", "Xe khách: còn dưới 2 giờ không được hoàn",
                "Máy bay: còn từ 24 giờ trở lên hoàn 70%", "Máy bay: còn từ 3 giờ đến dưới 24 giờ hoàn 50%", "Máy bay: còn dưới 3 giờ không được hoàn"
            })
            {
                StringAssert.Contains(chiDan, dong);
            }
        }

        [TestMethod]
        public void Hoi_GiaThuongGiaLayTheoSoDoCho()
        {
            ChatDuLieu duLieu = DuLieuMau();
            tblChuyenDi bay = Chuyen(9, 1, 1000000m);
            bay.PhuongTien = "Airbus A321";
            duLieu.Chuyen.Add(bay);
            StringAssert.Contains((string)LayBody("x", null, duLieu)["system_instruction"], "thương gia 1.800.000");
        }

        [TestMethod]
        public void Hoi_GiaPhoThongDacBietChiCoOA350()
        {
            ChatDuLieu duLieu = DuLieuMau();
            tblChuyenDi bay = Chuyen(9, 1, 1000000m);
            bay.PhuongTien = "Airbus A350";
            duLieu.Chuyen.Add(bay);
            StringAssert.Contains((string)LayBody("x", null, duLieu)["system_instruction"], "phổ thông đặc biệt 1.350.000 đ, thương gia 1.800.000 đ");

            bay.PhuongTien = "Airbus A321";
            Assert.IsFalse(((string)LayBody("x", null, duLieu)["system_instruction"]).Contains("phổ thông đặc biệt"));
        }

        [DataTestMethod]
        [DataRow("HP1", "ngồi mềm 100.000 đ, toa VIP 135.000 đ")]
        [DataRow("SE1", "ngồi mềm 100.000 đ, giường nằm khoang 6 và khoang 4 đắt hơn")]
        [DataRow("SP1", "ngồi mềm 100.000 đ, giường nằm khoang 6, khoang 4 và cabin 2 giường đắt hơn")]
        public void Hoi_GiaTauTheoLoaiToaCuaTungTau(string soHieu, string giaMongDoi)
        {
            ChatDuLieu duLieu = DuLieuMau();
            tblChuyenDi tau = Chuyen(9, 2, 100000m);
            tau.SoHieuChuyen = soHieu;
            tau.PhuongTien = "Đoàn tàu";
            duLieu.Chuyen.Add(tau);
            StringAssert.Contains((string)LayBody("x", null, duLieu)["system_instruction"], giaMongDoi);
        }

        [TestMethod]
        public void Hoi_ChiDanNoiNgayChayVaKhachKhongDangNhap()
        {
            string chiDan = (string)LayBody("x", null, DuLieuMau())["system_instruction"];
            StringAssert.Contains(chiDan, "chạy mỗi ngày");
            StringAssert.Contains(chiDan, "Đơn đặt khi không đăng nhập: gọi 1900 1080 để hủy hoặc hoàn tiền.");
        }

        [TestMethod]
        public void Hoi_GuiLichSuVaCheThongTinCaNhan()
        {
            var lichSu = new List<ChatTin>
            {
                new ChatTin { Vai = "khach", NoiDung = "Mail tôi là a@b.vn" },
                new ChatTin { Vai = "bot", NoiDung = "Bạn đi đâu?" }
            };
            JObject jo = LayBody("Đà Lạt, gọi 0901234567", lichSu, DuLieuMau());
            string vao = (string)jo["input"][0]["content"][0]["text"];
            StringAssert.Contains(vao, "Khách: Mail tôi là");
            StringAssert.Contains(vao, "Trợ lý: Bạn đi đâu?");
            StringAssert.Contains(vao, "Đà Lạt, gọi");
            Assert.IsFalse(jo.ToString().Contains("a@b.vn"));
            Assert.IsFalse(jo.ToString().Contains("0901234567"));
        }

        [DataTestMethod]
        [DataRow("a@b.vn")]
        [DataRow("0901234567")]
        [DataRow("+84 901 234 567")]
        [DataRow("090.123.4567")]
        [DataRow("(+84) 901234567")]
        public void CheThongTin_CheEmailVaSdt(string s)
        {
            Assert.AreEqual("gọi [đã ẩn] nhé", ChatService.CheThongTin("gọi " + s + " nhé"));
        }

        [DataTestMethod]
        [DataRow("vé 1.000.000-2.000.000 đồng, 300000đ, SE1, 08:30 22:15, 15/12/2026")]
        [DataRow("SE1 06:00 1.200.000 đ")]
        [DataRow("22:05 1.000.000đ")]
        [DataRow("ngày 05-12-2026 08:30")]
        [DataRow("ngày 05.12.2026 08:30")]
        public void CheThongTin_GiuGiaVaGio(string s)
        {
            Assert.AreEqual(s, ChatService.CheThongTin(s));
        }

        [DataTestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow("{")]
        [DataRow("123")]
        [DataRow("[null]")]
        [DataRow("[{\"Vai\":\"khach\"}]")]
        public void DocLichSu_HongThiRong(string json)
        {
            Assert.AreEqual(0, ChatService.DocLichSu(json).Count);
        }

        [TestMethod]
        public void DocLichSu_CatBot()
        {
            var tin = Enumerable.Range(1, 20).Select(i => new ChatTin { Vai = i == 20 ? "system" : "bot", NoiDung = i.ToString("00") + new string('a', 5000) });
            List<ChatTin> kq = ChatService.DocLichSu(JsonConvert.SerializeObject(tin));
            Assert.AreEqual(6, kq.Count);
            Assert.IsTrue(kq[0].NoiDung.StartsWith("15"));
            Assert.IsTrue(kq.All(t => t.NoiDung.Length == 1000));
            Assert.AreEqual("bot", kq[0].Vai);
            Assert.AreEqual("khach", kq[5].Vai);
        }

        [TestMethod]
        public void ChatGioiHan_ChanLuotThu11()
        {
            var gioiHan = new ChatGioiHan(10, TimeSpan.FromMinutes(1));
            for (int i = 0; i < 10; i++)
            {
                Assert.IsTrue(gioiHan.ChoPhep("1.1.1.1", Now.AddSeconds(i)));
            }
            Assert.IsFalse(gioiHan.ChoPhep("1.1.1.1", Now.AddSeconds(10)));
            Assert.IsTrue(gioiHan.ChoPhep("2.2.2.2", Now.AddSeconds(10)));
        }

        [TestMethod]
        public void ChatGioiHan_QuaMotPhutThiMoLai()
        {
            var gioiHan = new ChatGioiHan(1, TimeSpan.FromMinutes(1));
            Assert.IsTrue(gioiHan.ChoPhep("1.1.1.1", Now));
            Assert.IsFalse(gioiHan.ChoPhep("1.1.1.1", Now.AddSeconds(59)));
            Assert.IsTrue(gioiHan.ChoPhep("1.1.1.1", Now.AddSeconds(61)));
        }
    }
}
