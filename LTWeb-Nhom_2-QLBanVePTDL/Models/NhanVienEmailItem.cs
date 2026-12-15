namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    /// <summary>
    /// Thông tin email nhân viên hoặc quản trị viên để chuyển tiếp thư liên hệ.
    /// </summary>
    public class NhanVienEmailItem
    {
        public int MaND { get; set; }
        public string HoTen { get; set; }
        public string Email { get; set; }
        public int MaVaiTro { get; set; }

        public string TenVaiTro
        {
            get { return MaVaiTro == 1 ? "Quản trị viên" : "Nhân viên"; }
        }
    }
}
