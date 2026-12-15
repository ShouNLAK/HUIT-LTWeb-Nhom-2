using System;
using System.Collections.Generic;
using System.Linq;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class GoiYChuyenXeTests : CsdlTestBase
    {
        private static UngVienChuyenXe TaoUngVien(
            int id,
            string soHieu,
            decimal gia,
            int? thoiGianPhut,
            string nhomLoaiXe,
            int soChoTrong,
            string gioKhoiHanh = "21:00",
            int maHang = 5,
            string from = "SGN",
            string to = "DLI")
        {
            return new UngVienChuyenXe
            {
                MaChuyenDi = id,
                MaChuyen = "b" + id,
                MaLoaiPT = 3,
                TrangThai = true,
                SoHieuChuyen = soHieu,
                TenChuyenDi = "Chuyến " + soHieu,
                MaHang = maHang,
                TenHang = "Nhà xe " + maHang,
                LogoHang = "Content/img/Phuong-Trang.png",
                MaDiemDi = from,
                TenDiemDi = from,
                MaDiemDen = to,
                TenDiemDen = to,
                GioKhoiHanh = gioKhoiHanh,
                GioDen = "05:00",
                ThoiGianDiChuyen = thoiGianPhut.HasValue ? (thoiGianPhut.Value / 60 + "h " + (thoiGianPhut.Value % 60).ToString("00") + "p") : "",
                ThoiGianPhut = thoiGianPhut,
                GiaCoBan = gia,
                MauXe = nhomLoaiXe == "limo34" ? "LIMO_34" : (nhomLoaiXe == "cabin" ? "CABIN_22" : (nhomLoaiXe == "ghevip" ? "LIMO_20" : "SLEEPER_40")),
                NhomLoaiXe = nhomLoaiXe,
                LoaiXe = GoiYChuyenXeService.LayTenNhomLoaiXe(nhomLoaiXe),
                PhuongTien = nhomLoaiXe,
                LoaiChuyen = nhomLoaiXe,
                SoTang = nhomLoaiXe == "ghevip" ? 1 : 2,
                TongSoCho = 40,
                SoChoTrong = soChoTrong
            };
        }

        [TestMethod]
        public void KhongCoUngVien_TraRongVaCoGoiYDieuChinh()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(1, "XE-1", 300000m, 420, "limo34", 20, "22:00", 5)
            };

            var nhuCau = new NhuCauHanhKhachViewModel
            {
                MaDiemDi = "SGN",
                MaDiemDen = "DLI",
                SoHanhKhach = 1,
                NganSachToiDa = 200000m,
                BatBuocNganSach = true,
                KhungGio = "sang",
                BatBuocKhungGio = true
            };

            var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, nhuCau);
            Assert.IsTrue(kq.HopLe);
            Assert.AreEqual(0, kq.DanhSachGoiY.Count);
            Assert.AreEqual(0, kq.TongUngVienDatDieuKien);
            Assert.IsTrue(kq.GoiYDieuChinh.Any(g => g.LoaiDieuChinh == "tang_ngan_sach" && g.GiaTriNganSachDeXuat == 300000m));
            Assert.IsTrue(kq.GoiYDieuChinh.Any(g => g.LoaiDieuChinh == "bo_khung_gio"));
        }

        [TestMethod]
        public void ChiCoMotUngVien_MaxBangMin_DiemHopLeKhongChiaCho0()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(1, "XE-1", 300000m, 420, "limo34", 15)
            };

            var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel
            {
                MaDiemDi = "SGN",
                MaDiemDen = "DLI",
                CheDoUuTien = CheDoUuTienGoiY.CanBang
            });

            Assert.IsTrue(kq.HopLe);
            Assert.AreEqual(1, kq.DanhSachGoiY.Count);
            Assert.AreEqual(100.0, kq.DanhSachGoiY[0].DiemTong, 0.001);
        }

        [TestMethod]
        public void NhieuUngVien_DoiChieuTinhToanThuCongChinhXac()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(34, "PH-B1", 300000m, 420, "limo34", 27, "22:00", 5),
                TaoUngVien(35, "TH-B2", 420000m, 420, "cabin", 20, "23:30", 6),
                TaoUngVien(36, "PH-B3", 230000m, 420, "giuong40", 38, "21:00", 5)
            };

            var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel
            {
                MaDiemDi = "SGN",
                MaDiemDen = "DLI",
                LoaiXeMongMuon = "limo34",
                CheDoUuTien = CheDoUuTienGoiY.CanBang
            });

            Assert.IsTrue(kq.HopLe);
            Assert.AreEqual(3, kq.DanhSachGoiY.Count);

            // Đối chiếu đúng ví dụ tính tay: #1 PH-B3 (93.00), #2 PH-B1 (79.15), #3 TH-B2 (43.00)
            Assert.AreEqual(36, kq.DanhSachGoiY[0].MaChuyenDi);
            Assert.AreEqual(93.00, kq.DanhSachGoiY[0].DiemTong, 0.01);

            Assert.AreEqual(34, kq.DanhSachGoiY[1].MaChuyenDi);
            Assert.AreEqual(79.15, kq.DanhSachGoiY[1].DiemTong, 0.01);

            Assert.AreEqual(35, kq.DanhSachGoiY[2].MaChuyenDi);
            Assert.AreEqual(43.00, kq.DanhSachGoiY[2].DiemTong, 0.01);
        }

        [TestMethod]
        public void CacChuyenCungGia_ChuanHoaGiaBang1KhongChiaCho0()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(1, "A", 300000m, 400, "giuong40", 10),
                TaoUngVien(2, "B", 300000m, 350, "giuong40", 20)
            };

            var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel { MaDiemDi = "SGN", MaDiemDen = "DLI" });
            Assert.IsTrue(kq.HopLe);
            Assert.AreEqual(2, kq.DanhSachGoiY.Count);
            Assert.AreEqual(1.0, kq.DanhSachGoiY[0].ChiTietDiem.First(d => d.MaTieuChi == "gia").DiemChuanHoa, 0.0001);
            Assert.AreEqual(1.0, kq.DanhSachGoiY[1].ChiTietDiem.First(d => d.MaTieuChi == "gia").DiemChuanHoa, 0.0001);
        }

        [TestMethod]
        public void CacChuyenCungThoiGian_ChuanHoaThoiGianBang1KhongChiaCho0()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(1, "A", 250000m, 420, "giuong40", 15),
                TaoUngVien(2, "B", 350000m, 420, "giuong40", 15)
            };

            var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel { MaDiemDi = "SGN", MaDiemDen = "DLI" });
            Assert.IsTrue(kq.HopLe);
            Assert.AreEqual(1.0, kq.DanhSachGoiY[0].ChiTietDiem.First(d => d.MaTieuChi == "thoi_gian").DiemChuanHoa, 0.0001);
            Assert.AreEqual(1.0, kq.DanhSachGoiY[1].ChiTietDiem.First(d => d.MaTieuChi == "thoi_gian").DiemChuanHoa, 0.0001);
        }

        [TestMethod]
        public void ChuyenVuotNganSachBatBuoc_BiLoaiBoVaGoiYTangNganSach()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(1, "RE", 250000m, 420, "giuong40", 20),
                TaoUngVien(2, "DAT", 450000m, 360, "cabin", 20)
            };

            var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel
            {
                MaDiemDi = "SGN",
                MaDiemDen = "DLI",
                NganSachToiDa = 300000m,
                BatBuocNganSach = true
            });

            Assert.IsTrue(kq.HopLe);
            Assert.AreEqual(1, kq.DanhSachGoiY.Count);
            Assert.AreEqual(1, kq.DanhSachGoiY[0].MaChuyenDi);
        }

        [TestMethod]
        public void ChuyenKhongDuCho_BiLoaiBo()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(1, "IT-CHO", 200000m, 300, "ghevip", 2),
                TaoUngVien(2, "DU-CHO", 280000m, 300, "giuong40", 5)
            };

            var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel
            {
                MaDiemDi = "SGN",
                MaDiemDen = "DLI",
                SoHanhKhach = 4
            });

            Assert.IsTrue(kq.HopLe);
            Assert.AreEqual(1, kq.DanhSachGoiY.Count);
            Assert.AreEqual(2, kq.DanhSachGoiY[0].MaChuyenDi);
        }

        [TestMethod]
        public void ChuyenThieuDuLieuThoiGian_ApDungDiemTrungTinhVaGiaiThich()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(1, "CO-TG", 300000m, 420, "giuong40", 20),
                TaoUngVien(2, "THIEU-TG", 300000m, null, "giuong40", 20)
            };

            var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel
            {
                MaDiemDi = "SGN",
                MaDiemDen = "DLI"
            });

            Assert.IsTrue(kq.HopLe);
            var itemThieu = kq.DanhSachGoiY.Single(x => x.MaChuyenDi == 2);
            var ctTg = itemThieu.ChiTietDiem.Single(c => c.MaTieuChi == "thoi_gian");
            Assert.IsTrue(ctTg.ThieuDuLieu);
            Assert.AreEqual(0.5, ctTg.DiemChuanHoa, 0.0001);
            Assert.IsTrue(itemThieu.CanhBaoDuLieu.Any());
        }

        [TestMethod]
        public void TongTrongSoKhongHopLe_HoacTrongSoAm_BiTuChoi()
        {
            var ds = new List<UngVienChuyenXe> { TaoUngVien(1, "A", 300000m, 420, "giuong40", 20) };
            var nhuCau = new NhuCauHanhKhachViewModel();

            var kqTongSai = GoiYChuyenXeService.GoiYTuDanhSach(ds, nhuCau, new BoTrongSoGoiY
            {
                TrongSoGia = 0.50,
                TrongSoThoiGian = 0.30,
                TrongSoLoaiXe = 0.20,
                TrongSoChoTrong = 0.20
            });
            Assert.IsFalse(kqTongSai.HopLe);
            Assert.AreEqual("TONG_TRONG_SO_KHONG_BANG_1", kqTongSai.MaLoi);

            var kqAm = GoiYChuyenXeService.GoiYTuDanhSach(ds, nhuCau, new BoTrongSoGoiY
            {
                TrongSoGia = 0.80,
                TrongSoThoiGian = 0.30,
                TrongSoLoaiXe = -0.10,
                TrongSoChoTrong = 0.00
            });
            Assert.IsFalse(kqAm.HopLe);
            Assert.AreEqual("TRONG_SO_AM", kqAm.MaLoi);
        }

        [TestMethod]
        public void ChuanHoaKhiMaxBangMin_TatCaBangNhauKhongChiaCho0()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(1, "A", 300000m, 420, "giuong40", 20),
                TaoUngVien(2, "B", 300000m, 420, "giuong40", 20),
                TaoUngVien(3, "C", 300000m, 420, "giuong40", 20)
            };

            var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel());
            Assert.IsTrue(kq.HopLe);
            Assert.AreEqual(3, kq.DanhSachGoiY.Count);
            foreach (var item in kq.DanhSachGoiY)
            {
                Assert.AreEqual(100.0, item.DiemTong, 0.001);
            }
        }

        [TestMethod]
        public void DiemCuoiLuonNamTrongKhoang0Den100()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(1, "A", 100000m, 120, "giuong40", 40),
                TaoUngVien(2, "B", 900000m, 900, "ghevip", 1),
                TaoUngVien(3, "C", 450000m, 450, "limo34", 15)
            };

            foreach (var cheDo in CheDoUuTienGoiY.TatCa)
            {
                var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel
                {
                    LoaiXeMongMuon = "giuong40",
                    CheDoUuTien = cheDo
                });
                Assert.IsTrue(kq.HopLe);
                foreach (var item in kq.DanhSachGoiY)
                {
                    Assert.IsTrue(item.DiemTong >= 0.0 && item.DiemTong <= 100.0, "Score out of range: " + item.DiemTong);
                }
            }
        }

        [TestMethod]
        public void DoiCheDoUuTien_ThayDoiThuHangDungQuyTac_KhongThienViXeDat()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(1, "RE-NHANH", 200000m, 300, "giuong40", 30),
                TaoUngVien(2, "DAT-CABIN", 480000m, 420, "cabin", 15)
            };

            // Không chọn loại xe: không thiên vị xe đắt, chế độ tiết kiệm / di chuyển nhanh chọn RE-NHANH
            var kqMacDinh = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel
            {
                CheDoUuTien = CheDoUuTienGoiY.CanBang
            });
            Assert.AreEqual(1, kqMacDinh.DanhSachGoiY[0].MaChuyenDi);
            Assert.AreEqual(1.0, kqMacDinh.DanhSachGoiY[0].ChiTietDiem.Single(c => c.MaTieuChi == "loai_xe").DiemChuanHoa, 0.0001);
            Assert.AreEqual(1.0, kqMacDinh.DanhSachGoiY[1].ChiTietDiem.Single(c => c.MaTieuChi == "loai_xe").DiemChuanHoa, 0.0001);

            // Đổi sang ưu tiên loại xe Cabin: DAT-CABIN lên #1
            var kqCabin = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel
            {
                LoaiXeMongMuon = "cabin",
                CheDoUuTien = CheDoUuTienGoiY.UuTienLoaiXe
            });
            Assert.AreEqual(2, kqCabin.DanhSachGoiY[0].MaChuyenDi);
        }

        [TestMethod]
        public void UngVienDongDiem_XepHangOnDinhTheoTieuChiChinhVaMaChuyenDi()
        {
            var ds = new List<UngVienChuyenXe>
            {
                TaoUngVien(10, "C10", 300000m, 420, "giuong40", 20),
                TaoUngVien(5, "C5", 300000m, 420, "giuong40", 20),
                TaoUngVien(20, "C20", 300000m, 420, "giuong40", 20)
            };

            var kq = GoiYChuyenXeService.GoiYTuDanhSach(ds, new NhuCauHanhKhachViewModel());
            Assert.IsTrue(kq.HopLe);
            CollectionAssert.AreEqual(new[] { 5, 10, 20 }, kq.DanhSachGoiY.Select(x => x.MaChuyenDi).ToArray());
        }

        [TestMethod]
        public void KetQuaLapLaiNhatQuanVoiCungDauVao()
        {
            using (var db = TaoDb())
            {
                var nhuCau = new NhuCauHanhKhachViewModel
                {
                    MaDiemDi = "SGN",
                    MaDiemDen = "DLI",
                    NgayKhoiHanh = DateTime.Today.AddDays(3).ToString("yyyy-MM-dd"),
                    SoHanhKhach = 2,
                    CheDoUuTien = CheDoUuTienGoiY.CanBang
                };

                var lan1 = GoiYChuyenXeService.GoiYChuyenXe(db, nhuCau, xuLyDonHetHan: false);
                var lan2 = GoiYChuyenXeService.GoiYChuyenXe(db, nhuCau, xuLyDonHetHan: false);

                Assert.IsTrue(lan1.HopLe);
                Assert.IsTrue(lan2.HopLe);
                CollectionAssert.AreEqual(
                    lan1.DanhSachGoiY.Select(x => x.MaChuyenDi).ToArray(),
                    lan2.DanhSachGoiY.Select(x => x.MaChuyenDi).ToArray());
                CollectionAssert.AreEqual(
                    lan1.DanhSachGoiY.Select(x => x.DiemTong).ToArray(),
                    lan2.DanhSachGoiY.Select(x => x.DiemTong).ToArray());
            }
        }

        [TestMethod]
        public void KiemTraLaiSoChoThucTeTuCsdlKhiGheBiDatThem()
        {
            using (var db = TaoDb())
            using (var tx = db.Database.BeginTransaction())
            {
                // b13 là Limousine 11 chỗ (SGN -> BVT), ban đầu có ít ghế đã đặt
                var b13 = db.tblChuyenDis.Single(c => c.MaChuyen == "b13");
                var nhuCau = new NhuCauHanhKhachViewModel
                {
                    MaDiemDi = b13.MaDiemDi,
                    MaDiemDen = b13.MaDiemDen,
                    SoHanhKhach = 3
                };

                var truoc = GoiYChuyenXeService.GoiYChuyenXe(db, nhuCau, xuLyDonHetHan: false);
                Assert.AreEqual(1, truoc.DanhSachGoiY.Count);
                int soChoTruoc = truoc.DanhSachGoiY[0].SoChoTrong;

                // Giả lập có thêm người khác đặt hết chỉ còn đúng 1 ghế trống
                var existing = db.tblGhes.Where(g => g.MaChuyenDi == b13.MaChuyenDi).ToList();
                foreach (var g in existing) g.DaDat = true;
                for (int i = 1; i <= 10; i++)
                {
                    string soGhe = "A" + i.ToString("00");
                    if (!existing.Any(g => string.Equals(g.SoGhe, soGhe, StringComparison.OrdinalIgnoreCase)))
                    {
                        db.tblGhes.Add(new tblGhe
                        {
                            MaChuyenDi = b13.MaChuyenDi,
                            SoGhe = soGhe,
                            Tang = "lower",
                            MaHangVe = 7,
                            DaDat = true
                        });
                    }
                }
                db.SaveChanges();

                // Kiểm tra lại với 1 khách: số chỗ thực tế giảm xuống 1
                var sau1Khach = GoiYChuyenXeService.GoiYChuyenXe(db, new NhuCauHanhKhachViewModel
                {
                    MaDiemDi = b13.MaDiemDi,
                    MaDiemDen = b13.MaDiemDen,
                    SoHanhKhach = 1
                }, xuLyDonHetHan: false);
                Assert.AreEqual(1, sau1Khach.DanhSachGoiY.Count);
                Assert.IsTrue(sau1Khach.DanhSachGoiY[0].SoChoTrong < soChoTruoc);
                Assert.AreEqual(1, sau1Khach.DanhSachGoiY[0].SoChoTrong);

                // Kiểm tra lại với 3 khách: chuyến bị loại vì không còn đủ 3 chỗ
                var sau3Khach = GoiYChuyenXeService.GoiYChuyenXe(db, nhuCau, xuLyDonHetHan: false);
                Assert.AreEqual(0, sau3Khach.DanhSachGoiY.Count);
            }
        }
    }
}

