using System.Linq;
using System.Web.Mvc;

namespace LTWeb_Nhom_2_QLBanVePTDL.Controllers
{
    public class TinTucController : Controller
    {
        private QLBanVePTDLEntities db = new QLBanVePTDLEntities();

        public ActionResult Index(string sort)
        {
            var query = db.tblTinTucs.AsQueryable();
            if (sort == "views")
            {
                query = query.OrderByDescending(t => t.LuotXem).ThenByDescending(t => t.NgayDang);
            }
            else
            {
                sort = "newest";
                query = query.OrderByDescending(t => t.NgayDang);
            }

            ViewBag.Sort = sort;
            var list = query.ToList();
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

            tblDiaDiem diemDen = null;
            if (!string.IsNullOrWhiteSpace(tin.MaDiaDiem))
            {
                string maDiaDiem = tin.MaDiaDiem.Trim();
                diemDen = db.tblDiaDiems.FirstOrDefault(d => d.MaDiaDiem == maDiaDiem);
            }
            else
            {
                var tatCaDiaDiem = db.tblDiaDiems
                    .OrderByDescending(d => d.TenDiaDiem.Length)
                    .ToList();
                string tieuDe = tin.TieuDe ?? "";
                string tomTat = tin.TomTat ?? "";
                string noiDung = tin.NoiDung ?? "";

                diemDen = tatCaDiaDiem.FirstOrDefault(d => tieuDe.IndexOf(d.TenDiaDiem, System.StringComparison.OrdinalIgnoreCase) >= 0)
                       ?? tatCaDiaDiem.FirstOrDefault(d => tomTat.IndexOf(d.TenDiaDiem, System.StringComparison.OrdinalIgnoreCase) >= 0)
                       ?? tatCaDiaDiem.FirstOrDefault(d => noiDung.IndexOf(d.TenDiaDiem, System.StringComparison.OrdinalIgnoreCase) >= 0);

                if (diemDen == null)
                {
                    string vanBan = tieuDe + " " + tomTat + " " + noiDung;
                    if (vanBan.IndexOf("TP.HCM", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || vanBan.IndexOf("TPHCM", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || vanBan.IndexOf("Sài Gòn", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        diemDen = tatCaDiaDiem.FirstOrDefault(d => d.MaDiaDiem == "SGN");
                    }
                    else if (vanBan.IndexOf("Sapa", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        diemDen = tatCaDiaDiem.FirstOrDefault(d => d.TenDiaDiem.IndexOf("Sa Pa", System.StringComparison.OrdinalIgnoreCase) >= 0);
                    }
                    else if (vanBan.IndexOf("Huế", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        diemDen = tatCaDiaDiem.FirstOrDefault(d => d.TenDiaDiem.IndexOf("Huế", System.StringComparison.OrdinalIgnoreCase) >= 0);
                    }
                }
            }

            bool coMayBay = true;
            bool coTauHoa = true;
            bool coXeKhach = true;
            if (diemDen != null)
            {
                var loaiPtCoChuyen = db.tblChuyenDis
                    .Where(c => c.TrangThai && c.MaDiemDen == diemDen.MaDiaDiem)
                    .Select(c => c.MaLoaiPT)
                    .Distinct()
                    .ToList();

                if (loaiPtCoChuyen.Any())
                {
                    coMayBay = loaiPtCoChuyen.Contains(1);
                    coTauHoa = loaiPtCoChuyen.Contains(2);
                    coXeKhach = loaiPtCoChuyen.Contains(3);
                }
                else
                {
                    coMayBay = !string.IsNullOrWhiteSpace(diemDen.TenSanBay);
                    coTauHoa = !string.IsNullOrWhiteSpace(diemDen.TenGaTau);
                    coXeKhach = !string.IsNullOrWhiteSpace(diemDen.TenBenXe);
                }
            }

            ViewBag.DiemDen = diemDen;
            ViewBag.CoMayBay = coMayBay;
            ViewBag.CoTauHoa = coTauHoa;
            ViewBag.CoXeKhach = coXeKhach;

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

