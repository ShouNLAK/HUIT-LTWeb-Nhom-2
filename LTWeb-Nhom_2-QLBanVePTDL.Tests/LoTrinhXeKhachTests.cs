using System;
using System.Collections.Generic;
using System.Linq;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class LoTrinhXeKhachTests : CsdlTestBase
    {
        private static int LayIdTheoMaChuyen(QLBanVePTDLEntities db, string maChuyen)
        {
            return db.tblChuyenDis
                .Where(c => c.MaChuyen == maChuyen)
                .Select(c => c.MaChuyenDi)
                .Single();
        }

        private static int ThemDiemDungMau(QLBanVePTDLEntities db, string ten, string diaChi, string viDo = null, string kinhDo = null)
        {
            var kq = LoTrinhXeKhachService.ThemDiemDung(db, new DiemDungInputModel
            {
                TenDiemDung = ten + "_" + Hex(4),
                DiaChi = diaChi,
                ViDoRaw = viDo,
                KinhDoRaw = kinhDo,
                TrangThai = true
            });
            Assert.IsTrue(kq.ThanhCong, kq.ThongBao);
            return kq.MaDoiTuong.Value;
        }

        [TestMethod]
        public void ChuyenCoDayDuLoTrinh_LuuVaHienThiDung()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1"); // 22:00 - 05:00
                int d1 = ThemDiemDungMau(db, "Ben Xe Mien Dong", "TP.HCM", "10.879400", "106.813600");
                int d2 = ThemDiemDungMau(db, "Tram Nghi Madagui", "Lam Dong", "11.391700", "107.552800");
                int d3 = ThemDiemDungMau(db, "Ben Xe Da Lat", "Da Lat", "11.930900", "108.445200");

                var luu = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, b1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 0, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 2, PhutTuLucKhoiHanh = 180, ThoiGianDungPhut = 20, LoaiDiem = LoaiDiemLoTrinh.TramNghi, GhiChu = "Nghỉ 20 phút" },
                    new LoTrinhItemInputModel { MaDiemDung = d3, ThuTu = 3, PhutTuLucKhoiHanh = 420, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDen }
                });

                Assert.IsTrue(luu.ThanhCong, luu.ThongBao);
                Assert.AreEqual(0, luu.DanhSachCanhBao.Count);

                var chuyen = db.tblChuyenDis.AsNoTracking().Single(c => c.MaChuyenDi == b1);
                Assert.AreEqual(1, chuyen.SoDiemDung);

                string ngay = DateTime.Today.AddDays(3).ToString("yyyy-MM-dd");
                var vm = LoTrinhXeKhachService.LayLoTrinhHienThi(db, b1, ngay);
                Assert.IsTrue(vm.HopLe);
                Assert.IsTrue(vm.CoLoTrinh);
                Assert.IsTrue(vm.CoBanDo);
                Assert.AreEqual(3, vm.DanhSachDiem.Count);
                Assert.AreEqual(3, vm.SoDiemCoToaDo);
                Assert.AreEqual(420, vm.TongThoiGianPhut);
                Assert.AreEqual("7 giờ 00 phút", vm.TongThoiGianHienThi);
                Assert.AreEqual(20, vm.TongThoiGianDungPhut);
                Assert.AreEqual(1, vm.SoDiemDungTrungGian);
            }
        }

        [TestMethod]
        public void ChuyenChuaCoLoTrinh_HienThongBaoChuaCapNhat()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                int b4 = LayIdTheoMaChuyen(db, "b4");
                LoTrinhXeKhachService.XoaTatCaLoTrinhChuyen(db, b4);

                string ngay = DateTime.Today.AddDays(2).ToString("yyyy-MM-dd");
                var vm = LoTrinhXeKhachService.LayLoTrinhHienThi(db, b4, ngay);

                Assert.IsTrue(vm.HopLe);
                Assert.IsFalse(vm.CoLoTrinh);
                Assert.AreEqual("Nhà xe chưa cập nhật thông tin lộ trình", vm.ThongBaoRong);
                Assert.IsFalse(vm.CoBanDo);
                Assert.AreEqual(0, vm.DanhSachDiem.Count);
            }
        }

        [TestMethod]
        public void DiemDungTrungThuTu_BiTuChoi()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                int d1 = ThemDiemDungMau(db, "Diem A", "Dia chi A");
                int d2 = ThemDiemDungMau(db, "Diem B", "Dia chi B");

                var kq = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, b1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 0, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 1, PhutTuLucKhoiHanh = 120, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDen }
                });

                Assert.IsFalse(kq.ThanhCong);
                Assert.AreEqual("TRUNG_THU_TU", kq.MaLoi);
            }
        }

        [TestMethod]
        public void ThoiGianDiemDungKhongHopLe_BiTuChoi()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                int d1 = ThemDiemDungMau(db, "Diem 1", "Dia chi 1");
                int d2 = ThemDiemDungMau(db, "Diem 2", "Dia chi 2");
                int d3 = ThemDiemDungMau(db, "Diem 3", "Dia chi 3");

                // Thời gian âm
                var kqAm = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, b1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 0, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 2, PhutTuLucKhoiHanh = -10, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDen }
                });
                Assert.IsFalse(kqAm.ThanhCong);
                Assert.AreEqual("THOI_GIAN_AM", kqAm.MaLoi);

                // Xuất phát khác 0 phút
                var kqXuatPhat = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, b1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 15, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 2, PhutTuLucKhoiHanh = 120, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDen }
                });
                Assert.IsFalse(kqXuatPhat.ThanhCong);
                Assert.AreEqual("THOI_GIAN_XUAT_PHAT", kqXuatPhat.MaLoi);

                // Điểm sau nhỏ hơn thời điểm rời điểm trước (100 + 20 = 120 > 110)
                var kqChongCheo = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, b1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 0, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 2, PhutTuLucKhoiHanh = 100, ThoiGianDungPhut = 20, LoaiDiem = LoaiDiemLoTrinh.TramNghi },
                    new LoTrinhItemInputModel { MaDiemDung = d3, ThuTu = 3, PhutTuLucKhoiHanh = 110, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDen }
                });
                Assert.IsFalse(kqChongCheo.ThanhCong);
                Assert.AreEqual("THOI_GIAN_KHONG_HOP_LE", kqChongCheo.MaLoi);
            }
        }

        [TestMethod]
        public void CauTrucLoTrinhThieuHoacTrungXuatPhatDiemDen_BiTuChoi()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                int d1 = ThemDiemDungMau(db, "Diem 1", "Dia chi 1");
                int d2 = ThemDiemDungMau(db, "Diem 2", "Dia chi 2");
                int d3 = ThemDiemDungMau(db, "Diem 3", "Dia chi 3");

                var kqHaiXuatPhat = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, b1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 0, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 2, PhutTuLucKhoiHanh = 60, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d3, ThuTu = 3, PhutTuLucKhoiHanh = 120, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDen }
                });
                Assert.IsFalse(kqHaiXuatPhat.ThanhCong);
                Assert.AreEqual("SO_LUONG_XUAT_PHAT", kqHaiXuatPhat.MaLoi);

                var kqThieuDiemDen = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, b1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 0, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 2, PhutTuLucKhoiHanh = 60, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDung }
                });
                Assert.IsFalse(kqThieuDiemDen.ThanhCong);
                Assert.AreEqual("SO_LUONG_DIEM_DEN", kqThieuDiemDen.MaLoi);
            }
        }

        [TestMethod]
        public void ChuyenXeQuaNuaDemVaNhieuNgay_TinhNgayGioChinhXac()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1"); // GioKhoiHanh = 22:00
                int d1 = ThemDiemDungMau(db, "Xuat Phat", "TP.HCM");
                int d2 = ThemDiemDungMau(db, "Qua Nua Dem", "Lam Dong");
                int d3 = ThemDiemDungMau(db, "Sang Ngay Thu Hai", "Ha Noi");

                var luu = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, b1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 0, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 2, PhutTuLucKhoiHanh = 150, ThoiGianDungPhut = 15, LoaiDiem = LoaiDiemLoTrinh.TramNghi }, // 22:00 + 2h30 = 00:30 (+1 ngày)
                    new LoTrinhItemInputModel { MaDiemDung = d3, ThuTu = 3, PhutTuLucKhoiHanh = 1620, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDen } // 22:00 + 27h = 01:00 (+2 ngày)
                });
                Assert.IsTrue(luu.ThanhCong, luu.ThongBao);

                DateTime ngayDi = DateTime.Today.AddDays(5);
                var vm = LoTrinhXeKhachService.LayLoTrinhHienThi(db, b1, ngayDi.ToString("yyyy-MM-dd"));
                Assert.IsTrue(vm.HopLe);
                Assert.AreEqual(3, vm.DanhSachDiem.Count);

                // Điểm 1: 22:00 cùng ngày
                Assert.AreEqual("22:00", vm.DanhSachDiem[0].GioDenDuKien);
                Assert.AreEqual(0, vm.DanhSachDiem[0].LechNgayDen);
                Assert.AreEqual("", vm.DanhSachDiem[0].NhanLechNgayDen);

                // Điểm 2: 00:30 (+1 ngày), rời 00:45
                Assert.AreEqual("00:30", vm.DanhSachDiem[1].GioDenDuKien);
                Assert.AreEqual(1, vm.DanhSachDiem[1].LechNgayDen);
                Assert.AreEqual("+1 ngày", vm.DanhSachDiem[1].NhanLechNgayDen);
                Assert.AreEqual(ngayDi.AddDays(1).ToString("dd/MM/yyyy"), vm.DanhSachDiem[1].NgayDenDuKien);
                Assert.AreEqual("00:45", vm.DanhSachDiem[1].GioRoiDuKien);

                // Điểm 3: 01:00 (+2 ngày)
                Assert.AreEqual("01:00", vm.DanhSachDiem[2].GioDenDuKien);
                Assert.AreEqual(2, vm.DanhSachDiem[2].LechNgayDen);
                Assert.AreEqual("+2 ngày", vm.DanhSachDiem[2].NhanLechNgayDen);
                Assert.AreEqual(ngayDi.AddDays(2).ToString("dd/MM/yyyy"), vm.DanhSachDiem[2].NgayDenDuKien);
            }
        }

        [TestMethod]
        public void DiemDungThieuToaDo_VanLuuVaHienTimelineKhongCoMarker()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                int d1 = ThemDiemDungMau(db, "Khong Toa Do 1", "Dia chi 1", null, null);
                int d2 = ThemDiemDungMau(db, "Khong Toa Do 2", "Dia chi 2", "", "");

                var luu = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, b1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 0, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 2, PhutTuLucKhoiHanh = 240, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDen }
                });
                Assert.IsTrue(luu.ThanhCong, luu.ThongBao);
                Assert.IsTrue(luu.DanhSachCanhBao.Count > 0);

                var vm = LoTrinhXeKhachService.LayLoTrinhHienThi(db, b1, DateTime.Today.AddDays(2).ToString("yyyy-MM-dd"));
                Assert.IsTrue(vm.HopLe);
                Assert.IsTrue(vm.CoLoTrinh);
                Assert.IsFalse(vm.CoBanDo);
                Assert.AreEqual(0, vm.SoDiemCoToaDo);
                Assert.IsFalse(vm.DanhSachDiem[0].CoToaDoHopLe);
                Assert.IsFalse(vm.DanhSachDiem[1].CoToaDoHopLe);
            }
        }

        [TestMethod]
        public void ToaDoThieuMotChieu_HoacNgoaiPhamVi_BiTuChoi()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                var kqThieuKinhDo = LoTrinhXeKhachService.ThemDiemDung(db, new DiemDungInputModel
                {
                    TenDiemDung = "Test Lat Only",
                    DiaChi = "Dia chi",
                    ViDoRaw = "10.5",
                    KinhDoRaw = ""
                });
                Assert.IsFalse(kqThieuKinhDo.ThanhCong);
                Assert.AreEqual("TOA_DO_THIEU_MOT_CHIEU", kqThieuKinhDo.MaLoi);

                var kqViDoLon = LoTrinhXeKhachService.ThemDiemDung(db, new DiemDungInputModel
                {
                    TenDiemDung = "Test Lat > 90",
                    DiaChi = "Dia chi",
                    ViDoRaw = "95.0",
                    KinhDoRaw = "106.5"
                });
                Assert.IsFalse(kqViDoLon.ThanhCong);
                Assert.AreEqual("VI_DO_NGOAI_PHAM_VI", kqViDoLon.MaLoi);

                var kqKinhDoNho = LoTrinhXeKhachService.ThemDiemDung(db, new DiemDungInputModel
                {
                    TenDiemDung = "Test Lng < -180",
                    DiaChi = "Dia chi",
                    ViDoRaw = "10.5",
                    KinhDoRaw = "-185.0"
                });
                Assert.IsFalse(kqKinhDoNho.ThanhCong);
                Assert.AreEqual("KINH_DO_NGOAI_PHAM_VI", kqKinhDoNho.MaLoi);
            }
        }

        [TestMethod]
        public void MayBayVaTauHoa_KhongDuocPhepQuanLyLoTrinh()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                int f1 = LayIdTheoMaChuyen(db, "f1"); // Máy bay
                int t1 = LayIdTheoMaChuyen(db, "t1"); // Tàu hỏa
                int d1 = ThemDiemDungMau(db, "Diem A", "Dia chi A");
                int d2 = ThemDiemDungMau(db, "Diem B", "Dia chi B");

                var kqBay = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, f1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 0, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 2, PhutTuLucKhoiHanh = 90, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDen }
                });
                Assert.IsFalse(kqBay.ThanhCong);
                Assert.AreEqual("KHONG_PHAI_XE_KHACH", kqBay.MaLoi);

                var kqTau = LoTrinhXeKhachService.XoaTatCaLoTrinhChuyen(db, t1);
                Assert.IsFalse(kqTau.ThanhCong);
                Assert.AreEqual("KHONG_PHAI_XE_KHACH", kqTau.MaLoi);

                var vmBay = LoTrinhXeKhachService.LayLoTrinhHienThi(db, f1, DateTime.Today.ToString("yyyy-MM-dd"));
                Assert.IsFalse(vmBay.HopLe);
                Assert.AreEqual("KHONG_PHAI_XE_KHACH", vmBay.MaLoi);
            }
        }

        [TestMethod]
        public void DiemDung_CRUD_VaChanXoaKhiDangSuDung()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                int b1 = LayIdTheoMaChuyen(db, "b1");
                int d1 = ThemDiemDungMau(db, "Diem Goc", "Dia chi goc", "10.75", "106.66");
                int d2 = ThemDiemDungMau(db, "Diem Cuoi", "Dia chi cuoi", "11.93", "108.44");

                var sua = LoTrinhXeKhachService.SuaDiemDung(db, new DiemDungInputModel
                {
                    MaDiemDung = d1,
                    TenDiemDung = "Diem Da Sua",
                    DiaChi = "Dia chi moi",
                    ViDoRaw = "10.76",
                    KinhDoRaw = "106.67",
                    TrangThai = true
                });
                Assert.IsTrue(sua.ThanhCong, sua.ThongBao);

                var luu = LoTrinhXeKhachService.LuuLoTrinhChuyen(db, b1, new List<LoTrinhItemInputModel>
                {
                    new LoTrinhItemInputModel { MaDiemDung = d1, ThuTu = 1, PhutTuLucKhoiHanh = 0, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.XuatPhat },
                    new LoTrinhItemInputModel { MaDiemDung = d2, ThuTu = 2, PhutTuLucKhoiHanh = 360, ThoiGianDungPhut = 0, LoaiDiem = LoaiDiemLoTrinh.DiemDen }
                });
                Assert.IsTrue(luu.ThanhCong, luu.ThongBao);

                var xoaDangDung = LoTrinhXeKhachService.XoaDiemDung(db, d1);
                Assert.IsFalse(xoaDangDung.ThanhCong);
                Assert.AreEqual("DANG_SU_DUNG", xoaDangDung.MaLoi);

                LoTrinhXeKhachService.XoaTatCaLoTrinhChuyen(db, b1);
                var xoaHopLe = LoTrinhXeKhachService.XoaDiemDung(db, d1);
                Assert.IsTrue(xoaHopLe.ThanhCong, xoaHopLe.ThongBao);
            }
        }

        [TestMethod]
        public void NguoiDungThuong_KhongCoQuyenQuanTri()
        {
            using (var db = TaoDb())
            {
                var khach = db.tblNguoiDungs.First(u => u.MaVaiTro == 3 && u.TrangThai);
                var quanTri = db.tblNguoiDungs.First(u => u.MaVaiTro == 1 && u.TrangThai);

                Assert.IsFalse(DonHangService.LaNhanVien(db, khach));
                Assert.IsTrue(DonHangService.LaNhanVien(db, quanTri));
            }
        }
    }
}
