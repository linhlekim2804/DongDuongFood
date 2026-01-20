using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;
using System.IO;
using PagedList;

namespace Project_65131708.Areas.Admin_65131708.Controllers
{
    public class QuanLyDanhGia_65131708Controller : Controller
    {
        private QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();

        // GET: Admin_65131708/QuanLyDanhGia_65131708/AdminIndex
        public ActionResult AdminIndex(string search, int? rating, string type, string responseStatus, int? page)
        {
            // Kiểm tra quyền Admin
            string currentUserRole = Session["UserRole"] as string;
            if (currentUserRole != "Admin")
            {
                TempData["Error"] = "Bạn không có quyền truy cập trang này.";
                return RedirectToAction("Index", "AdminHome_65131708");
            }

            var query = db.DanhGias
                .Include(d => d.User)
                .Include(d => d.MonAn)
                .Include(d => d.NguyenLieu)
                .AsQueryable();

            // Filter by search (user name or review content)
            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(d =>
                    d.User.HoTen.Contains(search) ||
                    (!string.IsNullOrEmpty(d.NoiDung) && d.NoiDung.Contains(search)) ||
                    (d.MonAn != null && d.MonAn.TenMon.Contains(search)) ||
                    (d.NguyenLieu != null && d.NguyenLieu.TenNguyenLieu.Contains(search))
                );
            }

            // Filter by rating
            if (rating.HasValue && rating.Value >= 1 && rating.Value <= 5)
            {
                query = query.Where(d => d.SoSao == rating.Value);
            }

            // Filter by type (MonAn or NguyenLieu)
            if (!string.IsNullOrEmpty(type))
            {
                if (type == "MonAn")
                    query = query.Where(d => d.MonAnID != null);
                else if (type == "NguyenLieu")
                    query = query.Where(d => d.NguyenLieuID != null);
            }

            // Filter by response status
            if (!string.IsNullOrEmpty(responseStatus))
            {
                if (responseStatus == "ChuaPhanHoi")
                    query = query.Where(d => string.IsNullOrEmpty(d.PhanHoiTuAdmin));
                else if (responseStatus == "DaPhanHoi")
                    query = query.Where(d => !string.IsNullOrEmpty(d.PhanHoiTuAdmin));
            }

            var danhSachDanhGia = query.OrderByDescending(d => d.NgayDanhGia).ToList();

            // Thống kê
            ViewBag.TotalReviews = db.DanhGias.Count();
            ViewBag.AverageRating = db.DanhGias.Any() ? (db.DanhGias.Average(d => d.SoSao) ?? 0) : 0;
            ViewBag.Rating5 = db.DanhGias.Count(d => d.SoSao == 5);
            ViewBag.Rating4 = db.DanhGias.Count(d => d.SoSao == 4);
            ViewBag.Rating3 = db.DanhGias.Count(d => d.SoSao == 3);
            ViewBag.Rating2 = db.DanhGias.Count(d => d.SoSao == 2);
            ViewBag.Rating1 = db.DanhGias.Count(d => d.SoSao == 1);

            ViewBag.Search = search;
            ViewBag.Rating = rating;
            ViewBag.Type = type;
            ViewBag.ResponseStatus = responseStatus;

             // --- PHÂN TRANG ---
            int pageSize = 10;
            int pageNumber = (page ?? 1);
            // Explicitly specify view path to handle routing variations
            return View("~/Areas/Admin_65131708/Views/QuanLyDanhGia_65131708/AdminIndex.cshtml", danhSachDanhGia);
        }

        // POST: Admin_65131708/QuanLyDanhGia_65131708/SaveResponse
        [HttpPost]
        public ActionResult SaveResponse(long reviewId, string responseText)
        {
            string currentUserRole = Session["UserRole"] as string;
            if (currentUserRole != "Admin")
            {
                return Json(new { success = false, message = "Không có quyền." });
            }

            try
            {
                var review = db.DanhGias.Find(reviewId);
                if (review == null) return Json(new { success = false, message = "Không tìm thấy đánh giá" });

                review.PhanHoiTuAdmin = responseText;
                review.NgayPhanHoi = DateTime.Now; // Cập nhật ngày phản hồi
                db.SaveChanges();

                return Json(new { success = true, message = "Đã lưu phản hồi thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // POST: Admin_65131708/QuanLyDanhGia_65131708/ApproveReview
        [HttpPost]
        public ActionResult ApproveReview(long reviewId)
        {
            string currentUserRole = Session["UserRole"] as string;
            if (currentUserRole != "Admin") return Json(new { success = false, message = "Không có quyền." });

            try
            {
                var review = db.DanhGias.Find(reviewId);
                if (review == null) return Json(new { success = false, message = "Không tìm thấy đánh giá" });

                review.TrangThai = 0;
                review.GhiChuKiemDuyet = "Đã duyệt bởi Admin";
                db.SaveChanges();

                return Json(new { success = true, message = "Đã duyệt đánh giá thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // POST: Admin_65131708/QuanLyDanhGia_65131708/AdminDeleteReview
        [HttpPost]
        public ActionResult AdminDeleteReview(long reviewId)
        {
            string currentUserRole = Session["UserRole"] as string;
            if (currentUserRole != "Admin") return Json(new { success = false, message = "Không có quyền." });

            try
            {
                var review = db.DanhGias.Find(reviewId);
                if (review == null) return Json(new { success = false, message = "Không tìm thấy đánh giá" });

                if (!string.IsNullOrEmpty(review.HinhAnhURL)) DeleteFile(review.HinhAnhURL);

                db.DanhGias.Remove(review);
                db.SaveChanges();

                return Json(new { success = true, message = "Đã xóa đánh giá thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // POST: Admin_65131708/QuanLyDanhGia_65131708/BulkDelete
        [HttpPost]
        public JsonResult BulkDelete(List<long> ids)
        {
            string currentUserRole = Session["UserRole"] as string;
            if (currentUserRole != "Admin") return Json(new { success = false, message = "Không có quyền." });

            try
            {
                if (ids == null || ids.Count == 0) return Json(new { success = false, message = "Chưa chọn đánh giá nào." });

                var danhGiaToDelete = db.DanhGias.Where(d => ids.Contains(d.DanhGiaID)).ToList();
                foreach (var danhGia in danhGiaToDelete)
                {
                    if (!string.IsNullOrEmpty(danhGia.HinhAnhURL)) DeleteFile(danhGia.HinhAnhURL);
                    db.DanhGias.Remove(danhGia);
                }

                db.SaveChanges();
                return Json(new { success = true, message = $"Đã xóa {danhGiaToDelete.Count} đánh giá." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        private void DeleteFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return;
            try
            {
                string path = Path.Combine(Server.MapPath("~/Images/Reviews/"), fileName);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
            catch (Exception) { }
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
