using System.Collections.Generic;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public class ChuyenXeKhachSoSanhItem
    {
        public int MaChuyenDi { get; set; }
        public string MaChuyen { get; set; }
        public string SoHieuChuyen { get; set; }
        public string TenChuyenDi { get; set; }

        public string TenHang { get; set; }
        public string LogoHang { get; set; }

        public string MaDiemDi { get; set; }
        public string TenDiemDi { get; set; }
        public string TenBenXeDi { get; set; }

        public string MaDiemDen { get; set; }
        public string TenDiemDen { get; set; }
        public string TenBenXeDen { get; set; }

        public string GioKhoiHanh { get; set; }
        public string GioDen { get; set; }
        public string ThoiGianDiChuyen { get; set; }
        public int? ThoiGianPhut { get; set; }

        public decimal GiaCoBan { get; set; }

        public string MauXe { get; set; }
        public string LoaiXe { get; set; }
        public string PhuongTien { get; set; }
        public string LoaiChuyen { get; set; }

        public int SoTang { get; set; }
        public string MoTaSoTang { get; set; }

        public int TongSoCho { get; set; }
        public int SoChoTrong { get; set; }
        public bool HetCho { get; set; }

        public string TienNghi { get; set; }
        public List<string> DanhSachTienNghi { get; set; } = new List<string>();

        public bool LaGiaThapNhat { get; set; }
        public bool DongHangGiaThapNhat { get; set; }

        public bool LaThoiGianNganNhat { get; set; }
        public bool DongHangThoiGianNganNhat { get; set; }

        public bool LaNhieuChoTrongNhat { get; set; }
        public bool DongHangNhieuChoTrongNhat { get; set; }
    }

    public class SoSanhXeKhachViewModel
    {
        public bool HopLe { get; set; }
        public string MaLoi { get; set; }
        public string ThongBaoLoi { get; set; }

        public string NgayDaChon { get; set; }
        public string NgayDaChonHienThi { get; set; }
        public bool NgayDuocChuanHoa { get; set; }

        public string MaDiemDi { get; set; }
        public string TenDiemDi { get; set; }
        public string MaDiemDen { get; set; }
        public string TenDiemDen { get; set; }

        public bool CoDuLieuTienNghi { get; set; }
        public List<ChuyenXeKhachSoSanhItem> DanhSachChuyen { get; set; } = new List<ChuyenXeKhachSoSanhItem>();
    }
}

