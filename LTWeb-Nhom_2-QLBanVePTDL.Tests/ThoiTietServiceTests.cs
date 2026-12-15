using System;
using System.Collections.Generic;
using System.Linq;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class ThoiTietServiceTests : CsdlTestBase
    {
        [TestMethod]
        public void BanDoToaDo_BaoPhuToanBoDiaDiemTrongCsdl()
        {
            using (var db = TaoDb())
            {
                var tatCaMa = db.tblDiaDiems.Select(d => d.MaDiaDiem).ToList();
                var thieu = tatCaMa.Where(m => !ThoiTietService.BanDoToaDo.ContainsKey(m)).ToList();
                Assert.AreEqual(0, thieu.Count, "Thiếu tọa độ cho mã địa điểm: " + string.Join(", ", thieu));
            }
        }

        [TestMethod]
        public void TaoUrlOpenMeteo_DungDauChamBatKeLocaleViVn()
        {
            string url = ThoiTietService.TaoUrlOpenMeteo(new[] { "SGN", "HAN" });
            StringAssert.Contains(url, "latitude=10.8231,21.0285");
            StringAssert.Contains(url, "longitude=106.6297,105.8542");
            StringAssert.Contains(url, "current=temperature_2m,weather_code,is_day");
        }

        [TestMethod]
        public void PhanTichPhanHoi_HoTroCaObjectDonVaMang()
        {
            string singleJson = "{\"current\":{\"time\":\"2026-12-15T14:45\",\"temperature_2m\":31.6,\"weather_code\":1,\"is_day\":1}}";
            var single = ThoiTietService.PhanTichPhanHoi(new[] { "SGN" }, singleJson);
            Assert.IsTrue(single.ContainsKey("SGN"));
            Assert.AreEqual(32, single["SGN"].NhietDoTron);
            Assert.AreEqual(31.6, single["SGN"].NhietDo);
            Assert.AreEqual("Ít mây", single["SGN"].MoTa);
            Assert.AreEqual("bi-cloud-sun-fill", single["SGN"].Icon);
            Assert.AreEqual("14:45", single["SGN"].CapNhatLuc);

            string batchJson = "["
                + "{\"current\":{\"time\":\"2026-12-15T21:00\",\"temperature_2m\":18.4,\"weather_code\":0,\"is_day\":0}},"
                + "{\"current\":{\"time\":\"2026-12-15T21:00\",\"temperature_2m\":22.7,\"weather_code\":95,\"is_day\":0}}"
                + "]";
            var batch = ThoiTietService.PhanTichPhanHoi(new[] { "HAN", "DAD" }, batchJson);
            Assert.AreEqual(2, batch.Count);
            Assert.AreEqual("bi-moon-stars-fill", batch["HAN"].Icon);
            Assert.AreEqual("Đêm quang đãng", batch["HAN"].MoTa);
            Assert.AreEqual("storm", batch["DAD"].Tone);
            Assert.AreEqual("Dông sét", batch["DAD"].MoTa);
        }

        [TestMethod]
        public void LayThoiTiet_CacheVaLocMaKhongHopLe()
        {
            int callCount = 0;
            DateTime clock = new DateTime(2026, 12, 15, 7, 0, 0, DateTimeKind.Utc);
            var svc = new ThoiTietService(url =>
            {
                callCount++;
                return "{\"current\":{\"time\":\"2026-12-15T14:00\",\"temperature_2m\":29.2,\"weather_code\":3,\"is_day\":1}}";
            }, () => clock);

            var r1 = svc.LayThoiTiet(new[] { "sgn", "INVALID", "../hack", "999", "SGN" });
            Assert.AreEqual(1, callCount);
            Assert.AreEqual(1, r1.Count);
            Assert.AreEqual(29, r1["SGN"].NhietDoTron);

            clock = clock.AddMinutes(10);
            var r2 = svc.LayThoiTiet(new[] { "SGN" });
            Assert.AreEqual(1, callCount, "Trong 20 phút phải dùng cache, không gọi API lại.");
            Assert.AreEqual(29, r2["SGN"].NhietDoTron);

            clock = clock.AddMinutes(15);
            var r3 = svc.LayThoiTiet(new[] { "SGN" });
            Assert.AreEqual(2, callCount, "Sau 20 phút cache hết hạn phải gọi API mới.");
            Assert.AreEqual(29, r3["SGN"].NhietDoTron);
        }

        [TestMethod]
        public void LayThoiTiet_LoiMangKhongNemExceptionVaGiuDuLieuCu()
        {
            int callCount = 0;
            bool failNext = false;
            DateTime clock = new DateTime(2026, 12, 15, 7, 0, 0, DateTimeKind.Utc);
            var svc = new ThoiTietService(url =>
            {
                callCount++;
                if (failNext) throw new InvalidOperationException("Timeout");
                return "{\"current\":{\"time\":\"2026-12-15T14:00\",\"temperature_2m\":20.1,\"weather_code\":61,\"is_day\":1}}";
            }, () => clock);

            var ok = svc.LayThoiTiet(new[] { "DLI" });
            Assert.AreEqual(20, ok["DLI"].NhietDoTron);

            failNext = true;
            clock = clock.AddMinutes(25);
            var fallback = svc.LayThoiTiet(new[] { "DLI" });
            Assert.AreEqual(2, callCount);
            Assert.AreEqual(20, fallback["DLI"].NhietDoTron);
            Assert.AreEqual("Có mưa", fallback["DLI"].MoTa);

            var missing = svc.LayThoiTiet(new[] { "DAD" });
            Assert.AreEqual(0, missing.Count);
        }
    }
}
