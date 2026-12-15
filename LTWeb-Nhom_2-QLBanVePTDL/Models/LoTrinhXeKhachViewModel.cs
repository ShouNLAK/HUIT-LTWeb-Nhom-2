using System.Collections.Generic;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public static class LoaiDiemLoTrinh
    {
        public const string XuatPhat = "XUAT_PHAT";
        public const string DiemDung = "DIEM_DUNG";
        public const string TramNghi = "TRAM_NGHI";
        public const string DiemDen = "DIEM_DEN";

        public static readonly string[] TatCa = new[]
        {
            XuatPhat,
            DiemDung,
            TramNghi,
            DiemDen
        };
    }

    public class DiemDungInputModel
    {
        public int MaDiemDung { get; set; }
        public string TenDiemDung { get; set; }
        public string DiaChi { get; set; }
        public string ViDoRaw { get; set; }
        public string KinhDoRaw { get; set; }
        public bool TrangThai { get; set; } = true;
    }

    public class LoTrinhItemInputModel
    {
        public int MaDiemDung { get; set; }
        public int ThuTu { get; set; }
        public int PhutTuLucKhoiHanh { get; set; }
        public int ThoiGianDungPhut { get; set; }
        public string LoaiDiem { get; set; }
        public string GhiChu { get; set; }
    }

    public class KetQuaThaoTacLoTrinh
    {
        public bool ThanhCong { get; set; }
        public string MaLoi { get; set; }
        public string ThongBao { get; set; }
        public int? MaDoiTuong { get; set; }
        public List<string> DanhSachCanhBao { get; set; } = new List<string>();
    }

    public class DiemLoTrinhHienThiItem
    {
        public int MaLoTrinh { get; set; }
        public int MaDiemDung { get; set; }
        public int ThuTu { get; set; }
        public string TenDiemDung { get; set; }
        public string DiaChi { get; set; }
        public decimal? ViDo { get; set; }
        public decimal? KinhDo { get; set; }
        public bool CoToaDoHopLe { get; set; }
        public int PhutTuLucKhoiHanh { get; set; }
        public int ThoiGianDungPhut { get; set; }
        public string LoaiDiem { get; set; }
        public string TenLoaiDiem { get; set; }
        public string GhiChu { get; set; }

        public string GioDenDuKien { get; set; }
        public string NgayDenDuKien { get; set; }
        public int LechNgayDen { get; set; }
        public string NhanLechNgayDen { get; set; }

        public string GioRoiDuKien { get; set; }
        public string NgayRoiDuKien { get; set; }
        public int LechNgayRoi { get; set; }
    }

    public class LoTrinhXeKhachViewModel
    {
        public bool HopLe { get; set; }
        public string MaLoi { get; set; }
        public string ThongBaoLoi { get; set; }

        public bool CoLoTrinh { get; set; }
        public string ThongBaoRong { get; set; }

        public int MaChuyenDi { get; set; }
        public string SoHieuChuyen { get; set; }
        public string TenChuyenDi { get; set; }
        public string MaDiemDi { get; set; }
        public string MaDiemDen { get; set; }
        public string GioKhoiHanh { get; set; }
        public string NgayKhoiHanh { get; set; }
        public string NgayKhoiHanhHienThi { get; set; }

        public int TongThoiGianPhut { get; set; }
        public string TongThoiGianHienThi { get; set; }
        public int TongThoiGianDungPhut { get; set; }
        public int SoDiemDungTrungGian { get; set; }

        public int SoDiemCoToaDo { get; set; }
        public bool CoBanDo { get; set; }

        public List<string> DanhSachCanhBao { get; set; } = new List<string>();
        public List<DiemLoTrinhHienThiItem> DanhSachDiem { get; set; } = new List<DiemLoTrinhHienThiItem>();
    }

    public class AdminLoTrinhPageViewModel
    {
        public List<tblChuyenDi> DanhSachChuyenXeKhach { get; set; } = new List<tblChuyenDi>();
        public tblChuyenDi ChuyenDangChon { get; set; }
        public List<tblDiemDungXeKhach> DanhSachDiemDung { get; set; } = new List<tblDiemDungXeKhach>();
        public Dictionary<int, int> SoChuyenSuDungDiemDung { get; set; } = new Dictionary<int, int>();
        public Dictionary<int, int> SoDiemTheoChuyen { get; set; } = new Dictionary<int, int>();
        public LoTrinhXeKhachViewModel LoTrinhHienTai { get; set; }
    }
}

