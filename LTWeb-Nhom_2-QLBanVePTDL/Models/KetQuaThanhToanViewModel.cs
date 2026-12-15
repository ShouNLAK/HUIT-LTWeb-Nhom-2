using System;
using System.Collections.Generic;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class BuocKiemTraViewModel
    {
        public string TieuDe { get; set; }
        public string TrangThai { get; set; }
        public string ChiTiet { get; set; }
    }

    public class KetQuaThanhToanViewModel
    {
        public List<BuocKiemTraViewModel> CacBuoc { get; set; } = new List<BuocKiemTraViewModel>();
        public string MaDonHang { get; set; }
        public string Token { get; set; }
        public decimal? SoTien { get; set; }
        public DateTime? HanThanhToan { get; set; }
        public string MaPhanHoi { get; set; }
        public string TieuDeKetQua { get; set; }
        public string ThongBaoChinh { get; set; }
        public string ThongBaoPhu { get; set; }
        public string LoaiThongBao { get; set; } = "info";
        public bool CoTheXemVe { get; set; }
        public bool CoTheThuLai { get; set; }
        public bool CoLinkDonCho { get; set; }
    }
}
