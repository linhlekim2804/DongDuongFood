using Project_65131708.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace Project_65131708.Areas.User_65131708.Controllers
{
    public class Home_65131708Controller : Controller
    {
        private Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // Avoid disrupting Child Actions (partial views)
            if (filterContext.IsChildAction) return;

            var area = filterContext.RouteData.DataTokens["area"] as string;

            // 1. Correct Area Context (Redirect wrong context to correct dashboard)
            if (!string.IsNullOrEmpty(area))
            {
                if (string.Equals(area, "Admin_65131708", StringComparison.OrdinalIgnoreCase))
                {
                     filterContext.Result = new RedirectResult("/Admin_65131708");
                     return;
                }
                if (string.Equals(area, "Poster_65131708", StringComparison.OrdinalIgnoreCase))
                {
                     filterContext.Result = new RedirectResult("/Poster_65131708");
                     return;
                }
            }


            // 2. Role Check (Enforce strict separation)
            string role = Session["UserRole"] as string;
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                 filterContext.Result = new RedirectResult("/Admin_65131708");
                 return;
            }
            if (string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase))
            {
                 filterContext.Result = new RedirectResult("/Poster_65131708");
                 return;
            }

            base.OnActionExecuting(filterContext);
        }

        [HttpGet]
        public JsonResult GetSearchSuggestions(string query)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            {
                return Json(new List<string>(), JsonRequestBehavior.AllowGet);
            }
            
            var products = db.NguyenLieux
                .Where(x => !x.IsDeleted && x.TenNguyenLieu.Contains(query))
                .Select(x => x.TenNguyenLieu)
                .Take(5).ToList();

            var recipes = db.MonAns
                .Where(x => x.TrangThai == 1 && x.TenMon.Contains(query))
                .Select(x => x.TenMon)
                .Take(5).ToList();

            var news = db.TinTucs
                .Where(x => x.TrangThai == 1 && x.TieuDe.Contains(query))
                .Select(x => x.TieuDe)
                .Take(5).ToList();

            var suggestions = products.Concat(recipes).Concat(news).Take(10).ToList();

            return Json(suggestions, JsonRequestBehavior.AllowGet);
        }



        public ActionResult TimKiemChung(string search)
        {
            if (string.IsNullOrEmpty(search))
            {

                return RedirectToAction("Index");
            }

            search = search.Trim();
            ViewBag.SearchQuery = search;
            var sanPhams = db.NguyenLieux
                .Where(x => !x.IsDeleted && x.TenNguyenLieu.Contains(search))
                .Include(x => x.DanhMucNguyenLieu)
                .Include(x => x.KhuyenMais)
                .OrderByDescending(x => x.NgayTao)
                .ToList();



            var congThucs = db.MonAns
                .Where(x => x.TrangThai == 1 && x.TenMon.Contains(search))
                .OrderByDescending(x => x.LuotXem)
                .ToList();

            var tinTucs = db.TinTucs
                .Where(x => x.TrangThai == 1 && x.TieuDe.Contains(search))
                .Include(x => x.User)
                .OrderByDescending(x => x.NgayDang)
                .ToList();

            ViewBag.TotalResults = sanPhams.Count + congThucs.Count + tinTucs.Count;

            ViewBag.SanPhams = sanPhams;
            ViewBag.CongThucs = congThucs;
            ViewBag.TinTucs = tinTucs;

            return View();
        }

        public ActionResult Index(long? danhMucId = null)
        {

            var viewModel = new HomepageViewModel_65131708();

            viewModel.DanhMucs = db.DanhMucNguyenLieux.Where(x => !x.IsDeleted).ToList();

            ViewBag.ActiveCategoryId = danhMucId;

            DateTime now = DateTime.Now;
            IQueryable<MonAn> monAnQuery = db.MonAns.Where(m => m.TrangThai == 1);

            if (danhMucId.HasValue)
            {
                monAnQuery = monAnQuery.Where(m =>
                    m.MonAn_NguyenLieu.Any(manl =>
                        manl.NguyenLieu.DanhMucID == danhMucId ||
                        manl.NguyenLieu.DanhMucNguyenLieu.ParentID == danhMucId));
            }

            viewModel.MonAnMoi = monAnQuery
                .OrderByDescending(m => m.NgayTao)
                .Take(8)
                .ToList();

            IQueryable<NguyenLieu> nguyenLieuQuery = db.NguyenLieux.Where(nl => nl.IsDeleted == false);

            if (danhMucId.HasValue)
            {
                nguyenLieuQuery = nguyenLieuQuery.Where(n =>
                    n.DanhMucID == danhMucId ||
                    n.DanhMucNguyenLieu.ParentID == danhMucId);
            }

            viewModel.NguyenLieuMoi = nguyenLieuQuery
                .OrderByDescending(nl => nl.NgayTao)
                .Take(8)
                .ToList();

            var activePromo = db.KhuyenMais
                .Where(k => k.NgayBatDau <= now && k.NgayKetThuc > now)
                .OrderBy(k => k.NgayKetThuc)
                .FirstOrDefault();

            if (activePromo != null)
            {
                ViewBag.FlashSaleEndTime = activePromo.NgayKetThuc.ToString("yyyy-MM-dd'T'HH:mm:ss");

                var flashSaleItems = db.NguyenLieux
                    .Include(n => n.KhuyenMais)
                    .Where(n => n.IsDeleted == false &&
                                n.KhuyenMais.Any(k => k.NgayBatDau <= now && k.NgayKetThuc > now))
                    .OrderByDescending(n => n.KhuyenMais
                        .Where(k => k.NgayBatDau <= now && k.NgayKetThuc > now)
                        .OrderByDescending(k => k.TiLeGiamGia)
                        .FirstOrDefault().TiLeGiamGia)
                    .Take(8)
                    .ToList();

                viewModel.NguyenLieuGiamGia = flashSaleItems.Any() ? flashSaleItems : new List<NguyenLieu>();

                ViewBag.HasFlashSale = flashSaleItems.Any();
            }
            else
            {
                ViewBag.FlashSaleEndTime = null;
                viewModel.NguyenLieuGiamGia = new List<NguyenLieu>();
                ViewBag.HasFlashSale = false;
            }

            viewModel.TinTucs = db.TinTucs
                .Where(t => t.TrangThai == 1) 
                .OrderByDescending(t => t.NgayDang)
                .ToList();

            return View("~/Areas/User_65131708/Views/Home_65131708/Index.cshtml", viewModel);
        }
        public ActionResult DieuKhoan()
        {
            ViewBag.Title = "Ðiều Khoản & Ðiều Kiện";
            return View();
        }

        public ActionResult DichVu()
        {
            ViewBag.Title = "Dịch Vụ Của Chúng Tôi";
            return View();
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
