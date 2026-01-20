using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;
using OfficeOpenXml;
using Project_65131708.Models;
using Project_65131708.Controllers;


namespace Project_65131708.Areas.Admin_65131708.Controllers
{
    public class QuanLyNguoiDung_65131708Controller : Controller
    {
        private QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();
        private const string AvatarFolder = "~/Images/Avatars/";
        private const string DefaultAvatar = "employee.png";
        private const string TRANG_THAI_HOAN_THANH = "Hoàn thành";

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

        // Regex kiểm tra số điện thoại: 10-11 chữ số
        private bool IsValidPhone(string phone)
        {
            if (string.IsNullOrEmpty(phone)) return false;
            return Regex.IsMatch(phone, @"^[0-9]{10,11}$");
        }

        // =======================================================
        // 1. INDEX
        // =======================================================
        public ActionResult Index(string search, string role, string filterStatus, string layout, int? page)
        {
            // 1. Kiểm tra quyền Admin
            if (Session["UserRole"] as string != "Admin")
            {
                ViewBag.ProtectedUserIDs = new List<long>();
                ViewBag.SuspiciousUserIDs = new List<long>();
                ViewBag.AllRoles = db.Roles.OrderBy(r => r.RoleName).ToList();
                return View(new List<User>());
            }

            ViewBag.AllRoles = db.Roles.OrderBy(r => r.RoleName).ToList();

            var users = db.Users.Include(u => u.Role);

            // 3. Lọc theo từ khóa tìm kiếm
            if (!string.IsNullOrEmpty(search))
            {
                users = users.Where(s => s.Username.Contains(search) || s.Email.Contains(search) || (s.HoTen != null && s.HoTen.Contains(search)) || (s.Role != null && s.Role.RoleName.Contains(search)));
            }

            // 4. Lọc theo Vai trò (Sử dụng string role thay vì int ID)
            if (!string.IsNullOrEmpty(role) && role != "All")
            {
                if (role == "NewUser")
                {
                    // Lọc người dùng mới (7 ngày gần đây)
                    var sevenDaysAgo = DateTime.Today.AddDays(-7);
                    users = users.Where(s => s.NgayTao >= sevenDaysAgo);
                }
                else
                {
                    // Lọc theo tên vai trò khớp với Database
                    users = users.Where(s => s.Role != null && s.Role.RoleName == role);
                }
            }

            // 5. Lọc theo Trạng thái (Khớp với value "Active"/"Locked" bên View)
            if (!string.IsNullOrEmpty(filterStatus) && filterStatus != "All")
            {
                bool isActive = (filterStatus == "Active");
                users = users.Where(s => s.IsActive == isActive);
            }

            // 6. Logic thống kê đơn hàng để bảo vệ tài khoản 
            var orderStats = db.DonHangs
                .GroupBy(d => d.UserID)
                .Select(g => new {
                    UserID = g.Key,
                    TotalOrders = g.Count(),
                    SuccessfulOrders = g.Count(x => x.TrangThai == TRANG_THAI_HOAN_THANH)
                }).ToList();

            ViewBag.ProtectedUserIDs = orderStats.Where(s => s.SuccessfulOrders > 0).Select(s => s.UserID).ToList();
            ViewBag.SuspiciousUserIDs = orderStats.Where(s => s.SuccessfulOrders == 0 && s.TotalOrders >= 100).Select(s => s.UserID).ToList();

            // 7. Trả về kết quả
            return View(users.OrderByDescending(s => s.NgayTao).ToList());
        }

        // =======================================================
        // 2. TOGGLE STATUS
        // =======================================================
        public ActionResult ToggleStatus(long id)
        {
            var user = db.Users.Find(id);
            if (user != null)
            {
                var hasSuccessfulOrder = db.DonHangs.Any(d => d.UserID == user.UserID && d.TrangThai == TRANG_THAI_HOAN_THANH);
                if (hasSuccessfulOrder)
                {
                    TempData["ErrorMessage"] = "Không thể vô hiệu hóa khách hàng đã có lịch sử mua hàng thành công!";
                    return RedirectToAction("Index");
                }
                user.IsActive = !user.IsActive.GetValueOrDefault(true);
                db.Entry(user).State = EntityState.Modified;
                db.SaveChanges();
                TempData["SuccessMessage"] = user.IsActive == true ? "Đã mở khóa tài khoản thành công!" : "Đã khóa tài khoản thành công!";
            }
            return RedirectToAction("Index");
        }

        // =======================================================
        // 3. CREATE: Tạo người dùng mới
        // =======================================================
        public ActionResult Create()
        {
            PopulateRoles();
            return View(); // Trả về Partial View cho Modal
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Username,Password,Email,RoleID,HoTen,SDT,DiaChi,IsActive")] User user, HttpPostedFileBase HinhAnhFile)
        {
            // 1. Xóa các lỗi mặc định của framework để kiểm tra thủ công
            ModelState.Remove("HinhAnh");

            // 2. Kiểm tra các trường trống cơ bản
            if (string.IsNullOrWhiteSpace(user.Username)) ModelState.AddModelError("Username", "Tên đăng nhập không được để trống.");
            if (string.IsNullOrWhiteSpace(user.Email)) ModelState.AddModelError("Email", "Email không được để trống.");
            if (string.IsNullOrWhiteSpace(user.Password)) ModelState.AddModelError("Password", "Mật khẩu không được để trống.");
            if (string.IsNullOrWhiteSpace(user.SDT)) ModelState.AddModelError("SDT", "Số điện thoại không được để trống.");

            // 3. Logic Mật khẩu >= 8 ký tự
            if (!string.IsNullOrEmpty(user.Password) && user.Password.Length < 8)
                ModelState.AddModelError("Password", "Mật khẩu phải tối thiểu 8 ký tự.");

            // 4. Logic Email đúng định dạng
            if (!string.IsNullOrEmpty(user.Email))
            {
                string emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
                if (!Regex.IsMatch(user.Email, emailPattern))
                    ModelState.AddModelError("Email", "Địa chỉ Email không đúng định dạng.");
            }

            // 5. Logic Số điện thoại (10-11 số)
            if (!string.IsNullOrEmpty(user.SDT))
            {
                if (!Regex.IsMatch(user.SDT, @"^[0-9]{10,11}$"))
                    ModelState.AddModelError("SDT", "Số điện thoại phải từ 10 đến 11 chữ số.");
            }

            // ========================================================================
            // 🔥 6. LOGIC KIỂM TRA TRÙNG (Username, Email, SDT) - QUAN TRỌNG
            // ========================================================================

            // Kiểm tra Tên đăng nhập
            if (db.Users.Any(u => u.Username == user.Username))
            {
                ModelState.AddModelError("Username", "Tên đăng nhập này đã tồn tại!");
            }

            // Kiểm tra Email
            if (db.Users.Any(u => u.Email == user.Email))
            {
                ModelState.AddModelError("Email", "Email này đã được đăng ký bởi người khác!");
            }

            // Kiểm tra Số điện thoại
            if (db.Users.Any(u => u.SDT == user.SDT))
            {
                ModelState.AddModelError("SDT", "Số điện thoại này đã có trong hệ thống!");
            }

            // 7. Lưu dữ liệu nếu tất cả hợp lệ
            try
            {
                if (ModelState.IsValid)
                {
                    // Xử lý upload ảnh
                    if (HinhAnhFile != null && HinhAnhFile.ContentLength > 0)
                    {
                        var fileExtension = Path.GetExtension(HinhAnhFile.FileName);
                        string fileName = Guid.NewGuid().ToString() + fileExtension;
                        string path = Path.Combine(Server.MapPath(AvatarFolder), fileName);
                        HinhAnhFile.SaveAs(path);
                        user.HinhAnh = fileName;
                    }
                    else { user.HinhAnh = DefaultAvatar; }

                    user.NgayTao = DateTime.Now;
                    user.Password = HashPassword(user.Password);
                    user.IsActive = user.IsActive ?? true;

                    db.Users.Add(user);
                    db.SaveChanges();

                    TempData["SuccessMessage"] = "Tạo người dùng mới thành công!";
                    return RedirectToAction("Index");
                }
                else
                {
                    // Nếu có lỗi (bao gồm lỗi trùng), gán thông báo chung để hiện Alert đỏ
                    ViewBag.ErrorMessage = "Thông tin nhập vào bị trùng hoặc không hợp lệ. Vui lòng kiểm tra lại các ô báo đỏ.";
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi hệ thống: " + ex.Message);
                ViewBag.ErrorMessage = "Đã xảy ra lỗi hệ thống.";
            }

            PopulateRoles(user.RoleID);
            return View(user);
        }

        [HttpGet]
        public JsonResult CheckDuplicate(string field, string value)
        {
            bool isDuplicate = false;
            if (string.IsNullOrEmpty(value)) return Json(new { isDuplicate = false }, JsonRequestBehavior.AllowGet);

            if (field == "Username") isDuplicate = db.Users.Any(u => u.Username.ToLower() == value.ToLower());
            else if (field == "Email") isDuplicate = db.Users.Any(u => u.Email.ToLower() == value.ToLower());
            else if (field == "SDT") isDuplicate = db.Users.Any(u => u.SDT == value);

            return Json(new { isDuplicate = isDuplicate }, JsonRequestBehavior.AllowGet);
        }

        // =======================================================
        // 4. EDIT: Chỉnh sửa thông tin
        // =======================================================
        public ActionResult Edit(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            User user = db.Users.Find(id);
            if (user == null) return HttpNotFound();
            PopulateRoles(user.RoleID);
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "UserID,Username,Password,Email,RoleID,NgayTao,HoTen,HinhAnh,SDT,DiaChi,IsActive")] User user, HttpPostedFileBase AvatarFile)
        {
            var existingUser = db.Users.AsNoTracking().FirstOrDefault(u => u.UserID == user.UserID);
            if (existingUser == null) return HttpNotFound();

            long currentAdminID = Convert.ToInt64(Session["UserID"]);

            // 1. Chặn Admin sửa Email và SDT của User khác để tránh conflict, chỉ cho sửa của chính mình hoặc logic tùy chọn
            if (user.UserID != currentAdminID)
            {
                // Nếu muốn cho phép sửa thì bỏ comment 2 dòng dưới và thêm logic check trùng cho Edit
                user.Email = existingUser.Email;
                user.SDT = existingUser.SDT;
            }
            else
            {
                if (!IsValidPhone(user.SDT))
                    ModelState.AddModelError("SDT", "Số điện thoại không hợp lệ (10-11 số).");
            }

            // 2. Kiểm tra mật khẩu
            if (!string.IsNullOrEmpty(user.Password))
            {
                if (user.Password.Length < 8)
                    ModelState.AddModelError("Password", "Mật khẩu mới phải tối thiểu 8 ký tự.");
                else
                    user.Password = HashPassword(user.Password);
            }
            else
            {
                user.Password = existingUser.Password;
                ModelState.Remove("Password");
            }

            ModelState.Remove("HinhAnh");

            if (ModelState.IsValid)
            {
                if (AvatarFile != null && AvatarFile.ContentLength > 0)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(AvatarFile.FileName);
                    string path = Path.Combine(Server.MapPath(AvatarFolder), fileName);
                    AvatarFile.SaveAs(path);
                    user.HinhAnh = fileName;
                }
                else user.HinhAnh = existingUser.HinhAnh;

                user.NgayTao = existingUser.NgayTao;
                db.Entry(user).State = EntityState.Modified;
                db.SaveChanges();
                TempData["SuccessMessage"] = "Cập nhật thành công!";
                return RedirectToAction("Index");
            }
            PopulateRoles(user.RoleID);
            return View(user);
        }

        public ActionResult Details(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            User user = db.Users.Include(u => u.Role).FirstOrDefault(u => u.UserID == id);
            if (user == null) return HttpNotFound();
            return View(user);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(long id)
        {
            User user = db.Users.Find(id);
            if (user != null)
            {
                var hasSuccessfulOrder = db.DonHangs.Any(d => d.UserID == user.UserID && d.TrangThai == TRANG_THAI_HOAN_THANH);
                if (hasSuccessfulOrder)
                {
                    TempData["ErrorMessage"] = "Không thể xóa người dùng đã có lịch sử mua hàng thành công!";
                    return RedirectToAction("Index");
                }
                db.Users.Remove(user);
                db.SaveChanges();
                TempData["SuccessMessage"] = "Đã xóa người dùng.";
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        public JsonResult DeleteMultiple(List<long> ids)
        {
            if (ids == null || ids.Count == 0)
            {
                return Json(new { success = false, message = "Không có người dùng nào được chọn." });
            }

            int successCount = 0;
            int failCount = 0;

            foreach (var id in ids)
            {
                try
                {
                    var user = db.Users.Find(id);
                    if (user != null)
                    {
                        // Check if user has orders
                        bool hasOrders = db.DonHangs.Any(d => d.UserID == user.UserID && d.TrangThai == TRANG_THAI_HOAN_THANH);
                        
                        // Check if user is Admin (prevent self-delete or admin delete via bulk)
                         bool isAdmin = user.Role != null && user.Role.RoleName == "Admin";

                        if (!hasOrders && !isAdmin)
                        {
                            db.Users.Remove(user);
                            successCount++;
                        }
                        else
                        {
                            failCount++;
                        }
                    }
                }
                catch (Exception)
                {
                    failCount++;
                }
            }

            if (successCount > 0)
            {
                db.SaveChanges();
            }

            string message = $"Đã xóa {successCount} người dùng.";
            if (failCount > 0)
            {
                message += $" (Có {failCount} người dùng không thể xóa do là Admin hoặc đã có đơn hàng)";
            }

            return Json(new { success = successCount > 0, message = message, failCount = failCount });
        }

        public ActionResult ExportToExcel(string search, string filter = "All", string role = "All")
        {
            var query = db.Users.AsQueryable();

            if (filter == "Active") query = query.Where(u => u.IsActive == true);
            if (filter == "Locked") query = query.Where(u => u.IsActive == false);

            if (role != "All")
            {
                if (role == "NewUser")
                {
                    var newUsersSince = DateTime.Today.AddDays(-7);
                    query = query.Where(u => u.NgayTao >= newUsersSince);
                }
                else
                {
                    query = query.Where(u => u.Role != null && u.Role.RoleName == role);
                }
            }

            if (!string.IsNullOrEmpty(search))
            {
                var searchLower = search.ToLower();
                query = query.Where(u => u.Username.ToLower().Contains(searchLower) ||
                                    (u.Email != null && u.Email.ToLower().Contains(searchLower)));
            }

            var listData = query.OrderByDescending(u => u.NgayTao).ToList();

            ExcelPackage.License.SetNonCommercialPersonal("Student");

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Danh sách người dùng");

                worksheet.Cells[1, 1].Value = "STT";
                worksheet.Cells[1, 2].Value = "Tên tài khoản";
                worksheet.Cells[1, 3].Value = "Email";
                worksheet.Cells[1, 4].Value = "Số điện thoại";
                worksheet.Cells[1, 5].Value = "Vai trò";
                worksheet.Cells[1, 6].Value = "Ngày tham gia";
                worksheet.Cells[1, 7].Value = "Trạng thái";

                using (var range = worksheet.Cells[1, 1, 1, 7])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGreen);
                    range.Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                }

                int row = 2;
                int stt = 1;
                foreach (var item in listData)
                {
                    worksheet.Cells[row, 1].Value = stt++;
                    worksheet.Cells[row, 2].Value = item.Username;
                    worksheet.Cells[row, 3].Value = item.Email;
                    worksheet.Cells[row, 4].Value = item.SDT ?? "---";
                    worksheet.Cells[row, 5].Value = item.Role != null ? item.Role.RoleName : "User";
                    worksheet.Cells[row, 6].Value = item.NgayTao.HasValue ? item.NgayTao.Value.ToString("dd/MM/yyyy") : "";
                    worksheet.Cells[row, 7].Value = item.IsActive == true ? "Hoạt động" : "Đã khóa";

                    if (item.IsActive != true)
                    {
                        worksheet.Cells[row, 7].Style.Font.Color.SetColor(System.Drawing.Color.Red);
                    }
                    row++;
                }

                worksheet.Cells.AutoFitColumns();

                var stream = new MemoryStream();
                package.SaveAs(stream);
                string fileName = "DanhSachNguoiDung_" + DateTime.Now.ToString("ddMMyyyy_HHmm") + ".xlsx";
                string contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

                stream.Position = 0;
                return File(stream, contentType, fileName);
            }
        }
        [HttpPost]
        public ActionResult CreateJson(string RoleName)
        {
            try
            {
                if (string.IsNullOrEmpty(RoleName))
                    return Json(new { success = false, message = "Tên vai trò không được để trống" });

                // Kiểm tra trùng tên
                var exist = db.Roles.FirstOrDefault(r => r.RoleName == RoleName);
                if (exist != null)
                    return Json(new { success = false, message = "Vai trò này đã tồn tại!" });

                // Thêm mới
                Role newRole = new Role();
                newRole.RoleName = RoleName;
                db.Roles.Add(newRole);
                db.SaveChanges();

                return Json(new { success = true, roleName = RoleName });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
        [HttpPost]
        public JsonResult DeleteRoleJson(int id)
        {
            try
            {
                var role = db.Roles.Find(id);
                if (role == null)
                    return Json(new { success = false, message = "Vai trò không tồn tại." });

                bool isInUse = db.Users.Any(u => u.RoleID == id);
                if (isInUse)
                {
                    return Json(new { success = false, message = "Đang có người dùng thuộc vai trò này. Vui lòng chuyển họ sang vai trò khác trước khi xóa!" });
                }

                // Kiểm tra chặn xóa Admin/User mặc định (tùy chọn)
                if (role.RoleName == "Admin" || role.RoleName == "User")
                {
                    return Json(new { success = false, message = "Không thể xóa vai trò mặc định của hệ thống." });
                }

                db.Roles.Remove(role);
                db.SaveChanges();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }
        private string HashPassword(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (var b in bytes) builder.Append(b.ToString("x2"));
                return builder.ToString();
            }
        }

        private void PopulateRoles(object selectedRole = null)
        {
            ViewBag.RoleID = new SelectList(db.Roles.OrderBy(r => r.RoleName), "RoleID", "RoleName", selectedRole);
        }
    }
}