using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using System.IO;
using System.Text.RegularExpressions;
using System.Text;
using System.Globalization; 
using Project_65131708.Models;
using PagedList;
using Project_65131708.Attributes;

namespace Project_65131708.Areas.Poster_65131708.Controllers
{
    public class QuanLyTinTucPoster_65131708Controller : Controller
    {
        private Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();
        private const string TinTucImageFolder = "~/Images/TinTuc/";

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // 1. FAILSAFE: Check Area Context
            var area = filterContext.RouteData.DataTokens["area"] as string;
            if (string.IsNullOrEmpty(area) || !area.Equals("Poster_65131708", StringComparison.OrdinalIgnoreCase))
            {
                filterContext.Result = RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
                return;
            }

            string role = Session["UserRole"] as string;

            if (Session["UserID"] == null)
            {
                filterContext.Result = RedirectToAction("LoginAdmin", "TaiKhoan_65131708", new { area = "" });
                return;
            }

            if (!string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    filterContext.Result = RedirectToAction("Index", "AdminHome_65131708", new { area = "Admin_65131708" });
                    return;
                }
                
                filterContext.Result = RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
                return;
            }

            base.OnActionExecuting(filterContext);
        }

        public ActionResult Index(string search = "", int? status = null, int? page = 1)
        {
            long? userID = Session["UserID"] as long?;
            // Base Query
            var query = db.TinTucs.Where(t => t.NguoiDangID == userID);

            // Filter specific status if requested
            if (status.HasValue)
                query = query.Where(t => t.TrangThai == status.Value);

            // Pre-filter with Contains for DB performance
            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(t => t.TieuDe.Contains(search));
            }

            // Order by date
            var orderedQuery = query.OrderByDescending(t => t.NgayDang);

            // Execute Query to Memory
            var resultList = orderedQuery.ToList();

            // 5. UX FIX: Auto-redirect to Details if exact match found (e.g. from Notification)
            if (!string.IsNullOrEmpty(search) && resultList.Any())
            {
                // Prioritize EXACT match first
                var exactMatch = resultList.FirstOrDefault(t => t.TieuDe.Equals(search.Trim(), StringComparison.OrdinalIgnoreCase));
                if (exactMatch != null)
                {
                    return RedirectToAction("Details", new { id = exactMatch.TinTucID });
                }

                // Fallback: If only 1 result (partial match)
                if (resultList.Count == 1)
                {
                     return RedirectToAction("Details", new { id = resultList[0].TinTucID });
                }
            }

            // Paging
            int pageSize = 5;
            int pageNumber = (page ?? 1);

            // ViewBag cho dropdown (Restored)
            ViewBag.ListTrangThai = new SelectList(new List<SelectListItem>
            {
                new SelectListItem { Text = "Tất cả", Value = "" },
                new SelectListItem { Text = "Chờ duyệt", Value = "0" },
                new SelectListItem { Text = "Đã duyệt", Value = "1" },
                new SelectListItem { Text = "Đã từ chối", Value = "2" }
            }, "Value", "Text", status);

            return View(resultList.ToPagedList(pageNumber, pageSize));
        }

        // === T?O BÀI M?I ===
        public ActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult Create(TinTuc tinTuc, HttpPostedFileBase HinhAnhUpload)
        {
            if (ModelState.IsValid)
            {
                tinTuc.HinhAnh = (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0) ? SaveFile(HinhAnhUpload) : "placeholder.png";
                tinTuc.NguoiDangID = Session["UserID"] as long?;
                tinTuc.NgayDang = DateTime.Now;
                tinTuc.NgayCapNhat = DateTime.Now;
                tinTuc.LuotXem = 0;

                tinTuc.Slug = CreateSlug(tinTuc.TieuDe);

                tinTuc.TrangThai = 0; 
                db.TinTucs.Add(tinTuc);
                db.SaveChanges();

                string posterName = Session["HoTen"] as string ?? Session["UserName"] as string ?? "Một Poster";

                string tieuDe = "📰 Tin tức mới chờ duyệt";

                string noiDung = $"<strong>{posterName}</strong> vừa đăng bài viết <strong>{tinTuc.TieuDe}</strong>. Vui lòng kiểm tra và duyệt!";

                string link = Url.Action("Details", "QuanLyTinTuc_65131708", new { id = tinTuc.TinTucID, area = "Admin_65131708" }, Request.Url.Scheme);

                GuiThongBaoChoAdmin(db, tieuDe, noiDung, "DuyetBai", link);
                db.SaveChanges(); // Lưu thông báo

                TempData["SuccessMessage"] = "Đã gửi bài viết. Vui lòng chờ Admin duyệt.";
                return RedirectToAction("Index");
            }
            return View(tinTuc);
        }

        public ActionResult Details(long? id)
        {
            long? userID = Session["UserID"] as long?;
            var tinTuc = db.TinTucs.Include(t => t.User).FirstOrDefault(t => t.TinTucID == id && t.NguoiDangID == userID);
            if (tinTuc == null) return HttpNotFound();
            return View(tinTuc);
        }

        public ActionResult Edit(long? id)
        {
            long? userID = Session["UserID"] as long?;
            var tinTuc = db.TinTucs.FirstOrDefault(t => t.TinTucID == id && t.NguoiDangID == userID);
            if (tinTuc == null) return HttpNotFound();

            // T?o Dropdown tr?ng thái
            ViewBag.TrangThai = new SelectList(new List<SelectListItem>
            {
               new SelectListItem { Text = "Chờ duyệt", Value = "0" },
                new SelectListItem { Text = "Đã duyệt", Value = "1" },
                new SelectListItem { Text = "Từ chối", Value = "2" }
            }, "Value", "Text", tinTuc.TrangThai);

            return View(tinTuc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult Edit(TinTuc tinTuc, HttpPostedFileBase HinhAnhUpload)
        {
            var original = db.TinTucs.AsNoTracking().FirstOrDefault(t => t.TinTucID == tinTuc.TinTucID);

            if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
            {
                DeleteFile(original.HinhAnh);
                tinTuc.HinhAnh = SaveFile(HinhAnhUpload);
            }
            else tinTuc.HinhAnh = original.HinhAnh;

            tinTuc.Slug = (tinTuc.TieuDe != original.TieuDe) ? CreateSlug(tinTuc.TieuDe) : original.Slug;

            tinTuc.NgayDang = original.NgayDang;
            tinTuc.NguoiDangID = original.NguoiDangID;
            tinTuc.LuotXem = original.LuotXem;
            tinTuc.NgayCapNhat = DateTime.Now;
            tinTuc.TrangThai = 0;

            db.Entry(tinTuc).State = EntityState.Modified;
            db.SaveChanges();

            // Gửi thông báo cho Admin khi cập nhật
            string posterName = Session["HoTen"] as string ?? Session["UserName"] as string ?? "Một Poster";

            string tieuDe = "📰 Tin tức được cập nhật";

            string noiDung = $"<strong>{posterName}</strong> vừa chỉnh sửa bài viết <strong>{tinTuc.TieuDe}</strong>. Vui lòng kiểm tra lại!";

            string link = Url.Action("Details", "QuanLyTinTuc_65131708", new { id = tinTuc.TinTucID, area = "Admin_65131708" }, Request.Url.Scheme);

            GuiThongBaoChoAdmin(db, tieuDe, noiDung, "DuyetBai", link);
            db.SaveChanges(); // Lưu thông báo

            TempData["SuccessMessage"] = "Cập nhật bài viết thành công!";
            return RedirectToAction("Index");
        }

        // === XÓA BÀI ===
        public ActionResult Delete(long? id)
        {
            long? userID = Session["UserID"] as long?;
            var tinTuc = db.TinTucs.FirstOrDefault(t => t.TinTucID == id && t.NguoiDangID == userID);
            if (tinTuc == null) return HttpNotFound();
            return View(tinTuc);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(long id)
        {
            long? userID = Session["UserID"] as long?;
            var tinTuc = db.TinTucs.FirstOrDefault(t => t.TinTucID == id && t.NguoiDangID == userID);
            if (tinTuc != null)
            {
                DeleteFile(tinTuc.HinhAnh);
                db.TinTucs.Remove(tinTuc);
                db.SaveChanges();
                TempData["SuccessMessage"] = "Xóa bài viết thành công!";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        public ActionResult UploadImage(HttpPostedFileBase upload)
        {
            if (upload != null && upload.ContentLength > 0)
            {
                var fileName = DateTime.Now.ToString("yyyyMMddHHmmss") + "_" + Path.GetFileName(upload.FileName);
                var path = Path.Combine(Server.MapPath(TinTucImageFolder), fileName);
                upload.SaveAs(path);

                return Json(new
                {
                    uploaded = 1,
                    fileName = fileName,
                    url = Url.Content(TinTucImageFolder + fileName)
                });
            }

            return Json(new
            {
                uploaded = 0,
                error = new { message = "Không thể tải ảnh lên." }
            });
        }

        // --- PRIVATE HELPERS ---
        private string SaveFile(HttpPostedFileBase file)
        {
            string fileName = Path.GetFileNameWithoutExtension(file.FileName) + "_" + Guid.NewGuid().ToString().Substring(0, 8) + Path.GetExtension(file.FileName);
            string path = Path.Combine(Server.MapPath(TinTucImageFolder), fileName);
            file.SaveAs(path);
            return fileName;
        }

        private void DeleteFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || fileName == "placeholder.png") return;
            string path = Path.Combine(Server.MapPath(TinTucImageFolder), fileName);
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        }

        private string CreateSlug(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "";

            input = input.ToLower().Trim();
            string formD = input.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();

            foreach (char ch in formD)
            {
                UnicodeCategory uc = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (uc != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(ch);
                }
            }

            string str = sb.ToString().Normalize(NormalizationForm.FormC);

            str = str.Replace("d", "d");

            str = Regex.Replace(str, @"[^a-z0-9\s-]", "");

            str = Regex.Replace(str, @"\s+", "-");

            str = Regex.Replace(str, @"-+", "-");

            str = str.Trim('-');

            return str;
        }

        // ====================================================================
        // HELPER LOGIC THÔNG BÁO (PRIVATE)
        // ====================================================================
        private void TaoThongBao(Project_65131708.Models.QLKDNLTPDD_65131708Entities dbContext, long maNguoiNhan, string tieuDe, string noiDung, string loaiThongBao, string LienKet = null)
        {
            var thongBao = new ThongBao 
            { 
                UserID = maNguoiNhan, 
                TieuDe = tieuDe, 
                NoiDung = noiDung, 
                LoaiThongBao = loaiThongBao, 
                LienKet = LienKet, 
                DaDoc = false, 
                NgayTao = DateTime.Now 
            };
            dbContext.ThongBaos.Add(thongBao);
        }

        private void GuiThongBaoChoAdmin(Project_65131708.Models.QLKDNLTPDD_65131708Entities dbContext, string tieuDe, string noiDung, string loaiThongBao, string linkUrl = null)
        {
            var admins = dbContext.Users.Where(u => u.Role.RoleName.Contains("Admin") || u.Role.RoleName.Contains("Quản")).Select(u => u.UserID).ToList();
            foreach (var id in admins) 
            { 
                TaoThongBao(dbContext, id, tieuDe, noiDung, loaiThongBao, linkUrl); 
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
