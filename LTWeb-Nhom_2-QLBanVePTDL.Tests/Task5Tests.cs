using System;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class Task5Tests
    {
        [TestMethod]
        public void Cart_GiamGiaPTTT_KhongConGiamCungChoMa2()
        {
            var cart = new Cart
            {
                MaPTTT = 2,
                TyLeGiamPTTT = 0m
            };
            cart.Them(new CartItem(1, "VN123", "HAN - SGN", 1000000m, "Chỗ: 1A | Hạng: Phổ thông | Chuyến: VN123 | Ngày đi: 2026-12-20", "flight", ""));

            Assert.AreEqual(0m, cart.GiamGiaPTTT);
            Assert.AreEqual(1000000m, cart.TongThanhToan);
        }

        [TestMethod]
        public void Cart_GiamGiaPTTT_DungTyLeTuCsdlVaLamTronAwayFromZero()
        {
            var cart = new Cart
            {
                MaPTTT = 1,
                TyLeGiamPTTT = 0.05m
            };
            cart.Them(new CartItem(1, "VN123", "HAN - SGN", 100010m, "Chỗ: 1A", "flight", ""));

            // 100010 * 0.05 = 5000.5 -> làm tròn AwayFromZero thành 5001
            Assert.AreEqual(5001m, cart.GiamGiaPTTT);
            Assert.AreEqual(95009m, cart.TongThanhToan);
        }

        [TestMethod]
        public void CartItem_NgayDi_MacDinhLaDefaultVaGanDuoc()
        {
            var item = new CartItem();
            Assert.AreEqual(default(DateTime), item.NgayDi);

            var ngay = new DateTime(2026, 12, 25);
            item.NgayDi = ngay;
            Assert.AreEqual(ngay, item.NgayDi);
        }
    }
}
