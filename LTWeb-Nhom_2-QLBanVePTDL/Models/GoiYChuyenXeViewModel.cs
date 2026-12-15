using System.Collections.Generic;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public static class CheDoUuTienGoiY
    {
        public const string CanBang = "can_bang";
        public const string TietKiem = "tiet_kiem";
        public const string DiChuyenNhanh = "di_chuyen_nhanh";
        public const string UuTienLoaiXe = "uu_tien_loai_xe";

        public static readonly string[] TatCa = new[]
        {
            CanBang,
            TietKiem,
            DiChuyenNhanh,
            UuTienLoaiXe
        };
    }

    public class BoTrongSoGoiY
    {
        public string MaCheDo { get; set; }
        public string TenCheDo { get; set; }
        public string MoTa { get; set; }
        public double TrongSoGia { get; set; }
        public double TrongSoThoiGian { get; set; }
        public double TrongSoLoaiXe { get; set; }
        public double TrongSoChoTrong { get; set; }

        public double TongTrongSo
        {
            get { return TrongSoGia + TrongSoThoiGian + TrongSoLoaiXe + TrongSoChoTrong; }
        }
    }

    public class NhuCauHanhKhachViewModel
    {
        public string MaDiemDi { get; set; }
        public string MaDiemDen { get; set; }
        public string NgayKhoiHanh { get; set; }
        public int SoHanhKhach { get; set; } = 1;
        public decimal? NganSachToiDa { get; set; }
        public bool BatBuocNganSach { get; set; } = true;
        public string KhungGio { get; set; }
        public bool BatBuocKhungGio { get; set; }
        public string LoaiXeMongMuon { get; set; }
        public bool BatBuocLoaiXe { get; set; }
        public int? MaHangUuTien { get; set; }
        public bool BatBuocNhaXe { get; set; }
        public string CheDoUuTien { get; set; } = CheDoUuTienGoiY.CanBang;
    }

    public class UngVienChuyenXe
    {
        public int MaChuyenDi { get; set; }
        public string MaChuyen { get; set; }
        public int MaLoaiPT { get; set; }
        public bool TrangThai { get; set; }
        public string SoHieuChuyen { get; set; }
        public string TenChuyenDi { get; set; }
        public int MaHang { get; set; }
        public string TenHang { get; set; }
        public string LogoHang { get; set; }
        public string MaDiemDi { get; set; }
        public string TenDiemDi { get; set; }
        public string MaDiemDen { get; set; }
        public string TenDiemDen { get; set; }
        public string GioKhoiHanh { get; set; }
        public string GioDen { get; set; }
        public string ThoiGianDiChuyen { get; set; }
        public int? ThoiGianPhut { get; set; }
        public decimal GiaCoBan { get; set; }
        public string MauXe { get; set; }
        public string NhomLoaiXe { get; set; }
        public string LoaiXe { get; set; }
        public string PhuongTien { get; set; }
        public string LoaiChuyen { get; set; }
        public int SoTang { get; set; }
        public int TongSoCho { get; set; }
        public int SoChoTrong { get; set; }
        public bool CoLoTrinh { get; set; }
        public int SoDiemLoTrinh { get; set; }
    }

    public class ChiTietDiemGoiYViewModel
    {
        public string MaTieuChi { get; set; }
        public string TenTieuChi { get; set; }
        public string GiaTriThucTe { get; set; }
        public double DiemChuanHoa { get; set; }
        public double TrongSo { get; set; }
        public double DiemDongGop { get; set; }
        public bool ThieuDuLieu { get; set; }
        public string GhiChu { get; set; }
    }

    public class KetQuaGoiYChuyenXeItem
    {
        public int Hang { get; set; }
        public int MaChuyenDi { get; set; }
        public string MaChuyen { get; set; }
        public string SoHieuChuyen { get; set; }
        public string TenChuyenDi { get; set; }
        public int MaHang { get; set; }
        public string TenHang { get; set; }
        public string LogoHang { get; set; }
        public string MaDiemDi { get; set; }
        public string TenDiemDi { get; set; }
        public string MaDiemDen { get; set; }
        public string TenDiemDen { get; set; }
        public string GioKhoiHanh { get; set; }
        public string GioDen { get; set; }
        public string ThoiGianDiChuyen { get; set; }
        public int? ThoiGianPhut { get; set; }
        public decimal GiaCoBan { get; set; }
        public string MauXe { get; set; }
        public string NhomLoaiXe { get; set; }
        public string LoaiXe { get; set; }
        public string PhuongTien { get; set; }
        public string LoaiChuyen { get; set; }
        public int SoTang { get; set; }
        public int TongSoCho { get; set; }
        public int SoChoTrong { get; set; }
        public bool CoLoTrinh { get; set; }
        public int SoDiemLoTrinh { get; set; }

        public bool KhopKhungGio { get; set; }
        public bool KhopNhaXeUuTien { get; set; }
        public bool KhopLoaiXe { get; set; }
        public bool VuotNganSachMem { get; set; }

        public double DiemTong { get; set; }
        public List<ChiTietDiemGoiYViewModel> ChiTietDiem { get; set; } = new List<ChiTietDiemGoiYViewModel>();
        public List<string> LyDoDeXuat { get; set; } = new List<string>();
        public List<string> CanhBaoDuLieu { get; set; } = new List<string>();
    }

    public class GoiYDieuChinhItem
    {
        public string LoaiDieuChinh { get; set; }
        public string NoiDung { get; set; }
        public string NhanNut { get; set; }
        public decimal? GiaTriNganSachDeXuat { get; set; }
    }

    public class ThongKeLocBatBuoc
    {
        public int TongChuyenKhaoSat { get; set; }
        public int BiLoaiDoKhongDuCho { get; set; }
        public int BiLoaiDoVuotNganSach { get; set; }
        public int BiLoaiDoKhungGio { get; set; }
        public int BiLoaiDoLoaiXe { get; set; }
        public int BiLoaiDoNhaXe { get; set; }
        public decimal? GiaThapNhatCungTuyen { get; set; }
        public int SoChoTrongLonNhatCungTuyen { get; set; }
    }

    public class KetQuaGoiYChuyenXeViewModel
    {
        public bool HopLe { get; set; }
        public string MaLoi { get; set; }
        public string ThongBaoLoi { get; set; }

        public NhuCauHanhKhachViewModel NhuCau { get; set; } = new NhuCauHanhKhachViewModel();
        public BoTrongSoGoiY BoTrongSoApDung { get; set; }
        public string NgayDaChon { get; set; }
        public string NgayDaChonHienThi { get; set; }

        public int TongChuyenCungTuyen { get; set; }
        public int TongUngVienDatDieuKien { get; set; }
        public string GhiChuMinhBach { get; set; }

        public List<KetQuaGoiYChuyenXeItem> DanhSachGoiY { get; set; } = new List<KetQuaGoiYChuyenXeItem>();
        public List<GoiYDieuChinhItem> GoiYDieuChinh { get; set; } = new List<GoiYDieuChinhItem>();
    }
}

