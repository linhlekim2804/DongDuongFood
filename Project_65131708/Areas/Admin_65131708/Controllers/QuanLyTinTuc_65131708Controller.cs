using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization; 
using Project_65131708.Models;
using Project_65131708.Controllers;

namespace Project_65131708.Areas.Admin_65131708.Controllers
{
    public class QuanLyTinTuc_65131708Controller : Controller
    {
        private Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();
        private const string TinTucImageFolder = "~/Images/TinTuc/";

        // Middleware: Chặn nếu không phải Admin
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string role = Session["UserRole"] as string;
            if (role != "Admin")
            {
                filterContext.Result = new RedirectToRouteResult(
                    new System.Web.Routing.RouteValueDictionary(
                        new { controller = "AdminHome_65131708", action = "Index", area = "Admin_65131708" }
                    ));
            }
            base.OnActionExecuting(filterContext);
        }

        // =========================================================
        // 1. INDEX: QUẢN LÝ & LỌC BÀI VIẾT
        // =========================================================
        public ActionResult Index(string search = "", int? status = null)
        {
            IQueryable<TinTuc> query = db.TinTucs.Include(t => t.User);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(t => t.TieuDe.Contains(search));

            if (status.HasValue)
                query = query.Where(t => t.TrangThai == status.Value);

            ViewBag.ListTrangThai = new SelectList(new List<SelectListItem>
            {
                new SelectListItem { Text = "Tất cả", Value = "" },
                new SelectListItem { Text = "Chờ duyệt", Value = "0" },
                new SelectListItem { Text = "Đã duyệt", Value = "1" },
                new SelectListItem { Text = "Đã từ chối", Value = "2" }
            }, "Value", "Text", status);

            // Sắp xếp: Ưu tiên trạng thái (để gom nhóm bài chờ duyệt lên đầu)
            var resultList = query.OrderBy(t => t.TrangThai).ThenByDescending(t => t.NgayDang).ToList();

            // 6. SEARCH REFINEMENT: Filter for WHOLE WORDS only (in-memory)
            // Fixes issue where "cá" matches "cách" (leading to "thịt bò" results)
            if (!string.IsNullOrEmpty(search))
            {
                string cleanSearch = search.Trim();
                try 
                {
                    var regex = new System.Text.RegularExpressions.Regex(
                        $@"\b{System.Text.RegularExpressions.Regex.Escape(cleanSearch)}\b", 
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                    resultList = resultList.Where(t => regex.IsMatch(t.TieuDe)).ToList();
                }
                catch { /* Ignore regex errors, fallback to Contains results */ }
            }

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

            return View(resultList);
        }

        // =========================================================
        // 2. CREATE: ADMIN ĐĂNG BÀI MỚI
        // =========================================================
        public ActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult Create(TinTuc tinTuc, HttpPostedFileBase HinhAnhUpload)
        {
            // Bỏ qua check lỗi IsNoiBat vì checkbox HTML đôi khi không bind đúng
            if (ModelState.IsValid)
            {
                try
                {
                    // 1. Xử lý Ảnh
                    if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                    {
                        string fileName = Path.GetFileNameWithoutExtension(HinhAnhUpload.FileName);
                        string extension = Path.GetExtension(HinhAnhUpload.FileName);
                        // Rút ngắn tên file để tránh lỗi đường dẫn quá dài
                        if (fileName.Length > 50) fileName = fileName.Substring(0, 50);
                        fileName = fileName + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + extension;

                        string path = Path.Combine(Server.MapPath("~/Images/TinTuc/"), fileName);
                        HinhAnhUpload.SaveAs(path);
                        tinTuc.HinhAnh = fileName;
                    }
                    else
                    {
                        tinTuc.HinhAnh = "placeholder.png"; // Ảnh mặc định nếu không up
                    }

                    // 2. Điền thông tin hệ thống
                    tinTuc.NguoiDangID = Session["UserID"] as long?;
                    tinTuc.NgayDang = DateTime.Now;
                    tinTuc.NgayCapNhat = DateTime.Now;
                    tinTuc.LuotXem = 0;
                    tinTuc.TrangThai = 1; // Mặc định Đã duyệt

                    // 3. Xử lý Slug an toàn (Cắt xuống dưới 250 ký tự)
                    string slugRaw = CreateSlug(tinTuc.TieuDe);
                    if (slugRaw.Length > 250)
                    {
                        slugRaw = slugRaw.Substring(0, 250);
                    }
                    tinTuc.Slug = slugRaw;

                    // 4. Xử lý Checkbox Nổi Bật (Sửa tên thành IsNoiBat theo DB)
                    // Lấy giá trị từ form collection vì checkbox đôi khi không tự bind vào model
                    string isNoiBatValue = Request.Form["NoiBat"];
                    tinTuc.IsNoiBat = (isNoiBatValue == "true" || isNoiBatValue == "on");

                    // 5. Lưu vào database
                    db.TinTucs.Add(tinTuc);
                    db.SaveChanges();

                    TempData["Success"] = "Thêm bài viết thành công!";
                    return RedirectToAction("Index");
                }
                catch (System.Data.Entity.Validation.DbEntityValidationException e)
                {
                    // Code này giúp bạn soi ra lỗi chính xác là gì
                    var errorMsg = new StringBuilder();
                    foreach (var eve in e.EntityValidationErrors)
                    {
                        foreach (var ve in eve.ValidationErrors)
                        {
                            errorMsg.AppendLine($"- Lỗi tại: \"{ve.PropertyName}\", Lý do: \"{ve.ErrorMessage}\"");
                        }
                    }
                    // Hiện lỗi chi tiết lên màn hình để bạn sửa
                    ModelState.AddModelError("", "Lỗi Validation: " + errorMsg.ToString());
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi hệ thống: " + ex.Message);
                    // Nếu lỗi InnerException (thường do SQL)
                    if (ex.InnerException != null)
                    {
                        ModelState.AddModelError("", "Chi tiết: " + ex.InnerException.Message);
                        if (ex.InnerException.InnerException != null)
                        {
                            ModelState.AddModelError("", "Gốc rễ: " + ex.InnerException.InnerException.Message);
                        }
                    }
                }
            }

            // Nếu thất bại, trả về View để nhập lại
            return View(tinTuc);
        }
        // =========================================================
        // 3. EDIT: ADMIN SỬA BÀI (CỦA BẤT KỲ AI)
        // =========================================================
        public ActionResult Edit(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var tinTuc = db.TinTucs.Find(id);
            if (tinTuc == null) return HttpNotFound();

            // Tạo Dropdown trạng thái để hiển thị bên View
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
            // Lấy dữ liệu gốc từ DB để đối chiếu (dùng AsNoTracking để không bị lock)
            var original = db.TinTucs.AsNoTracking().FirstOrDefault(t => t.TinTucID == tinTuc.TinTucID);
            if (original == null) return HttpNotFound();

            if (ModelState.IsValid)
            {
                // 1. Xử lý ảnh
                if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                {
                    DeleteFile(original.HinhAnh);
                    tinTuc.HinhAnh = SaveFile(HinhAnhUpload);
                }
                else
                {
                    tinTuc.HinhAnh = original.HinhAnh;
                }

                // 2. Cập nhật Slug nếu tiêu đề đổi
                tinTuc.Slug = (tinTuc.TieuDe != original.TieuDe) ? CreateSlug(tinTuc.TieuDe) : original.Slug;

                // 3. Giữ lại các thông tin hệ thống quan trọng
                tinTuc.NgayDang = original.NgayDang;       // Không đổi ngày đăng gốc
                tinTuc.NguoiDangID = original.NguoiDangID; // Không đổi tác giả
                tinTuc.LuotXem = original.LuotXem;         // Không reset lượt xem
                tinTuc.NgayCapNhat = DateTime.Now;         // Cập nhật ngày sửa mới nhất

                // 4. Kiểm tra role: Admin tự động duyệt, Poster 
                string userRole = Session["UserRole"] as string;
                if (userRole == "Admin")
                {
                    // Admin edit → Tự động "Đã duyệt"
                    tinTuc.TrangThai = 1;
                }
                else
                {
                    // Poster edit → Giữ nguyên trạng thái cũ
                    tinTuc.TrangThai = original.TrangThai;
                }

                db.Entry(tinTuc).State = EntityState.Modified;
                db.SaveChanges();
                TempData["Success"] = "Đã cập nhật bài viết thành công.";
                return RedirectToAction("Index");
            }

            // Nếu model lỗi, load lại dropdown để không bị lỗi View
            ViewBag.TrangThai = new SelectList(new List<SelectListItem>
            {
                new SelectListItem { Text = "Chờ duyệt", Value = "0" },
                new SelectListItem { Text = "Đã duyệt", Value = "1" },
                new SelectListItem { Text = "Từ chối", Value = "2" }
            }, "Value", "Text", tinTuc.TrangThai);

            return View(tinTuc);
        }

        // Enum giả lập để code dễ đọc (bạn không cần copy cái này nếu không muốn dùng)
        public enum TrangThaiEnum { ChoDuyet = 0, DaDuyet = 1, TuChoi = 2 }

        // =========================================================
        // 4. DUYỆT & TỪ CHỐI NHANH
        // =========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Approve(long id)
        {
            var tinTuc = db.TinTucs.Include(t => t.User).FirstOrDefault(t => t.TinTucID == id);
            if (tinTuc != null)
            {
                tinTuc.TrangThai = 1; // Duyệt
                db.SaveChanges();

                // Gửi thông báo cho Poster
                if (tinTuc.NguoiDangID.HasValue && tinTuc.NguoiDangID.Value > 0)
                {
                    string tieuDe = "✅ Bài viết đã được duyệt";
                    string noiDung = $"Chúc mừng! Bài viết <strong>{tinTuc.TieuDe}</strong> của bạn đã được Admin phê duyệt.";
                    string link = Url.Action("Details", "QuanLyTinTucPoster_65131708", new { id = tinTuc.TinTucID }, Request.Url.Scheme);
                    TaoThongBao(db, tinTuc.NguoiDangID.Value, tieuDe, noiDung, "DuyetBai", link);
                    db.SaveChanges();
                }

                TempData["Success"] = $"Đã duyệt: {tinTuc.TieuDe}";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reject(long id)
        {
            var tinTuc = db.TinTucs.Include(t => t.User).FirstOrDefault(t => t.TinTucID == id);
            if (tinTuc != null)
            {
                tinTuc.TrangThai = 2; // Từ chối
                db.SaveChanges();

                // Gửi thông báo cho Poster
                if (tinTuc.NguoiDangID.HasValue && tinTuc.NguoiDangID.Value > 0)
                {
                    string tieuDe = "❌ Bài viết bị từ chối";
                    string noiDung = $"Rất tiếc, bài viết <strong>{tinTuc.TieuDe}</strong> của bạn chưa đạt yêu cầu. Vui lòng kiểm tra lại nội dung.";
                    string link = Url.Action("Edit", "QuanLyTinTucPoster_65131708", new { id = tinTuc.TinTucID }, Request.Url.Scheme);
                    TaoThongBao(db, tinTuc.NguoiDangID.Value, tieuDe, noiDung, "TuChoi", link);
                    db.SaveChanges();
                }

                TempData["Error"] = $"Đã từ chối: {tinTuc.TieuDe}";
            }
            return RedirectToAction("Index");
        }

        // =========================================================
        // 5. DELETE & DETAILS
        // =========================================================
        public ActionResult Details(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var tinTuc = db.TinTucs.Include(t => t.User).FirstOrDefault(t => t.TinTucID == id);
            if (tinTuc == null) return HttpNotFound();
            return View(tinTuc);
        }

        public ActionResult Delete(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var tinTuc = db.TinTucs.Find(id);
            if (tinTuc == null) return HttpNotFound();
            return View(tinTuc);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(long id)
        {
            var tinTuc = db.TinTucs.Find(id);
            if (tinTuc != null)
            {
                DeleteFile(tinTuc.HinhAnh);
                db.TinTucs.Remove(tinTuc);
                db.SaveChanges();
                TempData["Success"] = "Đã xóa bài viết vĩnh viễn.";
            }
            return RedirectToAction("Index");
        }
        [HttpPost]
        [ValidateInput(false)]
        public ActionResult UploadImage(HttpPostedFileBase upload, string CKEditorFuncNum, string CKEditor, string langCode)
        {
            if (upload != null && upload.ContentLength > 0)
            {
                try
                {
                    // 1. Tạo tên file
                    string fileName = Path.GetFileNameWithoutExtension(upload.FileName);
                    string extension = Path.GetExtension(upload.FileName);
                    fileName = fileName + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + extension;

                    // 2. Đảm bảo thư mục tồn tại
                    string directory = Server.MapPath("~/Images/TinTuc/");
                    if (!Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    // 3. Lưu file vào server
                    string path = Path.Combine(directory, fileName);
                    upload.SaveAs(path);

                    // 4. Tạo URL cho ảnh (sử dụng đường dẫn tuyệt đối)
                    string url = VirtualPathUtility.ToAbsolute("~/Images/TinTuc/" + fileName);

                    // 5. Kiểm tra nếu là request từ CKEditor 4 (có CKEditorFuncNum)
                    if (!string.IsNullOrEmpty(CKEditorFuncNum))
                    {
                        // Trả về response cho CKEditor 4
                        string script = "<script type='text/javascript'>window.parent.CKEDITOR.tools.callFunction(" + CKEditorFuncNum + ", '" + url + "', '');</script>";
                        return Content(script, "text/html");
                    }
                    else
                    {
                        // Trả về JSON cho CKEditor 5 (fallback)
                        return Json(new
                        {
                            uploaded = 1,
                            fileName = fileName,
                            url = url
                        });
                    }
                }
                catch (Exception ex)
                {
                    // Trả về lỗi
                    if (!string.IsNullOrEmpty(CKEditorFuncNum))
                    {
                        string errorMessage = "Lỗi: " + ex.Message.Replace("'", "\\'");
                        string errorScript = "<script type='text/javascript'>window.parent.CKEDITOR.tools.callFunction(" + CKEditorFuncNum + ", '', '" + errorMessage + "');</script>";
                        return Content(errorScript, "text/html");
                    }
                    else
                    {
                        return Json(new
                        {
                            uploaded = 0,
                            error = new { message = "Lỗi: " + ex.Message }
                        });
                    }
                }
            }

            // Không có file
            if (!string.IsNullOrEmpty(CKEditorFuncNum))
            {
                string noFileScript = "<script type='text/javascript'>window.parent.CKEDITOR.tools.callFunction(" + CKEditorFuncNum + ", '', 'Không có file nào được chọn.');</script>";
                return Content(noFileScript, "text/html");
            }
            else
            {
                return Json(new
                {
                    uploaded = 0,
                    error = new { message = "Không có file nào được chọn." }
                });
            }
        }
        // =========================================================
        // 6. PRIVATE HELPER METHODS
        // =========================================================
        private string SaveFile(HttpPostedFileBase file)
        {
            try
            {
                string fileName = Path.GetFileNameWithoutExtension(file.FileName) + "_" + Guid.NewGuid().ToString().Substring(0, 8) + Path.GetExtension(file.FileName);
                string path = Path.Combine(Server.MapPath(TinTucImageFolder), fileName);
                file.SaveAs(path);
                return fileName;
            }
            catch { return "placeholder.png"; }
        }

        private void DeleteFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || fileName == "placeholder.png") return;
            try
            {
                string path = Path.Combine(Server.MapPath(TinTucImageFolder), fileName);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
            catch { }
        }

        // Hàm xử lý Slug Full Regex (Chuẩn SEO)
        private string CreateSlug(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "";

            // 1. Chuyển sang chữ thường và xóa khoảng trắng
            input = input.ToLower().Trim();

            // 2. Chuẩn hóa Unicode để tách dấu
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

            // 3. Xử lý chữ đ
            str = str.Replace("đ", "d");

            // 4. Regex loại bỏ ký tự đặc biệt
            str = Regex.Replace(str, @"[^a-z0-9\s-]", "");

            // 5. Regex thay khoảng trắng bằng gạch ngang
            str = Regex.Replace(str, @"\s+", "-");

            // 6. Regex loại bỏ gạch ngang thừa
            str = Regex.Replace(str, @"-+", "-");

            return str.Trim('-');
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
            // Fix: Check role flexibly (contains "Admin" or "Quản lý")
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