using System;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class CartItem
    {
        public string Id { get; set; }
        public int? MaChuyenDi { get; set; }
        public string LoaiDichVu { get; set; }
        public string TuyenDuong { get; set; }
        public decimal DonGia { get; set; }
        public int SoLuong { get; set; }
        public string ThongTinChoNgoi { get; set; }
        public string LoaiPT { get; set; }
        public string Logo { get; set; }
        public string ThoiGianThem { get; set; }
        public DateTime NgayDi { get; set; }

        public decimal ThanhTien
        {
            get
            {
                return DonGia * SoLuong;
            }
        }

        public CartItem()
        {
            SoLuong = 1;
            ThoiGianThem = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
        }

        public CartItem(int? maChuyenDi, string loaiDichVu, string tuyenDuong, decimal donGia, string thongTinChoNgoi, string loaiPT, string logo, int soLuong = 1)
        {
            Id = "VTH" + Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
            MaChuyenDi = maChuyenDi;
            LoaiDichVu = loaiDichVu;
            TuyenDuong = tuyenDuong;
            DonGia = donGia;
            ThongTinChoNgoi = thongTinChoNgoi;
            LoaiPT = loaiPT;
            Logo = logo;
            SoLuong = soLuong > 0 ? soLuong : 1;
            ThoiGianThem = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
        }
    }
}

