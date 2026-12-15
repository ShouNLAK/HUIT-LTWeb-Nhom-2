using System;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class ThongTinDatCho
    {
        public string HoTen { get; set; }
        public string SoDienThoai { get; set; }
        public string Email { get; set; }
        public string CCCD { get; set; }
        public string GhiChu { get; set; }
        public int? MaPTTT { get; set; }
        public bool DongYDieuKhoan { get; set; }
        public bool LuuLienHe { get; set; }
        public decimal? TongHienThi { get; set; }
        public string MaGuiForm { get; set; }
    }

    public class VeVuaGoTam
    {
        public CartItem Ve { get; set; }
        public DateTime ThoiDiemGo { get; set; }
    }
}
