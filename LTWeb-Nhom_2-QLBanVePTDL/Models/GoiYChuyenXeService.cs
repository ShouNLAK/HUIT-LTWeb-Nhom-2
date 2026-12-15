using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public static class GoiYChuyenXeService
    {
        public const int MaLoaiPhuongTienXeKhach = 3;
        public const int SoKetQuaToiDa = 5;
        public const double DiemTrungTinhThieuDuLieu = 0.5;

        // Trọng số thiết kế sẵn theo từng chế độ ưu tiên (tổng luôn bằng 1.00)
        private static readonly Dictionary<string, BoTrongSoGoiY> BangTrongSoMacDinh =
            new Dictionary<string, BoTrongSoGoiY>(StringComparer.OrdinalIgnoreCase)
            {
                {
                    CheDoUuTienGoiY.CanBang,
                    new BoTrongSoGoiY
                    {
                        MaCheDo = CheDoUuTienGoiY.CanBang,
                        TenCheDo = "Cân bằng",
                        MoTa = "Kết hợp hài hòa giữa giá vé, thời gian di chuyển, loại xe và số chỗ trống.",
                        TrongSoGia = 0.40,
                        TrongSoThoiGian = 0.30,
                        TrongSoLoaiXe = 0.20,
                        TrongSoChoTrong = 0.10
                    }
                },
                {
                    CheDoUuTienGoiY.TietKiem,
                    new BoTrongSoGoiY
                    {
                        MaCheDo = CheDoUuTienGoiY.TietKiem,
                        TenCheDo = "Tiết kiệm chi phí",
                        MoTa = "Ưu tiên cao nhất các chuyến có giá vé cơ bản thấp.",
                        TrongSoGia = 0.70,
                        TrongSoThoiGian = 0.10,
                        TrongSoLoaiXe = 0.10,
                        TrongSoChoTrong = 0.10
                    }
                },
                {
                    CheDoUuTienGoiY.DiChuyenNhanh,
                    new BoTrongSoGoiY
                    {
                        MaCheDo = CheDoUuTienGoiY.DiChuyenNhanh,
                        TenCheDo = "Thời gian di chuyển ngắn",
                        MoTa = "Ưu tiên cao nhất các chuyến có thời gian hành trình ngắn.",
                        TrongSoGia = 0.15,
                        TrongSoThoiGian = 0.70,
                        TrongSoLoaiXe = 0.05,
                        TrongSoChoTrong = 0.10
                    }
                },
                {
                    CheDoUuTienGoiY.UuTienLoaiXe,
                    new BoTrongSoGoiY
                    {
                        MaCheDo = CheDoUuTienGoiY.UuTienLoaiXe,
                        TenCheDo = "Ưu tiên phù hợp loại xe",
                        MoTa = "Ưu tiên cao nhất dòng xe khớp với lựa chọn của bạn.",
                        TrongSoGia = 0.10,
                        TrongSoThoiGian = 0.10,
                        TrongSoLoaiXe = 0.70,
                        TrongSoChoTrong = 0.10
                    }
                }
            };

        public static IReadOnlyList<BoTrongSoGoiY> LayTatCaBoTrongSo()
        {
            return new[]
            {
                BangTrongSoMacDinh[CheDoUuTienGoiY.CanBang],
                BangTrongSoMacDinh[CheDoUuTienGoiY.TietKiem],
                BangTrongSoMacDinh[CheDoUuTienGoiY.DiChuyenNhanh],
                BangTrongSoMacDinh[CheDoUuTienGoiY.UuTienLoaiXe]
            };
        }

        public static BoTrongSoGoiY LayBoTrongSo(string cheDoUuTien)
        {
            string key = ChuanHoaCheDoUuTien(cheDoUuTien);
            BoTrongSoGoiY found;
            if (BangTrongSoMacDinh.TryGetValue(key, out found))
            {
                return found;
            }
            return BangTrongSoMacDinh[CheDoUuTienGoiY.CanBang];
        }

        public static string ChuanHoaCheDoUuTien(string raw)
        {
            string val = (raw ?? string.Empty).Trim().ToLowerInvariant();
            if (BangTrongSoMacDinh.ContainsKey(val))
            {
                return val;
            }
            return CheDoUuTienGoiY.CanBang;
        }

        public static bool KiemTraTrongSo(BoTrongSoGoiY boTrongSo, out string maLoi, out string thongBao)
        {
            maLoi = null;
            thongBao = null;
            if (boTrongSo == null)
            {
                maLoi = "TRONG_SO_RONG";
                thongBao = "Cấu hình trọng số không được để trống.";
                return false;
            }

            double[] weights =
            {
                boTrongSo.TrongSoGia,
                boTrongSo.TrongSoThoiGian,
                boTrongSo.TrongSoLoaiXe,
                boTrongSo.TrongSoChoTrong
            };

            if (weights.Any(w => double.IsNaN(w) || double.IsInfinity(w) || w < 0))
            {
                maLoi = "TRONG_SO_AM";
                thongBao = "Trọng số tiêu chí không được âm hoặc không hợp lệ.";
                return false;
            }

            double sum = weights.Sum();
            if (Math.Abs(sum - 1.0) > 1e-6)
            {
                maLoi = "TONG_TRONG_SO_KHONG_BANG_1";
                thongBao = string.Format(CultureInfo.InvariantCulture, "Tổng trọng số phải bằng 1.00 (hiện tại: {0:0.####}).", sum);
                return false;
            }

            return true;
        }

        public static string LayNhomLoaiXe(string mauXe)
        {
            switch (mauXe)
            {
                case "LIMO_11":
                case "LIMO_20":
                    return "ghevip";
                case "CABIN_22":
                case "CABIN_24":
                    return "cabin";
                case "LIMO_34":
                    return "limo34";
                default:
                    return "giuong40";
            }
        }

        public static string LayTenNhomLoaiXe(string nhomLoaiXe)
        {
            switch ((nhomLoaiXe ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "giuong40":
                    return "Giường nằm 40 chỗ";
                case "limo34":
                    return "Limousine 34 giường";
                case "cabin":
                    return "Cabin VIP / Cabin Đôi";
                case "ghevip":
                    return "Ghế VIP Limousine (1 tầng)";
                default:
                    return "Tất cả loại xe";
            }
        }

        public static string LayTenKhungGio(string khungGio)
        {
            switch ((khungGio ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "sang":
                    return "Buổi sáng (00:00 - 11:59)";
                case "chieu":
                    return "Buổi chiều (12:00 - 17:59)";
                case "toi":
                    return "Buổi tối & đêm (18:00 - 23:59)";
                default:
                    return "Mọi khung giờ";
            }
        }

        public static bool KhopKhungGio(string gioKhoiHanh, string khungGio)
        {
            string kg = (khungGio ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(kg))
            {
                return true;
            }
            string gio = (gioKhoiHanh ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(gio))
            {
                return false;
            }
            switch (kg)
            {
                case "sang":
                    return string.Compare(gio, "12:00", StringComparison.Ordinal) < 0;
                case "chieu":
                    return string.Compare(gio, "12:00", StringComparison.Ordinal) >= 0
                        && string.Compare(gio, "18:00", StringComparison.Ordinal) < 0;
                case "toi":
                    return string.Compare(gio, "18:00", StringComparison.Ordinal) >= 0;
                default:
                    return true;
            }
        }

        public static double TinhDiemPhuHopLoaiXe(string nhomLoaiXeChuyen, string loaiXeMongMuon, out string ghiChu)
        {
            string mongMuon = (loaiXeMongMuon ?? string.Empty).Trim().ToLowerInvariant();
            string thucTe = (nhomLoaiXeChuyen ?? string.Empty).Trim().ToLowerInvariant();

            if (string.IsNullOrEmpty(mongMuon))
            {
                ghiChu = "Không giới hạn loại xe, áp dụng điểm đồng đều 1.00.";
                return 1.0;
            }

            if (string.IsNullOrEmpty(thucTe))
            {
                ghiChu = "Thiếu thông tin loại xe, áp dụng điểm trung tính 0.50.";
                return DiemTrungTinhThieuDuLieu;
            }

            if (string.Equals(thucTe, mongMuon, StringComparison.OrdinalIgnoreCase))
            {
                ghiChu = "Khớp đúng loại xe mong muốn.";
                return 1.0;
            }

            // Hai nhóm giường nằm 2 tầng kế cận (giuong40 <-> limo34 hoặc limo34 <-> cabin)
            if ((mongMuon == "giuong40" && thucTe == "limo34")
                || (mongMuon == "limo34" && (thucTe == "giuong40" || thucTe == "cabin"))
                || (mongMuon == "cabin" && thucTe == "limo34"))
            {
                ghiChu = "Cùng kiểu xe giường/phòng nằm 2 tầng, khác phân khúc gần kề.";
                return 0.65;
            }

            // Giường nằm 40 chỗ <-> Cabin VIP (đều 2 tầng nằm nhưng chênh lệch cấu trúc phòng)
            if ((mongMuon == "giuong40" && thucTe == "cabin")
                || (mongMuon == "cabin" && thucTe == "giuong40"))
            {
                ghiChu = "Cùng xe 2 tầng nhưng khác phân khúc (giường tiêu chuẩn và cabin riêng).";
                return 0.40;
            }

            // Khác hẳn cấu trúc 1 tầng ghế ngồi (ghevip) và 2 tầng giường nằm
            ghiChu = "Khác cấu trúc khoang xe (1 tầng ghế ngồi so với 2 tầng giường/cabin).";
            return 0.35;
        }

        public static KetQuaGoiYChuyenXeViewModel GoiYChuyenXe(
            QLBanVePTDLEntities db,
            NhuCauHanhKhachViewModel nhuCau,
            BoTrongSoGoiY trongSoTuyChinh = null,
            bool xuLyDonHetHan = true)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            var nhuCauChuan = ChuanHoaNhuCau(nhuCau);
            List<UngVienChuyenXe> tatCaChuyen = TruyVanChuyenXeKhach(db, nhuCauChuan, xuLyDonHetHan);
            return GoiYTuDanhSach(tatCaChuyen, nhuCauChuan, trongSoTuyChinh);
        }

        // Tầng 1: Truy vấn dữ liệu chuyến xe khách thực tế từ CSDL (không N+1)
        public static List<UngVienChuyenXe> TruyVanChuyenXeKhach(
            QLBanVePTDLEntities db,
            NhuCauHanhKhachViewModel nhuCau,
            bool xuLyDonHetHan = true)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            if (xuLyDonHetHan)
            {
                DonHangService.XuLyDonHetHan(db);
            }

            string from = ((nhuCau != null ? nhuCau.MaDiemDi : null) ?? string.Empty).Trim();
            string to = ((nhuCau != null ? nhuCau.MaDiemDen : null) ?? string.Empty).Trim();

            var query = db.tblChuyenDis
                .AsNoTracking()
                .Include(c => c.tblHangVanChuyen)
                .Include(c => c.tblDiaDiem)
                .Include(c => c.tblDiaDiem1)
                .Where(c => c.MaLoaiPT == MaLoaiPhuongTienXeKhach && c.TrangThai);

            if (!string.IsNullOrEmpty(from))
            {
                query = query.Where(c => c.MaDiemDi == from);
            }
            if (!string.IsNullOrEmpty(to))
            {
                query = query.Where(c => c.MaDiemDen == to);
            }

            List<tblChuyenDi> chuyenList = query.ToList();
            if (chuyenList.Count == 0)
            {
                return new List<UngVienChuyenXe>();
            }

            List<int> ids = chuyenList.Select(c => c.MaChuyenDi).ToList();

            Dictionary<int, List<string>> gheDaDatTheoChuyen = db.tblGhes
                .AsNoTracking()
                .Where(g => ids.Contains(g.MaChuyenDi) && g.DaDat)
                .Select(g => new { g.MaChuyenDi, g.SoGhe })
                .ToList()
                .GroupBy(g => g.MaChuyenDi)
                .ToDictionary(gr => gr.Key, gr => gr.Select(x => x.SoGhe).ToList());

            Dictionary<int, int> soDiemLoTrinhTheoChuyen = db.tblLoTrinhXeKhaches
                .AsNoTracking()
                .Where(l => ids.Contains(l.MaChuyenDi))
                .GroupBy(l => l.MaChuyenDi)
                .Select(gr => new { MaChuyenDi = gr.Key, SoDiem = gr.Count() })
                .ToDictionary(x => x.MaChuyenDi, x => x.SoDiem);

            var result = new List<UngVienChuyenXe>(chuyenList.Count);
            foreach (tblChuyenDi c in chuyenList)
            {
                List<string> daDat;
                if (!gheDaDatTheoChuyen.TryGetValue(c.MaChuyenDi, out daDat))
                {
                    daDat = new List<string>();
                }

                int soDiemLoTrinh;
                soDiemLoTrinhTheoChuyen.TryGetValue(c.MaChuyenDi, out soDiemLoTrinh);

                string mauXe = SoDoCho.XacDinhMauXeKhach(c);
                int tongSoCho = SoDoCho.TongSoChoTheoSoDo(c);
                int soChoTrong = SoDoCho.TinhSoChoTrongThucTe(c, daDat);

                string tenHang = c.tblHangVanChuyen != null && !string.IsNullOrWhiteSpace(c.tblHangVanChuyen.TenHang)
                    ? c.tblHangVanChuyen.TenHang
                    : c.TenChuyenDi;
                string logoHang = c.tblHangVanChuyen != null && !string.IsNullOrWhiteSpace(c.tblHangVanChuyen.Logo)
                    ? c.tblHangVanChuyen.Logo
                    : (!string.IsNullOrWhiteSpace(c.HinhAnh) ? c.HinhAnh : "Content/img/Phuong-Trang.png");

                // Lưu ý EDMX: tblDiaDiem1 là Điểm đi, tblDiaDiem là Điểm đến
                string tenDiemDi = c.tblDiaDiem1 != null && !string.IsNullOrWhiteSpace(c.tblDiaDiem1.TenDiaDiem)
                    ? c.tblDiaDiem1.TenDiaDiem
                    : c.MaDiemDi;
                string tenDiemDen = c.tblDiaDiem != null && !string.IsNullOrWhiteSpace(c.tblDiaDiem.TenDiaDiem)
                    ? c.tblDiaDiem.TenDiaDiem
                    : c.MaDiemDen;

                result.Add(new UngVienChuyenXe
                {
                    MaChuyenDi = c.MaChuyenDi,
                    MaChuyen = c.MaChuyen,
                    MaLoaiPT = c.MaLoaiPT,
                    TrangThai = c.TrangThai,
                    SoHieuChuyen = c.SoHieuChuyen,
                    TenChuyenDi = c.TenChuyenDi,
                    MaHang = c.MaHang,
                    TenHang = tenHang,
                    LogoHang = logoHang,
                    MaDiemDi = c.MaDiemDi,
                    TenDiemDi = tenDiemDi,
                    MaDiemDen = c.MaDiemDen,
                    TenDiemDen = tenDiemDen,
                    GioKhoiHanh = c.GioKhoiHanh,
                    GioDen = c.GioDen,
                    ThoiGianDiChuyen = c.ThoiGianDiChuyen,
                    ThoiGianPhut = SoSanhXeKhachService.PhanTichThoiGianPhut(c.ThoiGianDiChuyen, c.GioKhoiHanh, c.GioDen),
                    GiaCoBan = c.GiaCoBan,
                    MauXe = mauXe,
                    NhomLoaiXe = LayNhomLoaiXe(mauXe),
                    LoaiXe = SoSanhXeKhachService.LayTenLoaiXe(mauXe),
                    PhuongTien = c.PhuongTien,
                    LoaiChuyen = c.LoaiChuyen,
                    SoTang = SoSanhXeKhachService.LaySoTang(mauXe),
                    TongSoCho = tongSoCho,
                    SoChoTrong = soChoTrong,
                    CoLoTrinh = soDiemLoTrinh >= 2,
                    SoDiemLoTrinh = soDiemLoTrinh
                });
            }

            return result;
        }

        public static KetQuaGoiYChuyenXeViewModel GoiYTuDanhSach(
            IList<UngVienChuyenXe> tatCaUngVien,
            NhuCauHanhKhachViewModel nhuCau,
            BoTrongSoGoiY trongSoTuyChinh = null)
        {
            var nhuCauChuan = ChuanHoaNhuCau(nhuCau);
            BoTrongSoGoiY boTrongSo = trongSoTuyChinh ?? LayBoTrongSo(nhuCauChuan.CheDoUuTien);

            var kqNgay = VnValidation.PhanTichNgayKhoiHanh(nhuCauChuan.NgayKhoiHanh, batBuoc: false);
            if (!kqNgay.HopLe)
            {
                return new KetQuaGoiYChuyenXeViewModel
                {
                    HopLe = false,
                    MaLoi = kqNgay.MaLoi,
                    ThongBaoLoi = kqNgay.ThongBaoLoi,
                    NhuCau = nhuCauChuan,
                    BoTrongSoApDung = boTrongSo,
                    NgayDaChon = string.Empty,
                    NgayDaChonHienThi = string.Empty
                };
            }
            string ngayHopLe = kqNgay.NgayChuanHoa;
            nhuCauChuan.NgayKhoiHanh = ngayHopLe;

            string maLoiTrongSo;
            string thongBaoTrongSo;
            if (!KiemTraTrongSo(boTrongSo, out maLoiTrongSo, out thongBaoTrongSo))
            {
                return new KetQuaGoiYChuyenXeViewModel
                {
                    HopLe = false,
                    MaLoi = maLoiTrongSo,
                    ThongBaoLoi = thongBaoTrongSo,
                    NhuCau = nhuCauChuan,
                    BoTrongSoApDung = boTrongSo,
                    NgayDaChon = ngayHopLe,
                    NgayDaChonHienThi = DinhDangNgay(ngayHopLe)
                };
            }

            if (nhuCauChuan.SoHanhKhach < 1 || nhuCauChuan.SoHanhKhach > 20)
            {
                return new KetQuaGoiYChuyenXeViewModel
                {
                    HopLe = false,
                    MaLoi = "SO_HANH_KHACH_KHONG_HOP_LE",
                    ThongBaoLoi = "Số hành khách phải nằm trong khoảng từ 1 đến 20.",
                    NhuCau = nhuCauChuan,
                    BoTrongSoApDung = boTrongSo,
                    NgayDaChon = ngayHopLe,
                    NgayDaChonHienThi = DinhDangNgay(ngayHopLe)
                };
            }

            if (nhuCauChuan.NganSachToiDa.HasValue && nhuCauChuan.NganSachToiDa.Value <= 0)
            {
                return new KetQuaGoiYChuyenXeViewModel
                {
                    HopLe = false,
                    MaLoi = "NGAN_SACH_KHONG_HOP_LE",
                    ThongBaoLoi = "Ngân sách tối đa mỗi người phải lớn hơn 0 đ.",
                    NhuCau = nhuCauChuan,
                    BoTrongSoApDung = boTrongSo,
                    NgayDaChon = ngayHopLe,
                    NgayDaChonHienThi = DinhDangNgay(ngayHopLe)
                };
            }

            // Tầng 2: Hard Filtering
            ThongKeLocBatBuoc thongKeLoc;
            List<UngVienChuyenXe> datDieuKien = LocDieuKienBatBuoc(tatCaUngVien ?? new List<UngVienChuyenXe>(), nhuCauChuan, out thongKeLoc);

            var vm = new KetQuaGoiYChuyenXeViewModel
            {
                HopLe = true,
                NhuCau = nhuCauChuan,
                BoTrongSoApDung = boTrongSo,
                NgayDaChon = ngayHopLe,
                NgayDaChonHienThi = DinhDangNgay(ngayHopLe),
                TongChuyenCungTuyen = thongKeLoc.TongChuyenKhaoSat,
                TongUngVienDatDieuKien = datDieuKien.Count,
                GhiChuMinhBach = "Điểm phù hợp (0–100) được tính bằng phương pháp Weighted Scoring với bộ trọng số thiết kế sẵn theo chế độ ưu tiên, không phải mô hình Machine Learning hay xác suất. Số chỗ còn trống phản ánh dữ liệu hiện tại của chuyến xe, chưa tách riêng tồn chỗ theo từng ngày khởi hành."
            };

            if (datDieuKien.Count == 0)
            {
                vm.GoiYDieuChinh = TaoGoiYDieuChinhKhiKhongCoKetQua(nhuCauChuan, thongKeLoc);
                return vm;
            }

            // Tầng 3 + 4: Normalization & Weighted Scoring
            List<KetQuaGoiYChuyenXeItem> daChamDiem = ChuanHoaVaChamDiem(datDieuKien, nhuCauChuan, boTrongSo);

            // Tầng 5: Deterministic Ranking + Top 5
            List<KetQuaGoiYChuyenXeItem> topKetQua = XepHangVaCatTop(daChamDiem, nhuCauChuan);

            // Tầng 6: Explainability từ dữ liệu thực
            TaoGiaiThich(topKetQua, daChamDiem, nhuCauChuan, boTrongSo);

            vm.DanhSachGoiY = topKetQua;
            return vm;
        }

        public static List<UngVienChuyenXe> LocDieuKienBatBuoc(
            IList<UngVienChuyenXe> danhSachNguon,
            NhuCauHanhKhachViewModel nhuCau,
            out ThongKeLocBatBuoc thongKe)
        {
            thongKe = new ThongKeLocBatBuoc();
            var ketQua = new List<UngVienChuyenXe>();
            if (danhSachNguon == null || danhSachNguon.Count == 0)
            {
                return ketQua;
            }

            string from = (nhuCau.MaDiemDi ?? string.Empty).Trim();
            string to = (nhuCau.MaDiemDen ?? string.Empty).Trim();

            var cungTuyen = danhSachNguon
                .Where(c => c != null
                    && c.MaLoaiPT == MaLoaiPhuongTienXeKhach
                    && c.TrangThai
                    && (string.IsNullOrEmpty(from) || string.Equals(c.MaDiemDi, from, StringComparison.OrdinalIgnoreCase))
                    && (string.IsNullOrEmpty(to) || string.Equals(c.MaDiemDen, to, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            thongKe.TongChuyenKhaoSat = cungTuyen.Count;
            if (cungTuyen.Count > 0)
            {
                var giaHopLe = cungTuyen.Where(c => c.GiaCoBan > 0).Select(c => c.GiaCoBan).ToList();
                if (giaHopLe.Count > 0)
                {
                    thongKe.GiaThapNhatCungTuyen = giaHopLe.Min();
                }
                thongKe.SoChoTrongLonNhatCungTuyen = cungTuyen.Max(c => c.SoChoTrong);
            }

            foreach (var c in cungTuyen)
            {
                bool dat = true;

                if (c.SoChoTrong < nhuCau.SoHanhKhach)
                {
                    thongKe.BiLoaiDoKhongDuCho++;
                    dat = false;
                }

                if (nhuCau.NganSachToiDa.HasValue && nhuCau.NganSachToiDa.Value > 0 && nhuCau.BatBuocNganSach)
                {
                    if (c.GiaCoBan > nhuCau.NganSachToiDa.Value)
                    {
                        thongKe.BiLoaiDoVuotNganSach++;
                        dat = false;
                    }
                }

                if (!string.IsNullOrEmpty(nhuCau.KhungGio) && nhuCau.BatBuocKhungGio)
                {
                    if (!KhopKhungGio(c.GioKhoiHanh, nhuCau.KhungGio))
                    {
                        thongKe.BiLoaiDoKhungGio++;
                        dat = false;
                    }
                }

                if (!string.IsNullOrEmpty(nhuCau.LoaiXeMongMuon) && nhuCau.BatBuocLoaiXe)
                {
                    if (!string.Equals(c.NhomLoaiXe, nhuCau.LoaiXeMongMuon, StringComparison.OrdinalIgnoreCase))
                    {
                        thongKe.BiLoaiDoLoaiXe++;
                        dat = false;
                    }
                }

                if (nhuCau.MaHangUuTien.HasValue && nhuCau.MaHangUuTien.Value > 0 && nhuCau.BatBuocNhaXe)
                {
                    if (c.MaHang != nhuCau.MaHangUuTien.Value)
                    {
                        thongKe.BiLoaiDoNhaXe++;
                        dat = false;
                    }
                }

                if (dat)
                {
                    ketQua.Add(c);
                }
            }

            return ketQua;
        }

        private static List<KetQuaGoiYChuyenXeItem> ChuanHoaVaChamDiem(
            List<UngVienChuyenXe> ungViens,
            NhuCauHanhKhachViewModel nhuCau,
            BoTrongSoGoiY w)
        {
            var validPrices = ungViens.Where(x => x.GiaCoBan > 0).Select(x => (double)x.GiaCoBan).ToList();
            double minPrice = validPrices.Count > 0 ? validPrices.Min() : 0;
            double maxPrice = validPrices.Count > 0 ? validPrices.Max() : 0;

            var validDurations = ungViens.Where(x => x.ThoiGianPhut.HasValue && x.ThoiGianPhut.Value > 0).Select(x => (double)x.ThoiGianPhut.Value).ToList();
            double minDur = validDurations.Count > 0 ? validDurations.Min() : 0;
            double maxDur = validDurations.Count > 0 ? validDurations.Max() : 0;

            double minSeats = ungViens.Min(x => (double)Math.Max(0, x.SoChoTrong));
            double maxSeats = ungViens.Max(x => (double)Math.Max(0, x.SoChoTrong));

            var ketQua = new List<KetQuaGoiYChuyenXeItem>(ungViens.Count);

            foreach (var u in ungViens)
            {
                var canhBao = new List<string>();

                // 1. Giá vé (chi phí - càng nhỏ càng tốt)
                double normPrice;
                bool missingPrice = u.GiaCoBan <= 0;
                string priceNote;
                if (missingPrice)
                {
                    normPrice = DiemTrungTinhThieuDuLieu;
                    priceNote = "Thiếu dữ liệu giá vé hợp lệ, áp dụng mức chuẩn hóa trung tính 0.50.";
                    canhBao.Add(priceNote);
                }
                else if (Math.Abs(maxPrice - minPrice) < 1e-9)
                {
                    normPrice = 1.0;
                    priceNote = "Các chuyến ứng viên có cùng mức giá, gán điểm chuẩn hóa 1.00.";
                }
                else
                {
                    normPrice = (maxPrice - (double)u.GiaCoBan) / (maxPrice - minPrice);
                    priceNote = "Chuẩn hóa chi phí (giá càng thấp điểm càng cao).";
                }
                normPrice = KepTrongKhoang01(normPrice);

                // 2. Thời gian di chuyển (chi phí - càng nhỏ càng tốt)
                double normDuration;
                bool missingDuration = !u.ThoiGianPhut.HasValue || u.ThoiGianPhut.Value <= 0;
                string durationNote;
                if (missingDuration)
                {
                    normDuration = DiemTrungTinhThieuDuLieu;
                    durationNote = "Thiếu dữ liệu thời gian di chuyển, áp dụng mức chuẩn hóa trung tính 0.50.";
                    canhBao.Add(durationNote);
                }
                else if (Math.Abs(maxDur - minDur) < 1e-9)
                {
                    normDuration = 1.0;
                    durationNote = "Các chuyến ứng viên có cùng thời gian di chuyển, gán điểm chuẩn hóa 1.00.";
                }
                else
                {
                    normDuration = (maxDur - (double)u.ThoiGianPhut.Value) / (maxDur - minDur);
                    durationNote = "Chuẩn hóa chi phí (thời gian càng ngắn điểm càng cao).";
                }
                normDuration = KepTrongKhoang01(normDuration);

                // 3. Mức độ phù hợp loại xe
                string vehicleNote;
                double normVehicle = KepTrongKhoang01(TinhDiemPhuHopLoaiXe(u.NhomLoaiXe, nhuCau.LoaiXeMongMuon, out vehicleNote));

                // 4. Số chỗ còn trống (lợi ích - càng lớn càng tốt)
                double normSeats;
                string seatsNote;
                int choThuc = Math.Max(0, u.SoChoTrong);
                if (Math.Abs(maxSeats - minSeats) < 1e-9)
                {
                    normSeats = 1.0;
                    seatsNote = "Các chuyến ứng viên có cùng số chỗ trống, gán điểm chuẩn hóa 1.00.";
                }
                else
                {
                    normSeats = (choThuc - minSeats) / (maxSeats - minSeats);
                    seatsNote = "Chuẩn hóa lợi ích (nhiều chỗ trống hơn điểm cao hơn).";
                }
                normSeats = KepTrongKhoang01(normSeats);

                double rawScore = 100.0 * (
                    w.TrongSoGia * normPrice +
                    w.TrongSoThoiGian * normDuration +
                    w.TrongSoLoaiXe * normVehicle +
                    w.TrongSoChoTrong * normSeats);

                double finalScore = Math.Round(Math.Max(0.0, Math.Min(100.0, rawScore)), 2, MidpointRounding.AwayFromZero);

                bool khopGio = KhopKhungGio(u.GioKhoiHanh, nhuCau.KhungGio);
                bool khopHang = !nhuCau.MaHangUuTien.HasValue || nhuCau.MaHangUuTien.Value <= 0 || u.MaHang == nhuCau.MaHangUuTien.Value;
                bool khopXe = string.IsNullOrEmpty(nhuCau.LoaiXeMongMuon) || string.Equals(u.NhomLoaiXe, nhuCau.LoaiXeMongMuon, StringComparison.OrdinalIgnoreCase);
                bool vuotNganSachMem = nhuCau.NganSachToiDa.HasValue && nhuCau.NganSachToiDa.Value > 0 && !nhuCau.BatBuocNganSach && u.GiaCoBan > nhuCau.NganSachToiDa.Value;

                var chiTiet = new List<ChiTietDiemGoiYViewModel>
                {
                    new ChiTietDiemGoiYViewModel
                    {
                        MaTieuChi = "gia",
                        TenTieuChi = "Giá vé cơ bản",
                        GiaTriThucTe = missingPrice ? "Thiếu dữ liệu" : u.GiaCoBan.ToString("N0", CultureInfo.InvariantCulture) + " đ",
                        DiemChuanHoa = Math.Round(normPrice, 4, MidpointRounding.AwayFromZero),
                        TrongSo = w.TrongSoGia,
                        DiemDongGop = Math.Round(100.0 * w.TrongSoGia * normPrice, 2, MidpointRounding.AwayFromZero),
                        ThieuDuLieu = missingPrice,
                        GhiChu = priceNote
                    },
                    new ChiTietDiemGoiYViewModel
                    {
                        MaTieuChi = "thoi_gian",
                        TenTieuChi = "Thời gian di chuyển",
                        GiaTriThucTe = missingDuration ? "Thiếu dữ liệu" : (string.IsNullOrWhiteSpace(u.ThoiGianDiChuyen) ? (u.ThoiGianPhut.Value + " phút") : u.ThoiGianDiChuyen),
                        DiemChuanHoa = Math.Round(normDuration, 4, MidpointRounding.AwayFromZero),
                        TrongSo = w.TrongSoThoiGian,
                        DiemDongGop = Math.Round(100.0 * w.TrongSoThoiGian * normDuration, 2, MidpointRounding.AwayFromZero),
                        ThieuDuLieu = missingDuration,
                        GhiChu = durationNote
                    },
                    new ChiTietDiemGoiYViewModel
                    {
                        MaTieuChi = "loai_xe",
                        TenTieuChi = "Phù hợp loại xe",
                        GiaTriThucTe = u.LoaiXe,
                        DiemChuanHoa = Math.Round(normVehicle, 4, MidpointRounding.AwayFromZero),
                        TrongSo = w.TrongSoLoaiXe,
                        DiemDongGop = Math.Round(100.0 * w.TrongSoLoaiXe * normVehicle, 2, MidpointRounding.AwayFromZero),
                        ThieuDuLieu = false,
                        GhiChu = vehicleNote
                    },
                    new ChiTietDiemGoiYViewModel
                    {
                        MaTieuChi = "cho_trong",
                        TenTieuChi = "Số chỗ còn trống",
                        GiaTriThucTe = u.SoChoTrong + "/" + u.TongSoCho + " chỗ",
                        DiemChuanHoa = Math.Round(normSeats, 4, MidpointRounding.AwayFromZero),
                        TrongSo = w.TrongSoChoTrong,
                        DiemDongGop = Math.Round(100.0 * w.TrongSoChoTrong * normSeats, 2, MidpointRounding.AwayFromZero),
                        ThieuDuLieu = false,
                        GhiChu = seatsNote
                    }
                };

                ketQua.Add(new KetQuaGoiYChuyenXeItem
                {
                    MaChuyenDi = u.MaChuyenDi,
                    MaChuyen = u.MaChuyen,
                    SoHieuChuyen = u.SoHieuChuyen,
                    TenChuyenDi = u.TenChuyenDi,
                    MaHang = u.MaHang,
                    TenHang = u.TenHang,
                    LogoHang = u.LogoHang,
                    MaDiemDi = u.MaDiemDi,
                    TenDiemDi = u.TenDiemDi,
                    MaDiemDen = u.MaDiemDen,
                    TenDiemDen = u.TenDiemDen,
                    GioKhoiHanh = u.GioKhoiHanh,
                    GioDen = u.GioDen,
                    ThoiGianDiChuyen = u.ThoiGianDiChuyen,
                    ThoiGianPhut = u.ThoiGianPhut,
                    GiaCoBan = u.GiaCoBan,
                    MauXe = u.MauXe,
                    NhomLoaiXe = u.NhomLoaiXe,
                    LoaiXe = u.LoaiXe,
                    PhuongTien = u.PhuongTien,
                    LoaiChuyen = u.LoaiChuyen,
                    SoTang = u.SoTang,
                    TongSoCho = u.TongSoCho,
                    SoChoTrong = u.SoChoTrong,
                    CoLoTrinh = u.CoLoTrinh,
                    SoDiemLoTrinh = u.SoDiemLoTrinh,
                    KhopKhungGio = khopGio,
                    KhopNhaXeUuTien = khopHang,
                    KhopLoaiXe = khopXe,
                    VuotNganSachMem = vuotNganSachMem,
                    DiemTong = finalScore,
                    ChiTietDiem = chiTiet,
                    CanhBaoDuLieu = canhBao
                });
            }

            return ketQua;
        }

        private static List<KetQuaGoiYChuyenXeItem> XepHangVaCatTop(
            List<KetQuaGoiYChuyenXeItem> items,
            NhuCauHanhKhachViewModel nhuCau)
        {
            string cheDo = ChuanHoaCheDoUuTien(nhuCau.CheDoUuTien);
            bool coKhungGio = !string.IsNullOrEmpty(nhuCau.KhungGio);
            bool coNhaXe = nhuCau.MaHangUuTien.HasValue && nhuCau.MaHangUuTien.Value > 0;

            IOrderedEnumerable<KetQuaGoiYChuyenXeItem> ordered = items
                .OrderByDescending(x => x.DiemTong)
                .ThenByDescending(x => coKhungGio ? (x.KhopKhungGio ? 1 : 0) : 0)
                .ThenByDescending(x => coNhaXe ? (x.KhopNhaXeUuTien ? 1 : 0) : 0);

            if (cheDo == CheDoUuTienGoiY.DiChuyenNhanh)
            {
                ordered = ordered
                    .ThenBy(x => x.ThoiGianPhut.HasValue && x.ThoiGianPhut.Value > 0 ? x.ThoiGianPhut.Value : int.MaxValue)
                    .ThenBy(x => x.GiaCoBan > 0 ? x.GiaCoBan : decimal.MaxValue)
                    .ThenByDescending(x => x.SoChoTrong);
            }
            else if (cheDo == CheDoUuTienGoiY.UuTienLoaiXe)
            {
                ordered = ordered
                    .ThenByDescending(x => x.ChiTietDiem.First(d => d.MaTieuChi == "loai_xe").DiemChuanHoa)
                    .ThenBy(x => x.GiaCoBan > 0 ? x.GiaCoBan : decimal.MaxValue)
                    .ThenByDescending(x => x.SoChoTrong);
            }
            else
            {
                ordered = ordered
                    .ThenBy(x => x.GiaCoBan > 0 ? x.GiaCoBan : decimal.MaxValue)
                    .ThenBy(x => x.ThoiGianPhut.HasValue && x.ThoiGianPhut.Value > 0 ? x.ThoiGianPhut.Value : int.MaxValue)
                    .ThenByDescending(x => x.SoChoTrong);
            }

            List<KetQuaGoiYChuyenXeItem> top = ordered
                .ThenBy(x => x.MaChuyenDi)
                .Take(SoKetQuaToiDa)
                .ToList();

            for (int i = 0; i < top.Count; i++)
            {
                top[i].Hang = i + 1;
            }
            return top;
        }

        private static void TaoGiaiThich(
            List<KetQuaGoiYChuyenXeItem> top,
            List<KetQuaGoiYChuyenXeItem> tatCaUngVien,
            NhuCauHanhKhachViewModel nhuCau,
            BoTrongSoGoiY w)
        {
            var validPrices = tatCaUngVien.Where(x => x.GiaCoBan > 0).Select(x => x.GiaCoBan).ToList();
            decimal minPrice = validPrices.Count > 0 ? validPrices.Min() : 0;
            decimal maxPrice = validPrices.Count > 0 ? validPrices.Max() : 0;

            var validDurs = tatCaUngVien.Where(x => x.ThoiGianPhut.HasValue && x.ThoiGianPhut.Value > 0).Select(x => x.ThoiGianPhut.Value).ToList();
            int minDur = validDurs.Count > 0 ? validDurs.Min() : 0;

            int maxSeats = tatCaUngVien.Max(x => x.SoChoTrong);

            foreach (var item in top)
            {
                var reasons = new List<string>();

                if (item.GiaCoBan > 0 && validPrices.Count > 1)
                {
                    if (item.GiaCoBan == minPrice && minPrice < maxPrice)
                    {
                        reasons.Add("Giá vé cơ bản thấp nhất trong nhóm đạt điều kiện (" + item.GiaCoBan.ToString("N0", CultureInfo.InvariantCulture) + " đ).");
                    }
                    else if (item.GiaCoBan < maxPrice)
                    {
                        decimal tietKiem = maxPrice - item.GiaCoBan;
                        reasons.Add("Thấp hơn mức giá cao nhất trong nhóm " + tietKiem.ToString("N0", CultureInfo.InvariantCulture) + " đ/vé.");
                    }
                }
                else if (item.GiaCoBan > 0)
                {
                    reasons.Add("Giá vé cơ bản " + item.GiaCoBan.ToString("N0", CultureInfo.InvariantCulture) + " đ/vé.");
                }

                if (item.ThoiGianPhut.HasValue && item.ThoiGianPhut.Value > 0)
                {
                    if (validDurs.Count > 1 && item.ThoiGianPhut.Value == minDur)
                    {
                        reasons.Add("Thời gian di chuyển thuộc nhóm ngắn nhất (" + item.ThoiGianDiChuyen + ").");
                    }
                    else
                    {
                        reasons.Add("Thời gian di chuyển dự kiến " + item.ThoiGianDiChuyen + ".");
                    }
                }

                if (!string.IsNullOrEmpty(nhuCau.LoaiXeMongMuon))
                {
                    if (item.KhopLoaiXe)
                    {
                        reasons.Add("Đúng dòng xe mong muốn (" + item.LoaiXe + ").");
                    }
                    else
                    {
                        var diemXe = item.ChiTietDiem.First(d => d.MaTieuChi == "loai_xe");
                        reasons.Add("Loại xe " + item.LoaiXe + " (điểm tương thích " + diemXe.DiemChuanHoa.ToString("0.00", CultureInfo.InvariantCulture) + ").");
                    }
                }

                if (!string.IsNullOrEmpty(nhuCau.KhungGio))
                {
                    reasons.Add(item.KhopKhungGio
                        ? "Khởi hành lúc " + item.GioKhoiHanh + ", khớp khung giờ mong muốn."
                        : "Khởi hành lúc " + item.GioKhoiHanh + " (ngoài khung giờ ưu tiên nhưng không đặt lọc bắt buộc).");
                }

                if (nhuCau.MaHangUuTien.HasValue && nhuCau.MaHangUuTien.Value > 0 && item.KhopNhaXeUuTien)
                {
                    reasons.Add("Thuộc nhà xe ưu tiên (" + item.TenHang + ").");
                }

                if (item.SoChoTrong == maxSeats && tatCaUngVien.Count > 1)
                {
                    reasons.Add("Nhiều chỗ trống nhất nhóm (" + item.SoChoTrong + "/" + item.TongSoCho + " chỗ, đáp ứng " + nhuCau.SoHanhKhach + " khách).");
                }
                else
                {
                    reasons.Add("Còn " + item.SoChoTrong + "/" + item.TongSoCho + " chỗ (đáp ứng nhu cầu " + nhuCau.SoHanhKhach + " khách).");
                }

                if (item.VuotNganSachMem && nhuCau.NganSachToiDa.HasValue)
                {
                    reasons.Add("Lưu ý: giá vé vượt ngân sách tham khảo " + nhuCau.NganSachToiDa.Value.ToString("N0", CultureInfo.InvariantCulture) + " đ do không bật lọc bắt buộc.");
                }

                reasons.Add("Đạt " + item.DiemTong.ToString("0.##", CultureInfo.InvariantCulture) + "/100 điểm theo chế độ \"" + w.TenCheDo + "\".");
                item.LyDoDeXuat = reasons;
            }
        }

        private static List<GoiYDieuChinhItem> TaoGoiYDieuChinhKhiKhongCoKetQua(
            NhuCauHanhKhachViewModel nhuCau,
            ThongKeLocBatBuoc thongKe)
        {
            var list = new List<GoiYDieuChinhItem>();

            if (thongKe.TongChuyenKhaoSat == 0)
            {
                return list;
            }

            if (thongKe.BiLoaiDoVuotNganSach > 0 && nhuCau.NganSachToiDa.HasValue && thongKe.GiaThapNhatCungTuyen.HasValue)
            {
                decimal goiYNganSach = thongKe.GiaThapNhatCungTuyen.Value;
                list.Add(new GoiYDieuChinhItem
                {
                    LoaiDieuChinh = "tang_ngan_sach",
                    NoiDung = string.Format(
                        CultureInfo.InvariantCulture,
                        "Có {0} chuyến vượt ngân sách {1:N0} đ. Giá thấp nhất hiện có trên tuyến là {2:N0} đ/người.",
                        thongKe.BiLoaiDoVuotNganSach,
                        nhuCau.NganSachToiDa.Value,
                        goiYNganSach),
                    NhanNut = "Tăng ngân sách lên " + goiYNganSach.ToString("N0", CultureInfo.InvariantCulture) + " đ",
                    GiaTriNganSachDeXuat = goiYNganSach
                });
            }

            if (thongKe.BiLoaiDoKhungGio > 0 && !string.IsNullOrEmpty(nhuCau.KhungGio) && nhuCau.BatBuocKhungGio)
            {
                list.Add(new GoiYDieuChinhItem
                {
                    LoaiDieuChinh = "bo_khung_gio",
                    NoiDung = "Có " + thongKe.BiLoaiDoKhungGio + " chuyến không nằm trong khung giờ bắt buộc (" + LayTenKhungGio(nhuCau.KhungGio) + ").",
                    NhanNut = "Mở rộng khung giờ khởi hành"
                });
            }

            if (thongKe.BiLoaiDoLoaiXe > 0 && !string.IsNullOrEmpty(nhuCau.LoaiXeMongMuon) && nhuCau.BatBuocLoaiXe)
            {
                list.Add(new GoiYDieuChinhItem
                {
                    LoaiDieuChinh = "mo_rong_loai_xe",
                    NoiDung = "Có " + thongKe.BiLoaiDoLoaiXe + " chuyến khác loại xe bắt buộc (" + LayTenNhomLoaiXe(nhuCau.LoaiXeMongMuon) + ").",
                    NhanNut = "Mở rộng sang tất cả loại xe"
                });
            }

            if (thongKe.BiLoaiDoNhaXe > 0 && nhuCau.MaHangUuTien.HasValue && nhuCau.BatBuocNhaXe)
            {
                list.Add(new GoiYDieuChinhItem
                {
                    LoaiDieuChinh = "bo_nha_xe",
                    NoiDung = "Có " + thongKe.BiLoaiDoNhaXe + " chuyến của các nhà xe khác trên cùng tuyến.",
                    NhanNut = "Bỏ giới hạn nhà xe bắt buộc"
                });
            }

            if (thongKe.BiLoaiDoKhongDuCho > 0 && thongKe.SoChoTrongLonNhatCungTuyen < nhuCau.SoHanhKhach)
            {
                list.Add(new GoiYDieuChinhItem
                {
                    LoaiDieuChinh = "giam_so_khach",
                    NoiDung = "Hiện mỗi chuyến trên tuyến còn tối đa " + thongKe.SoChoTrongLonNhatCungTuyen + " chỗ, chưa đủ cho " + nhuCau.SoHanhKhach + " hành khách trong một chuyến.",
                    NhanNut = "Điều chỉnh lại số hành khách"
                });
            }

            return list;
        }

        private static NhuCauHanhKhachViewModel ChuanHoaNhuCau(NhuCauHanhKhachViewModel input)
        {
            var src = input ?? new NhuCauHanhKhachViewModel();
            return new NhuCauHanhKhachViewModel
            {
                MaDiemDi = (src.MaDiemDi ?? string.Empty).Trim().ToUpperInvariant(),
                MaDiemDen = (src.MaDiemDen ?? string.Empty).Trim().ToUpperInvariant(),
                NgayKhoiHanh = (src.NgayKhoiHanh ?? string.Empty).Trim(),
                SoHanhKhach = src.SoHanhKhach,
                NganSachToiDa = src.NganSachToiDa,
                BatBuocNganSach = src.BatBuocNganSach,
                KhungGio = (src.KhungGio ?? string.Empty).Trim().ToLowerInvariant(),
                BatBuocKhungGio = src.BatBuocKhungGio,
                LoaiXeMongMuon = (src.LoaiXeMongMuon ?? string.Empty).Trim().ToLowerInvariant(),
                BatBuocLoaiXe = src.BatBuocLoaiXe,
                MaHangUuTien = (src.MaHangUuTien.HasValue && src.MaHangUuTien.Value > 0) ? src.MaHangUuTien : null,
                BatBuocNhaXe = src.BatBuocNhaXe,
                CheDoUuTien = ChuanHoaCheDoUuTien(src.CheDoUuTien)
            };
        }

        private static double KepTrongKhoang01(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return 0.0;
            if (value < 0.0) return 0.0;
            if (value > 1.0) return 1.0;
            return value;
        }

        private static string DinhDangNgay(string yyyyMmDd)
        {
            DateTime parsed;
            if (DateTime.TryParseExact(yyyyMmDd, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return parsed.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            }
            return yyyyMmDd;
        }
    }
}
