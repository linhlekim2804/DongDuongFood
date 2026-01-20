using Project_65131708.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading;
using ClosedXML.Excel;
using System.Web.Mvc;
using Project_65131708.Controllers;

namespace Project_65131708.Areas.Admin_65131708.Controllers
{
    public class QuanLyDonHang_65131708Controller : Controller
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

        #region === Hằng số và Helper ===
        private const string TRANG_THAI_CHO_XAC_NHAN = "Chờ xác nhận";
        private const string TRANG_THAI_DANG_CHUAN_BI = "Đang chuẩn bị hàng";
        private const string TRANG_THAI_VAN_CHUYEN = "Vận chuyển";
        private const string TRANG_THAI_CHO_GIAO_HANG = "Chờ giao hàng";
        private const string TRANG_THAI_DANG_GIAO_HANG = "Đang giao hàng";
        private const string TRANG_THAI_HOAN_THANH = "Hoàn thành";

        // Trạng thái hủy
        private const string TRANG_THAI_CHO_XAC_NHAN_HUY = "Chờ xác nhận hủy";
        private const string TRANG_THAI_DON_HUY = "Đơn hủy";
        private const string TRANG_THAI_DA_HUY_ADMIN = "Đã hủy bởi Admin";

        // Trạng thái hoàn tiền/trả hàng
        private const string TRANG_THAI_TRA_HANG = "Trả hàng/Hoàn tiền";
        private const string TRANG_THAI_CHO_XAC_NHAN_HOAN_HANG = "Chờ xác nhận hoàn hàng";
        private const string TRANG_THAI_DANG_HOAN_HANG = "Đang hoàn hàng";
        private const string TRANG_THAI_HOAN_HANG_THANH_CONG = "Hoàn hàng thành công";
        private const string TRANG_THAI_DANG_HOAN_TIEN = "Đang hoàn tiền";
        private const string TRANG_THAI_DA_HOAN_TIEN_THANH_CONG = "Đã hoàn tiền thành công";

        // Trạng thái thanh toán
        private const string TRANG_THAI_CHO_THANH_TOAN = "Chờ thanh toán";
        private const string TRANG_THAI_DA_THANH_TOAN = "Đã thanh toán";
        
        // Trạng thái hoàn tiền cho đơn đã thanh toán (NEW)
        private const string TRANG_THAI_CHO_HOAN_TIEN = "Chờ hoàn tiền"; // User cancelled paid order, waiting for admin refund

        private long? GetCurrentUserId()
        {
            if (Session["UserID"] != null && long.TryParse(Session["UserID"].ToString(), out long userId))
            {
                return userId;
            }
            return null;
        }

        private string GetCurrentUserRole()
        {
            return Session["UserRole"] as string;
        }

        private string GetMaDonHang(long id)
        {
            return $"HD{id.ToString("D5")}";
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

        private decimal GetCurrentFlashSalePrice(NguyenLieu nguyenLieu)
        {
            if (nguyenLieu == null) return 0;
            decimal giaGoc = nguyenLieu.Gia ?? 0;
            var now = DateTime.Now;
            var flashSale = db.KhuyenMais.AsNoTracking()
                                         .Where(km => km.NguyenLieuID == nguyenLieu.NguyenLieuID)
                                         .Where(km => km.NgayBatDau <= now && km.NgayKetThuc >= now)
                                         .OrderByDescending(km => km.NgayBatDau)
                                         .FirstOrDefault();

            if (flashSale != null && flashSale.GiaSauGiam.HasValue && flashSale.GiaSauGiam.Value < giaGoc)
            {
                return flashSale.GiaSauGiam.Value;
            }
            return giaGoc;
        }

        private decimal GetItemDetailsForOrder(long nguyenLieuID, long? phanLoaiID)
        {
            var nl = db.NguyenLieux.Find(nguyenLieuID);
            if (nl == null) return 0;
            if (phanLoaiID.HasValue)
            {
                var pl = db.PhanLoais.Find(phanLoaiID.Value);
                if (pl != null) return pl.Gia;
            }
            return GetCurrentFlashSalePrice(nl);
        }

public ActionResult ExportExcel(
    string filter,
    string searchString,
    string fromDate,
    string toDate)
    {
        var db = new QLKDNLTPDD_65131708Entities();
        var query = db.DonHangs.Include("User").AsQueryable();

        // ===== FILTER LOGIC (GIỐNG ADMININDEX) =====
        if (!string.IsNullOrEmpty(searchString))
        {
            query = query.Where(d =>
                d.User.HoTen.Contains(searchString) ||
                d.DonHangID.ToString().Contains(searchString));
        }

        if (DateTime.TryParse(fromDate, out DateTime from))
            query = query.Where(d => d.NgayDatHang >= from);

        if (DateTime.TryParse(toDate, out DateTime to))
            query = query.Where(d => d.NgayDatHang <= to.AddDays(1));

        if (!string.IsNullOrEmpty(filter))
        {
            if (filter == "Chưa duyệt")
                query = query.Where(d => d.TrangThai.Contains("Chờ"));
            else if (filter == "Hoàn thành")
                query = query.Where(d => d.TrangThai.Contains("Hoàn thành"));
            else if (filter == "Đã hủy")
                query = query.Where(d => d.TrangThai.Contains("Hủy"));
            else if (filter == "Trả hàng/Hoàn tiền")
                query = query.Where(d => d.TrangThai.Contains("Trả") || d.TrangThai.Contains("Hoàn"));
        }

        var data = query.OrderByDescending(d => d.DonHangID).ToList();

        // ===== TẠO EXCEL =====
        using (var wb = new XLWorkbook())
        {
            var ws = wb.Worksheets.Add("DonHang");

            // HEADER
            ws.Cell(1, 1).Value = "Mã đơn";
            ws.Cell(1, 2).Value = "Khách hàng";
            ws.Cell(1, 3).Value = "Ngày đặt";
            ws.Cell(1, 4).Value = "Tổng tiền";
            ws.Cell(1, 5).Value = "Thanh toán";
            ws.Cell(1, 6).Value = "Trạng thái";

            ws.Range("A1:F1").Style.Font.Bold = true;
            ws.Range("A1:F1").Style.Fill.BackgroundColor = XLColor.LightGreen;

            int row = 2;
            foreach (var d in data)
            {
                ws.Cell(row, 1).Value = $"DH{d.DonHangID:D5}";
                ws.Cell(row, 2).Value = d.User?.HoTen;
                ws.Cell(row, 3).Value = d.NgayDatHang?.ToString("dd/MM/yyyy HH:mm");
                ws.Cell(row, 4).Value = d.TongTien;
                ws.Cell(row, 5).Value = d.PhuongThucTT;
                ws.Cell(row, 6).Value = d.TrangThai;
                row++;
            }

            ws.Columns().AdjustToContents();

            using (var stream = new MemoryStream())
            {
                wb.SaveAs(stream);
                return File(
                    stream.ToArray(),
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"DonHang_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
                );
            }
        }
    }

    private void LoadViewBags(DonHang donHang = null)
        {
            ViewBag.NguoiDungList = new SelectList(db.Users.ToList(),"UserID","HoTen",donHang?.UserID);

            var trangThaiList = new List<SelectListItem>
            {
                new SelectListItem { Text = "Chờ xác nhận", Value = TRANG_THAI_CHO_XAC_NHAN },
                new SelectListItem { Text = "Chờ thanh toán", Value = TRANG_THAI_CHO_THANH_TOAN },
                new SelectListItem { Text = "Đã thanh toán", Value = TRANG_THAI_DA_THANH_TOAN },
                new SelectListItem { Text = "Đang chuẩn bị hàng", Value = TRANG_THAI_DANG_CHUAN_BI },
                new SelectListItem { Text = "Vận chuyển", Value = TRANG_THAI_VAN_CHUYEN },
                new SelectListItem { Text = "Chờ giao hàng", Value = TRANG_THAI_CHO_GIAO_HANG },
                new SelectListItem { Text = "Đang giao hàng", Value = TRANG_THAI_DANG_GIAO_HANG },
                new SelectListItem { Text = "Hoàn thành", Value = TRANG_THAI_HOAN_THANH },
                new SelectListItem { Text = "Chờ xác nhận hủy", Value = TRANG_THAI_CHO_XAC_NHAN_HUY },
                new SelectListItem { Text = "Đơn hủy", Value = TRANG_THAI_DON_HUY },
                new SelectListItem { Text = "Đã hủy bởi Admin", Value = TRANG_THAI_DA_HUY_ADMIN },
                new SelectListItem { Text = "Tr\u1ea3 hàng/Hoàn tiền (Yêu cầu)", Value = TRANG_THAI_TRA_HANG },
                new SelectListItem { Text = "Chờ xác nhận hoàn hàng", Value = TRANG_THAI_CHO_XAC_NHAN_HOAN_HANG },
                new SelectListItem { Text = "Đang hoàn hàng", Value = TRANG_THAI_DANG_HOAN_HANG },
                new SelectListItem { Text = "Hoàn hàng thành công", Value = TRANG_THAI_HOAN_HANG_THANH_CONG },
                new SelectListItem { Text = "Đang hoàn tiền", Value = TRANG_THAI_DANG_HOAN_TIEN },
                new SelectListItem { Text = "Đã hoàn tiền thành công", Value = TRANG_THAI_DA_HOAN_TIEN_THANH_CONG },
                new SelectListItem { Text = "Chờ hoàn tiền (Đã thanh toán - Khách hủy)", Value = TRANG_THAI_CHO_HOAN_TIEN },
            };
            ViewBag.TrangThaiList = new SelectList(trangThaiList, "Value", "Text", donHang?.TrangThai);
            var phuongThucTTList = new List<SelectListItem>
            {
                new SelectListItem { Text = "Thanh toán khi nhận hàng (COD)", Value = "Tiền mặt" },
                new SelectListItem { Text = "Chuyển khoản ngân hàng", Value = "Ngân hàng" }
            };
            ViewBag.PhuongThucTT = new SelectList(phuongThucTTList, "Value", "Text", donHang?.PhuongThucTT);
            var nguyenLieuData = db.NguyenLieux.Where(nl => nl.IsDeleted == false).Select(nl => new { nl.NguyenLieuID, nl.TenNguyenLieu, Gia = nl.Gia ?? 0m, PhanLoais = nl.PhanLoais.Select(pl => new { pl.PhanLoaiID, pl.TenPhanLoai, Gia = pl.Gia }).ToList() }).ToList();
            ViewBag.NguyenLieuList = nguyenLieuData;
        }
        #endregion

        #region === AJAX ADMIN ACTIONS (Duyệt, Hủy) ===
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DuyetDon(long id)
        {
            if (GetCurrentUserRole() != "Admin") return Json(new { success = false, message = "Bạn không có quyền." });
            try
            {
                var donHang = db.DonHangs.Find(id);
                if (donHang == null) return Json(new { success = false, message = "Không tìm thấy đơn hàng." });

                if (donHang.TrangThai == TRANG_THAI_CHO_XAC_NHAN || donHang.TrangThai == TRANG_THAI_CHO_THANH_TOAN || donHang.TrangThai == TRANG_THAI_DA_THANH_TOAN)
                {
                    donHang.TrangThai = TRANG_THAI_DANG_CHUAN_BI;
                    db.SaveChanges();

                    string link = Url.Action("Details", "QuanLyDonHang_65131708", new { id = id, area = "Admin_65131708" }, Request.Url.Scheme);
                    TaoThongBao(db, donHang.UserID, "📦 Đơn hàng được duyệt", $"Đơn hàng {GetMaDonHang(id)} đã được Admin xác nhận và đang chuẩn bị.", "System", link);
                    db.SaveChanges();

                    return Json(new { success = true, message = "Duyệt đơn thành công!", newStatus = TRANG_THAI_DANG_CHUAN_BI });
                }
                return Json(new { success = false, message = "Trạng thái đơn hàng không hợp lệ để duyệt." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HuyDon(long id, string lyDo)
        {
            if (GetCurrentUserRole() != "Admin") return Json(new { success = false, message = "Bạn không có quyền." });

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var donHang = db.DonHangs.Find(id);
                    if (donHang == null) return Json(new { success = false, message = "Không tìm thấy đơn hàng." });

                    string trangThaiCu = donHang.TrangThai;
                    donHang.TrangThai = TRANG_THAI_DA_HUY_ADMIN;
                    donHang.GhiChu += " | Admin hủy: " + lyDo;
                    db.Entry(donHang).State = EntityState.Modified;

                    if (trangThaiCu != TRANG_THAI_DON_HUY && trangThaiCu != TRANG_THAI_DA_HUY_ADMIN && trangThaiCu != TRANG_THAI_TRA_HANG)
                    {
                        var chiTietItems = db.DonHang_ChiTiet.Where(ct => ct.DonHangID == id).ToList();
                        foreach (var item in chiTietItems)
                        {
                            if (item.PhanLoaiID.HasValue)
                            {
                                var pl = db.PhanLoais.Find(item.PhanLoaiID.Value);
                                if (pl != null) pl.SoLuongTon = pl.SoLuongTon + (int)item.SoLuong;
                                db.Entry(pl).State = EntityState.Modified;
                            }
                            else
                            {
                                var nguyenLieu = db.NguyenLieux.Find(item.NguyenLieuID);
                                if (nguyenLieu != null) nguyenLieu.SoLuong = (nguyenLieu.SoLuong ?? 0) + (int)item.SoLuong;
                                db.Entry(nguyenLieu).State = EntityState.Modified;
                            }
                            var nl = db.NguyenLieux.Find(item.NguyenLieuID);
                            if (nl != null)
                            {
                                nl.LuotMua = Math.Max(0, (nl.LuotMua ?? 0) - 1);
                                db.Entry(nl).State = EntityState.Modified;
                            }
                        }
                    }

                    string linkDetails = Url.Action("Details", "QuanLyDonHang_65131708", new { id = id, area = "Admin_65131708" }, Request.Url.Scheme);
                    string linkAdmin = Url.Action("Edit", "QuanLyDonHang_65131708", new { id = id, area = "Admin_65131708" }, Request.Url.Scheme);
                    string tenAdmin = Session["UserName"] as string ?? "Admin";

                    string msgKhach = $"Đơn hàng {GetMaDonHang(id)} đã bị hủy bởi Admin. Lý do: {lyDo}";
                    TaoThongBao(db, donHang.UserID, "🛑 Đơn hàng đã hủy", msgKhach, "HuyDon", linkDetails);
                    GuiThongBaoChoAdmin(db, "⚠️ Hủy đơn hàng (Admin)", $"Bạn ({tenAdmin}) đã hủy đơn hàng {GetMaDonHang(id)}. Lý do: {lyDo}", "HuyDon", linkAdmin);

                    db.SaveChanges();
                    transaction.Commit();
                    return Json(new { success = true, message = "Đã hủy đơn thành công.", newStatus = TRANG_THAI_DA_HUY_ADMIN });
                }
                catch (Exception ex) { transaction.Rollback(); return Json(new { success = false, message = "Lỗi: " + ex.Message }); }
            }
        }
        #endregion

        #region === HuyDonHang (Khách Hàng) ===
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

                    if (donHang.TrangThai.Contains(TRANG_THAI_CHO_XAC_NHAN) || donHang.TrangThai.Contains(TRANG_THAI_CHO_THANH_TOAN))
                    {
                        donHang.TrangThai = TRANG_THAI_DON_HUY;
                        donHang.GhiChu += " | Khách hủy: " + lyDo;
                        db.Entry(donHang).State = EntityState.Modified;

                        var chiTietItems = db.DonHang_ChiTiet.Where(ct => ct.DonHangID == id).ToList();
                        foreach (var item in chiTietItems)
                        {
                            if (item.PhanLoaiID.HasValue)
                            {
                                var pl = db.PhanLoais.Find(item.PhanLoaiID.Value);
                                if (pl != null) pl.SoLuongTon = pl.SoLuongTon + (int)item.SoLuong;
                                db.Entry(pl).State = EntityState.Modified;
                            }
                            else
                            {
                                var nguyenLieu = db.NguyenLieux.Find(item.NguyenLieuID);
                                if (nguyenLieu != null) nguyenLieu.SoLuong = (nguyenLieu.SoLuong ?? 0) + (int)item.SoLuong;
                                db.Entry(nguyenLieu).State = EntityState.Modified;
                            }
                            var nl = db.NguyenLieux.Find(item.NguyenLieuID);
                            if (nl != null)
                            {
                                nl.LuotMua = Math.Max(0, (nl.LuotMua ?? 0) - 1);
                                db.Entry(nl).State = EntityState.Modified;
                            }
                        }
                        TaoThongBao(db, donHang.UserID, "🗑️ Hủy đơn thành công", $"Bạn đã hủy đơn {GetMaDonHang(id)}.", "HuyDon", Url.Action("Details", "QuanLyDonHang_65131708", new { id = id, area = "Admin_65131708" }, Request.Url.Scheme));
                        GuiThongBaoChoAdmin(db, "⚠️ Khách hủy đơn", $"Khách {Session["UserName"]} hủy đơn {GetMaDonHang(id)}. Lý do: {lyDo}", "HuyDon", Url.Action("Edit", "QuanLyDonHang_65131708", new { id = id, area = "Admin_65131708" }, Request.Url.Scheme));

                        db.SaveChanges();
                        transaction.Commit();
                        return Json(new { success = true, message = "Đã hủy đơn hàng thành công." });
                    }
                    return Json(new { success = false, message = "Đơn hàng đã được xử lý, không thể hủy." });
                }
                catch (Exception ex) { transaction.Rollback(); return Json(new { success = false, message = "Lỗi: " + ex.Message }); }
            }
        }
        #endregion

        #region === YÊU CẦU HOÀN TIỀN (USER) ===
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult YeuCauHoanTien(long id, string lyDo, string moTa, string email, string tinhHuong, long? taiKhoanNganHangID)
        {
            long? currentUserId = GetCurrentUserId();
            if (currentUserId == null) return Json(new { success = false, message = "Vui lòng đăng nhập." });

            try
            {
                var donHang = db.DonHangs.Include(d => d.User).FirstOrDefault(d => d.DonHangID == id);
                if (donHang == null || donHang.UserID != currentUserId.Value) return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
                if (donHang.TrangThai != TRANG_THAI_HOAN_THANH) return Json(new { success = false, message = "Đơn hàng chưa hoàn thành." });

                donHang.TrangThai = TRANG_THAI_TRA_HANG;
                UserBankAccount tKNH = null;
                if (taiKhoanNganHangID.HasValue) tKNH = db.UserBankAccounts.FirstOrDefault(tk => tk.ID == taiKhoanNganHangID.Value && tk.UserID == currentUserId.Value);

                string thongTinTK = (tKNH != null) ? $"[TK: {tKNH.BankName} | STK: {tKNH.AccountNumber} | Tên: {tKNH.AccountName}]" : "[KHÔNG CÓ TKNH]";
                string ghiChuHoanTien = $"[YÊU CẦU HOÀN TIỀN] Tình huống: {tinhHuong} | Lý do: {lyDo} | Mô tả: {moTa} | Email: {email} {thongTinTK}";
                donHang.GhiChu = string.IsNullOrEmpty(donHang.GhiChu) ? ghiChuHoanTien : donHang.GhiChu + " | " + ghiChuHoanTien;
                db.Entry(donHang).State = EntityState.Modified;

                GuiThongBaoChoAdmin(db, "💸 Yêu cầu Hoàn tiền", $"Đơn {GetMaDonHang(id)} yêu cầu hoàn tiền. Check mail ngay!", "HoanTien", Url.Action("Edit", "QuanLyDonHang_65131708", new { id = id, area = "Admin_65131708" }, Request.Url.Scheme));
                TaoThongBao(db, donHang.UserID, "📨 Đã gửi yêu cầu hoàn tiền", $"Yêu cầu cho đơn {GetMaDonHang(id)} đang được xem xét.", "HoanTien", Url.Action("Details", "QuanLyDonHang_65131708", new { id = id, area = "Admin_65131708" }, Request.Url.Scheme));
                db.SaveChanges();

                return Json(new { success = true, message = "Gửi yêu cầu thành công!" });
            }
            catch (Exception ex) { return Json(new { success = false, message = "Lỗi: " + ex.Message }); }
        }
        #endregion

        #region === XỬ LÝ HOÀN TIỀN ADMIN ===
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult XacNhanNhanHangHoan(long id)
        {
            if (GetCurrentUserRole() != "Admin") return Json(new { success = false, message = "Bạn không có quyền." });
            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    var donHang = db.DonHangs.Find(id);
                    if (donHang == null) return Json(new { success = false, message = "Không tìm thấy." });

                    donHang.TrangThai = TRANG_THAI_DANG_HOAN_TIEN;
                    var chiTietItems = db.DonHang_ChiTiet.Where(ct => ct.DonHangID == id).ToList();
                    foreach (var item in chiTietItems)
                    {
                        if (item.PhanLoaiID.HasValue)
                        {
                            var pl = db.PhanLoais.Find(item.PhanLoaiID.Value);
                            if (pl != null) pl.SoLuongTon += (int)item.SoLuong;
                        }
                        else
                        {
                            var nl = db.NguyenLieux.Find(item.NguyenLieuID);
                            if (nl != null) nl.SoLuong = (nl.SoLuong ?? 0) + (int)item.SoLuong;
                        }
                        var mainNl = db.NguyenLieux.Find(item.NguyenLieuID);
                        if (mainNl != null) mainNl.LuotMua = Math.Max(0, (mainNl.LuotMua ?? 0) - 1);
                    }
                    db.SaveChanges();
                    transaction.Commit();
                    TaoThongBao(db, donHang.UserID, "📦 Shop đã nhận hàng hoàn", $"Hàng hoàn cho đơn {GetMaDonHang(id)} đã xác nhận. Đang hoàn tiền.", "HoanTien", Url.Action("Details", "DonHang_65131708", new { id = id, area = "User_65131708" }, Request.Url.Scheme));
                    return Json(new { success = true, message = "Thành công!", newStatus = TRANG_THAI_DANG_HOAN_TIEN });
                }
                catch (Exception ex) { transaction.Rollback(); return Json(new { success = false, message = ex.Message }); }
            }
        }

        [HttpPost]
        public ActionResult AdminXacNhanHoanTien(long id, string emailKhachHang)
        {
            if (GetCurrentUserRole() != "Admin") return Json(new { success = false, message = "Không có quyền." });
            try
            {
                var donHang = db.DonHangs.Include(d => d.User).FirstOrDefault(d => d.DonHangID == id);
                if (donHang == null) return Json(new { success = false, message = "Không tìm thấy." });

                donHang.TrangThai = TRANG_THAI_DA_HOAN_TIEN_THANH_CONG;
                var bankInfo = db.UserBankAccounts.FirstOrDefault(b => b.UserID == donHang.UserID);
                string bankDetails = bankInfo != null ? $"{bankInfo.BankName} - {bankInfo.AccountNumber}" : "N/A";
                donHang.GhiChu += $" | Đã hoàn tiền vào: {bankDetails} lúc {DateTime.Now}";

                TaoThongBao(db, donHang.UserID, "✅ Hoàn tiền thành công", $"Shop đã hoàn {donHang.TongTien:N0}đ vào tài khoản của bạn.", "HoanTien", Url.Action("Details", "QuanLyDonHang_65131708", new { id = id }, Request.Url.Scheme));
                db.SaveChanges();
                return Json(new { success = true, message = "Xác nhận hoàn tiền thành công!" });
            }
            catch (Exception ex) { return Json(new { success = false, message = ex.Message }); }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThucHienHoanTien(long id)
        {
            if (GetCurrentUserRole() != "Admin") return Json(new { success = false, message = "Bạn không có quyền." });
            try
            {
                var donHang = db.DonHangs.Include(d => d.User).FirstOrDefault(d => d.DonHangID == id);
                if (donHang == null) return Json(new { success = false, message = "Không tìm thấy đơn hàng." });

                // Kiểm tra trạng thái hợp lệ
                if (donHang.TrangThai != TRANG_THAI_DANG_HOAN_TIEN)
                {
                    return Json(new { success = false, message = "Đơn hàng chưa ở trạng thái 'Đang hoàn tiền'." });
                }

                // Cập nhật trạng thái
                donHang.TrangThai = TRANG_THAI_DA_HOAN_TIEN_THANH_CONG;
                
                // Lấy thông tin ngân hàng
                var bankInfo = db.UserBankAccounts.FirstOrDefault(b => b.UserID == donHang.UserID);
                string bankDetails = bankInfo != null ? $"{bankInfo.BankName} - {bankInfo.AccountNumber}" : "Chuyển khoản trực tiếp";
                
                // Ghi chú hoàn tiền
                donHang.GhiChu += $" | [HOÀN TIỀN] Đã hoàn {donHang.TongTien:N0}đ vào {bankDetails} lúc {DateTime.Now.ToString("dd/MM/yyyy HH:mm")}";
                
                db.Entry(donHang).State = EntityState.Modified;
                
                // Tạo thông báo cho khách hàng
                TaoThongBao(db, donHang.UserID, "✅ Hoàn tiền thành công", 
                    $"Shop đã hoàn {donHang.TongTien:N0}đ cho đơn hàng {GetMaDonHang(id)} vào tài khoản của bạn.", 
                    "HoanTien", 
                    Url.Action("Details", "QuanLyDonHang_65131708", new { id = id, area = "Admin_65131708" }, Request.Url.Scheme));
                
                db.SaveChanges();
                
                return Json(new { success = true, message = "Đã hoàn tiền thành công!" });
            }
            catch (Exception ex) 
            { 
                return Json(new { success = false, message = "Lỗi: " + ex.Message }); 
            }
        }
        
        /// <summary>
        /// Action mới: Admin xác nhận hoàn tiền cho đơn hàng đã thanh toán bị hủy
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HoanTien(long id, string ghiChu)
        {
            if (GetCurrentUserRole() != "Admin") 
                return Json(new { success = false, message = "Bạn không có quyền." });
            
            try
            {
                var donHang = db.DonHangs.Find(id);
                if (donHang == null) 
                    return Json(new { success = false, message = "Không tìm thấy đơn hàng." });
                
                // Kiểm tra trạng thái hợp lệ
                if (donHang.TrangThai != TRANG_THAI_CHO_HOAN_TIEN)
                {
                    return Json(new { success = false, message = $"Đơn hàng không ở trạng thái 'Chờ hoàn tiền'. Trạng thái hiện tại: {donHang.TrangThai}" });
                }
                
                // Cập nhật trạng thái
                donHang.TrangThai = TRANG_THAI_DA_HOAN_TIEN_THANH_CONG;
                
                // Lấy thông tin ngân hàng
                var bankInfo = db.UserBankAccounts.FirstOrDefault(b => b.UserID == donHang.UserID);
                string bankDetails = bankInfo != null 
                    ? $"{bankInfo.BankName} - {bankInfo.AccountNumber} ({bankInfo.AccountName})" 
                    : "Chuyển khoản trực tiếp";
                
                // Ghi chú hoàn tiền
                string adminName = Session["UserName"] as string ?? "Admin";
                string refundNote = $" | [HOÀN TIỀN] Admin {adminName} đã hoàn {donHang.TongTien:N0}đ vào {bankDetails} lúc {DateTime.Now:dd/MM/yyyy HH:mm}";
                if (!string.IsNullOrEmpty(ghiChu))
                {
                    refundNote += $" | Ghi chú: {ghiChu}";
                }
                donHang.GhiChu = (donHang.GhiChu ?? "") + refundNote;
                
                db.Entry(donHang).State = EntityState.Modified;
                
                // Tạo thông báo cho khách hàng
                string userLink = Url.Action("Details", "DonHang_65131708", new { id = id, area = "User_65131708" }, Request.Url.Scheme);
                TaoThongBao(db, donHang.UserID, 
                    "✅ Hoàn tiền thành công", 
                    $"Shop đã hoàn {donHang.TongTien:N0}đ cho đơn hàng {GetMaDonHang(id)} vào tài khoản của bạn.",
                    "HoanTien",
                    userLink);
                
                // Thông báo cho admin khác
                string adminLink = Url.Action("Edit", "QuanLyDonHang_65131708", new { id = id, area = "Admin_65131708" }, Request.Url.Scheme);
                GuiThongBaoChoAdmin(db, 
                    "💰 Đã hoàn tiền",
                    $"Admin {adminName} đã hoàn tiền cho đơn {GetMaDonHang(id)} ({donHang.TongTien:N0}đ).",
                    "HoanTien",
                    adminLink);
                
                db.SaveChanges();
                
                return Json(new { 
                    success = true, 
                    message = "Đã xác nhận hoàn tiền thành công!",
                    newStatus = TRANG_THAI_DA_HOAN_TIEN_THANH_CONG
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }
        #endregion
        //lấy thông tin khách hàng
        [HttpGet]
        public JsonResult GetUserDetails(long id)
        {
            using (var db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities())
            {
                var user = db.Users.Find(id);
                if (user != null)
                {
                    return Json(new
                    {
                        success = true,
                        diaChi = user.DiaChi,
                        sdt = user.SDT
                    }, JsonRequestBehavior.AllowGet);
                }
                return Json(new { success = false }, JsonRequestBehavior.AllowGet);
            }
        }

        // ======================================================================
        //  HÀM CREATE
        // ======================================================================
        public ActionResult Create()
        {
            LoadViewBags();
            var viewModel = new DonHangViewModel_65131708
            {
                DonHangMaster = new DonHang { NgayDatHang = DateTime.Now, TrangThai = TRANG_THAI_CHO_XAC_NHAN, TongTien = 0, UserID = GetCurrentUserId() ?? db.Users.FirstOrDefault()?.UserID ?? 1, PhuongThucTT = "Tiền mặt", PhiShip = 0 },
                ChiTietItems = new List<DonHang_ChiTiet>()
            };

            // NẾU GỌI TỪ MODAL (AJAX) -> TRẢ VỀ PARTIAL VIEW
            if (Request.IsAjaxRequest())
            {
                return PartialView(viewModel);
            }

            return View("~/Areas/Admin_65131708/Views/QuanLyDonHang_65131708/Create.cshtml", viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(DonHangViewModel_65131708 viewModel)
        {
            Thread.CurrentThread.CurrentCulture = new CultureInfo("vi-VN");
            if (viewModel.ChiTietItems != null) viewModel.ChiTietItems = viewModel.ChiTietItems.Where(ct => ct.NguyenLieuID > 0 && ct.SoLuong > 0).ToList();
            if (viewModel.ChiTietItems == null || viewModel.ChiTietItems.Count == 0) ModelState.AddModelError("", "Phải có ít nhất 1 mặt hàng.");

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        var donHang = viewModel.DonHangMaster;
                        db.DonHangs.Add(donHang);
                        db.SaveChanges();

                        decimal tongTienHang = 0;
                        foreach (var chiTiet in viewModel.ChiTietItems)
                        {
                            var nl = db.NguyenLieux.Find(chiTiet.NguyenLieuID);
                            decimal giaBan = GetItemDetailsForOrder(chiTiet.NguyenLieuID, chiTiet.PhanLoaiID);
                            chiTiet.DonHangID = donHang.DonHangID;
                            chiTiet.GiaBanLucDatHang = giaBan;
                            tongTienHang += chiTiet.SoLuong * giaBan;

                            if (chiTiet.PhanLoaiID.HasValue) { var pl = db.PhanLoais.Find(chiTiet.PhanLoaiID.Value); pl.SoLuongTon -= (int)chiTiet.SoLuong; }
                            else { nl.SoLuong -= (int)chiTiet.SoLuong; }
                            nl.LuotMua = (nl.LuotMua ?? 0) + 1;
                            db.DonHang_ChiTiet.Add(chiTiet);
                        }
                        donHang.PhiShip = TinhPhiShip(tongTienHang, donHang.DiaChiGiao);
                        donHang.TongTien = tongTienHang + donHang.PhiShip;
                        db.SaveChanges();
                        transaction.Commit();

                        // NẾU LÀ AJAX (MODAL) -> TRẢ VỀ JSON SUCCESS
                        if (Request.IsAjaxRequest())
                        {
                            return Json(new { success = true, message = "Tạo đơn hàng thành công!" });
                        }

                        return RedirectToAction("AdminIndex");
                    }
                    catch (Exception ex) { transaction.Rollback(); ModelState.AddModelError("", ex.Message); }
                }
            }

            LoadViewBags(viewModel.DonHangMaster);

            // NẾU LỖI MÀ LÀ AJAX -> TRẢ VỀ PARTIAL VIEW ĐỂ HIỆN LẠI MODAL KÈM LỖI
            if (Request.IsAjaxRequest())
            {
                return PartialView(viewModel);
            }

            return View("~/Areas/Admin_65131708/Views/QuanLyDonHang_65131708/Create.cshtml", viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatTrangThai(long DonHangID, string TrangThaiMoi)
        {
            if (GetCurrentUserRole() != "Admin") return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            var donHang = db.DonHangs.Find(DonHangID);
            if (donHang == null) return HttpNotFound();
            string trangThaiCu = donHang.TrangThai;
            if (trangThaiCu == TrangThaiMoi)
            {
                TempData["Info"] = "Trạng thái đơn hàng không thay đổi.";
                return RedirectToAction("Edit", new { id = DonHangID });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    donHang.TrangThai = TrangThaiMoi;
                    if ((TrangThaiMoi == TRANG_THAI_DON_HUY || TrangThaiMoi == TRANG_THAI_DA_HUY_ADMIN) && trangThaiCu != TRANG_THAI_DON_HUY)
                    {
                        var chiTiet = db.DonHang_ChiTiet.Where(ct => ct.DonHangID == DonHangID);
                        foreach (var item in chiTiet)
                        {
                            if (item.PhanLoaiID.HasValue) { var pl = db.PhanLoais.Find(item.PhanLoaiID); pl.SoLuongTon += (int)item.SoLuong; }
                            else { var nl = db.NguyenLieux.Find(item.NguyenLieuID); nl.SoLuong += (int)item.SoLuong; }
                        }
                    }
                    db.SaveChanges();
                    transaction.Commit();
                    TempData["Success"] = $"Đã cập nhật trạng thái đơn hàng thành công: {TrangThaiMoi}";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["Error"] = "Lỗi khi cập nhật trạng thái: " + ex.Message;
                }
            }
            return RedirectToAction("Edit", new { id = DonHangID });
        }

        public ActionResult Index(string filter = "Tất cả")
        {
            long? userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Index", "AdminHome_65131708");
            var query = db.DonHangs.Include(d => d.User).Where(d => d.UserID == userId && (d.DaXoaNguoiDung == false || d.DaXoaNguoiDung == null));
            return View(query.OrderByDescending(d => d.NgayDatHang).ToList());
        }

        // ==========================================
        // KHU VỰC ADMIN INDEX ĐÃ ĐƯỢC CẬP NHẬT LOGIC
        // ==========================================
        public ActionResult AdminIndex(string searchString, string fromDate, string toDate, string filter = "Mới nhất")
        {
            if (GetCurrentUserRole() != "Admin")
            {
                // Trả về Model rỗng để tránh lộ dữ liệu, nhưng vẫn render View để kích hoạt Modal
                ViewBag.TotalOrders = 0;
                return View(new List<DonHang>());
            }


            // 1. Khởi tạo query và Include đầy đủ
            var query = db.DonHangs.Include("User").Include("DonHang_ChiTiet").AsQueryable();

            // 2. Lọc theo từ khóa (Mã đơn hoặc Tên khách)
            if (!string.IsNullOrEmpty(searchString))
            {
                searchString = searchString.ToLower().Trim();
                int idSearch = 0;
                bool isId = int.TryParse(searchString.Replace("dh", ""), out idSearch); // Thử tách số từ chuỗi "DH00005"

                query = query.Where(d =>
                    (isId && d.DonHangID == idSearch) ||
                    d.User.HoTen.ToLower().Contains(searchString) ||
                    d.User.SDT.Contains(searchString)
                );
            }

            // 3. Lọc theo ngày (dd/MM/yyyy)
            if (!string.IsNullOrEmpty(fromDate))
            {
                DateTime dtFrom;
                if (DateTime.TryParseExact(fromDate, "d/M/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out dtFrom))
                {
                    query = query.Where(d => d.NgayDatHang >= dtFrom);
                }
            }

            if (!string.IsNullOrEmpty(toDate))
            {
                DateTime dtTo;
                if (DateTime.TryParseExact(toDate, "d/M/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out dtTo))
                {
                    dtTo = dtTo.AddDays(1); // Cộng thêm 1 ngày để lấy hết ngày
                    query = query.Where(d => d.NgayDatHang < dtTo);
                }
            }

            // 4. Lọc theo Trạng thái & Logic Nghi Vấn
            switch (filter)
            {
                case "Chưa duyệt":
                    query = query.Where(d => d.TrangThai.Contains("Chờ") || d.TrangThai == "Mới");
                    break;
                case "Đã duyệt":
                    query = query.Where(d => d.TrangThai.Contains("Chuẩn bị") || d.TrangThai.Contains("Giao"));
                    break;
                case "Hoàn thành":
                    query = query.Where(d => d.TrangThai == "Giao hàng thành công" || d.TrangThai.Contains("Hoàn thành"));
                    break;
                case "Đã hủy":
                    query = query.Where(d => d.TrangThai.Contains("Hủy"));
                    break;
                case "Trả hàng/Hoàn tiền":
                    query = query.Where(d => d.TrangThai.Contains("Trả") || d.TrangThai.Contains("Hoàn tiền"));
                    break;
                case "Khách thân thiết":
                    // Khách đã mua thành công trên 5 đơn
                    var vipUsers = db.DonHangs.Where(d => d.TrangThai.Contains("Hoàn thành"))
                                              .GroupBy(d => d.UserID)
                                              .Where(g => g.Count() > 5)
                                              .Select(g => g.Key)
                                              .ToList();
                    query = query.Where(d => vipUsers.Contains(d.UserID));
                    break;
                case "Khách sỉ":
                    // Lọc đơn > 5 triệu
                    query = query.Where(d => d.TongTien > 5000000);
                    break;
                case "Đơn hàng đáng ngờ":
                    query = query.Where(d =>
                        // 1. Khách mới đặt số lượng lớn (Chưa có đơn hoàn thành nào trước đó & Số lượng đơn này >= 100)
                        (!db.DonHangs.Any(old => old.UserID == d.UserID && (old.TrangThai.Contains("Hoàn thành") || old.TrangThai == TRANG_THAI_HOAN_THANH))
                          && d.DonHang_ChiTiet.Sum(ct => ct.SoLuong) >= 100)

                        || // HOẶC

                        // 2. Đơn to (> 10 triệu) nhưng đòi COD (Rủi ro bom hàng cao)
                        (d.TongTien > 10000000 && d.PhuongThucTT.Contains("COD"))

                        || // HOẶC 

                        // 3. Số điện thoại nhìn là biết "ảo" (độ dài khác 10 hoặc chứa số lặp vô nghĩa)
                        (d.User.SDT.Length != 10 || d.User.SDT == "0123456789")
                    );
                    break;
                default: // Mới nhất
                    break;
            }

            // 5. Sắp xếp giảm dần theo ngày
            query = query.OrderByDescending(d => d.NgayDatHang);

            // 6. Tính toán thống kê SAU KHI LỌC
            ViewBag.TotalOrders = query.Count();
            ViewBag.CurrentFilter = filter;
            ViewBag.SearchString = searchString;
            ViewBag.FromDate = fromDate;
            ViewBag.ToDate = toDate;

            return View("~/Areas/Admin_65131708/Views/QuanLyDonHang_65131708/AdminIndex.cshtml", query.ToList());
        }

        public ActionResult Edit(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var donHang = db.DonHangs.Include(d => d.User).Include(d => d.DonHang_ChiTiet.Select(c => c.NguyenLieu)).FirstOrDefault(d => d.DonHangID == id);
            if (donHang == null) return HttpNotFound();
            LoadViewBags(donHang);
            return View("~/Areas/Admin_65131708/Views/QuanLyDonHang_65131708/Edit.cshtml", donHang);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(long id)
        {
            var donHang = db.DonHangs.Find(id);
            db.DonHang_ChiTiet.RemoveRange(db.DonHang_ChiTiet.Where(ct => ct.DonHangID == id));
            db.DonHangs.Remove(donHang);
            db.SaveChanges();
            return RedirectToAction("AdminIndex");
        }

        // Action xóa hàng loạt 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult BulkDelete(List<long> ids)
        {
            if (GetCurrentUserRole() != "Admin")
            {
                return Json(new { success = false, message = "Bạn không có quyền thực hiện thao tác này." });
            }

            if (ids == null || ids.Count == 0)
            {
                return Json(new { success = false, message = "Không có đơn hàng nào được chọn." });
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    foreach (var id in ids)
                    {
                        // Xóa chi tiết đơn hàng
                        var chiTiet = db.DonHang_ChiTiet.Where(ct => ct.DonHangID == id);
                        db.DonHang_ChiTiet.RemoveRange(chiTiet);

                        // Xóa đơn hàng
                        var donHang = db.DonHangs.Find(id);
                        if (donHang != null)
                        {
                            db.DonHangs.Remove(donHang);
                        }
                    }

                    db.SaveChanges();
                    transaction.Commit();

                    return Json(new { success = true, message = $"Đã xóa {ids.Count} đơn hàng thành công." });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    return Json(new { success = false, message = "Lỗi khi xóa: " + ex.Message });
                }
            }
        }

        #region === IN HÓA ĐƠN ===
        public ActionResult InHoaDon(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var donHang = db.DonHangs
                .Include(d => d.User)
                .Include(d => d.DonHang_ChiTiet.Select(c => c.NguyenLieu))
                .FirstOrDefault(d => d.DonHangID == id);
            if (donHang == null) return HttpNotFound();
            ViewBag.MaDonHang = GetMaDonHang(donHang.DonHangID);
            return View("~/Areas/Admin_65131708/Views/QuanLyDonHang_65131708/InHoaDon.cshtml", donHang);
        }
        #endregion

        protected override void Dispose(bool disposing) { if (disposing) db.Dispose(); base.Dispose(disposing); }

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
    }
}

