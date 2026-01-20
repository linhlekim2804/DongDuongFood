using System;
using System.Linq;
using System.Web.Mvc;
using Project_65131708.Models;

namespace Project_65131708.Areas.Admin_65131708.Controllers
{
    public class LoaiMon_65131708Controller : Controller
    {
        private QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (Session["UserID"] == null)
            {
                filterContext.Result = RedirectToAction("LoginAdmin", "TaiKhoan_65131708", new { area = "" });
                return;
            }

            string userRole = Session["UserRole"] as string;
            if (userRole != "Admin" && userRole != "Poster")
            {
                filterContext.Result = new HttpUnauthorizedResult();
                return;
            }

            base.OnActionExecuting(filterContext);
        }

        // GET: Create
        public ActionResult Create()
        {
            return View(new LoaiMon());
        }

        // POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(LoaiMon model)
        {
            if (ModelState.IsValid)
            {
                // Kiểm tra trùng tên
                var exists = db.LoaiMons.Any(x => x.TenLoai.ToLower() == model.TenLoai.ToLower());
                if (exists)
                {
                    TempData["Error"] = "Tên loại món đã tồn tại!";
                    return View(model);
                }

                db.LoaiMons.Add(model);
                db.SaveChanges();
                TempData["Success"] = $"Đã thêm loại món '{model.TenLoai}' thành công!";
                return RedirectToAction("Index", "QuanLyCongThuc_65131708");
            }

            return View(model);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
