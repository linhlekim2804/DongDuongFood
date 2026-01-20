using Project_65131708.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Mvc;

namespace QLKDNLTPDD_65131708.Controllers
{
    public class KhachHang_65131708Controller : Controller
    {
        private QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();
        private const string AvatarFolder = "~/Images/Avatars/";
        private const string DefaultAvatar = "employee.png";

        // ===========================================================
        // HELPER FUNCTION: HASH MẬT KHẨU
        // ===========================================================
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

        // ===========================================================
        // HELPER FUNCTIONS: ROLE DETECTION
        // ===========================================================
        private bool IsAdminRoleName(string roleName)
        {
            string cleanRole = (roleName ?? "").Trim().ToLower();
            return cleanRole.Contains("admin") || cleanRole.Contains("quản lý") || cleanRole.Contains("quan ly") || cleanRole.Contains("quản trị");
        }

        private bool IsPosterRoleName(string roleName)
        {
            string cleanRole = (roleName ?? "").Trim().ToLower();
            return cleanRole.Contains("poster") || cleanRole.Contains("đăng") || cleanRole.Contains("người đăng");
        }

        // ===========================================================
        // 🔒 QUÊN MẬT KHẨU & ĐẶT LẠI MẬT KHẨU  
        // ===========================================================

        public ActionResult QuenMatKhau()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult QuenMatKhau(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Vui lòng nhập email!";
                return View();
            }

            var user = db.Users.FirstOrDefault(u => u.Email.Trim().ToLower() == email.Trim().ToLower());

            if (user == null)
            {
                ViewBag.Error = "Tài khoản không tồn tại!";
                return View();
            }

            try
            {
                // 1. Tạo Token duy nhất
                string token = Guid.NewGuid().ToString();

                // 2. Lưu vào bảng PasswordResetTokens
                var reset = new PasswordResetToken
                {
                    UserID = user.UserID,
                    Token = token,
                    CreatedAt = DateTime.Now, // Sử dụng thời gian hệ thống
                    Expiration = DateTime.Now.AddHours(1),
                    IsUsed = false
                };

                db.PasswordResetTokens.Add(reset);
                db.SaveChanges();

                // 3. Cấu hình gửi mail
                string resetLink = Url.Action("DatLaiMatKhau", "KhachHang_65131708", new { token = token }, Request.Url.Scheme);

                // Thông tin tài khoản gửi (Nên để trong Web.config nếu làm thực tế)
                string fromEmail = "linh.lk.65cntt@ntu.edu.vn";
                string passwordApp = "trsm cenk uzvn mdld"; // Mật khẩu ứng dụng Gmail

                MailMessage mail = new MailMessage();
                mail.From = new MailAddress(fromEmail, "DongDuongShop Support");
                mail.To.Add(user.Email); // Gửi đến đúng email của người dùng tìm thấy
                mail.Subject = "🔐 Khôi phục mật khẩu - 🍲 DongDuongShop";
                mail.IsBodyHtml = true;
                mail.Body = $@"
                    <div style='font-family:Segoe UI,Arial,sans-serif; background:#f4f4f4; padding:20px;'>
                        <div style='max-width:600px; margin:auto; background:white; border-radius:10px; border: 1px solid #ddd; overflow:hidden;'>
                            <div style='background:#ff7043; color:white; padding:20px; text-align:center; font-size:22px;'>
                                🍲 DongDuongShop
                            </div>
                            <div style='padding:30px; color:#333;'>
                                <p>Xin chào <strong>{user.Username}</strong>,</p>
                                <p>Chúng tôi nhận được yêu cầu đặt lại mật khẩu cho tài khoản của bạn. Vui lòng nhấn vào nút bên dưới để tiếp tục:</p>
                                <div style='text-align:center; margin:30px 0;'>
                                    <a href='{resetLink}' style='background:#ff7043; color:white; text-decoration:none; padding:15px 30px; border-radius:5px; font-weight:bold; display:inline-block;'>
                                        ĐẶT LẠI MẬT KHẨU
                                    </a>
                                </div>
                                <p style='font-size:13px; color:#777;'>Liên kết này có giá trị trong 60 phút. Nếu bạn không yêu cầu thay đổi này, hãy bỏ qua email này.</p>
                            </div>
                        </div>
                    </div>";

                using (SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587))
                {
                    smtp.Credentials = new NetworkCredential(fromEmail, passwordApp);
                    smtp.EnableSsl = true;
                    smtp.Send(mail);
                }

                ViewBag.Success = "✅ Một liên kết khôi phục đã được gửi đến: " + user.Email;
            }
            catch (Exception ex)
            {
                ViewBag.Error = "❌ Không thể gửi email. Lỗi: " + ex.Message;
            }

            return View();
        }

        public ActionResult DatLaiMatKhau(string token)
        {
            if (string.IsNullOrEmpty(token)) return HttpNotFound("Token không hợp lệ");

            // Kiểm tra token còn hạn và chưa dùng
            var resetToken = db.PasswordResetTokens.FirstOrDefault(t => t.Token == token && !t.IsUsed && t.Expiration > DateTime.Now);

            if (resetToken == null)
                return Content("Liên kết không hợp lệ, đã được sử dụng hoặc đã hết hạn.");

            ViewBag.Token = token;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatLaiMatKhau(string token, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 8)
            {
                ViewBag.Error = "Mật khẩu mới phải có ít nhất 8 ký tự.";
                ViewBag.Token = token;
                return View();
            }

            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "Xác nhận mật khẩu không khớp.";
                ViewBag.Token = token;
                return View();
            }

            var resetToken = db.PasswordResetTokens.FirstOrDefault(t => t.Token == token && !t.IsUsed && t.Expiration > DateTime.Now);
            if (resetToken == null) return Content("Hết hạn hoặc không hợp lệ.");

            // Include Role để check redirect
            var user = db.Users.Include(u => u.Role).FirstOrDefault(u => u.UserID == resetToken.UserID);
            if (user != null)
            {
                user.Password = HashPassword(newPassword);
                resetToken.IsUsed = true; // Vô hiệu hóa token sau khi dùng
                db.SaveChanges();

                // Check role bằng helper methods để đảm bảo đúng
                string roleName = user.Role?.RoleName;
                bool isAdmin = IsAdminRoleName(roleName);
                bool isPoster = IsPosterRoleName(roleName);
                bool isAdminOrPoster = isAdmin || isPoster;

                TempData["SuccessMessage"] = "Đổi mật khẩu thành công! Vui lòng đăng nhập lại.";
                
                if (isAdminOrPoster)
                {
                    return RedirectToAction("LoginAdmin", "TaiKhoan_65131708", new { area = "" });
                }
                return RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
            }

            return Content("Lỗi không xác định.");
        }

        // ===========================================================
        // 📞 LIÊN HỆ
        // ===========================================================

        public ActionResult LienHe()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LienHe(ContactViewModel_65131708 model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    using (MailMessage mail = new MailMessage())
                    {
                        mail.From = new MailAddress("linh.lk.65cntt@ntu.edu.vn");
                        mail.To.Add("linh.lk.65cntt@ntu.edu.vn");
                        mail.ReplyToList.Add(new MailAddress(model.YourEmail, model.YourName));
                        mail.Subject = "[Liên Hệ Web] - " + model.Subject;
                        mail.IsBodyHtml = true;
                        mail.Body = $"<p><strong>Từ:</strong> {model.YourName} ({model.YourEmail})</p><p><strong>Nội dung:</strong> {model.Message}</p>";

                        using (SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587))
                        {
                            smtp.Credentials = new NetworkCredential("linh.lk.65cntt@ntu.edu.vn", "trsm cenk uzvn mdld");
                            smtp.EnableSsl = true;
                            smtp.Send(mail);
                        }
                    }

                    var admins = db.Users.Where(u => u.Role.RoleName == "Admin").ToList();
                    foreach (var admin in admins)
                    {
                        var tb = new ThongBao
                        {
                            UserID = admin.UserID,
                            TieuDe = $"📩 Liên hệ mới từ: {model.YourName}",
                            NoiDung = model.Message,
                            LienKet = $"/QuanLyNguoiDung_65131708/ReplyPage?email={model.YourEmail}&content={HttpUtility.UrlEncode(model.Message)}",
                            LoaiThongBao = "LienHe",
                            DaDoc = false,
                            NgayTao = DateTime.Now
                        };
                        db.ThongBaos.Add(tb);
                    }
                    db.SaveChanges();

                    ViewBag.Success = "✅ Đã gửi tin nhắn thành công!";
                    ModelState.Clear();
                    return View(new ContactViewModel_65131708());
                }
                catch (Exception ex)
                {
                    ViewBag.Error = "❌ Lỗi: " + ex.Message;
                }
            }
            return View(model);
        }

        // ===========================================================
        // 📝 ĐĂNG KÝ
        // ===========================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangKy(string Username, string Email, string Password, string SoDienThoai, string GioiTinh)
        {
            if (db.Users.Any(u => u.Username == Username || u.Email == Email))
            {
                ViewBag.Error = "Tên đăng nhập hoặc Email đã tồn tại!";
                return View();
            }

            var newUser = new Project_65131708.Models.User
            {
                Username = Username,
                Email = Email,
                Password = HashPassword(Password),
                SDT = SoDienThoai,
                GioiTinh = GioiTinh,
                RoleID = 3,
                NgayTao = DateTime.Now,
                HinhAnh = DefaultAvatar,
                IsActive = true
            };

            db.Users.Add(newUser);
            db.SaveChanges();
            return RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
        }
    }
}
