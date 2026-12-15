using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Transactions;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using LTWeb_Nhom_2_QLBanVePTDL.Controllers;
using LTWeb_Nhom_2_QLBanVePTDL.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace LTWeb_Nhom_2_QLBanVePTDL.Tests
{
    [TestClass]
    public class DongBoNgayKhoiHanhTests : CsdlTestBase
    {
        private sealed class FakeSession : HttpSessionStateBase
        {
            private readonly Dictionary<string, object> _store = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            public override object this[string name]
            {
                get => _store.TryGetValue(name, out object val) ? val : null;
                set => _store[name] = value;
            }

            public override void Remove(string name)
            {
                _store.Remove(name);
            }

            public override int Count => _store.Count;

            public override IEnumerator GetEnumerator() => _store.Keys.GetEnumerator();
        }

        private sealed class FakeHttpRequest : HttpRequestBase
        {
            private readonly NameValueCollection _headers = new NameValueCollection();
            private readonly NameValueCollection _serverVars = new NameValueCollection();
            public override string ApplicationPath => "/";
            public override string AppRelativeCurrentExecutionFilePath => "~/";
            public override string PathInfo => "";
            public override NameValueCollection Headers => _headers;
            public override NameValueCollection ServerVariables => _serverVars;
        }

        private sealed class FakeHttpResponse : HttpResponseBase
        {
            public override string ApplyAppPathModifier(string virtualPath) => virtualPath;
        }

        private sealed class FakeHttpContext : HttpContextBase
        {
            private readonly HttpSessionStateBase _session = new FakeSession();
            private readonly HttpRequestBase _request = new FakeHttpRequest();
            private readonly HttpResponseBase _response = new FakeHttpResponse();
            private readonly Hashtable _items = new Hashtable();

            public override HttpSessionStateBase Session => _session;
            public override HttpRequestBase Request => _request;
            public override HttpResponseBase Response => _response;
            public override IDictionary Items => _items;
            public override object GetService(Type serviceType) => null;
        }

        private static T GanHttpContext<T>(T ctrl) where T : Controller
        {
            if (RouteTable.Routes["Default"] == null)
            {
                RouteConfig.RegisterRoutes(RouteTable.Routes);
            }
            var httpCtx = new FakeHttpContext();
            var routeData = new RouteData();
            ctrl.ControllerContext = new ControllerContext(httpCtx, routeData, ctrl);
            ctrl.Url = new UrlHelper(new RequestContext(httpCtx, routeData), RouteTable.Routes);
            return ctrl;
        }

        private static JObject DocJson(JsonResult jr)
        {
            Assert.IsNotNull(jr);
            Assert.IsNotNull(jr.Data);
            return JObject.Parse(JsonConvert.SerializeObject(jr.Data));
        }

        private static int LayIdChuyen(QLBanVePTDLEntities db, string maChuyen)
        {
            return db.tblChuyenDis.Single(c => c.MaChuyen == maChuyen).MaChuyenDi;
        }

        [TestMethod]
        public void PhanTichNgay_HopLe_MacDinh_QuaKhu_SaiDinhDang()
        {
            // Không truyền ngày: không bắt buộc -> mặc định hôm nay; bắt buộc -> báo lỗi
            var macDinh = VnValidation.PhanTichNgayKhoiHanh(null, batBuoc: false);
            Assert.IsTrue(macDinh.HopLe);
            Assert.IsTrue(macDinh.LaMacDinh);
            Assert.AreEqual(DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), macDinh.NgayChuanHoa);

            var batBuocRong = VnValidation.PhanTichNgayKhoiHanh("", batBuoc: true);
            Assert.IsFalse(batBuocRong.HopLe);
            Assert.AreEqual("NGAY_TRONG", batBuocRong.MaLoi);

            // Ngày hợp lệ tương lai: bảo toàn nguyên vẹn
            DateTime future = DateTime.Today.AddDays(18);
            string futureIso = future.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var ok = VnValidation.PhanTichNgayKhoiHanh("  " + futureIso + "  ", batBuoc: true);
            Assert.IsTrue(ok.HopLe);
            Assert.IsFalse(ok.LaMacDinh);
            Assert.AreEqual(futureIso, ok.NgayChuanHoa);
            Assert.AreEqual(future.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), ok.NgayHienThi);

            // Ngày quá khứ -> từ chối
            string pastIso = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var past = VnValidation.PhanTichNgayKhoiHanh(pastIso, batBuoc: false);
            Assert.IsFalse(past.HopLe);
            Assert.AreEqual("NGAY_QUA_KHU", past.MaLoi);

            // Sai định dạng / ngày lịch không tồn tại -> từ chối
            Assert.AreEqual("NGAY_SAI_DINH_DANG", VnValidation.PhanTichNgayKhoiHanh("25/12/2026", false).MaLoi);
            Assert.AreEqual("NGAY_SAI_DINH_DANG", VnValidation.PhanTichNgayKhoiHanh("2026-02-29", false).MaLoi);
            Assert.AreEqual("NGAY_SAI_DINH_DANG", VnValidation.PhanTichNgayKhoiHanh("2026-02-31", false).MaLoi);

            // Vượt quá 2 năm -> từ chối
            string farIso = DateTime.Today.AddYears(2).AddDays(5).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            Assert.AreEqual("NGAY_QUA_XA", VnValidation.PhanTichNgayKhoiHanh(farIso, false).MaLoi);
        }

        [TestMethod]
        public void XeKhachController_TimKiem_Loc_SapXep_ChiTiet_GiuNguyenNgay()
        {
            string futureIso = DateTime.Today.AddDays(14).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            int b1Id;
            using (var db = TaoDb())
            {
                b1Id = LayIdChuyen(db, "b1");
            }

            using (var ctrl = GanHttpContext(new XeKhachController()))
            {
                // Tìm kiếm + lọc + sắp xếp giữ nguyên ViewData["Date"]
                var idxRes = ctrl.Index("SGN", "DLI", futureIso, null, null, null, null, "price_asc", null) as ViewResult;
                Assert.IsNotNull(idxRes);
                Assert.AreEqual(futureIso, (string)idxRes.ViewData["Date"]);
                Assert.IsFalse((bool)idxRes.ViewData["DateInvalid"]);

                // Chi tiết có date -> giữ nguyên date cả trong ViewData lẫn LoTrinh
                var dtRes = ctrl.Details(b1Id, futureIso) as ViewResult;
                Assert.IsNotNull(dtRes);
                Assert.AreEqual(futureIso, (string)dtRes.ViewData["Date"]);
                Assert.IsFalse((bool)dtRes.ViewData["DateInvalid"]);
                var loTrinh = dtRes.ViewData["LoTrinh"] as LoTrinhXeKhachViewModel;
                Assert.IsNotNull(loTrinh);
                Assert.IsTrue(loTrinh.HopLe);
                Assert.AreEqual(futureIso, loTrinh.NgayKhoiHanh);

                // URL không có tham số date -> mặc định hôm nay
                var dtNoDate = ctrl.Details(b1Id, null) as ViewResult;
                Assert.IsNotNull(dtNoDate);
                Assert.AreEqual(DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), (string)dtNoDate.ViewData["Date"]);
                Assert.IsFalse((bool)dtNoDate.ViewData["DateInvalid"]);

                // Ngày quá khứ -> đánh dấu DateInvalid = true, không reset về hôm nay
                string pastIso = DateTime.Today.AddDays(-2).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                var dtPast = ctrl.Details(b1Id, pastIso) as ViewResult;
                Assert.IsNotNull(dtPast);
                Assert.IsTrue((bool)dtPast.ViewData["DateInvalid"]);
                Assert.AreEqual(string.Empty, (string)dtPast.ViewData["Date"]);
                Assert.IsFalse(string.IsNullOrWhiteSpace((string)dtPast.ViewData["DateError"]));

                // Ngày sai định dạng trên Index -> DateInvalid = true, không gán hôm nay
                var idxBad = ctrl.Index(null, null, "ngay-sai", null, null, null, null, null, null) as ViewResult;
                Assert.IsNotNull(idxBad);
                Assert.IsTrue((bool)idxBad.ViewData["DateInvalid"]);
                Assert.AreEqual(string.Empty, (string)idxBad.ViewData["Date"]);
            }
        }

        [TestMethod]
        public void SoSanh_Va_GoiY_GiuNguyenNgayTrongJsonVaLienKet()
        {
            string futureIso = DateTime.Today.AddDays(21).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string pastIso = DateTime.Today.AddDays(-4).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            int b1, b2;
            using (var db = TaoDb())
            {
                b1 = LayIdChuyen(db, "b1");
                b2 = LayIdChuyen(db, "b2");
            }

            using (var ctrl = GanHttpContext(new XeKhachController()))
            {
                // DuLieuSoSanh giữ nguyên date và xuất urlChiTiet có đúng date
                JObject cmpJson = DocJson(ctrl.DuLieuSoSanh(b1 + "," + b2, futureIso));
                Assert.IsTrue(cmpJson["success"].Value<bool>());
                Assert.AreEqual(futureIso, cmpJson["ngayDaChon"].Value<string>());
                foreach (var item in cmpJson["danhSachChuyen"])
                {
                    StringAssert.Contains(item["urlChiTiet"].Value<string>(), "date=" + futureIso);
                }

                // DuLieuSoSanh từ chối ngày quá khứ
                JObject cmpPast = DocJson(ctrl.DuLieuSoSanh(b1 + "," + b2, pastIso));
                Assert.IsFalse(cmpPast["success"].Value<bool>());
                Assert.AreEqual("NGAY_QUA_KHU", cmpPast["maLoi"].Value<string>());

                // GoiY nhận date qua route ?date=... từ trang tìm kiếm và bảo toàn khi thay đổi tiêu chí
                var goiYView = ctrl.GoiY(new NhuCauHanhKhachViewModel { MaDiemDi = "SGN", MaDiemDen = "DLI", SoHanhKhach = 1 }, date: futureIso) as ViewResult;
                Assert.IsNotNull(goiYView);
                var kqView = goiYView.Model as KetQuaGoiYChuyenXeViewModel;
                Assert.IsNotNull(kqView);
                Assert.IsTrue(kqView.HopLe);
                Assert.AreEqual(futureIso, kqView.NgayDaChon);

                // Đổi ngân sách / chế độ ưu tiên trên DuLieuGoiY -> vẫn giữ đúng NgayKhoiHanh
                var nhuCauMoi = new NhuCauHanhKhachViewModel
                {
                    MaDiemDi = "SGN",
                    MaDiemDen = "DLI",
                    NgayKhoiHanh = futureIso,
                    SoHanhKhach = 2,
                    NganSachToiDa = 900000m,
                    BatBuocNganSach = true,
                    CheDoUuTien = CheDoUuTienGoiY.TietKiem
                };
                JObject gyJson = DocJson(ctrl.DuLieuGoiY(nhuCauMoi));
                Assert.IsTrue(gyJson["success"].Value<bool>());
                Assert.AreEqual(futureIso, gyJson["ngayDaChon"].Value<string>());
                foreach (var item in gyJson["danhSachGoiY"])
                {
                    StringAssert.Contains(item["urlChiTiet"].Value<string>(), "date=" + futureIso);
                    StringAssert.Contains(item["urlLoTrinh"].Value<string>(), "date=" + futureIso);
                }

                // DuLieuGoiY từ chối ngày sai định dạng
                JObject gyBad = DocJson(ctrl.DuLieuGoiY(new NhuCauHanhKhachViewModel { NgayKhoiHanh = "2026-99-99", SoHanhKhach = 1 }));
                Assert.IsFalse(gyBad["success"].Value<bool>());
                Assert.AreEqual("NGAY_SAI_DINH_DANG", gyBad["maLoi"].Value<string>());
            }
        }

        [TestMethod]
        public void LoTrinh_QuaNuaDem_CuoiThang_CuoiNam_TinhDungVaKhongSuaDb()
        {
            // Chọn các mốc tương lai hợp lệ động theo DateTime.Today:
            // 1. Tháng kế tiếp: ngày cuối tháng (22:00 + 180 phút -> 01:00 ngày 01 tháng tiếp theo)
            DateTime firstOfNextMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(1);
            DateTime monthEnd = new DateTime(firstOfNextMonth.Year, firstOfNextMonth.Month, DateTime.DaysInMonth(firstOfNextMonth.Year, firstOfNextMonth.Month));
            DateTime monthNextDay = monthEnd.AddDays(1);

            // 2. Cuối năm tương lai (31/12 năm hiện tại nếu >= Today, else năm kế tiếp) + 180 phút -> 01/01 năm sau
            int yearTarget = DateTime.Today <= new DateTime(DateTime.Today.Year, 12, 31) ? DateTime.Today.Year : DateTime.Today.Year + 1;
            DateTime yearEnd = new DateTime(yearTarget, 12, 31);
            DateTime yearNextDay = new DateTime(yearTarget + 1, 1, 1);

            using (new TransactionScope())
            using (var db = TaoDb())
            {
                var chuyen = db.tblChuyenDis.First(c => c.MaLoaiPT == 3 && c.TrangThai);
                chuyen.GioKhoiHanh = "22:00";

                var dd1 = new tblDiemDungXeKhach { TenDiemDung = "Bến xuất phát đêm", DiaChi = "TP.HCM", TrangThai = true };
                var dd2 = new tblDiemDungXeKhach { TenDiemDung = "Trạm rạng sáng", DiaChi = "Lâm Đồng", TrangThai = true };
                db.tblDiemDungXeKhaches.Add(dd1);
                db.tblDiemDungXeKhaches.Add(dd2);
                db.SaveChanges();

                // Xóa lộ trình cũ của chuyến trong phạm vi rollback để test chính xác 2 điểm
                db.tblLoTrinhXeKhaches.RemoveRange(db.tblLoTrinhXeKhaches.Where(l => l.MaChuyenDi == chuyen.MaChuyenDi));
                db.tblLoTrinhXeKhaches.Add(new tblLoTrinhXeKhach
                {
                    MaChuyenDi = chuyen.MaChuyenDi,
                    MaDiemDung = dd1.MaDiemDung,
                    ThuTu = 1,
                    PhutTuLucKhoiHanh = 0,
                    ThoiGianDungPhut = 0,
                    LoaiDiem = LoaiDiemLoTrinh.XuatPhat
                });
                db.tblLoTrinhXeKhaches.Add(new tblLoTrinhXeKhach
                {
                    MaChuyenDi = chuyen.MaChuyenDi,
                    MaDiemDung = dd2.MaDiemDung,
                    ThuTu = 2,
                    PhutTuLucKhoiHanh = 180,
                    ThoiGianDungPhut = 15,
                    LoaiDiem = LoaiDiemLoTrinh.DiemDen
                });
                db.SaveChanges();

                int countBefore = db.tblLoTrinhXeKhaches.Count(l => l.MaChuyenDi == chuyen.MaChuyenDi);

                // Qua cuối tháng (vd 31/01 -> 01/02)
                var vmMonth = LoTrinhXeKhachService.LayLoTrinhHienThi(db, chuyen.MaChuyenDi, monthEnd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                Assert.IsTrue(vmMonth.HopLe);
                Assert.IsTrue(vmMonth.CoLoTrinh);
                Assert.AreEqual("22:00", vmMonth.DanhSachDiem[0].GioDenDuKien);
                Assert.AreEqual(monthEnd.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), vmMonth.DanhSachDiem[0].NgayDenDuKien);
                Assert.AreEqual("01:00", vmMonth.DanhSachDiem[1].GioDenDuKien);
                Assert.AreEqual(monthNextDay.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), vmMonth.DanhSachDiem[1].NgayDenDuKien);
                Assert.AreEqual("+1 ngày", vmMonth.DanhSachDiem[1].NhanLechNgayDen);

                // Qua cuối năm (31/12/yyyy -> 01/01/(yyyy+1))
                var vmYear = LoTrinhXeKhachService.LayLoTrinhHienThi(db, chuyen.MaChuyenDi, yearEnd.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                Assert.IsTrue(vmYear.HopLe);
                Assert.AreEqual(yearEnd.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), vmYear.DanhSachDiem[0].NgayDenDuKien);
                Assert.AreEqual("01:00", vmYear.DanhSachDiem[1].GioDenDuKien);
                Assert.AreEqual(yearNextDay.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), vmYear.DanhSachDiem[1].NgayDenDuKien);

                // Đổi ngày nhiều lần không làm thay đổi dữ liệu gốc trong CSDL
                Assert.AreEqual(countBefore, db.tblLoTrinhXeKhaches.Count(l => l.MaChuyenDi == chuyen.MaChuyenDi));
                Assert.AreEqual(180, db.tblLoTrinhXeKhaches.Single(l => l.MaChuyenDi == chuyen.MaChuyenDi && l.ThuTu == 2).PhutTuLucKhoiHanh);
            }
        }

        [TestMethod]
        public void SoDoController_LayGheDaDat_Ca6MauXeKhach_VaKiemTraNgay()
        {
            string futureIso = DateTime.Today.AddDays(35).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var mauCanKiem = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "LIMO_11", "LIMO_20", "CABIN_22", "CABIN_24", "LIMO_34", "SLEEPER_40"
            };
            var daGapMau = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            using (var db = TaoDb())
            {
                foreach (var c in db.tblChuyenDis.Where(x => x.MaLoaiPT == 3 && x.TrangThai).ToList())
                {
                    string mau = SoDoCho.XacDinhMauXeKhach(c);
                    if (mauCanKiem.Contains(mau) && !daGapMau.ContainsKey(mau))
                    {
                        daGapMau[mau] = c.MaChuyenDi;
                    }
                }
            }

            Assert.AreEqual(6, daGapMau.Count, "CSDL phải có đủ 6 mẫu xe khách đang hoạt động.");

            using (var ctrl = GanHttpContext(new SoDoController()))
            {
                foreach (var kv in daGapMau)
                {
                    JObject res = DocJson(ctrl.LayGheDaDat(kv.Value, futureIso));
                    Assert.IsTrue(res["success"].Value<bool>(), "Mẫu " + kv.Key + " phải tải thành công.");
                    Assert.AreEqual(kv.Key, res["mauPhuongTien"].Value<string>());
                    Assert.AreEqual(futureIso, res["ngayDi"].Value<string>());
                }

                // Ngày quá khứ -> SoDoController từ chối
                int firstId = daGapMau.Values.First();
                string pastIso = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                JObject pastRes = DocJson(ctrl.LayGheDaDat(firstId, pastIso));
                Assert.IsFalse(pastRes["success"].Value<bool>());
                Assert.AreEqual("NGAY_QUA_KHU", pastRes["maLoi"].Value<string>());
            }
        }

        [TestMethod]
        public void CartController_ThemVe_DongBoNgayDi_VaKhongAnhHuongMayBayTauHoa()
        {
            string futureIso = DateTime.Today.AddDays(40).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            DateTime futureDt = DateTime.ParseExact(futureIso, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            int busId, flightId, trainId;

            using (var db = TaoDb())
            {
                busId = db.tblChuyenDis.First(c => c.MaLoaiPT == 3 && c.TrangThai && c.SoChoTrong > 0).MaChuyenDi;
                flightId = db.tblChuyenDis.First(c => c.MaLoaiPT == 1 && c.TrangThai && c.SoChoTrong > 0).MaChuyenDi;
                trainId = db.tblChuyenDis.First(c => c.MaLoaiPT == 2 && c.TrangThai && c.SoChoTrong > 0).MaChuyenDi;
            }

            using (var ctrl = GanHttpContext(new CartController()))
            {
                // Từ chối ngayDi rỗng, sai định dạng, quá khứ
                JObject emptyRes = DocJson(ctrl.ThemVe(busId, "A01", "") as JsonResult);
                Assert.IsFalse(emptyRes["success"].Value<bool>());

                JObject badRes = DocJson(ctrl.ThemVe(busId, "A01", "2026-02-30") as JsonResult);
                Assert.IsFalse(badRes["success"].Value<bool>());

                string pastIso = DateTime.Today.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                JObject pastRes = DocJson(ctrl.ThemVe(busId, "A01", pastIso) as JsonResult);
                Assert.IsFalse(pastRes["success"].Value<bool>());

                // Chọn ghế trống đầu tiên trên chuyến xe khách
                string seatBus = LayGheTrongDauTien(busId);
                JObject okBus = DocJson(ctrl.ThemVe(busId, seatBus, futureIso) as JsonResult);
                Assert.IsTrue(okBus["success"].Value<bool>());
                Assert.AreEqual(futureIso, okBus["ngayDi"].Value<string>());

                // Kiểm tra Cart trong Session lưu chính xác NgayDi
                var cart = ctrl.Session["Cart"] as Cart;
                Assert.IsNotNull(cart);
                var busItem = cart.Items.Single(x => x.MaChuyenDi == busId);
                Assert.AreEqual(futureDt, busItem.NgayDi);
                StringAssert.Contains(busItem.ThongTinChoNgoi, "Ngày đi: " + futureIso);

                // Hồi quy Máy bay & Tàu hỏa với date hợp lệ
                string seatFlight = LayGheTrongDauTien(flightId);
                JObject okFlight = DocJson(ctrl.ThemVe(flightId, seatFlight, futureIso) as JsonResult);
                Assert.IsTrue(okFlight["success"].Value<bool>());

                string seatTrain = LayGheTrongDauTien(trainId);
                JObject okTrain = DocJson(ctrl.ThemVe(trainId, seatTrain, futureIso) as JsonResult);
                Assert.IsTrue(okTrain["success"].Value<bool>());
            }
        }

        private string LayGheTrongDauTien(int maChuyenDi)
        {
            using (var db = TaoDb())
            {
                var c = db.tblChuyenDis.Single(x => x.MaChuyenDi == maChuyenDi);
                var daDat = new HashSet<string>(
                    db.tblGhes.Where(g => g.MaChuyenDi == maChuyenDi && g.DaDat).Select(g => g.SoGhe).ToList(),
                    StringComparer.OrdinalIgnoreCase);

                if (c.MaLoaiPT == 1)
                {
                    for (int row = 1; row <= 30; row++)
                    {
                        foreach (string col in new[] { "A", "B", "C", "D", "E", "F" })
                        {
                            string code = row + col;
                            if (!daDat.Contains(code) && SoDoCho.Tinh(c, code).HopLe) return code;
                        }
                    }
                }
                else if (c.MaLoaiPT == 2)
                {
                    for (int toa = 1; toa <= 6; toa++)
                    {
                        for (int idx = 1; idx <= 60; idx++)
                        {
                            string code = "T" + toa + "-" + idx.ToString("00", CultureInfo.InvariantCulture);
                            if (!daDat.Contains(code) && SoDoCho.Tinh(c, code).HopLe) return code;
                        }
                    }
                }
                else
                {
                    foreach (string prefix in new[] { "A", "B" })
                    {
                        for (int idx = 1; idx <= 24; idx++)
                        {
                            string code = prefix + idx.ToString("00", CultureInfo.InvariantCulture);
                            if (!daDat.Contains(code) && SoDoCho.Tinh(c, code).HopLe) return code;
                        }
                    }
                }
                Assert.Fail("Không tìm thấy ghế trống cho chuyến " + maChuyenDi);
                return null;
            }
        }
    }
}

