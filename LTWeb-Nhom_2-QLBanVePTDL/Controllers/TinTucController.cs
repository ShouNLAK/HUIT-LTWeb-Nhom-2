using System.Linq;
using System.Web.Mvc;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class TinTucController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        public ActionResult Index()
        {
            var list = db.tblTinTucs.OrderByDescending(t => t.NgayDang).ToList();
            return View(list);
        }

        public ActionResult Details(int? id)
        {
            if (!id.HasValue || id.Value <= 0)
            {
                return RedirectToAction("Index");
            }

            var tin = db.tblTinTucs.FirstOrDefault(t => t.MaTinTuc == id.Value);
            if (tin == null)
            {
                return RedirectToAction("Index");
            }

            tin.LuotXem += 1;
            db.SaveChanges();

            ViewBag.TinKhac = db.tblTinTucs
                .Where(t => t.MaTinTuc != id.Value)
                .OrderByDescending(t => t.NgayDang)
                .Take(4)
                .ToList();

            return View(tin);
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

