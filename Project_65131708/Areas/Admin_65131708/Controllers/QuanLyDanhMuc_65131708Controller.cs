using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;
using Project_65131708.Controllers;

namespace Project_65131708.Areas.Admin_65131708.Controllers
{
    public class QuanLyDanhMuc_65131708Controller : Controller
    {
        private QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string role = Session["UserRole"] as string;
            if (Session["UserID"] != null && !string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase))
                {
                    filterContext.Result = RedirectToAction("Index", "QuanLyCongThucPoster_65131708", new { area = "Poster_65131708" });
                    return;
                }

                filterContext.Result = RedirectToAction("Index", "AdminHome_65131708", new { area = "Admin_65131708" });
                return;
            }

            base.OnActionExecuting(filterContext);
        }

        // Middleware: Chỉ Admin được vào


        // 1. TRANG QUẢN LÝ CHUNG (Đã tích hợp logic tìm kiếm)
        public ActionResult Index(string searchBank, string searchBranch)
        {
            if (Session["UserRole"] as string != "Admin")
            {
                ViewBag.ListNganHang = new List<DmNganHang>();
                ViewBag.ListChiNhanh = new List<DmChiNhanh>();
                return View();
            }

            var bankQuery = db.DmNganHangs.AsQueryable();
            var branchQuery = db.DmChiNhanhs.AsQueryable();

            // Xử lý Tìm kiếm Ngân hàng
            if (!string.IsNullOrEmpty(searchBank))
            {
                bankQuery = bankQuery.Where(x => x.BankName.Contains(searchBank));
                ViewBag.SearchBank = searchBank;
            }

            // Xử lý Tìm kiếm Chi nhánh
            if (!string.IsNullOrEmpty(searchBranch))
            {
                branchQuery = branchQuery.Where(x => x.Branch.Contains(searchBranch));
                ViewBag.SearchBranch = searchBranch;
            }

            ViewBag.ListNganHang = bankQuery.OrderBy(x => x.BankName).ToList();
            ViewBag.ListChiNhanh = branchQuery.OrderBy(x => x.Branch).ToList();
            return View();
        }

        // =========================================================
        // PHẦN QUẢN LÝ TÊN NGÂN HÀNG (SỬA CHỮA/THÊM)
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemNganHang(string bankName)
        {
            if (!string.IsNullOrEmpty(bankName))
            {
                bankName = bankName.Trim();
                if (!db.DmNganHangs.Any(x => x.BankName.ToLower() == bankName.ToLower()))
                {
                    var item = new DmNganHang { BankName = bankName };
                    db.DmNganHangs.Add(item);
                    db.SaveChanges();
                    TempData["Success"] = "Đã thêm ngân hàng: " + bankName;
                }
                else
                {
                    TempData["Error"] = "Tên ngân hàng đã tồn tại!";
                }
            }
            // Redirect về Index của chính Controller này
            return RedirectToAction("Index");
        }

        // SỬA TÊN NGÂN HÀNG BẰNG AJAX
        [HttpPost]
        public ActionResult SuaNganHang(int id, string newName)
        {
            try
            {
                var bank = db.DmNganHangs.Find(id);
                if (bank == null || string.IsNullOrEmpty(newName))
                {
                    return Json(new { success = false, message = "Dữ liệu không hợp lệ." });
                }

                // Kiểm tra trùng lặp trước khi sửa
                if (db.DmNganHangs.Any(x => x.BankName.ToLower() == newName.Trim().ToLower() && x.ID != id))
                {
                    return Json(new { success = false, message = "Tên ngân hàng đã tồn tại." });
                }

                bank.BankName = newName.Trim();
                db.SaveChanges();
                return Json(new { success = true, message = "Cập nhật thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
        public ActionResult XoaNganHang(int id)
        {
            var item = db.DmNganHangs.Find(id);
            if (item != null)
            {
                db.DmNganHangs.Remove(item);
                db.SaveChanges();
                TempData["Success"] = "Đã xóa ngân hàng thành công.";
            }
            // Redirect về Index của chính Controller này
            return RedirectToAction("Index");
        }

        // =========================================================
        // PHẦN QUẢN LÝ CHI NHÁNH / TỈNH THÀNH (SỬA CHỮA/THÊM)
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemChiNhanh(string branchName)
        {
            if (!string.IsNullOrEmpty(branchName))
            {
                branchName = branchName.Trim();
                if (!db.DmChiNhanhs.Any(x => x.Branch.ToLower() == branchName.ToLower()))
                {
                    var item = new DmChiNhanh { Branch = branchName };
                    db.DmChiNhanhs.Add(item);
                    db.SaveChanges();
                    TempData["Success"] = "Đã thêm chi nhánh: " + branchName;
                }
                else
                {
                    TempData["Error"] = "Tên chi nhánh đã tồn tại!";
                }
            }
            // Redirect về Index của chính Controller này
            return RedirectToAction("Index");
        }

        // SỬA TÊN CHI NHÁNH BẰNG AJAX
        [HttpPost]
        public ActionResult SuaChiNhanh(int id, string newName)
        {
            try
            {
                var branch = db.DmChiNhanhs.Find(id);
                if (branch == null || string.IsNullOrEmpty(newName))
                {
                    return Json(new { success = false, message = "Dữ liệu không hợp lệ." });
                }

                // Kiểm tra trùng lặp trước khi sửa
                if (db.DmChiNhanhs.Any(x => x.Branch.ToLower() == newName.Trim().ToLower() && x.ID != id))
                {
                    return Json(new { success = false, message = "Tên chi nhánh đã tồn tại." });
                }

                branch.Branch = newName.Trim();
                db.SaveChanges();
                return Json(new { success = true, message = "Cập nhật thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
        public ActionResult XoaChiNhanh(int id)
        {
            var item = db.DmChiNhanhs.Find(id);
            if (item != null)
            {
                db.DmChiNhanhs.Remove(item);
                db.SaveChanges();
                TempData["Success"] = "Đã xóa chi nhánh thành công.";
            }
            // Redirect về Index của chính Controller này
            return RedirectToAction("Index");
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}