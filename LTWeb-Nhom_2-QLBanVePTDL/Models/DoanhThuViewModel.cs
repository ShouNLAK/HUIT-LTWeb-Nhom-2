using System;
using System.Collections.Generic;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class DoanhThuViewModel
    {
        public DateTime? TuNgay { get; set; }
        public DateTime? DenNgay { get; set; }
        public int? Nam { get; set; }
        public List<int> DanhSachNam { get; set; } = new List<int>();

        public decimal TongDoanhThu { get; set; }
        public decimal TongTamTinh { get; set; }
        public decimal TongGiamGia { get; set; }
        public decimal TongPhiThue { get; set; }
        public decimal GiaTriTrungBinhDon { get; set; }

        public int SoDonThanhToan { get; set; }
        public int SoDonChoThanhToan { get; set; }
        public int SoDonDaHuy { get; set; }
        public int SoDonHoanTien { get; set; }
        public int SoDonChoDuyetHoan { get; set; }
        public int TongSoVeBan { get; set; }

        public List<DoanhThuThangItem> TheoThang { get; set; } = new List<DoanhThuThangItem>();
        public List<DoanhThuNhomItem> TheoLoaiPhuongTien { get; set; } = new List<DoanhThuNhomItem>();
        public List<DoanhThuNhomItem> TheoPhuongThuc { get; set; } = new List<DoanhThuNhomItem>();
        public List<DoanhThuTuyenItem> TopTuyenDuong { get; set; } = new List<DoanhThuTuyenItem>();
        public List<tblHoaDon> HoaDonGanDay { get; set; } = new List<tblHoaDon>();
    }

    public class DoanhThuThangItem
    {
        public int Nam { get; set; }
        public int Thang { get; set; }
        public string Nhan { get; set; }
        public int SoDon { get; set; }
        public decimal DoanhThu { get; set; }
        public int TyLeChieuCao { get; set; }
    }

    public class DoanhThuNhomItem
    {
        public string TenNhom { get; set; }
        public string BieuTuong { get; set; }
        public string MauSac { get; set; }
        public int SoLuong { get; set; }
        public decimal DoanhThu { get; set; }
        public decimal TyLePhanTram { get; set; }
    }

    public class DoanhThuTuyenItem
    {
        public string TuyenDuong { get; set; }
        public string LoaiPT { get; set; }
        public int SoVe { get; set; }
        public decimal DoanhThu { get; set; }
    }
}

