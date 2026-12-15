using System;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using System.Web.SessionState;
using LTWeb_Nhom_2_QLBanVePTDL.Models;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    // Session chỉ đọc: chờ Gemini vài giây mà không khoá các trang khác của cùng khách.
    [SessionState(SessionStateBehavior.ReadOnly)]
    public class ChatController : Controller
    {
        private static readonly ChatGioiHan GioiHan = new ChatGioiHan(10, TimeSpan.FromMinutes(1));

        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        // Tắt kiểm tra HTML đầu vào để khách gõ được "giá < 300k"; nội dung chỉ trả về dạng JSON và hiện bằng textContent.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public JsonResult Hoi(string cauHoi, string lichSu)
        {
            string hoi = (cauHoi ?? "").Trim();
            if (hoi.Length == 0 || hoi.Length > ChatService.DoDaiCauHoi)
            {
                return Loi("CAU_HOI", "Câu hỏi cần từ 1 đến " + ChatService.DoDaiCauHoi + " ký tự.");
            }
            if (!GioiHan.ChoPhep(Request.UserHostAddress, DateTime.Now))
            {
                return Loi("NHANH", "Bạn hỏi hơi nhanh, thử lại sau một phút.");
            }

            ChatService service = ChatService.TuCauHinh();
            ChatKetQua kq = service != null
                ? service.Hoi(hoi, ChatService.DocLichSu(lichSu), ChatDuLieu.Doc(db), DateTime.Now)
                : new ChatKetQua();
            if (!kq.ThanhCong)
            {
                return Loi("BAN", "Trợ lý đang bận.");
            }

            return Json(new
            {
                ok = true,
                traLoi = kq.TraLoi,
                chuyen = kq.Chuyen.Select(c => new
                {
                    hang = c.tblHangVanChuyen.TenHang + " " + c.SoHieuChuyen,
                    tuyen = c.tblDiaDiem1.TenDiaDiem + " → " + c.tblDiaDiem.TenDiaDiem,
                    gioDi = c.GioKhoiHanh,
                    gioDen = c.GioDen,
                    gia = c.GiaCoBan.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")),
                    url = Url.Action("Details", c.MaLoaiPT == 1 ? "MayBay" : (c.MaLoaiPT == 2 ? "TauHoa" : "XeKhach"), new { id = c.MaChuyenDi })
                })
            });
        }

        private JsonResult Loi(string ma, string loi)
        {
            return Json(new { ok = false, ma, loi });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
