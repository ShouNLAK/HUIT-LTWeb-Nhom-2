using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Models
{
    public static class LoTrinhXeKhachService
    {
        public const int MaLoaiPhuongTienXeKhach = 3;
        public const string ThongBaoChuaCapNhat = "Nhà xe chưa cập nhật thông tin lộ trình";

        public static string ChuanHoaLoaiDiem(string loaiDiem)
        {
            string val = (loaiDiem ?? string.Empty).Trim().ToUpperInvariant();
            if (LoaiDiemLoTrinh.TatCa.Contains(val))
            {
                return val;
            }
            return string.Empty;
        }

        public static string LayTenLoaiDiem(string loaiDiem)
        {
            switch (ChuanHoaLoaiDiem(loaiDiem))
            {
                case LoaiDiemLoTrinh.XuatPhat:
                    return "Điểm xuất phát";
                case LoaiDiemLoTrinh.DiemDung:
                    return "Điểm dừng";
                case LoaiDiemLoTrinh.TramNghi:
                    return "Trạm nghỉ";
                case LoaiDiemLoTrinh.DiemDen:
                    return "Điểm đến";
                default:
                    return "Điểm dừng";
            }
        }

        public static string DinhDangThoiLuong(int tongPhut)
        {
            if (tongPhut <= 0)
            {
                return "0 phút";
            }
            int gio = tongPhut / 60;
            int phut = tongPhut % 60;
            if (gio == 0)
            {
                return phut + " phút";
            }
            return gio + " giờ " + phut.ToString("00", CultureInfo.InvariantCulture) + " phút";
        }

        public static bool KiemTraToaDo(
            decimal? viDo,
            decimal? kinhDo,
            out string maLoi,
            out string thongBao)
        {
            maLoi = null;
            thongBao = null;

            if (!viDo.HasValue && !kinhDo.HasValue)
            {
                return true;
            }

            if (viDo.HasValue != kinhDo.HasValue)
            {
                maLoi = "TOA_DO_THIEU_MOT_CHIEU";
                thongBao = "Vui lòng nhập đầy đủ cả Vĩ độ và Kinh độ, hoặc để trống cả hai.";
                return false;
            }

            if (viDo.Value < -90m || viDo.Value > 90m)
            {
                maLoi = "VI_DO_NGOAI_PHAM_VI";
                thongBao = "Vĩ độ phải nằm trong khoảng từ -90 đến 90.";
                return false;
            }

            if (kinhDo.Value < -180m || kinhDo.Value > 180m)
            {
                maLoi = "KINH_DO_NGOAI_PHAM_VI";
                thongBao = "Kinh độ phải nằm trong khoảng từ -180 đến 180.";
                return false;
            }

            return true;
        }

        public static bool TryParseToaDo(
            string viDoRaw,
            string kinhDoRaw,
            out decimal? viDo,
            out decimal? kinhDo,
            out string maLoi,
            out string thongBao)
        {
            viDo = null;
            kinhDo = null;
            maLoi = null;
            thongBao = null;

            string rawLat = (viDoRaw ?? string.Empty).Trim();
            string rawLng = (kinhDoRaw ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(rawLat) && string.IsNullOrEmpty(rawLng))
            {
                return true;
            }

            if (string.IsNullOrEmpty(rawLat) || string.IsNullOrEmpty(rawLng))
            {
                maLoi = "TOA_DO_THIEU_MOT_CHIEU";
                thongBao = "Vui lòng nhập đầy đủ cả Vĩ độ và Kinh độ, hoặc để trống cả hai.";
                return false;
            }

            decimal parsedLat;
            decimal parsedLng;
            if (!decimal.TryParse(rawLat, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out parsedLat)
                || !decimal.TryParse(rawLng, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out parsedLng))
            {
                maLoi = "TOA_DO_SAI_DINH_DANG";
                thongBao = "Tọa độ không đúng định dạng số (sử dụng dấu chấm thập phân, ví dụ 10.879400).";
                return false;
            }

            parsedLat = Math.Round(parsedLat, 6, MidpointRounding.AwayFromZero);
            parsedLng = Math.Round(parsedLng, 6, MidpointRounding.AwayFromZero);

            if (!KiemTraToaDo(parsedLat, parsedLng, out maLoi, out thongBao))
            {
                return false;
            }

            viDo = parsedLat;
            kinhDo = parsedLng;
            return true;
        }

        public static KetQuaThaoTacLoTrinh ThemDiemDung(QLBanVePTDLEntities db, DiemDungInputModel input)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (input == null)
            {
                return Loi("DU_LIEU_RONG", "Thiếu thông tin điểm dừng.");
            }

            string ten = (input.TenDiemDung ?? string.Empty).Trim();
            string diaChi = (input.DiaChi ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(ten) || ten.Length > 150)
            {
                return Loi("TEN_KHONG_HOP_LE", "Tên điểm dừng không được để trống và tối đa 150 ký tự.");
            }
            if (string.IsNullOrEmpty(diaChi) || diaChi.Length > 300)
            {
                return Loi("DIA_CHI_KHONG_HOP_LE", "Địa chỉ điểm dừng không được để trống và tối đa 300 ký tự.");
            }

            decimal? viDo;
            decimal? kinhDo;
            string maLoi;
            string thongBao;
            if (!TryParseToaDo(input.ViDoRaw, input.KinhDoRaw, out viDo, out kinhDo, out maLoi, out thongBao))
            {
                return Loi(maLoi, thongBao);
            }

            var entity = new tblDiemDungXeKhach
            {
                TenDiemDung = ten,
                DiaChi = diaChi,
                ViDo = viDo,
                KinhDo = kinhDo,
                TrangThai = input.TrangThai
            };
            db.tblDiemDungXeKhaches.Add(entity);
            db.SaveChanges();

            return new KetQuaThaoTacLoTrinh
            {
                ThanhCong = true,
                MaDoiTuong = entity.MaDiemDung,
                ThongBao = "Đã thêm điểm dừng \"" + entity.TenDiemDung + "\"."
            };
        }

        public static KetQuaThaoTacLoTrinh SuaDiemDung(QLBanVePTDLEntities db, DiemDungInputModel input)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (input == null || input.MaDiemDung <= 0)
            {
                return Loi("ID_KHONG_HOP_LE", "Mã điểm dừng không hợp lệ.");
            }

            var found = db.tblDiemDungXeKhaches.FirstOrDefault(d => d.MaDiemDung == input.MaDiemDung);
            if (found == null)
            {
                return Loi("KHONG_TIM_THAY", "Không tìm thấy điểm dừng cần cập nhật.");
            }

            string ten = (input.TenDiemDung ?? string.Empty).Trim();
            string diaChi = (input.DiaChi ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(ten) || ten.Length > 150)
            {
                return Loi("TEN_KHONG_HOP_LE", "Tên điểm dừng không được để trống và tối đa 150 ký tự.");
            }
            if (string.IsNullOrEmpty(diaChi) || diaChi.Length > 300)
            {
                return Loi("DIA_CHI_KHONG_HOP_LE", "Địa chỉ điểm dừng không được để trống và tối đa 300 ký tự.");
            }

            decimal? viDo;
            decimal? kinhDo;
            string maLoi;
            string thongBao;
            if (!TryParseToaDo(input.ViDoRaw, input.KinhDoRaw, out viDo, out kinhDo, out maLoi, out thongBao))
            {
                return Loi(maLoi, thongBao);
            }

            found.TenDiemDung = ten;
            found.DiaChi = diaChi;
            found.ViDo = viDo;
            found.KinhDo = kinhDo;
            found.TrangThai = input.TrangThai;
            db.SaveChanges();

            return new KetQuaThaoTacLoTrinh
            {
                ThanhCong = true,
                MaDoiTuong = found.MaDiemDung,
                ThongBao = "Đã cập nhật điểm dừng \"" + found.TenDiemDung + "\"."
            };
        }

        public static KetQuaThaoTacLoTrinh XoaDiemDung(QLBanVePTDLEntities db, int maDiemDung)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            if (maDiemDung <= 0)
            {
                return Loi("ID_KHONG_HOP_LE", "Mã điểm dừng không hợp lệ.");
            }

            var found = db.tblDiemDungXeKhaches.FirstOrDefault(d => d.MaDiemDung == maDiemDung);
            if (found == null)
            {
                return Loi("KHONG_TIM_THAY", "Không tìm thấy điểm dừng cần xóa.");
            }

            bool dangDuocSuDung = db.tblLoTrinhXeKhaches.Any(l => l.MaDiemDung == maDiemDung);
            if (dangDuocSuDung)
            {
                return Loi("DANG_SU_DUNG", "Điểm dừng \"" + found.TenDiemDung + "\" đang được gắn trong lộ trình chuyến xe, không thể xóa.");
            }

            db.tblDiemDungXeKhaches.Remove(found);
            db.SaveChanges();

            return new KetQuaThaoTacLoTrinh
            {
                ThanhCong = true,
                ThongBao = "Đã xóa điểm dừng \"" + found.TenDiemDung + "\"."
            };
        }

        public static KetQuaThaoTacLoTrinh KiemTraDanhSachLoTrinh(
            QLBanVePTDLEntities db,
            int maChuyenDi,
            IList<LoTrinhItemInputModel> items,
            out List<LoTrinhItemInputModel> daSapXep,
            out List<string> danhSachCanhBao)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            daSapXep = new List<LoTrinhItemInputModel>();
            danhSachCanhBao = new List<string>();

            tblChuyenDi chuyen = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == maChuyenDi);
            if (chuyen == null)
            {
                return Loi("CHUYEN_KHONG_TON_TAI", "Chuyến đi không tồn tại.");
            }
            if (chuyen.MaLoaiPT != MaLoaiPhuongTienXeKhach)
            {
                return Loi("KHONG_PHAI_XE_KHACH", "Chức năng lộ trình chỉ áp dụng cho chuyến xe khách, không áp dụng cho máy bay hoặc tàu hỏa.");
            }

            if (items == null || items.Count < 2)
            {
                return Loi("SO_DIEM_TOI_THIEU", "Lộ trình hoàn chỉnh phải có ít nhất 2 điểm (điểm xuất phát và điểm đến cuối cùng).");
            }

            var thuTuSet = new HashSet<int>();
            var normalized = new List<LoTrinhItemInputModel>(items.Count);

            foreach (var raw in items)
            {
                if (raw == null || raw.MaDiemDung <= 0)
                {
                    return Loi("DIEM_DUNG_KHONG_HOP_LE", "Vui lòng chọn điểm dừng hợp lệ cho tất cả các dòng.");
                }
                if (raw.ThuTu < 1)
                {
                    return Loi("THU_TU_KHONG_HOP_LE", "Thứ tự điểm dừng phải từ 1 trở lên.");
                }
                if (!thuTuSet.Add(raw.ThuTu))
                {
                    return Loi("TRUNG_THU_TU", "Thứ tự điểm dừng (" + raw.ThuTu + ") bị trùng trong cùng chuyến xe.");
                }
                if (raw.PhutTuLucKhoiHanh < 0)
                {
                    return Loi("THOI_GIAN_AM", "Thời gian từ lúc khởi hành không được âm.");
                }
                if (raw.ThoiGianDungPhut < 0)
                {
                    return Loi("THOI_GIAN_DUNG_AM", "Thời gian dừng/nghỉ tại điểm không được âm.");
                }

                string loai = ChuanHoaLoaiDiem(raw.LoaiDiem);
                if (string.IsNullOrEmpty(loai))
                {
                    return Loi("LOAI_DIEM_KHONG_HOP_LE", "Loại điểm dừng không hợp lệ.");
                }

                string ghiChu = (raw.GhiChu ?? string.Empty).Trim();
                if (ghiChu.Length > 255)
                {
                    return Loi("GHI_CHU_QUA_DAI", "Ghi chú điểm dừng tối đa 255 ký tự.");
                }

                normalized.Add(new LoTrinhItemInputModel
                {
                    MaDiemDung = raw.MaDiemDung,
                    ThuTu = raw.ThuTu,
                    PhutTuLucKhoiHanh = raw.PhutTuLucKhoiHanh,
                    ThoiGianDungPhut = raw.ThoiGianDungPhut,
                    LoaiDiem = loai,
                    GhiChu = string.IsNullOrEmpty(ghiChu) ? null : ghiChu
                });
            }

            List<int> requestedStopIds = normalized.Select(x => x.MaDiemDung).Distinct().ToList();
            Dictionary<int, tblDiemDungXeKhach> stopMap = db.tblDiemDungXeKhaches
                .AsNoTracking()
                .Where(d => requestedStopIds.Contains(d.MaDiemDung))
                .ToDictionary(d => d.MaDiemDung);

            if (stopMap.Count != requestedStopIds.Count)
            {
                return Loi("DIEM_DUNG_KHONG_TON_TAI", "Một hoặc nhiều điểm dừng được chọn không còn tồn tại trong hệ thống.");
            }

            List<LoTrinhItemInputModel> sorted = normalized.OrderBy(x => x.ThuTu).ToList();

            int soXuatPhat = sorted.Count(x => x.LoaiDiem == LoaiDiemLoTrinh.XuatPhat);
            if (soXuatPhat != 1)
            {
                return Loi("SO_LUONG_XUAT_PHAT", "Lộ trình hoàn chỉnh phải có đúng một điểm xuất phát.");
            }
            if (sorted[0].LoaiDiem != LoaiDiemLoTrinh.XuatPhat)
            {
                return Loi("VI_TRI_XUAT_PHAT", "Điểm xuất phát phải là điểm đầu tiên (thứ tự nhỏ nhất) trong lộ trình.");
            }
            if (sorted[0].PhutTuLucKhoiHanh != 0)
            {
                return Loi("THOI_GIAN_XUAT_PHAT", "Điểm xuất phát phải có thời gian từ lúc khởi hành bằng 0 phút.");
            }

            int soDiemDen = sorted.Count(x => x.LoaiDiem == LoaiDiemLoTrinh.DiemDen);
            if (soDiemDen != 1)
            {
                return Loi("SO_LUONG_DIEM_DEN", "Lộ trình hoàn chỉnh phải có đúng một điểm đến cuối cùng.");
            }
            if (sorted[sorted.Count - 1].LoaiDiem != LoaiDiemLoTrinh.DiemDen)
            {
                return Loi("VI_TRI_DIEM_DEN", "Điểm đến cuối cùng phải là điểm cuối cùng trong lộ trình.");
            }

            for (int i = 1; i < sorted.Count; i++)
            {
                var prev = sorted[i - 1];
                var curr = sorted[i];
                int roiDiemTruoc = prev.PhutTuLucKhoiHanh + prev.ThoiGianDungPhut;
                if (curr.PhutTuLucKhoiHanh <= prev.PhutTuLucKhoiHanh || curr.PhutTuLucKhoiHanh < roiDiemTruoc)
                {
                    return Loi(
                        "THOI_GIAN_KHONG_HOP_LE",
                        string.Format(
                            CultureInfo.InvariantCulture,
                            "Thời gian tại điểm thứ tự {0} ({1} phút) phải lớn hơn thời điểm khởi hành và không nhỏ hơn thời điểm rời điểm trước ({2} phút).",
                            curr.ThuTu,
                            curr.PhutTuLucKhoiHanh,
                            roiDiemTruoc));
                }
            }

            int thieuToaDo = 0;
            foreach (var item in sorted)
            {
                var dd = stopMap[item.MaDiemDung];
                if (!dd.ViDo.HasValue || !dd.KinhDo.HasValue)
                {
                    thieuToaDo++;
                }
                if (!dd.TrangThai)
                {
                    danhSachCanhBao.Add("Điểm dừng \"" + dd.TenDiemDung + "\" đang ở trạng thái tạm ẩn.");
                }
            }
            if (thieuToaDo > 0)
            {
                danhSachCanhBao.Add("Có " + thieuToaDo + " điểm dừng chưa có tọa độ; các điểm này vẫn hiển thị trên timeline nhưng không hiện marker trên bản đồ.");
            }

            daSapXep = sorted;
            return new KetQuaThaoTacLoTrinh
            {
                ThanhCong = true,
                DanhSachCanhBao = danhSachCanhBao
            };
        }

        public static KetQuaThaoTacLoTrinh LuuLoTrinhChuyen(
            QLBanVePTDLEntities db,
            int maChuyenDi,
            IList<LoTrinhItemInputModel> items)
        {
            List<LoTrinhItemInputModel> daSapXep;
            List<string> canhBao;
            var check = KiemTraDanhSachLoTrinh(db, maChuyenDi, items, out daSapXep, out canhBao);
            if (!check.ThanhCong)
            {
                return check;
            }

            DbContextTransaction tuMoTx = db.Database.CurrentTransaction == null
                ? db.Database.BeginTransaction()
                : null;

            using (tuMoTx)
            {
                var existing = db.tblLoTrinhXeKhaches.Where(l => l.MaChuyenDi == maChuyenDi).ToList();
                if (existing.Count > 0)
                {
                    db.tblLoTrinhXeKhaches.RemoveRange(existing);
                    db.SaveChanges();
                }

                foreach (var item in daSapXep)
                {
                    db.tblLoTrinhXeKhaches.Add(new tblLoTrinhXeKhach
                    {
                        MaChuyenDi = maChuyenDi,
                        MaDiemDung = item.MaDiemDung,
                        ThuTu = item.ThuTu,
                        PhutTuLucKhoiHanh = item.PhutTuLucKhoiHanh,
                        ThoiGianDungPhut = item.ThoiGianDungPhut,
                        LoaiDiem = item.LoaiDiem,
                        GhiChu = item.GhiChu
                    });
                }

                var chuyen = db.tblChuyenDis.First(c => c.MaChuyenDi == maChuyenDi);
                chuyen.SoDiemDung = daSapXep.Count(x => x.LoaiDiem == LoaiDiemLoTrinh.DiemDung || x.LoaiDiem == LoaiDiemLoTrinh.TramNghi);
                db.SaveChanges();

                if (tuMoTx != null)
                {
                    tuMoTx.Commit();
                }
            }

            return new KetQuaThaoTacLoTrinh
            {
                ThanhCong = true,
                MaDoiTuong = maChuyenDi,
                ThongBao = "Đã lưu lộ trình gồm " + daSapXep.Count + " điểm cho chuyến xe.",
                DanhSachCanhBao = canhBao
            };
        }

        public static KetQuaThaoTacLoTrinh XoaTatCaLoTrinhChuyen(QLBanVePTDLEntities db, int maChuyenDi)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));
            var chuyen = db.tblChuyenDis.FirstOrDefault(c => c.MaChuyenDi == maChuyenDi);
            if (chuyen == null)
            {
                return Loi("CHUYEN_KHONG_TON_TAI", "Chuyến đi không tồn tại.");
            }
            if (chuyen.MaLoaiPT != MaLoaiPhuongTienXeKhach)
            {
                return Loi("KHONG_PHAI_XE_KHACH", "Chức năng lộ trình chỉ áp dụng cho chuyến xe khách.");
            }

            var existing = db.tblLoTrinhXeKhaches.Where(l => l.MaChuyenDi == maChuyenDi).ToList();
            if (existing.Count > 0)
            {
                db.tblLoTrinhXeKhaches.RemoveRange(existing);
            }
            chuyen.SoDiemDung = 0;
            db.SaveChanges();

            return new KetQuaThaoTacLoTrinh
            {
                ThanhCong = true,
                ThongBao = "Đã xóa toàn bộ lộ trình của chuyến " + chuyen.SoHieuChuyen + "."
            };
        }

        public static LoTrinhXeKhachViewModel LayLoTrinhHienThi(
            QLBanVePTDLEntities db,
            int maChuyenDi,
            string dateRaw,
            bool chiChuyenDangMo = true)
        {
            if (db == null) throw new ArgumentNullException(nameof(db));

            var kqNgay = VnValidation.PhanTichNgayKhoiHanh(dateRaw, batBuoc: false);
            if (!kqNgay.HopLe)
            {
                return new LoTrinhXeKhachViewModel
                {
                    HopLe = false,
                    MaLoi = kqNgay.MaLoi,
                    ThongBaoLoi = kqNgay.ThongBaoLoi,
                    MaChuyenDi = maChuyenDi,
                    NgayKhoiHanh = string.Empty,
                    NgayKhoiHanhHienThi = string.Empty,
                    ThongBaoRong = ThongBaoChuaCapNhat
                };
            }
            string ngayHopLe = kqNgay.NgayChuanHoa;

            var chuyen = db.tblChuyenDis
                .AsNoTracking()
                .FirstOrDefault(c => c.MaChuyenDi == maChuyenDi && (!chiChuyenDangMo || c.TrangThai));

            if (chuyen == null)
            {
                return new LoTrinhXeKhachViewModel
                {
                    HopLe = false,
                    MaLoi = "CHUYEN_KHONG_TON_TAI",
                    ThongBaoLoi = "Chuyến xe không tồn tại hoặc đã ngừng hoạt động.",
                    NgayKhoiHanh = ngayHopLe,
                    NgayKhoiHanhHienThi = DinhDangNgay(ngayHopLe)
                };
            }

            if (chuyen.MaLoaiPT != MaLoaiPhuongTienXeKhach)
            {
                return new LoTrinhXeKhachViewModel
                {
                    HopLe = false,
                    MaLoi = "KHONG_PHAI_XE_KHACH",
                    ThongBaoLoi = "Chức năng lộ trình chỉ áp dụng cho chuyến xe khách.",
                    NgayKhoiHanh = ngayHopLe,
                    NgayKhoiHanhHienThi = DinhDangNgay(ngayHopLe)
                };
            }

            DateTime mocKhoiHanh;
            if (!TryGhepMocKhoiHanh(ngayHopLe, chuyen.GioKhoiHanh, out mocKhoiHanh))
            {
                mocKhoiHanh = DateTime.Today;
            }

            var rawStops = db.tblLoTrinhXeKhaches
                .AsNoTracking()
                .Include(l => l.tblDiemDungXeKhach)
                .Where(l => l.MaChuyenDi == maChuyenDi)
                .OrderBy(l => l.ThuTu)
                .ToList();

            var vm = new LoTrinhXeKhachViewModel
            {
                HopLe = true,
                MaChuyenDi = chuyen.MaChuyenDi,
                SoHieuChuyen = chuyen.SoHieuChuyen,
                TenChuyenDi = chuyen.TenChuyenDi,
                MaDiemDi = chuyen.MaDiemDi,
                MaDiemDen = chuyen.MaDiemDen,
                GioKhoiHanh = chuyen.GioKhoiHanh,
                NgayKhoiHanh = ngayHopLe,
                NgayKhoiHanhHienThi = DinhDangNgay(ngayHopLe),
                ThongBaoRong = ThongBaoChuaCapNhat
            };

            if (rawStops.Count == 0)
            {
                vm.CoLoTrinh = false;
                return vm;
            }

            vm.CoLoTrinh = true;
            foreach (var row in rawStops)
            {
                var dd = row.tblDiemDungXeKhach;
                decimal? viDo = dd != null ? dd.ViDo : null;
                decimal? kinhDo = dd != null ? dd.KinhDo : null;
                bool toaDoHopLe = viDo.HasValue && kinhDo.HasValue
                    && viDo.Value >= -90m && viDo.Value <= 90m
                    && kinhDo.Value >= -180m && kinhDo.Value <= 180m;

                DateTime den = mocKhoiHanh.AddMinutes(row.PhutTuLucKhoiHanh);
                int lechNgayDen = (int)(den.Date - mocKhoiHanh.Date).TotalDays;
                DateTime roi = den.AddMinutes(row.ThoiGianDungPhut);
                int lechNgayRoi = (int)(roi.Date - mocKhoiHanh.Date).TotalDays;

                vm.DanhSachDiem.Add(new DiemLoTrinhHienThiItem
                {
                    MaLoTrinh = row.MaLoTrinh,
                    MaDiemDung = row.MaDiemDung,
                    ThuTu = row.ThuTu,
                    TenDiemDung = dd != null ? dd.TenDiemDung : ("Điểm dừng #" + row.MaDiemDung),
                    DiaChi = dd != null ? dd.DiaChi : string.Empty,
                    ViDo = toaDoHopLe ? viDo : null,
                    KinhDo = toaDoHopLe ? kinhDo : null,
                    CoToaDoHopLe = toaDoHopLe,
                    PhutTuLucKhoiHanh = row.PhutTuLucKhoiHanh,
                    ThoiGianDungPhut = row.ThoiGianDungPhut,
                    LoaiDiem = ChuanHoaLoaiDiem(row.LoaiDiem),
                    TenLoaiDiem = LayTenLoaiDiem(row.LoaiDiem),
                    GhiChu = row.GhiChu,
                    GioDenDuKien = den.ToString("HH:mm", CultureInfo.InvariantCulture),
                    NgayDenDuKien = den.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    LechNgayDen = lechNgayDen,
                    NhanLechNgayDen = lechNgayDen > 0 ? ("+" + lechNgayDen + " ngày") : string.Empty,
                    GioRoiDuKien = roi.ToString("HH:mm", CultureInfo.InvariantCulture),
                    NgayRoiDuKien = roi.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    LechNgayRoi = lechNgayRoi
                });
            }

            var diemCuoi = vm.DanhSachDiem[vm.DanhSachDiem.Count - 1];
            vm.TongThoiGianPhut = diemCuoi.PhutTuLucKhoiHanh;
            vm.TongThoiGianHienThi = DinhDangThoiLuong(vm.TongThoiGianPhut);
            vm.TongThoiGianDungPhut = vm.DanhSachDiem.Sum(x => x.ThoiGianDungPhut);
            vm.SoDiemDungTrungGian = vm.DanhSachDiem.Count(x => x.LoaiDiem == LoaiDiemLoTrinh.DiemDung || x.LoaiDiem == LoaiDiemLoTrinh.TramNghi);
            vm.SoDiemCoToaDo = vm.DanhSachDiem.Count(x => x.CoToaDoHopLe);
            vm.CoBanDo = vm.SoDiemCoToaDo > 0;

            return vm;
        }

        private static bool TryGhepMocKhoiHanh(string ngayYyyyMmDd, string gioKhoiHanh, out DateTime ketQua)
        {
            ketQua = DateTime.Today;
            DateTime ngay;
            if (!DateTime.TryParseExact(ngayYyyyMmDd, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out ngay))
            {
                return false;
            }
            TimeSpan gio;
            if (!TimeSpan.TryParseExact((gioKhoiHanh ?? string.Empty).Trim(), new[] { @"h\:mm", @"hh\:mm" }, CultureInfo.InvariantCulture, out gio))
            {
                gio = TimeSpan.Zero;
            }
            ketQua = ngay.Date + gio;
            return true;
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

        private static KetQuaThaoTacLoTrinh Loi(string maLoi, string thongBao)
        {
            return new KetQuaThaoTacLoTrinh
            {
                ThanhCong = false,
                MaLoi = maLoi,
                ThongBao = thongBao
            };
        }
    }
}
