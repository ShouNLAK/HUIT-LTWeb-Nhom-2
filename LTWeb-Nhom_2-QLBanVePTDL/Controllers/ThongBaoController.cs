using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class ThongBaoController : Controller
    {
        private readonly QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        private sealed class Notice
        {
            public string Key, Title, Detail, Url, Icon;
            public DateTime Sort;
            public bool Read;
        }

        private List<Notice> Build(int userId)
        {
            var now = DateTime.Now;
            var tomorrow = now.AddDays(1);
            var since = now.AddDays(-90);
            var items = new List<Notice>();
            var orders = db.tblHoaDons.Where(h => h.MaND == userId);
            foreach (var h in orders.Where(o => o.NgayDat >= since || o.HanThanhToan > now)
                .Select(o => new { o.MaHD, o.MaDonHang, o.MaTinhTrang, o.NgayDat, o.HanThanhToan, o.TongTien }))
            {
                bool pending = h.MaTinhTrang == TinhTrangDon.ChoThanhToan;
                string title, icon;
                switch (h.MaTinhTrang)
                {
                    case TinhTrangDon.ChoThanhToan:
                        if (h.HanThanhToan <= now) continue;
                        title = "Chờ thanh toán"; icon = "clock"; break;
                    case TinhTrangDon.DaThanhToan: title = "Đã thanh toán"; icon = "check-circle"; break;
                    case TinhTrangDon.DaHuy: title = "Đơn đã hủy"; icon = "x-circle"; break;
                    case TinhTrangDon.ChoDuyetHoan: title = "Đang xét hoàn tiền"; icon = "hourglass-split"; break;
                    case TinhTrangDon.DaHoanTien: title = "Đã hoàn tiền"; icon = "wallet2"; break;
                    default: continue;
                }
                items.Add(new Notice {
                    Key = "order-" + h.MaHD + "-" + h.MaTinhTrang, Title = title, Icon = icon,
                    Detail = h.MaDonHang + (pending && h.HanThanhToan.HasValue
                        ? " · Hạn " + h.HanThanhToan.Value.ToString("HH:mm dd/MM")
                        : " · Đặt ngày " + h.NgayDat.ToString("dd/MM/yyyy")),
                    Sort = h.NgayDat,
                    Url = pending ? Url.Action("DonCho", "ThanhToan", new { maDon = h.MaDonHang })
                                  : Url.Action("ChiTiet", "HoaDon", new { maDon = h.MaDonHang })
                });
            }
            foreach (var r in db.tblYeuCauHoanTiens.Where(x => x.tblHoaDon.MaND == userId &&
                x.TrangThai == HoanTienService.TrangThaiTuChoi && x.ThoiDiemXuLy >= since)
                .Select(x => new { x.MaYC, x.tblHoaDon.MaDonHang, x.ThoiDiemXuLy }))
            {
                items.Add(new Notice {
                    Key = "refund-" + r.MaYC, Title = "Yêu cầu hoàn tiền bị từ chối", Icon = "wallet2",
                    Detail = r.MaDonHang + " · " + r.ThoiDiemXuLy.Value.ToString("dd/MM/yyyy"),
                    Sort = r.ThoiDiemXuLy.Value, Url = Url.Action("ChiTiet", "HoaDon", new { maDon = r.MaDonHang })
                });
            }
            var trips = db.tblChiTietHoaDons.Where(t => t.tblHoaDon.MaND == userId &&
                t.tblHoaDon.MaTinhTrang == TinhTrangDon.DaThanhToan && t.ThoiDiemCheckIn == null &&
                t.NgayKhoiHanh > now && t.NgayKhoiHanh <= tomorrow)
                .Select(t => new { t.MaHD, t.MaChuyenDi, t.tblHoaDon.MaDonHang, t.TuyenDuong, t.NgayKhoiHanh }).Distinct();
            foreach (var t in trips)
            {
                var departure = t.NgayKhoiHanh.Value;
                items.Add(new Notice {
                    Key = "trip-" + t.MaHD + "-" + t.MaChuyenDi + "-" + departure.Ticks,
                    Title = "Sắp khởi hành · " + departure.ToString("HH:mm dd/MM"), Icon = "geo-alt",
                    Detail = t.MaDonHang + " · " + t.TuyenDuong, Sort = tomorrow - (departure - now),
                    Url = Url.Action("ChiTiet", "HoaDon", new { maDon = t.MaDonHang })
                });
            }
            var read = new HashSet<string>(db.Database.SqlQuery<string>(
                "SELECT MaThongBao FROM dbo.tblThongBaoDaDoc WHERE MaND=@p0", userId));
            foreach (var item in items) item.Read = read.Contains(item.Key);
            return items.OrderByDescending(i => i.Sort).ToList();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public ActionResult Inbox(string key, int owner)
        {
            Response.Cache.SetNoStore();
            var user = Session["TaiKhoan"] as tblNguoiDung;
            if (user == null || owner != user.MaND || !db.tblNguoiDungs.Any(u => u.MaND == owner && u.TrangThai))
                return new HttpStatusCodeResult(403);
            var items = Build(user.MaND);
            if (!string.IsNullOrEmpty(key))
            {
                using (var tx = db.Database.BeginTransaction())
                {
                    foreach (var item in items.Where(i => !i.Read && (key == "all" || key == i.Key)).OrderBy(i => i.Key))
                    {
                        db.Database.ExecuteSqlCommand(@"IF NOT EXISTS (SELECT 1 FROM dbo.tblThongBaoDaDoc
                            WITH (UPDLOCK,HOLDLOCK) WHERE MaND=@p0 AND MaThongBao=@p1)
                            INSERT dbo.tblThongBaoDaDoc(MaND,MaThongBao) VALUES(@p0,@p1)", user.MaND, item.Key);
                        item.Read = true;
                    }
                    tx.Commit();
                }
            }
            return Json(items.Select(i => new { i.Key, i.Title, i.Detail, i.Icon, i.Url, i.Read }));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
