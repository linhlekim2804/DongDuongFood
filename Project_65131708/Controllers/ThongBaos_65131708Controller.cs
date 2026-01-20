using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;
using System.Net.Mail;
using System.Configuration;

namespace Project_65131708.Controllers
{
    public class ThongBaos_65131708Controller : Controller
    {
        private QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();

        // ===== HELPER LẤY USERID (Dùng long?) =====
        private long? CurrentUserID
        {
            get
            {
                if (Session["UserID"] == null)
                {
                    return null;
                }
                if (long.TryParse(Session["UserID"].ToString(), out long userId))
                {
                    return userId;
                }
                return null;
            }
        }

        // ===== HELPER LẤY VAI TRÒ =====
        private string CurrentUserRole
        {
            get
            {
                return Session["UserRole"] as string;
            }
        }
        // ======================================

        public ActionResult Index()
        {
            var userId = this.CurrentUserID;
            if (userId == null)
            {
                // Fix: Nếu mất Session nhưng còn Cookie (đã từng đăng nhập), kiểm tra Role để Redirect về đúng LoginAdmin
                if (User.Identity.IsAuthenticated)
                {
                    var username = User.Identity.Name;
                    var user = db.Users.Include(u => u.Role).FirstOrDefault(u => u.Username == username);
                    if (user != null && user.Role != null)
                    {
                        string role = user.Role.RoleName ?? "";
                        // Kiểm tra Admin hoặc Poster
                        if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase) || 
                            role.ToLower().Contains("poster") || 
                            role.Equals("Quản lý", StringComparison.OrdinalIgnoreCase))
                        {
                            return RedirectToAction("LoginAdmin", "TaiKhoan_65131708");
                        }
                    }
                }
                return RedirectToAction("Login", "TaiKhoan_65131708");
            }

            var userRole = this.CurrentUserRole;
            IQueryable<ThongBao> query = db.ThongBaos.Include(tb => tb.User);

            // SỬA: u.Role.RoleName thay vì u.Role
            if (userRole == "Admin")
            {
                // Admin xem TẤT CẢ thông báo GỬI CHO BẤT KỲ Admin nào
                var adminIds = db.Users.Where(u => u.Role.RoleName.Contains("Admin") || u.Role.RoleName.Contains("Quản")).Select(u => u.UserID).ToList();
                query = query.Where(tb => adminIds.Contains((long)tb.UserID));
            }
            else
            {
                // User/Poster xem thông báo của chính họ
                query = query.Where(tb => tb.UserID == userId.Value);
            }

            var thongBaoList = query.OrderByDescending(tb => tb.NgayTao).ToList();
            ViewBag.CountAll = thongBaoList.Count;
            ViewBag.CountUnread = thongBaoList.Count(tb => !tb.DaDoc);
            ViewBag.CountRead = thongBaoList.Count(tb => tb.DaDoc);

            return View(thongBaoList);
        }

        // ✅ ĐÃ CẬP NHẬT (Logic lấy thông báo cho Admin/Poster) ✅
        [HttpGet]
        public JsonResult LayDanhSachThongBao()
        {
            try
            {
                var userId = this.CurrentUserID;
                if (userId == null)
                {
                    return Json(new List<object>(), JsonRequestBehavior.AllowGet);
                }

                var userRole = this.CurrentUserRole;

                IQueryable<ThongBao> query;

                // 1. Xây dựng truy vấn dựa trên vai trò
                // SỬA: u.Role.RoleName thay vì u.Role
                if (userRole == "Admin")
                {
                    // Admin: Lấy TẤT CẢ thông báo gửi cho BẤT KỲ Admin nào
                    var adminIds = db.Users.Where(u => u.Role.RoleName.Contains("Admin") || u.Role.RoleName.Contains("Quản")).Select(u => u.UserID).ToList();
                    query = db.ThongBaos.Where(tb => adminIds.Contains((long)tb.UserID));
                }
                else
                {
                    // User/Poster: Chỉ lấy thông báo của chính mình
                    query = db.ThongBaos.Where(tb => tb.UserID == userId.Value);
                }

                // 2. LẤY DỮ LIỆU THÔ 
                var dbThongBaoList = query
                    .OrderByDescending(tb => tb.NgayTao)
                    .Take(20)
                    .Select(tb => new
                    {
                        tb.ThongBaoID,
                        tb.TieuDe,
                        tb.NoiDung,
                        tb.LoaiThongBao,
                        tb.DaDoc,
                        tb.NgayTao,
                        tb.LienKet
                    })
                    .ToList();

                // 3. BIẾN ĐỔI DỮ LIỆU 
                var formattedList = dbThongBaoList
                    .Select(tb => new
                    {
                        tb.ThongBaoID,
                        tb.TieuDe,
                        tb.NoiDung,
                        tb.LoaiThongBao,
                        tb.DaDoc,
                        NgayTao = tb.NgayTao.HasValue
                                         ? tb.NgayTao.Value.ToString("dd/MM/yyyy HH:mm")
                                         : string.Empty,
                        Icon = GetIconByType(tb.LoaiThongBao),
                        tb.LienKet
                    })
                    .ToList();

                return Json(formattedList, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // ✅ ĐÃ CẬP NHẬT (Logic đếm cho Admin/Poster) ✅
        [HttpGet]
        public JsonResult LaySoLuongChuaDoc()
        {
            try
            {
                var userId = this.CurrentUserID;
                if (userId == null)
                {
                    return Json(new { count = 0 }, JsonRequestBehavior.AllowGet);
                }

                var userRole = this.CurrentUserRole;
                int soLuongChuaDoc = 0;

                // SỬA: u.Role.RoleName thay vì u.Role
                if (userRole == "Admin")
                {
                    // Admin: Đếm TẤT CẢ thông báo chưa đọc của BẤT KỲ Admin nào
                    var adminIds = db.Users.Where(u => u.Role.RoleName.Contains("Admin") || u.Role.RoleName.Contains("Quản")).Select(u => u.UserID).ToList();
                    soLuongChuaDoc = db.ThongBaos
                        .Count(tb => adminIds.Contains((long)tb.UserID) && tb.DaDoc == false);
                }
                else
                {
                    // User/Poster: Đếm thông báo chưa đọc của chính mình
                    soLuongChuaDoc = db.ThongBaos
                        .Count(tb => tb.UserID == userId.Value && tb.DaDoc == false);
                }

                return Json(new { count = soLuongChuaDoc }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { count = 0, error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        #region === DanhDauDaDoc ===
        [HttpPost]
        public JsonResult DanhDauDaDoc(long maThongBao)
        {
            try
            {
                var thongBao = db.ThongBaos.Find(maThongBao);
                if (thongBao != null)
                {
                    var userId = this.CurrentUserID;
                    var userRole = this.CurrentUserRole;

                    if (userId == null)
                    {
                        return Json(new { success = false, message = "Chưa đăng nhập" });
                    }

                    bool laChuNhan = (thongBao.UserID == userId.Value);
                    bool laAdminXemThongBaoCuaAdmin = false;

                    // SỬA: u.Role.RoleName thay vì u.Role
                    if (userRole == "Admin")
                    {
                        var adminIds = db.Users.Where(u => u.Role.RoleName.Contains("Admin") || u.Role.RoleName.Contains("Quản")).Select(u => u.UserID).ToList();
                        if (adminIds.Contains((long)thongBao.UserID))
                        {
                            laAdminXemThongBaoCuaAdmin = true;
                        }
                    }

                    if (!laChuNhan && !laAdminXemThongBaoCuaAdmin)
                    {
                        return Json(new { success = false, message = "Không có quyền" });
                    }

                    thongBao.DaDoc = true;
                    db.SaveChanges();
                    return Json(new { success = true });
                }
                return Json(new { success = false, message = "Không tìm thấy thông báo" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        #endregion

        #region === DanhDauTatCaDaDoc ===
        [HttpPost]
        public JsonResult DanhDauTatCaDaDoc()
        {
            try
            {
                var userId = this.CurrentUserID;
                if (userId == null)
                {
                    return Json(new { success = false, message = "Chưa đăng nhập" });
                }
                IQueryable<ThongBao> query;

                // SỬA: u.Role.RoleName thay vì u.Role
                if (this.CurrentUserRole == "Admin")
                {
                    var adminIds = db.Users.Where(u => u.Role.RoleName.Contains("Admin") || u.Role.RoleName.Contains("Quản")).Select(u => u.UserID).ToList();
                    query = db.ThongBaos.Where(tb => adminIds.Contains((long)tb.UserID) && tb.DaDoc == false);
                }
                else
                {
                    query = db.ThongBaos.Where(tb => tb.UserID == userId.Value && tb.DaDoc == false);
                }

                var thongBaos = query.ToList();

                foreach (var tb in thongBaos)
                {
                    tb.DaDoc = true;
                }

                db.SaveChanges();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        #endregion

        private string GetIconByType(string loaiThongBao)
        {
            switch (loaiThongBao)
            {
                case "DonHang": return "<i class='bi bi-box-seam-fill text-primary'></i>";
                case "GiaoHang": return "<i class='bi bi-truck text-info'></i>";
                case "ThanhToan": return "<i class='bi bi-cash-coin text-warning'></i>";
                case "HuyDon": return "<i class='bi bi-x-circle-fill text-danger'></i>";
                case "KhuyenMai": return "<i class='bi bi-gift-fill text-danger'></i>";
                case "HeThong": return "<i class='bi bi-megaphone-fill text-secondary'></i>";
                case "UuDai": return "<i class='bi bi-lightning-charge-fill text-warning'></i>";
                case "DuyetBai": return "<i class='bi bi-check-circle-fill text-success'></i>";
                case "TuChoi": return "<i class='bi bi-x-octagon-fill text-danger'></i>";
                default: return "<i class='bi bi-bell-fill text-primary'></i>";
            }
        }

        #region === Các hàm Static và Xóa ===

        public static void TaoThongBao(QLKDNLTPDD_65131708Entities db, long maNguoiNhan, string tieuDe, string noiDung, string loaiThongBao, string LienKet = null)
        {
            try
            {
                var userExists = db.Users.Any(u => u.UserID == maNguoiNhan);
                if (!userExists)
                {
                    System.Diagnostics.Debug.WriteLine($"Lỗi tạo thông báo: UserID {maNguoiNhan} không tồn tại.");
                    return;
                }
                var thongBao = new ThongBao
                {
                    UserID = maNguoiNhan,
                    TieuDe = tieuDe,
                    NoiDung = noiDung,
                    LoaiThongBao = loaiThongBao,
                    DaDoc = false,
                    NgayTao = DateTime.Now,
                    LienKet = LienKet
                };
                db.ThongBaos.Add(thongBao);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi khi TẠO thông báo: {ex.Message}");
            }
        }

        public static void GuiThongBaoChoAdmin(QLKDNLTPDD_65131708Entities db, string tieuDe, string noiDung, string loaiThongBao, string linkUrl = null)
        {
            try
            {
                // SỬA: u.Role.RoleName thay vì u.Role
                var adminIds = db.Users
                    .Where(u => u.Role.RoleName.Contains("Admin") || u.Role.RoleName.Contains("Quản"))
                    .Select(u => u.UserID)
                    .ToList();

                foreach (var adminId in adminIds)
                {
                    TaoThongBao(db, adminId, tieuDe, noiDung, loaiThongBao, linkUrl);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi khi GỬI thông báo cho admin: {ex.Message}");
            }
        }

        [HttpPost]
        public JsonResult XoaThongBao(long maThongBao)
        {
            try
            {
                var userId = this.CurrentUserID;
                if (userId == null)
                {
                    return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn." });
                }

                var userRole = this.CurrentUserRole;
                var notification = db.ThongBaos.Find(maThongBao);

                if (notification == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy thông báo." });
                }

                bool laChuNhan = (notification.UserID == userId.Value);
                bool laAdminXoaThongBaoCuaAdmin = false;

                // SỬA: u.Role.RoleName thay vì u.Role
                if (userRole == "Admin")
                {
                    var adminIds = db.Users.Where(u => u.Role.RoleName.Contains("Admin") || u.Role.RoleName.Contains("Quản")).Select(u => u.UserID).ToList();
                    if (adminIds.Contains((long)notification.UserID))
                    {
                        laAdminXoaThongBaoCuaAdmin = true;
                    }
                }

                if (!laChuNhan && !laAdminXoaThongBaoCuaAdmin)
                {
                    return Json(new { success = false, message = "Bạn không có quyền xóa." });
                }

                db.ThongBaos.Remove(notification);
                db.SaveChanges();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
                return Json(new { success = false, message = "Đã xảy ra lỗi máy chủ." });
            }
        }

        [HttpPost]
        public JsonResult XoaTatCaLichSu()
        {
            try
            {
                var userId = this.CurrentUserID;
                if (userId == null)
                {
                    return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại." });
                }

                IQueryable<ThongBao> notifications;

                // SỬA: u.Role.RoleName thay vì u.Role
                if (this.CurrentUserRole == "Admin")
                {
                    var adminIds = db.Users.Where(u => u.Role.RoleName.Contains("Admin") || u.Role.RoleName.Contains("Quản")).Select(u => u.UserID).ToList();
                    notifications = db.ThongBaos.Where(tb => adminIds.Contains((long)tb.UserID));
                }
                else
                {
                    notifications = db.ThongBaos.Where(tb => tb.UserID == userId.Value);
                }

                if (notifications.Any())
                {
                    db.ThongBaos.RemoveRange(notifications);
                    db.SaveChanges();
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
                return Json(new { success = false, message = "Đã xảy ra lỗi máy chủ. Không thể xóa." });
            }
        }
        #endregion

        // === ĐĂNG KÝ NHẬN TIN TỪ FOOTER ===
        [HttpPost]
        public JsonResult DangKyNhanTin(string email)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                {
                    return Json(new { success = false, message = "Vui lòng nhập email!" });
                }

                // Validate email format
                if (!System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                {
                    return Json(new { success = false, message = "Email không hợp lệ!" });
                }

                // Tạo thông báo cho Admin
                string tieuDe = "📨 Đăng Ký Nhận Tin Mới";
                string noiDung = $"Có khách hàng đăng ký nhận tin với email: {email}";
                
                GuiThongBaoChoAdmin(db, tieuDe, noiDung, "HeThong");
                db.SaveChanges();

                // === TỰ ĐỘNG GỬI EMAIL CHÀO MỪNG ===
                try
                {
                    // Get SMTP config
                    string smtpHost = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";
                    int smtpPort = int.Parse(ConfigurationManager.AppSettings["SmtpPort"] ?? "587");
                    string smtpEmail = ConfigurationManager.AppSettings["SmtpEmail"] ?? "";
                    string smtpPassword = ConfigurationManager.AppSettings["SmtpPassword"] ?? "";
                    bool enableSSL = bool.Parse(ConfigurationManager.AppSettings["SmtpEnableSSL"] ?? "true");

                    string emailSubject = "Chào mừng bạn đến với Đông Dương Shop! 🌱";
                    string emailBody = $@"
                        <html>
                        <body style='font-family: Arial, sans-serif; line-height: 1.8; color: #333; background-color: #f9f9f9; padding: 20px;'>
                            <div style='max-width: 600px; margin: 0 auto; background: white; padding: 30px; border-radius: 15px; box-shadow: 0 4px 6px rgba(0,0,0,0.1);'>
                                <div style='text-align: center; margin-bottom: 30px;'>
                                    <h1 style='color: #4CAF50; margin: 0; font-size: 28px;'>🌱 Đông Dương Shop</h1>
                                    <p style='color: #777; margin-top: 10px; font-style: italic;'>Nơi khởi nguồn của những bữa ăn hạnh phúc</p>
                                </div>
                                
                                <hr style='border: none; border-top: 2px solid #4CAF50; margin: 20px 0;' />
                                
                                <h2 style='color: #333; font-size: 22px;'>Xin chào! 👋</h2>
                                
                                <p style='font-size: 16px; margin: 15px 0;'>
                                        Cảm ơn bạn đã đăng ký nhận tin từ <strong>Đông Dương Shop</strong>! 
                                        Chúng tôi rất vui được đồng hành cùng bạn trong hành trình khám phá những công thức nấu ăn tuyệt vời và những nguyên liệu tươi ngon nhất.
                                </p>

                                <div style='background: #f0fdf4; padding: 20px; border-radius: 10px; margin: 25px 0; border-left: 4px solid #4CAF50;'>
                                    <p style='margin: 0 0 10px 0; font-weight: bold; font-size: 18px; color: #2E7D32;'>
                                        Chúng tôi cam kết mang đến cho bạn:
                                    </p>
                                    <ul style='margin: 10px 0; padding-left: 20px;'>
                                        <li style='margin: 8px 0;'>🥗 Nguyên liệu tươi ngon, nguồn gốc rõ ràng</li>
                                        <li style='margin: 8px 0;'>📖 Công thức nấu ăn chi tiết, dễ làm</li>
                                        <li style='margin: 8px 0;'>🚚 Giao hàng nhanh chóng tại Đà Lạt & lân cận</li>
                                        <li style='margin: 8px 0;'>💬 Hỗ trợ tư vấn nhiệt tình 24/7</li>
                                    </ul>
                                </div>

                                <div style='background: #fff3cd; padding: 20px; border-radius: 10px; margin: 25px 0; border-left: 4px solid #ffc107;'>
                                    <h3 style='margin-top: 0; color: #856404; font-size: 18px;'>📞 Bạn cần tư vấn?</h3>
                                    <p style='margin: 10px 0; font-size: 15px;'>
                                        Đội ngũ của chúng tôi luôn sẵn sàng hỗ trợ bạn! Nếu bạn có bất kỳ câu hỏi nào về:
                                    </p>
                                    <ul style='margin: 10px 0; padding-left: 20px;'>
                                        <li style='margin: 5px 0;'>Cách chọn nguyên liệu phù hợp</li>
                                        <li style='margin: 5px 0;'>Công thức nấu ăn cho gia đình</li>
                                        <li style='margin: 5px 0;'>Đặt hàng và giao nhận</li>
                                    </ul>
                                    <p style='margin: 15px 0 0 0; font-size: 15px;'>
                                        📧 <strong>Email:</strong> linh.lk.65cntt@ntu.edu.vn<br/>
                                        ☎️ <strong>Hotline:</strong> +012 345 67890<br/>
                                        📍 <strong>Địa chỉ:</strong> Đồi Chè, Đà Lạt, Lâm Đồng
                                    </p>
                                </div>

                                <div style='text-align: center; margin: 30px 0;'>
                                    <a href='https://localhost:44304' style='background: linear-gradient(135deg, #4CAF50, #388E3C); color: white; padding: 15px 40px; text-decoration: none; border-radius: 50px; display: inline-block; font-weight: bold; font-size: 16px; box-shadow: 0 4px 15px rgba(76,175,80,0.3);'>
                                        👉 Khám phá cửa hàng ngay
                                    </a>
                                </div>

                                <hr style='border: none; border-top: 1px solid #eee; margin: 30px 0;' />
                                
                                <p style='text-align: center; color: #777; font-size: 13px; margin: 20px 0 0 0;'>
                                    © 2026 Đông Dương Shop - Thiết kế bởi Lê Kim Linh_65131708<br/>
                                    <span style='font-size: 11px; color: #999;'>Bạn nhận email này vì đã đăng ký nhận tin từ website của chúng tôi</span>
                                </p>
                            </div>
                        </body>
                        </html>
                    ";

                    using (var smtpClient = new SmtpClient(smtpHost, smtpPort))
                    {
                        smtpClient.EnableSsl = enableSSL;
                        smtpClient.Credentials = new System.Net.NetworkCredential(smtpEmail, smtpPassword);

                        var mailMessage = new MailMessage
                        {
                            From = new MailAddress(smtpEmail, "Đông Dương Shop"),
                            Subject = emailSubject,
                            Body = emailBody,
                            IsBodyHtml = true
                        };

                        mailMessage.To.Add(email);
                        smtpClient.Send(mailMessage);
                    }
                }
                catch (Exception emailEx)
                {
                    System.Diagnostics.Debug.WriteLine($"Lỗi gửi email tự động: {emailEx.Message}");
                    // Không return error - vẫn thành công đã email không gửi được
                }

                return Json(new { success = true, message = "Cảm ơn bạn đã đăng ký! Chúng tôi đã gửi email chào mừng đến bạn." });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi đăng ký email: {ex.Message}");
                return Json(new { success = false, message = "Có lỗi xảy ra. Vui lòng thử lại sau!" });
            }
        }

        // === GỬI EMAIL PHẢN HỒI CHO NGƯỜI ĐĂNG KÝ NEWSLETTER ===
        [HttpPost]
        public JsonResult GuiEmailPhanHoi(string toEmail, string subject, string message)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(toEmail) || string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(message))
                {
                    return Json(new { success = false, message = "Vui lòng điền đầy đủ thông tin!" });
                }

                // Get SMTP config and send email
                string smtpHost = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";
                int smtpPort = int.Parse(ConfigurationManager.AppSettings["SmtpPort"] ?? "587");
                string smtpEmail = ConfigurationManager.AppSettings["SmtpEmail"] ?? "";
                string smtpPassword = ConfigurationManager.AppSettings["SmtpPassword"] ?? "";
                bool enableSSL = bool.Parse(ConfigurationManager.AppSettings["SmtpEnableSSL"] ?? "true");
                
                // Tạo HTML email đẹp
                string emailBody = $@"
                    <html>
                    <body style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                        <div style='max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #ddd; border-radius: 10px;'>
                            <h2 style='color: #4CAF50; text-align: center;'>Đông Dương Shop</h2>
                            <hr style='border: 1px solid #4CAF50;' />
                            <div style='margin: 20px 0;'>
                                {message.Replace("\n", "<br/>")}
                            </div>
                            <hr style='border: 1px solid #eee; margin-top: 30px;' />
                            <p style='text-align: center; color: #777; font-size: 12px;'>
                                © 2024 Đông Dương Shop - Nơi khởi nguồn của những bữa ăn hạnh phúc
                            </p>
                        </div>
                    </body>
                    </html>
                ";

                // Send email using SmtpClient
                bool result = false;
                try
                {
                    using (var smtpClient = new SmtpClient(smtpHost, smtpPort))
                    {
                        smtpClient.EnableSsl = enableSSL;
                        smtpClient.Credentials = new System.Net.NetworkCredential(smtpEmail, smtpPassword);

                        var mailMessage = new MailMessage
                        {
                            From = new MailAddress(smtpEmail, "Đông Dương Shop"),
                            Subject = subject,
                            Body = emailBody,
                            IsBodyHtml = true
                        };

                        mailMessage.To.Add(toEmail);
                        smtpClient.Send(mailMessage);
                        result = true;
                    }
                }
                catch
                {
                    result = false;
                }

                if (result)
                {
                    return Json(new { success = true, message = "Email đã được gửi thành công!" });
                }
                else
                {
                    return Json(new { success = false, message = "Không thể gửi email. Vui lòng kiểm tra cấu hình SMTP!" });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Lỗi gửi email: {ex.Message}");
                return Json(new { success = false, message = $"Lỗi: {ex.Message}" });
            }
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
