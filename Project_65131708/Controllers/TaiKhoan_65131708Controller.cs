using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Script.Serialization;
using System.Web.Security;
using Project_65131708.Models;

namespace Project_65131708.Controllers
{
    public class TaiKhoan_65131708Controller : Controller
    {
        private QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();

        #region Helper: Mã hóa mật khẩu (SHA-256)
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                var sb = new StringBuilder();
                for (int i = 0; i < hashedBytes.Length; i++)
                {
                    sb.Append(hashedBytes[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }
        #endregion

        // =========================================================================
        // PHẦN 1: QUẢN LÝ TÀI KHOẢN (ĐĂNG KÝ, ĐĂNG NHẬP, PROFILE, ĐỔI MK)
        // =========================================================================

        // GET: (Đăng Ký)
        public ActionResult DangKy()
        {
            if (Session["UserRole"] != null)
            {
                return RedirectToAction("Index", "Home_65131708");
            }
            return View();
        }

        // POST: Xử lý Đăng Ký
        // GET: Partial View for Login Modal
        public ActionResult LoginPartial()
        {
            // If user is already logged in, maybe show profile or nothing?
            // But usually this is called when not logged in.
            return PartialView();
        }

        // GET: Partial View for Register Modal
        public ActionResult DangKyPartial()
        {
            return PartialView();
        }

        // Duplicate Login method removed. See unified method below.

        // POST: Xử lý Đăng Ký
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangKy(string Username, string Email, string Password, string ConfirmPassword, string SoDienThoai, string GioiTinh, string HoTen, bool isAjaxRequest = false)
        {
            // Clean inputs
            Username = Username?.Trim();
            Email = Email?.Trim();
            SoDienThoai = SoDienThoai?.Trim();
            HoTen = HoTen?.Trim();

            // Error Dictionary for AJAX
            var errors = new Dictionary<string, string>();

            // Helper to check ajax
            bool isAjax = isAjaxRequest || Request.IsAjaxRequest();

            // Kiểm tra điền thiếu thông tin
            if (string.IsNullOrEmpty(Username) || string.IsNullOrEmpty(Email) || string.IsNullOrEmpty(HoTen) ||
                string.IsNullOrEmpty(Password) || string.IsNullOrEmpty(SoDienThoai) || string.IsNullOrEmpty(GioiTinh))
            {
                if (isAjax)
                {
                    Response.StatusCode = 400;
                    return Json(new { message = "Vui lòng điền đầy đủ thông tin." }, JsonRequestBehavior.AllowGet);
                }
                ViewBag.ErrorMessage = "Vui lòng điền đầy đủ thông tin.";
                return View();
            }

            // Kiểm tra mật khẩu khớp
            if (Password != ConfirmPassword)
            {
                 if (isAjax) { errors.Add("ConfirmPassword", "Mật khẩu xác nhận không khớp."); }
                 else ViewBag.ErrorMessage = "Mật khẩu xác nhận không khớp.";
            }

            // --- VALIDATION NÂNG CAO (SERVER SIDE) ---
            bool hasError = errors.Count > 0;

            // Validate Username (Chỉ chữ, số, ., _, -)
            if (!System.Text.RegularExpressions.Regex.IsMatch(Username, @"^[a-zA-Z0-9._-]+$"))
            {
                 string msg = "Tên đăng nhập chứa ký tự không hợp lệ.";
                 ModelState.AddModelError("Username", msg);
                 if(!errors.ContainsKey("Username")) errors.Add("Username", msg);
                 hasError = true;
            }

            // Validate Email (Gmail hoặc Edu)
            if (!Email.EndsWith("@gmail.com") && !Email.EndsWith(".edu.vn"))
            {
                 string msg = "Vui lòng sử dụng Gmail hoặc Email giáo dục.";
                 ModelState.AddModelError("Email", msg);
                 if(!errors.ContainsKey("Email")) errors.Add("Email", msg);
                 hasError = true;
            }

            // Validate Phone (10 số, bắt đầu bằng 0)
            if (!System.Text.RegularExpressions.Regex.IsMatch(SoDienThoai, @"^0[0-9]{9}$"))
            {
                 string msg = "Số điện thoại không hợp lệ (10 số, bắt đầu là 0).";
                 ModelState.AddModelError("SoDienThoai", msg);
                 if(!errors.ContainsKey("SoDienThoai")) errors.Add("SoDienThoai", msg);
                 hasError = true;
            }
            
            // Validate HoTen (Chữ cái, Dấu câu tiếng Việt NFD/NFC, Khoảng trắng)
            if (!System.Text.RegularExpressions.Regex.IsMatch(HoTen, @"^[\p{L}\p{M}\s]+$"))
            {
                 string msg = "Họ tên không được chứa số hoặc ký tự đặc biệt.";
                 ModelState.AddModelError("HoTen", msg);
                 if(!errors.ContainsKey("HoTen")) errors.Add("HoTen", msg);
                 hasError = true;
            }

            // Kiểm tra trùng lặp DB
            if (db.Users.Any(u => u.Username == Username)) { 
                string msg = "Tên đăng nhập đã có người sử dụng.";
                ModelState.AddModelError("Username", msg);
                if(!errors.ContainsKey("Username")) errors.Add("Username", msg);
                hasError = true; 
            }
            if (db.Users.Any(u => u.Email == Email)) { 
                string msg = "Email này đã được đăng ký.";
                ModelState.AddModelError("Email", msg);
                if(!errors.ContainsKey("Email")) errors.Add("Email", msg);
                hasError = true; 
            }
            if (db.Users.Any(u => u.SDT == SoDienThoai)) { 
                string msg = "Số điện thoại này đã được sử dụng.";
                ModelState.AddModelError("SoDienThoai", msg);
                if(!errors.ContainsKey("SoDienThoai")) errors.Add("SoDienThoai", msg);
                hasError = true; 
            }

            if (hasError)
            {
                if (isAjax)
                {
                    Response.StatusCode = 400;
                    return Json(errors, JsonRequestBehavior.AllowGet);
                }
                ViewBag.ErrorMessage = "Thông tin không hợp lệ. Vui lòng kiểm tra lại.";
                return View();
            }

            // 5. Tạo User mới và Lưu
            var newUser = new User
            {
                Username = Username,
                Email = Email,
                HoTen = HoTen, // Trimmed
                Password = HashPassword(Password),
                SDT = SoDienThoai,
                GioiTinh = GioiTinh,
                RoleID = 3, // User
                IsActive = true,
                NgayTao = DateTime.Now,
                HinhAnh = "employee.png"
            };

            db.Users.Add(newUser);
            db.SaveChanges();

            // Tự động đăng nhập
            SetUserSession(newUser);
            
            if (isAjax)
            {
                return Json(new { success = true, redirectUrl = Url.Action("Index", "Home_65131708", new { area = "User_65131708" }) });
            }

            TempData["SuccessMessage"] = "Đăng ký thành công! Chào mừng bạn đến với Đông Dương Shop.";
            return RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
        }

        // --- AJAX CHECK DUPLICATE ACTIONS ---
        [HttpPost]
        public JsonResult CheckUsernameExists(string username)
        {
            try { return Json(new { exists = db.Users.Any(x => x.Username == username) }); }
            catch { return Json(new { exists = false }); }
        }

        [HttpPost]
        public JsonResult CheckEmailExists(string email)
        {
            try { return Json(new { exists = db.Users.Any(x => x.Email == email) }); }
            catch { return Json(new { exists = false }); }
        }

        [HttpPost]
        public JsonResult CheckCurrentPassword(string oldPassword)
        {
            if (Session["UserID"] == null) return Json(new { valid = false, message = "Session expired" });
            try 
            {
                long id = (long)Session["UserID"];
                var user = db.Users.Find(id);
                if (user == null) return Json(new { valid = false });

                // Compare hashed password with DB (Case Insensitive to match SQL behavior)
                var hash = HashPassword(oldPassword);
                
                // Use OrdinalIgnoreCase to handle potential case differences (SQL vs C#)
                bool isValid = string.Equals(user.Password, hash, StringComparison.OrdinalIgnoreCase);
                // Also try trimming DB password just in case of CHAR padding
                if (!isValid && user.Password != null) 
                {
                    isValid = string.Equals(user.Password.Trim(), hash, StringComparison.OrdinalIgnoreCase);
                }
                
                return Json(new { valid = isValid });
            }
            catch { return Json(new { valid = false }); }
        }

        // GET: Login
        public ActionResult Login()
        {
            if (Session["UserID"] != null)
            {
                string role = Session["UserRole"] as string;
                if (role == "Admin") return RedirectToAction("Index", "AdminHome_65131708", new { area = "Admin_65131708" });
                return RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
            }

            ViewBag.SuccessMessage = TempData["SuccessMessage"];
            ViewBag.ErrorMessage = TempData["ErrorMessage"];
            return View();
        }

        // POST: Login Thường
        // POST: Login (Unified for both Modal and Standalone Page)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string Username, string Password, string ten_dang_nhap, string mat_khau, string redirectUrl, bool rememberMe = false, bool isAjaxRequest = false)
        {
            // 1. Unify Inputs
            string actualUsername = !string.IsNullOrEmpty(Username) ? Username : ten_dang_nhap;
            string actualPassword = !string.IsNullOrEmpty(Password) ? Password : mat_khau;

             // Handle clean up
            actualUsername = actualUsername?.Trim();
            // actualPassword = actualPassword; // Don't trim password

            // Helper to check ajax - paraniod check
            bool isAjax = isAjaxRequest || Request["isAjaxRequest"] == "true" || Request.IsAjaxRequest();

            try
            {
                if (string.IsNullOrEmpty(actualUsername) || string.IsNullOrEmpty(actualPassword))
                {
                    string msg = "Vui lòng nhập tên đăng nhập và mật khẩu.";
                    if (isAjax) return Json(new { success = false, message = msg });
                    ViewBag.ErrorMessage = msg;
                    ViewBag.Username = actualUsername;
                    return View();
                }

                // 2. Authenticate
                // Hỗ trợ đăng nhập bằng cả Email và Username
                var pHash = HashPassword(actualPassword);
                var user = db.Users.Include("Role").FirstOrDefault(u => 
                    (u.Username == actualUsername || u.Email == actualUsername) && 
                    u.Password == pHash
                );

                if (user == null)
                {
                    // Check existence for better error message
                    bool exists = db.Users.Any(u => u.Username == actualUsername || u.Email == actualUsername);
                    string msg = exists ? "Mật khẩu không chính xác." : "Tài khoản không tồn tại.";
                    
                    if (isAjax) return Json(new { success = false, message = msg });
                    ViewBag.ErrorMessage = msg;
                    ViewBag.Username = actualUsername;
                    return View();
                }

                if (user.IsActive == false)
                {
                    string msg = "Tài khoản đã bị khóa.";
                    if (isAjax) return Json(new { success = false, message = msg });
                    ViewBag.ErrorMessage = msg;
                    return View();
                }

                // 3. Login Success
                SetUserSession(user, rememberMe);
                
                // 4. Redirect Logic
                if (string.IsNullOrEmpty(redirectUrl))
                {
                    string roleName = user.Role != null ? user.Role.RoleName : "User";

                    if (roleName == "Admin" || roleName == "Quản lý") 
                        redirectUrl = Url.Action("Index", "AdminHome_65131708", new { area = "Admin_65131708" });
                    else if (roleName == "Poster")
                        redirectUrl = Url.Action("Index", "HomePoster_65131708", new { area = "Poster_65131708" });
                    else
                        redirectUrl = Url.Action("Index", "Home_65131708", new { area = "User_65131708" });
                }
                
                if (isAjax) return Json(new { success = true, redirectUrl = redirectUrl, message = "Đăng nhập thành công!" });
                return Redirect(redirectUrl);
            }
            catch (Exception ex)
            {
                if (isAjax) return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
                ViewBag.ErrorMessage = "Lỗi hệ thống: " + ex.Message;
                return View();
            }
        }

        // POST: Login Google
        [HttpPost]
        public async Task<ActionResult> LoginGoogleJS(string idToken)
        {
            if (string.IsNullOrEmpty(idToken))
            {
                return Json(new { success = false, message = "Token Google rỗng." });
            }

            try
            {
                // Validate token (đơn giản qua Google API client library đã dùng trước đó)
                var payload = await Google.Apis.Auth.GoogleJsonWebSignature.ValidateAsync(idToken);
                string email = payload.Email;
                string name = payload.Name;

                var user = db.Users.FirstOrDefault(u => u.Email == email);

                if (user == null)
                {
                    // Tạo username từ email
                    string newUsername = email.Split('@')[0];
                    if (db.Users.Any(u => u.Username == newUsername))
                    {
                        newUsername += new Random().Next(100, 999).ToString();
                    }

                    user = new User
                    {
                        Username = newUsername,
                        Email = email,
                        HoTen = name,
                        Password = HashPassword(Guid.NewGuid().ToString().Substring(0,8)), // Random pass
                        RoleID = 3, // User
                        IsActive = true,
                        NgayTao = DateTime.Now,
                        HinhAnh = "employee.png"
                    };

                    db.Users.Add(user);
                    db.SaveChanges();
                }
                else
                {
                    if (user.IsActive == false) return Json(new { success = false, message = "Tài khoản bị khóa." });
                }

                SetUserSession(user);
                
                string redirectUrl = Url.Action("Index", "Home_65131708", new { area = "User_65131708" }); 
                if (user.Role != null)
                {
                    if (user.Role.RoleName == "Admin" || user.Role.RoleName == "Quản lý")
                        redirectUrl = Url.Action("Index", "AdminHome_65131708", new { area = "Admin_65131708" });
                    else if (user.Role.RoleName == "Poster")
                        redirectUrl = Url.Action("Index", "HomePoster_65131708", new { area = "Poster_65131708" });
                }

                return Json(new { success = true, redirectUrl = redirectUrl, message = "Đăng nhập Google thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi Google Login: " + ex.Message });
            }
        }

        private void SetUserSession(User user, bool isPersistent = false)
        {
            FormsAuthentication.SetAuthCookie(user.Username, isPersistent);
            Session["User"] = user;
            Session["UserID"] = user.UserID;
            Session["UserName"] = user.Username;
            Session["UserRole"] = user.Role != null ? user.Role.RoleName : "User";
            Session["UserEmail"] = user.Email;
            Session["HoTen"] = user.HoTen;
            Session["HinhAnh"] = user.HinhAnh;
        }

        //
        // GET: /TaiKhoan_65131708/LoginAdmin
        //
        public ActionResult LoginAdmin()
        {
            return View();
        }

        //
        // POST: /TaiKhoan_65131708/LoginAdmin
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LoginAdmin(string ten_dang_nhap, string mat_khau, bool rememberMe = false)
        {
            // Clean input
            ten_dang_nhap = ten_dang_nhap?.Trim();

            try
            {
                // 1. Validate input
                if (string.IsNullOrWhiteSpace(ten_dang_nhap) || string.IsNullOrWhiteSpace(mat_khau))
                {
                    ViewBag.ErrorMessage = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.";
                    ViewBag.Username = ten_dang_nhap;
                    return View();
                }

                // 2. Authenticate - tìm theo Username HOẶC Email
                var pHash = HashPassword(mat_khau);
                var user = db.Users.Include("Role").FirstOrDefault(u =>
                    (u.Username == ten_dang_nhap || u.Email == ten_dang_nhap) &&
                    u.Password == pHash
                );

                if (user == null)
                {
                    // Better error message
                    bool exists = db.Users.Any(u => u.Username == ten_dang_nhap || u.Email ==  ten_dang_nhap);
                    ViewBag.ErrorMessage = exists ? "Mật khẩu không chính xác." : "Tài khoản không tồn tại.";
                    ViewBag.Username = ten_dang_nhap;
                    return View();
                }

                // 3. Check if account is active
                if (user.IsActive == false)
                {
                    ViewBag.ErrorMessage = "Tài khoản đã bị khóa.";
                    return View();
                }

                // 4. Check if user has Admin/Poster permission
                string roleName = user.Role != null ? user.Role.RoleName : "User";
                
                if (roleName != "Admin" && roleName != "Quản lý" && roleName != "Poster")
                {
                    // Update: Allow login via Admin page but redirect to User Home
                    SetUserSession(user, rememberMe);
                    TempData["SuccessMessage"] = "Đăng nhập thành công! Đã chuyển về trang người dùng.";
                    return RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
                }

                // 5. Login Success - Set Session
                SetUserSession(user, rememberMe);

                // 6. Redirect based on role
                if (roleName == "Admin" || roleName == "Quản lý")
                {
                    return RedirectToAction("Index", "AdminHome_65131708", new { area = "Admin_65131708" });
                }
                else if (roleName == "Poster")
                {
                    return RedirectToAction("Index", "HomePoster_65131708", new { area = "Poster_65131708" });
                }

                // Fallback (should never reach here)
                ViewBag.ErrorMessage = $"Role '{roleName}' không được cấu hình đúng.";
                return View();
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Lỗi hệ thống: " + ex.Message;
                return View();
            }
        }

        public ActionResult Logout()
        {
            string role = Session["UserRole"] as string;
            Session.Clear();
            FormsAuthentication.SignOut();
            
            if (role == "Admin" || role == "Quản lý" || role == "Poster")
            {
                return RedirectToAction("LoginAdmin");
            }
            
            // User thường thì về trang chủ hoặc trang login thường
            return RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
        }

        // Check Session Status (for AJAX)
        public JsonResult CheckSession()
        {
            bool isAuthenticated = Session["UserID"] != null;
            return Json(new { isAuthenticated = isAuthenticated }, JsonRequestBehavior.AllowGet);
        }


        // =========================================================================
        // PHẦN 2: PROFILE & ĐỔI MK
        // =========================================================================

        public new ActionResult Profile()
        {
            if (Session["UserID"] == null) return RedirectToAction("Login");
            long id = (long)Session["UserID"];
            var user = db.Users.Find(id);
            if (user == null) return HttpNotFound();
            ViewBag.SuccessMessage = TempData["SuccessMessage_Profile"];
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]

        public new ActionResult Profile([Bind(Include = "UserID, Email, HoTen, DiaChi")] User userForm, HttpPostedFileBase HinhAnhUpload)
        {
            if (Session["UserID"] == null || (long)Session["UserID"] != userForm.UserID) return RedirectToAction("Login");
            var userToUpdate = db.Users.Find(userForm.UserID);
            if (userToUpdate == null) return HttpNotFound();

            userToUpdate.Email = userForm.Email;
            userToUpdate.HoTen = userForm.HoTen;
            userToUpdate.DiaChi = userForm.DiaChi;

            if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
            {
                if (!string.IsNullOrEmpty(userToUpdate.HinhAnh) && userToUpdate.HinhAnh != "employee.png")
                {
                    try { 
                        var oldP = Path.Combine(Server.MapPath("~/Images/Avatars/"), userToUpdate.HinhAnh);
                        if(System.IO.File.Exists(oldP)) System.IO.File.Delete(oldP); 
                    } catch { }
                }
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(HinhAnhUpload.FileName);
                HinhAnhUpload.SaveAs(Path.Combine(Server.MapPath("~/Images/Avatars/"), fileName));
                userToUpdate.HinhAnh = fileName;
            }

            db.SaveChanges();
            Session["UserAvatar"] = userToUpdate.HinhAnh;
            Session["HoTen"] = userToUpdate.HoTen;
            TempData["SuccessMessage_Profile"] = "Cập nhật thành công!";
            return RedirectToAction("Profile");
        }

        public ActionResult DoiMatKhau()
        {
            if (Session["UserID"] == null) return RedirectToAction("Login");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DoiMatKhau(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrEmpty(oldPassword) || string.IsNullOrEmpty(newPassword) || string.IsNullOrEmpty(confirmPassword))
            {
                ViewBag.ErrorMessage = "Vui lòng điền đầy đủ thông tin.";
                return View();
            }
            if (newPassword != confirmPassword)
            {
                ViewBag.ErrorMessage = "Mật khẩu xác nhận không khớp.";
                return View();
            }

            long id = (long)Session["UserID"];
            var user = db.Users.Find(id);
            if (user == null) return RedirectToAction("Login");

            if (user.Password != HashPassword(oldPassword))
            {
                ViewBag.ErrorMessage = "Mật khẩu cũ không chính xác.";
                return View();
            }

            user.Password = HashPassword(newPassword);
            db.SaveChanges();

            TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("Index", "Home_65131708");
        }

        // =========================================================================
        // PHẦN 3: QUẢN LÝ NGÂN HÀNG (Ví của tôi)
        // =========================================================================

        public ActionResult DanhSachTaiKhoanNganHang()
        {
            if (Session["UserID"] == null) return RedirectToAction("Login");
            long userId = (long)Session["UserID"];

            var list = db.UserBankAccounts
                         .Where(x => x.UserID == userId)
                         .OrderByDescending(x => x.IsDefault)
                         .ThenByDescending(x => x.CreatedDate)
                         .ToList();

            ViewBag.ListNganHang = db.DmNganHangs.OrderBy(x => x.BankName).ToList();
            ViewBag.ListChiNhanh = db.DmChiNhanhs.OrderBy(x => x.Branch).ToList();
            ViewBag.SuccessMessage = TempData["SuccessMessage"];

            return View(list);
        }

        [HttpPost]
        public JsonResult ThemNganHang(UserBankAccount model)
        {
            try
            {
                if (Session["UserID"] == null) return Json(new { success = false, message = "Vui lòng đăng nhập lại." });
                long userId = (long)Session["UserID"];

                model.UserID = userId;
                model.CreatedDate = DateTime.Now;
                
                if (string.IsNullOrEmpty(model.HoTenThat) && !string.IsNullOrEmpty(model.AccountName))
                    model.HoTenThat = model.AccountName;

                if (ModelState.IsValid)
                {
                    bool hasCard = db.UserBankAccounts.Any(x => x.UserID == userId);
                    if (!hasCard) model.IsDefault = true; // First card is default
                    else if (model.IsDefault)
                    {
                        var others = db.UserBankAccounts.Where(x => x.UserID == userId && x.IsDefault).ToList();
                        foreach(var item in others) item.IsDefault = false;
                    }

                    db.UserBankAccounts.Add(model);
                    db.SaveChanges();
                    TempData["SuccessMessage"] = "Thêm tài khoản thành công!";
                    return Json(new { success = true });
                }
                
                var errors = string.Join("\n", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return Json(new { success = false, message = "Dữ liệu không hợp lệ:\n" + errors });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        [HttpPost]
        public ActionResult DatLamMacDinh(int id, bool status)
        {
            if (Session["UserID"] == null) return Json(new { success = false, message = "Chưa đăng nhập" });
            long userId = (long)Session["UserID"];
            var bank = db.UserBankAccounts.FirstOrDefault(x => x.ID == id && x.UserID == userId);

            if (bank != null)
            {
                if (status)
                {
                    var others = db.UserBankAccounts.Where(x => x.UserID == userId && x.ID != id).ToList();
                    foreach (var item in others) item.IsDefault = false;
                    bank.IsDefault = true;
                    TempData["SuccessMessage"] = "Đã đặt làm mặc định.";
                }
                else
                {
                    bank.IsDefault = false;
                    TempData["SuccessMessage"] = "Đã hủy mặc định.";
                }
                db.SaveChanges();
            }
            return Json(new { success = true });
        }

        public ActionResult XoaNganHang(int id)
        {
            if (Session["UserID"] == null) return RedirectToAction("Login");
            long userId = (long)Session["UserID"];
            var bank = db.UserBankAccounts.FirstOrDefault(x => x.ID == id && x.UserID == userId);

            if (bank != null)
            {
                bool wasDefault = bank.IsDefault;
                db.UserBankAccounts.Remove(bank);
                db.SaveChanges();

                if (wasDefault)
                {
                    var newest = db.UserBankAccounts.Where(x => x.UserID == userId).OrderByDescending(x => x.CreatedDate).FirstOrDefault();
                    if (newest != null)
                    {
                        newest.IsDefault = true;
                        db.SaveChanges();
                    }
                }
                TempData["SuccessMessage"] = "Đã xóa tài khoản.";
            }
            return RedirectToAction("DanhSachTaiKhoanNganHang");
        }
        
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
