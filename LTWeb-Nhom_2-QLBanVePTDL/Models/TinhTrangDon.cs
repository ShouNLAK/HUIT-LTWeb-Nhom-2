namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public static class TinhTrangDon
    {
        public const int DaThanhToan = 1;
        public const int ChoThanhToan = 2;
        public const int DaHuy = 3;
        public const int DaHoanTien = 4;
        public const int ChoDuyetHoan = 5;

        public static bool GiuGhe(int maTinhTrang)
        {
            return maTinhTrang == DaThanhToan
                || maTinhTrang == ChoThanhToan
                || maTinhTrang == ChoDuyetHoan;
        }
    }
}
