using Project_65131708.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace Project_65131708.Areas.User_65131708.Controllers
{
    public class DonHang_65131708Controller : Controller
    {
        private QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();

        #region === CONSTANTS & HELPER ===
        private const string TT_CHO_XAC_NHAN = "Chờ xác nhận";
        private const string TT_DANG_CHUAN_BI = "Đang chuẩn bị";
        private const string TT_VAN_CHUYEN = "Vận chuyển";
        private const string TT_CHO_GIAO_HANG = "Chờ giao hàng";
        private const string TT_DANG_GIAO_HANG = "Đang giao hàng";
        private const string TT_HOAN_THANH = "Hoàn thành";
        private const string TT_DON_HUY = "Đơn hủy";
        private const string TT_DA_HUY = "Đã hủy";
        private const string TT_DA_HUY_ADMIN = "Đã hủy bởi Admin";
        private const string TT_TRA_HANG = "Trả hàng/Hoàn tiền";
        private const string TT_CHO_THANH_TOAN = "Chờ thanh toán";
        private const string TT_DA_THANH_TOAN = "Đã thanh toán";
        private const string TT_CHO_HOAN_TIEN = "Chờ hoàn tiền";  // New: Order cancelled, waiting for refund
        private const string TT_DA_HOAN_TIEN = "Đã hoàn tiền thành công";  // New: Refund completed

        private long? GetCurrentUserId()
        {
            if (Session["UserID"] != null && long.TryParse(Session["UserID"].ToString(), out long userId)) return userId;
            return null;
        }

        private string GetMaDonHang(long id) => $"HD{id.ToString("D5")}";

        // --- Helper G?i Email (Ch?y ng?m) ---
        private void SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            Task.Run(() =>
            {
                try
                {
                    MailMessage mail = new MailMessage();
                    mail.From = new MailAddress("linh.lk.65cntt@ntu.edu.vn", "Ðông Dương Food Support");
                    mail.To.Add(toEmail);
                    mail.Subject = subject;
                    mail.Body = htmlBody;
                    mail.IsBodyHtml = true;

                    SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587);
                    smtp.EnableSsl = true;
                    smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                    smtp.UseDefaultCredentials = false;
                    smtp.Credentials = new NetworkCredential("linh.lk.65cntt@ntu.edu.vn", "trsm cenk uzvn mdld");
                    smtp.Send(mail);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Email Error: " + ex.Message);
                }
            });
        }

        private string GetRefundEmailTemplate(string maDon, string khachHang, string emailKhach, string tinhHuong, string lyDo, string moTa, string linkAdmin)
        {
            return $@"
            <div style='font-family: Arial, sans-serif; background-color: #121212; color: #e0e0e0; padding: 20px;'>
                <div style='max-width: 600px; margin: 0 auto; background-color: #1e1e1e; border-radius: 8px; overflow: hidden; border: 1px solid #333;'>
                    <div style='padding: 20px; border-bottom: 1px solid #333;'>
                        <h2 style='color: #ff6b6b; margin: 0;'>?? Có yêu cầu Hoàn tiền / Trả hàng mới</h2>
                    </div>
                    <div style='padding: 20px;'>
                        <p style='margin: 10px 0;'><strong>Mã đơn hàng:</strong> <span style='background-color: #333; padding: 2px 6px; border-radius: 4px;'>{maDon}</span></p>
                        <p style='margin: 10px 0;'><strong>Khách hàng:</strong> {khachHang}</p>
                        <p style='margin: 10px 0;'><strong>Email liên hệ:</strong> <a href='mailto:{emailKhach}' style='color: #4dabf7;'>{emailKhach}</a></p>
                        <hr style='border: 0; border-top: 1px solid #333; margin: 20px 0;'/>
                        <p style='margin: 10px 0;'><strong>Tình huống gặp phải:</strong></p>
                        <p style='color: #ffd43b;'>{tinhHuong}</p>
                        <p style='margin: 10px 0;'><strong>Lý do chi tiết:</strong> {lyDo}</p>
                        <p style='margin: 10px 0;'><strong>Mô tả thêm:</strong></p>
                        <blockquote style='background-color: #252525; padding: 15px; border-left: 4px solid #ff6b6b; margin: 0; color: #bbb;'>
                            {moTa}
                        </blockquote>
                        <br/>
                        <div style='text-align: center; margin-top: 20px;'>
                            <a href='{linkAdmin}' style='background-color: #ff6b6b; color: white; padding: 12px 24px; text-decoration: none; border-radius: 5px; font-weight: bold;'>Xử lý yêu cầu này</a>
                        </div>
                    </div>
                </div>
            </div>";
        }

        private string GetPaymentSuccessEmail(string maDon, string customerName, bool isAdmin = false)
        {
            string title = isAdmin ? "?? Có giao dịch chuyển khoản mới" : "? Xác nhận thanh toán thành công";
            string message = isAdmin ? $"Khách hàng <strong>{customerName}</strong> vừa xác nhận đã chuyển khoản cho đơn hàng <strong>{maDon}</strong>. Vui lòng kiểm tra tài khoản ngân hàng."
                                     : $"C?m on <strong>{customerName}</strong>! Chúng tôi dã nhận được thông tin chuyển khoản cho đơn hàng <strong>{maDon}</strong>. Đơn hàng sẽ sớm được xử lý.";

            return $@"
            <div style='font-family: Arial, sans-serif; background-color: #f4f4f4; padding: 20px;'>
                <div style='max-width: 600px; margin: 0 auto; background-color: #fff; padding: 20px; border-radius: 8px; border-top: 5px solid #28a745;'>
                    <h2 style='color: #28a745; margin-top: 0;'>{title}</h2>
                    <p style='font-size: 16px; color: #333;'>{message}</p>
                    <hr style='border: 0; border-top: 1px solid #eee; margin: 20px 0;'/>
                    <p style='color: #666; font-size: 14px;'>Trân tr?ng,<br/>Ðội ngũ Ðông Dương Food</p>
                </div>
            </div>";
        }

        private decimal TinhPhiShip(decimal tongTienHang, string diaChi)
        {
            if (tongTienHang >= 300000) return 0;
            if (!string.IsNullOrEmpty(diaChi))
            {
                string s = diaChi.ToLower();
                if (s.Contains("đồi chè") || s.Contains("cầu đất")) return 0;
                if (s.Contains("lâm đồng") || s.Contains("đà lạt") || s.Contains("đức trọng") || s.Contains("lạc dương") || s.Contains("bảo lộc") || s.Contains("di linh") || s.Contains("đơn dương") || s.Contains("lâm hà"))
                {
                    if (s.Contains("phường 1") || s.Contains("phường 2") || s.Contains("hòa bình")) return 15000;
                    return 25000;
                }
            }
            return 30000;
        }
        private decimal GetCurrentFlashSalePrice(NguyenLieu nguyenLieu) { if (nguyenLieu == null) return 0; decimal giaGoc = nguyenLieu.Gia ?? 0; var now = DateTime.Now; var flashSale = db.KhuyenMais.AsNoTracking().Where(km => km.NguyenLieuID == nguyenLieu.NguyenLieuID).Where(km => km.NgayBatDau <= now && km.NgayKetThuc >= now).OrderByDescending(km => km.NgayBatDau).FirstOrDefault(); if (flashSale != null && flashSale.GiaSauGiam.HasValue && flashSale.GiaSauGiam.Value < giaGoc) return flashSale.GiaSauGiam.Value; return giaGoc; }
        private decimal GetItemDetailsForOrder(long nguyenLieuID, long? phanLoaiID) { var nl = db.NguyenLieux.Find(nguyenLieuID); if (nl == null) return 0; if (phanLoaiID.HasValue) { var pl = db.PhanLoais.Find(phanLoaiID.Value); if (pl != null) return pl.Gia; } return GetCurrentFlashSalePrice(nl); }
        private void LoadViewBags(DonHang donHang = null) { var phuongThucTTList = new List<SelectListItem> { new SelectListItem { Text = "Thanh toán khi nhận hàng (COD)", Value = "COD" }, new SelectListItem { Text = "Chuy?n kho?n ngân hàng", Value = "BankTransfer" }, new SelectListItem { Text = "Thanh toán qua ví điện tử", Value = "EWallet" } }; ViewBag.PhuongThucTT = new SelectList(phuongThucTTList, "Value", "Text", donHang?.PhuongThucTT); var nguyenLieuData = db.NguyenLieux.Where(nl => nl.IsDeleted == false).Select(nl => new { nl.NguyenLieuID, nl.TenNguyenLieu, Gia = nl.Gia ?? 0m, PhanLoais = nl.PhanLoais.Select(pl => new { pl.PhanLoaiID, pl.TenPhanLoai, Gia = pl.Gia }).ToList() }).ToList(); ViewBag.NguyenLieuList = nguyenLieuData; }
        #endregion

        public ActionResult Index(string filter = "Tất cả", string searchString = "")
        {
            long? currentUserId = GetCurrentUserId();
            if (currentUserId == null) { TempData["ErrorMessage"] = "Vui lòng đăng nhập."; return RedirectToAction("Index", "Home_65131708"); }

            // 1. Get ALL orders for user first (In-Memory processing for correct Accent searching)
            var query = db.DonHangs
                .Include(d => d.User)
                .Include(d => d.DonHang_ChiTiet.Select(ct => ct.NguyenLieu)) // Eager Load to prevent N+1
                .Where(d => d.UserID == currentUserId.Value && (d.DaXoaNguoiDung == false || d.DaXoaNguoiDung == null))
                .OrderByDescending(d => d.NgayDatHang);

            // Execute Query immediately to work with objects in memory
            var donHangs = query.ToList();

            // 2. Filter in Memory (C# String Comparison is safer than SQL LIKE for accents)
            if (!string.IsNullOrEmpty(searchString))
            {
                string searchKey = searchString.Trim();
                // Use IndexOf for Case-Insensitive but Accent-Sensitive match
                donHangs = donHangs.Where(d => 
                    d.DonHangID.ToString().IndexOf(searchKey, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    d.DonHang_ChiTiet.Any(ct => ct.NguyenLieu != null && 
                                              ct.NguyenLieu.TenNguyenLieu.IndexOf(searchKey, StringComparison.OrdinalIgnoreCase) >= 0)
                ).ToList();
            }

            // 3. Filter by Status
            switch (filter)
            {
                case TT_CHO_XAC_NHAN: donHangs = donHangs.Where(d => d.TrangThai == TT_CHO_XAC_NHAN).ToList(); break;
                case TT_CHO_THANH_TOAN: donHangs = donHangs.Where(d => d.TrangThai == TT_CHO_THANH_TOAN).ToList(); break;
                case TT_VAN_CHUYEN: donHangs = donHangs.Where(d => d.TrangThai == TT_VAN_CHUYEN || d.TrangThai == TT_DANG_GIAO_HANG).ToList(); break;
                case TT_HOAN_THANH: donHangs = donHangs.Where(d => d.TrangThai == TT_HOAN_THANH).ToList(); break;
                case TT_DON_HUY: donHangs = donHangs.Where(d => d.TrangThai == TT_DON_HUY || d.TrangThai == TT_DA_HUY || d.TrangThai == TT_DA_HUY_ADMIN).ToList(); break;
                case TT_TRA_HANG: donHangs = donHangs.Where(d => (d.TrangThai ?? "").Contains("Hoàn") || d.TrangThai == TT_TRA_HANG).ToList(); break;
            }

            ViewBag.CurrentFilter = filter;
            ViewBag.CurrentSearch = searchString;
            return View("~/Areas/User_65131708/Views/DonHang_65131708/Index.cshtml", donHangs);
        }

        public ActionResult Details(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            DonHang donHang = db.DonHangs.Include(d => d.DonHang_ChiTiet.Select(c => c.NguyenLieu)).FirstOrDefault(d => d.DonHangID == id);
            if (donHang == null) return HttpNotFound();
            long? currentUserId = GetCurrentUserId();
            if (currentUserId == null || donHang.UserID != currentUserId.Value) { TempData["ErrorMessage"] = "Bạn không có quyền xem đơn hàng này."; return RedirectToAction("Index"); }
            return View("~/Areas/User_65131708/Views/DonHang_65131708/Details.cshtml", donHang);
        }

        // CH? S?A QUAN TR?NG: u.Role.RoleName thay vì u.Role
        [HttpGet]
        public ActionResult LayDanhSachNganHangJson()
        {
            var adminUser = db.Users.FirstOrDefault(u => u.Role.RoleName == "Admin");
            if (adminUser == null) return Json(new List<object>(), JsonRequestBehavior.AllowGet);
            var banks = db.UserBankAccounts.Where(x => x.UserID == adminUser.UserID).Select(t => new { TenNganHang = t.BankName, SoTaiKhoan = t.AccountNumber }).ToList();
            return Json(banks, JsonRequestBehavior.AllowGet);
        }

        public ActionResult Create() { LoadViewBags(); var viewModel = new DonHangViewModel_65131708 { DonHangMaster = new DonHang { NgayDatHang = DateTime.Now, TrangThai = TT_CHO_XAC_NHAN, TongTien = 0, UserID = GetCurrentUserId() ?? db.Users.FirstOrDefault()?.UserID ?? 1, PhuongThucTT = "COD", PhiShip = 0 }, ChiTietItems = new List<DonHang_ChiTiet>() }; return View(viewModel); }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(DonHangViewModel_65131708 viewModel)
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("vi-VN");
            Thread.CurrentThread.CurrentUICulture = new CultureInfo("vi-VN");
            if (viewModel.ChiTietItems != null) viewModel.ChiTietItems = viewModel.ChiTietItems.Where(ct => ct.NguyenLieuID > 0 && ct.SoLuong > 0).ToList();
            if (viewModel.ChiTietItems == null || viewModel.ChiTietItems.Count == 0) ModelState.AddModelError("", "Ðơn hàng phải có ít nhất một nguyên liệu.");
            if (!ModelState.IsValid && ModelState.ContainsKey("DonHangMaster.NgayDatHang"))
            {
                ModelState["DonHangMaster.NgayDatHang"]?.Errors.Clear();
                if (DateTime.TryParseExact(Request.Form["DonHangMaster.NgayDatHang"], "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate)) viewModel.DonHangMaster.NgayDatHang = parsedDate;
                else ModelState.AddModelError("DonHangMaster.NgayDatHang", "Ðịnh dạng ngày không hợp lệ.");
            }
            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        var donHang = viewModel.DonHangMaster;
                        if (donHang.NgayDatHang == null) donHang.NgayDatHang = DateTime.Now;
                        donHang.UserID = GetCurrentUserId() ?? donHang.UserID;
                        string pttt = donHang.PhuongThucTT != null ? donHang.PhuongThucTT.ToLower() : "";
                        if (pttt.Contains("bank") || pttt.Contains("chuyển khoản") || pttt.Contains("ck") || pttt.Contains("transfer")) { donHang.TrangThai = TT_CHO_THANH_TOAN; }
                        else { donHang.TrangThai = TT_CHO_XAC_NHAN; }
                        db.DonHangs.Add(donHang);
                        db.SaveChanges();
                        decimal tongTienHang = 0;
                        var nlIds = viewModel.ChiTietItems.Select(c => c.NguyenLieuID).ToList();
                        var plIds = viewModel.ChiTietItems.Where(c => c.PhanLoaiID.HasValue).Select(c => c.PhanLoaiID.Value).ToList();
                        var nguyenLieuMap = db.NguyenLieux.Where(nl => nlIds.Contains(nl.NguyenLieuID)).ToDictionary(nl => nl.NguyenLieuID);
                        var phanLoaiMap = db.PhanLoais.Where(pl => plIds.Contains(pl.PhanLoaiID)).ToDictionary(pl => pl.PhanLoaiID);
                        foreach (var chiTiet in viewModel.ChiTietItems)
                        {
                            if (!nguyenLieuMap.TryGetValue(chiTiet.NguyenLieuID, out NguyenLieu nguyenLieu)) throw new Exception($"Không tìm thấy Nguyên liệu ID: {chiTiet.NguyenLieuID}.");
                            decimal tonKhoHienTai = nguyenLieu.SoLuong ?? 0m;
                            if (chiTiet.PhanLoaiID.HasValue && phanLoaiMap.TryGetValue(chiTiet.PhanLoaiID.Value, out PhanLoai plCheck)) { tonKhoHienTai = plCheck.SoLuongTon; }
                            if (tonKhoHienTai < chiTiet.SoLuong) throw new Exception($"Nguyên liệu '{nguyenLieu.TenNguyenLieu}' không đơn hàng.");
                            decimal giaBan = GetItemDetailsForOrder(chiTiet.NguyenLieuID, chiTiet.PhanLoaiID);
                            chiTiet.DonHangID = donHang.DonHangID;
                            chiTiet.GiaBanLucDatHang = giaBan;
                            chiTiet.DaDanhGia = false;
                            tongTienHang += chiTiet.SoLuong * chiTiet.GiaBanLucDatHang;
                            if (chiTiet.PhanLoaiID.HasValue && phanLoaiMap.TryGetValue(chiTiet.PhanLoaiID.Value, out PhanLoai phanLoai)) { phanLoai.SoLuongTon -= (int)chiTiet.SoLuong; db.Entry(phanLoai).State = EntityState.Modified; }
                            else { nguyenLieu.SoLuong = (nguyenLieu.SoLuong ?? 0) - (int)chiTiet.SoLuong; db.Entry(nguyenLieu).State = EntityState.Modified; }
                            nguyenLieu.LuotMua = (nguyenLieu.LuotMua ?? 0) + 1;
                            if (db.Entry(nguyenLieu).State == EntityState.Unchanged) db.Entry(nguyenLieu).State = EntityState.Modified;
                            db.DonHang_ChiTiet.Add(chiTiet);
                        }
                        decimal phiShipTinhToan = TinhPhiShip(tongTienHang, donHang.DiaChiGiao);
                        donHang.PhiShip = phiShipTinhToan;
                        donHang.TongTien = tongTienHang + phiShipTinhToan;
                        db.Entry(donHang).State = EntityState.Modified;
                        db.SaveChanges();
                        transaction.Commit();
                        TempData["SuccessMessage"] = $"Ðơn hàng {GetMaDonHang(donHang.DonHangID)} tạo thành công.";
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex) { transaction.Rollback(); ModelState.AddModelError("", "Lỗi khi tạo đơn hàng: " + ex.Message); }
                }
            }
            LoadViewBags(viewModel.DonHangMaster);
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HuyDonHang(long id, string lyDo)
        {
            long? currentUserId = GetCurrentUserId();
            if (currentUserId == null) return Json(new { success = false, message = "Vui lòng đăng nhập." });
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    DonHang donHang = db.DonHangs.Find(id);
                    if (donHang == null || donHang.UserID != currentUserId.Value) return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
                    
                    string trangThai = donHang.TrangThai != null ? donHang.TrangThai.Trim() : "";
                    string phuongThucTT = donHang.PhuongThucTT != null ? donHang.PhuongThucTT.Trim() : "";

                    if (trangThai == TT_DA_THANH_TOAN && phuongThucTT == "Ngân hàng")
                    {
                        donHang.TrangThai = TT_CHO_HOAN_TIEN;
                        db.Entry(donHang).State = EntityState.Modified;

                        var chiTietItems = db.DonHang_ChiTiet.Where(ct => ct.DonHangID == id).ToList();
                        foreach (var item in chiTietItems)
                        {
                            var nl = db.NguyenLieux.Find(item.NguyenLieuID);
                            if (nl != null) 
                            { 
                                nl.LuotMua = Math.Max(0, (nl.LuotMua ?? 0) - 1); 
                                db.Entry(nl).State = EntityState.Modified; 
                            }
                        }
                        
                        string userLink = Url.Action("Details", "DonHang_65131708", new { id = id }, Request.Url.Scheme);
                        TaoThongBao(db, donHang.UserID, "?? Yêu cầu hoàn tiền dang xử lý", 
                            $"Bạn đã hủy đơn {GetMaDonHang(id)} (đã thanh toán). Yêu cầu hoàn tiền đang được xử lý.", 
                            "YeuCauHoanTien", userLink);
                        
                        string adminLink = Url.Action("Edit", "QuanLyDonHang_65131708", new { id = id }, Request.Url.Scheme);
                        string noiDungAdmin = $"?? QUAN TRỌNG: Khách {Session["UserName"]} hủy đơn ÐÃ THANH TOÁN {GetMaDonHang(id)}. Lý do: {lyDo}. Còn hoàn tiền cho khách.";
                        GuiThongBaoChoAdmin(db, "?? Yêu cầu hoàn tiền", noiDungAdmin, "YeuCauHoanTien", adminLink);
                        
                        db.SaveChanges();
                        transaction.Commit();
                        return Json(new { success = true, message = "Ðã hủy đơn thành công. Yêu cầu hoàn tiền đang được xử lý." });
                    }
                    else if (trangThai == TT_CHO_XAC_NHAN || trangThai == TT_CHO_THANH_TOAN)
                    {
                        donHang.TrangThai = TT_DON_HUY;
                        db.Entry(donHang).State = EntityState.Modified;
                        
                        // HOÀN KHO vì don chua x? lý
                        var chiTietItems = db.DonHang_ChiTiet.Where(ct => ct.DonHangID == id).ToList();
                        foreach (var item in chiTietItems)
                        {
                            if (item.PhanLoaiID.HasValue) 
                            { 
                                var pl = db.PhanLoais.Find(item.PhanLoaiID.Value); 
                                if (pl != null) 
                                { 
                                    pl.SoLuongTon += (int)item.SoLuong; 
                                    db.Entry(pl).State = EntityState.Modified; 
                                } 
                            }
                            else 
                            { 
                                var nguyenLieu = db.NguyenLieux.Find(item.NguyenLieuID); 
                                if (nguyenLieu != null) 
                                { 
                                    nguyenLieu.SoLuong = (nguyenLieu.SoLuong ?? 0) + (int)item.SoLuong; 
                                    db.Entry(nguyenLieu).State = EntityState.Modified; 
                                } 
                            }
                            
                            var nl = db.NguyenLieux.Find(item.NguyenLieuID);
                            if (nl != null) 
                            { 
                                nl.LuotMua = Math.Max(0, (nl.LuotMua ?? 0) - 1); 
                                db.Entry(nl).State = EntityState.Modified; 
                            }
                        }
                        
                        string userLink = Url.Action("Details", "DonHang_65131708", new { id = id }, Request.Url.Scheme);
                        TaoThongBao(db, donHang.UserID, "Hủy đơn thành công", $"Bạn đã hủy đơn{GetMaDonHang(id)}.", "HuyDon", userLink);
                        
                        string adminLink = Url.Action("Edit", "QuanLyDonHang_65131708", new { id = id }, Request.Url.Scheme);
                        string noiDungAdmin = $"Khách {Session["UserName"]} hủy đơn {GetMaDonHang(id)}. Lý do: {lyDo}";
                        GuiThongBaoChoAdmin(db, "Khách hủy đơn", noiDungAdmin, "HuyDon", adminLink);
                        
                        db.SaveChanges();
                        transaction.Commit();
                        return Json(new { success = true, message = "Ðã hủy đơn hàng thành công." });
                    }
                    else 
                    { 
                        return Json(new { success = false, message = "Ðon hàng đã được xử lý, không thể hủy." }); 
                    }
                }
                catch (Exception ex) 
                { 
                    transaction.Rollback(); 
                    return Json(new { success = false, message = "Lỗi: " + ex.Message }); 
                }
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatDiaChi(long DonHangID, string TenNguoiNhan, string SoDienThoai, string DiaChiGiao)
        {
            long? currentUserId = GetCurrentUserId();
            var donHang = db.DonHangs.Find(DonHangID);
            if (donHang == null || (currentUserId == null || donHang.UserID != currentUserId.Value)) return HttpNotFound();
            string trangThai = donHang.TrangThai != null ? donHang.TrangThai.Trim() : "";
            if (trangThai == TT_CHO_XAC_NHAN || trangThai == TT_CHO_THANH_TOAN)
            {
                donHang.TenNguoiNhan = TenNguoiNhan; donHang.SoDienThoai = SoDienThoai; donHang.DiaChiGiao = DiaChiGiao;
                decimal tongTienHang = db.DonHang_ChiTiet.Where(ct => ct.DonHangID == DonHangID).Sum(ct => ct.SoLuong * ct.GiaBanLucDatHang);
                decimal newPhiShip = TinhPhiShip(tongTienHang, DiaChiGiao);
                donHang.PhiShip = newPhiShip; donHang.TongTien = tongTienHang + newPhiShip;
                db.Entry(donHang).State = EntityState.Modified; db.SaveChanges();
                TempData["SuccessMessage"] = $"Cập nhật thành công! Phí ship mới: {newPhiShip:N0}d";
            }
            else { TempData["ErrorMessage"] = "Không thể cập nhật lúc này."; }
            return RedirectToAction("Details", new { id = DonHangID });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XoaLichSuDonHang(long id) { var donHang = db.DonHangs.Find(id); long? currentUserId = GetCurrentUserId(); if (donHang != null && donHang.UserID == currentUserId.Value) { donHang.DaXoaNguoiDung = true; db.SaveChanges(); } return RedirectToAction("Index"); }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult YeuCauHoanTien(long id, string lyDo, string moTa, string email, string tinhHuong)
        {
            long? currentUserId = GetCurrentUserId();
            if (currentUserId == null) return Json(new { success = false, message = "Vui lòng đăng nhập." });
            try
            {
                var donHang = db.DonHangs.Find(id);
                if (donHang == null || donHang.UserID != currentUserId.Value) return Json(new { success = false, message = "Không tìm thấy đơn." });
                if (donHang.TrangThai != TT_HOAN_THANH) return Json(new { success = false, message = "Chưa được hoàn tiền khi đơn đã hoàn thành." });
                donHang.TrangThai = TT_TRA_HANG;
                string ghiChuHoanTien = $"[YÊU CầU HOÀN TIỀN] Tình huống: {tinhHuong} | Lý do: {lyDo} | Mô tả: {moTa} | Email: {email}";
                donHang.GhiChu = string.IsNullOrEmpty(donHang.GhiChu) ? ghiChuHoanTien : donHang.GhiChu + " | " + ghiChuHoanTien;
                db.Entry(donHang).State = EntityState.Modified;
                string linkAdmin = Url.Action("Edit", "QuanLyDonHang_65131708", new { id = id }, Request.Url.Scheme);
                string linkUser = Url.Action("Details", "DonHang_65131708", new { id = id }, Request.Url.Scheme);
                GuiThongBaoChoAdmin(db, "?? Yêu cầu Hoàn tiền", $"Ðon {GetMaDonHang(id)}: Khách yêu cầu hoàn tiền.", "HoanTien", linkAdmin);
                TaoThongBao(db, donHang.UserID, "?? Ðã gửi yêu cầu hoàn tiền", $"Yêu cầu cho đơn {GetMaDonHang(id)} đang được xem xét.", "HoanTien", linkUser);
                db.SaveChanges();
                string emailBody = GetRefundEmailTemplate(GetMaDonHang(id), Session["UserName"].ToString() + " (ID: " + donHang.UserID + ")", email, tinhHuong, lyDo, moTa, linkAdmin);
                SendEmailAsync("linh.lk.65cntt@ntu.edu.vn", $"[Yêu Cầu Hoàn Tiền] - {GetMaDonHang(id)}", emailBody);
                return Json(new { success = true, message = "Ðã gửi yêu cầu và Email thông báo thành công!" });
            }
            catch (Exception ex) { return Json(new { success = false, message = "Lỗi server: " + ex.Message }); }
        }

        [HttpPost]
        public ActionResult XacNhanThanhToan(long id, string bankInfo)
        {
            long? currentUserId = GetCurrentUserId();
            if (currentUserId == null) return Json(new { success = false, message = "Vui lòng đăng nhập" });
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var donHang = db.DonHangs.Find(id);
                    if (donHang == null || donHang.UserID != currentUserId.Value) return Json(new { success = false, message = "Đơn hàng không tồn tại." });
                    string tt = donHang.TrangThai != null ? donHang.TrangThai.Trim() : "";
                    if (tt != TT_CHO_THANH_TOAN && tt != TT_CHO_XAC_NHAN) return Json(new { success = false, message = "Trạng thái không hợp lệ." });
                    donHang.TrangThai = TT_DA_THANH_TOAN;
                    string info = string.IsNullOrEmpty(bankInfo) ? "Không rõ TK" : bankInfo;
                    string notePayment = $" | Khách đã xác nhận chuyển khoản TK ({info})";
                    donHang.GhiChu = string.IsNullOrEmpty(donHang.GhiChu) ? notePayment : donHang.GhiChu + notePayment;
                    db.Entry(donHang).State = EntityState.Modified;
                    string linkAdmin = Url.Action("Edit", "QuanLyDonHang_65131708", new { id = id }, Request.Url.Scheme);
                    GuiThongBaoChoAdmin(db, "Khách đã thanh toán", $"Ðơn {GetMaDonHang(id)}: {info}", "ThanhToan", linkAdmin);
                    string linkUser = Url.Action("Details", "DonHang_65131708", new { id = id }, Request.Url.Scheme);
                    TaoThongBao(db, donHang.UserID, "? Thanh toán thành công", $"Hệ thống đã ghi nhận thanh toán cho đơn {GetMaDonHang(id)}.", "ThanhToan", linkUser);
                    db.SaveChanges(); transaction.Commit();
                    string adminEmail = "linh.lk.65cntt@ntu.edu.vn";
                    string userEmail = db.Users.Find(donHang.UserID)?.Email;
                    SendEmailAsync(adminEmail, $"[Thanh Toán Mới] - {GetMaDonHang(id)}", GetPaymentSuccessEmail(GetMaDonHang(id), Session["UserName"].ToString(), true));
                    if (!string.IsNullOrEmpty(userEmail)) SendEmailAsync(userEmail, $"Xác nhận thanh toán đơn hàng {GetMaDonHang(id)}", GetPaymentSuccessEmail(GetMaDonHang(id), Session["UserName"].ToString(), false));
                    return Json(new { success = true });
                }
                catch (Exception ex) { transaction.Rollback(); return Json(new { success = false, message = "Lỗi: " + ex.Message }); }
            }
        }

        private void TaoThongBao(QLKDNLTPDD_65131708Entities dbContext, long maNguoiNhan, string tieuDe, string noiDung, string loaiThongBao, string LienKet = null)
        {
            var thongBao = new ThongBao { UserID = maNguoiNhan, TieuDe = tieuDe, NoiDung = noiDung, LoaiThongBao = loaiThongBao, LienKet = LienKet, DaDoc = false, NgayTao = DateTime.Now };
            dbContext.ThongBaos.Add(thongBao);
        }

        private void GuiThongBaoChoAdmin(QLKDNLTPDD_65131708Entities dbContext, string tieuDe, string noiDung, string loaiThongBao, string linkUrl = null)
        {
            var admins = dbContext.Users.Where(u => u.Role.RoleName == "Admin").Select(u => u.UserID).ToList();
            foreach (var id in admins) { TaoThongBao(dbContext, id, tieuDe, noiDung, loaiThongBao, linkUrl); }
        }

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }
    }
}
