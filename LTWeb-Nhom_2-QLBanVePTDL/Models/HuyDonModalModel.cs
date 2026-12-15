using System.Collections.Generic;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class HuyDonModalModel
    {
        public string MaDonHang { get; set; }
        public List<string> DanhSachGhe { get; set; } = new List<string>();
    }
}
