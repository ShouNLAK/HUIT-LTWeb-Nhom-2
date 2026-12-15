using System;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public enum TrangThaiTruyVan
    {
        ThanhCong,
        ThatBai,
        ChuaThanhToan,
        KhongRo
    }

    public class KetQuaTruyVan
    {
        public TrangThaiTruyVan TrangThai { get; set; }
        public decimal SoTien { get; set; }
        public string MaGDCong { get; set; }
        public string MaNganHang { get; set; }
        public string MaPhanHoi { get; set; }
        public string DuLieuTho { get; set; }
        public string ThongBao { get; set; }
    }

    public class KetQuaHoan
    {
        public bool ThanhCong { get; set; }
        public bool KhongRo { get; set; }
        public string MaGDCong { get; set; }
        public string MaPhanHoi { get; set; }
        public string DuLieuTho { get; set; }
        public string ThongBao { get; set; }
    }

    public interface IVnpayApi
    {
        KetQuaTruyVan TruyVan(string txnRef, DateTime ngayTaoGiaoDich, string orderInfo, string ip);
        KetQuaHoan HoanTien(string txnRef, decimal soTien, bool toanPhan, string maGDCong, DateTime ngayTaoGiaoDich, string nguoiTao, string orderInfo, string ip);
    }
}
