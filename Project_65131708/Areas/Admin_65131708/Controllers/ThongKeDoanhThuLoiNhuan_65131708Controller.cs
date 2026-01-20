using Project_65131708.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using Project_65131708.Controllers;
using ClosedXML.Excel;
using System.IO;

namespace Project_65131708.Areas.Admin_65131708.Controllers
{
    public class ThongKeDoanhThuLoiNhuan_65131708Controller : Controller
    {
        private Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();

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

        // Dùng class này để trả về sản phẩm bán chạy nhất
        public class BestSellingProductDTO
        {
            public string Name { get; set; }
            // Quantity ở đây được dùng để lưu TỔNG DOANH THU mà sản phẩm mang lại
            public decimal Quantity { get; set; }
        }

        // Action Index
        public ActionResult Index()
        {
            string userRole = Session["UserRole"] as string;
            string cleanRole = (userRole ?? "").Trim().ToLower();
            bool isAdmin = cleanRole.Contains("admin") || cleanRole.Contains("quản lý") || cleanRole.Contains("quan ly") || cleanRole.Contains("quản trị");

            if (!isAdmin)
            {
                return View();
            }
            return View();
        }

        // Đổi tên Action cũ thành GetThongKeDoanhThu (Để dùng cho AJAX)
        [HttpGet]
        public JsonResult GetThongKeDoanhThu(
            string reportType, DateTime? ngayBatDau,
            DateTime? ngayKetThuc, int? nam)
        {
            // [SỬA 2.1] - Xử lý mặc định cho ReportType "Ngay"
            if (reportType == "Ngay" && (!ngayBatDau.HasValue || !ngayKetThuc.HasValue))
            {
                ngayKetThuc = DateTime.Today.Date.AddDays(1).AddTicks(-1); // Cuối ngày hôm nay
                ngayBatDau = ngayKetThuc.Value.AddDays(-7).Date; // Lấy 7 ngày gần nhất
            }

            // [SỬA 2.2] - Xử lý mặc định cho ReportType "Thang" và "Nam"
            if ((reportType == "Thang" || reportType == "Nam") && !nam.HasValue)
            {
                nam = DateTime.Now.Year;
            }

            // 1. Xác định chính xác khoảng thời gian (startDate và endDate)
            DateTime startDate;
            DateTime endDate;

            if (reportType == "Ngay" && ngayBatDau.HasValue && ngayKetThuc.HasValue)
            {
                startDate = ngayBatDau.Value.Date;
                endDate = ngayKetThuc.Value.Date.AddDays(1).AddTicks(-1);
            }
            else if (reportType == "Thang" && nam.HasValue)
            {
                startDate = new DateTime(nam.Value, 1, 1);
                endDate = new DateTime(nam.Value, 12, 31).AddDays(1).AddTicks(-1);
            }
            else if (reportType == "Nam" && nam.HasValue)
            {
                // Logic cho reportType "Nam" (lấy 10 năm gần nhất)
                endDate = DateTime.Today.Date.AddDays(1).AddTicks(-1);
                startDate = endDate.AddYears(-10);
            }
            else
            {
                // Trường hợp không có bộ lọc hợp lệ (hoặc không phải 3 loại trên)
                // Cần thiết lập giá trị mặc định cho startDate/endDate để không bị lỗi DBNull.Value nếu hàm được gọi lần đầu mà thiếu tham số
                startDate = DateTime.Today.AddYears(-1);
                endDate = DateTime.Today.Date.AddDays(1).AddTicks(-1);

                if (reportType != "Ngay" && reportType != "Thang" && reportType != "Nam")
                {
                    return Json(new { success = false, message = "Lỗi tham số ReportType." }, JsonRequestBehavior.AllowGet);
                }
            }

            // Chuẩn bị tham số cho Stored Procedure (Sử dụng giá trị đã tính toán)
            var pNgayBatDau = new SqlParameter("@NgayBatDau", (object)startDate ?? DBNull.Value);
            var pNgayKetThuc = new SqlParameter("@NgayKetThuc", (object)endDate ?? DBNull.Value);
            var pNam = new SqlParameter("@Nam", (object)nam ?? DBNull.Value);
            var pReportType = new SqlParameter("@ReportType", reportType);

            try
            {
                // === A. LẤY DỮ LIỆU ĐỒ THỊ VÀ TỔNG HỢP ===
                var sql = "EXEC [dbo].[ThongKe_DoanhThuLoiNhuan] @ReportType, @NgayBatDau, @NgayKetThuc, @Nam";
                var results = db.Database.SqlQuery<ThongKe_DoanhThuLoiNhuan_Result>(
                    sql,
                    pReportType,
                    pNgayBatDau,
                    pNgayKetThuc,
                    pNam
                ).ToList();

                // === B. TÍNH TOÁN DỮ LIỆU SẢN PHẨM ===

                // 1. Tổng Sản Phẩm Hiện Có (Total Products)
                var totalProductsCount = db.NguyenLieux.Count(nl => nl.IsDeleted == false);

                // 2. Sản Phẩm Bán Chạy Nhất (Best Selling Product - LOGIC TÍNH THEO DOANH THU)
                var queryDonHang = db.DonHangs.Where(d => d.TrangThai == "Hoàn thành"
                                                     && d.NgayDatHang >= startDate
                                                     && d.NgayDatHang <= endDate);

                var bestSellerStats = db.DonHang_ChiTiet
                    .Where(ct => queryDonHang.Select(d => d.DonHangID).Contains(ct.DonHangID))
                    .GroupBy(ct => ct.NguyenLieu.TenNguyenLieu) // Nhóm theo tên Nguyên liệu
                    .Select(g => new BestSellingProductDTO
                    {
                        Name = g.Key,
                        // ✨ ĐÃ SỬA LỖI TÍNH TOÁN: Tính tổng Doanh thu (Số lượng * Giá bán)
                        Quantity = g.Sum(ct => ct.SoLuong * ct.GiaBanLucDatHang)
                    })
                    .OrderByDescending(x => x.Quantity)
                    .FirstOrDefault();

                // --- XỬ LÝ TRƯỜNG HỢP KHÔNG CÓ DOANH THU (TRẢ VỀ NULL RÕ RÀNG) ---
                if (bestSellerStats == null || bestSellerStats.Quantity == 0)
                {
                    bestSellerStats = null;
                }

                // === C. TRẢ VỀ JSON CUỐI CÙNG (CẤU HÌNH MAX LENGTH) ===
                var jsonResult = Json(new
                {
                    success = true,
                    data = results,
                    totalProducts = totalProductsCount,
                    // Trả về sản phẩm bán chạy nhất theo doanh thu
                    bestSellingProduct = bestSellerStats
                }, JsonRequestBehavior.AllowGet);

                jsonResult.MaxJsonLength = int.MaxValue; // Mở rộng giới hạn JSON tối đa
                return jsonResult;
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi truy vấn cơ sở dữ liệu: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // Action xuất Excel
        [HttpGet]
        public ActionResult ExportExcel(string reportType, DateTime? ngayBatDau, DateTime? ngayKetThuc, int? nam)
        {
            // Xử lý mặc định cho ReportType "Ngay"
            if (reportType == "Ngay" && (!ngayBatDau.HasValue || !ngayKetThuc.HasValue))
            {
                ngayKetThuc = DateTime.Today.Date.AddDays(1).AddTicks(-1);
                ngayBatDau = ngayKetThuc.Value.AddDays(-7).Date;
            }

            // Xử lý mặc định cho ReportType "Thang" và "Nam"
            if ((reportType == "Thang" || reportType == "Nam") && !nam.HasValue)
            {
                nam = DateTime.Now.Year;
            }

            // Xác định khoảng thời gian
            DateTime startDate;
            DateTime endDate;

            if (reportType == "Ngay" && ngayBatDau.HasValue && ngayKetThuc.HasValue)
            {
                startDate = ngayBatDau.Value.Date;
                endDate = ngayKetThuc.Value.Date.AddDays(1).AddTicks(-1);
            }
            else if (reportType == "Thang" && nam.HasValue)
            {
                startDate = new DateTime(nam.Value, 1, 1);
                endDate = new DateTime(nam.Value, 12, 31).AddDays(1).AddTicks(-1);
            }
            else if (reportType == "Nam" && nam.HasValue)
            {
                endDate = DateTime.Today.Date.AddDays(1).AddTicks(-1);
                startDate = endDate.AddYears(-10);
            }
            else
            {
                startDate = DateTime.Today.AddYears(-1);
                endDate = DateTime.Today.Date.AddDays(1).AddTicks(-1);
            }

            // Chuẩn bị tham số cho Stored Procedure
            var pNgayBatDau = new SqlParameter("@NgayBatDau", (object)startDate ?? DBNull.Value);
            var pNgayKetThuc = new SqlParameter("@NgayKetThuc", (object)endDate ?? DBNull.Value);
            var pNam = new SqlParameter("@Nam", (object)nam ?? DBNull.Value);
            var pReportType = new SqlParameter("@ReportType", reportType);

            try
            {
                // Lấy dữ liệu từ Stored Procedure
                var sql = "EXEC [dbo].[ThongKe_DoanhThuLoiNhuan] @ReportType, @NgayBatDau, @NgayKetThuc, @Nam";
                var results = db.Database.SqlQuery<ThongKe_DoanhThuLoiNhuan_Result>(
                    sql,
                    pReportType,
                    pNgayBatDau,
                    pNgayKetThuc,
                    pNam
                ).ToList();

                // Tạo workbook Excel
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Thống Kê Doanh Thu");

                    // Tiêu đề báo cáo
                    worksheet.Cell(1, 1).Value = "BÁO CÁO THỐNG KÊ DOANH THU VÀ LỢI NHUẬN";
                    worksheet.Cell(1, 1).Style.Font.Bold = true;
                    worksheet.Cell(1, 1).Style.Font.FontSize = 16;
                    worksheet.Range(1, 1, 1, 4).Merge();
                    worksheet.Range(1, 1, 1, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    // Thông tin thời gian
                    string periodInfo = "";
                    if (reportType == "Ngay")
                    {
                        periodInfo = $"Từ ngày {startDate:dd/MM/yyyy} đến {endDate:dd/MM/yyyy}";
                    }
                    else if (reportType == "Thang")
                    {
                        periodInfo = $"Năm {nam}";
                    }
                    else if (reportType == "Nam")
                    {
                        periodInfo = "10 năm gần nhất";
                    }

                    worksheet.Cell(2, 1).Value = periodInfo;
                    worksheet.Cell(2, 1).Style.Font.Italic = true;
                    worksheet.Range(2, 1, 2, 4).Merge();
                    worksheet.Range(2, 1, 2, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    // Dòng trống
                    worksheet.Cell(3, 1).Value = "";

                    // Header
                    worksheet.Cell(4, 1).Value = "STT";
                    worksheet.Cell(4, 2).Value = "Thời Gian";
                    worksheet.Cell(4, 3).Value = "Tổng Doanh Thu (VNĐ)";
                    worksheet.Cell(4, 4).Value = "Tổng Lợi Nhuận (VNĐ)";

                    // Style header
                    var headerRange = worksheet.Range(4, 1, 4, 4);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#7e57c2");
                    headerRange.Style.Font.FontColor = XLColor.White;
                    headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

                    // Data rows
                    int row = 5;
                    int stt = 1;
                    decimal totalRevenue = 0;
                    decimal totalProfit = 0;

                    foreach (var item in results)
                    {
                        worksheet.Cell(row, 1).Value = stt;
                        worksheet.Cell(row, 2).Value = item.KyThongKe;
                        worksheet.Cell(row, 3).Value = item.TongDoanhThu;
                        worksheet.Cell(row, 4).Value = item.TongLoiNhuan;

                        // Format currency
                        worksheet.Cell(row, 3).Style.NumberFormat.Format = "#,##0";
                        worksheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0";

                        // Alignment
                        worksheet.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        worksheet.Cell(row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        worksheet.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                        // Border
                        worksheet.Range(row, 1, row, 4).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

                        totalRevenue += item.TongDoanhThu;
                        totalProfit += item.TongLoiNhuan;

                        row++;
                        stt++;
                    }

                    // Tổng cộng
                    worksheet.Cell(row, 1).Value = "TỔNG CỘNG";
                    worksheet.Cell(row, 1).Style.Font.Bold = true;
                    worksheet.Range(row, 1, row, 2).Merge();
                    worksheet.Range(row, 1, row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    worksheet.Cell(row, 3).Value = totalRevenue;
                    worksheet.Cell(row, 3).Style.NumberFormat.Format = "#,##0";
                    worksheet.Cell(row, 3).Style.Font.Bold = true;
                    worksheet.Cell(row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                    worksheet.Cell(row, 4).Value = totalProfit;
                    worksheet.Cell(row, 4).Style.NumberFormat.Format = "#,##0";
                    worksheet.Cell(row, 4).Style.Font.Bold = true;
                    worksheet.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                    // Style tổng cộng
                    var totalRange = worksheet.Range(row, 1, row, 4);
                    totalRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#ede7f6");
                    totalRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;

                    // Tỷ suất lợi nhuận
                    row += 2;
                    worksheet.Cell(row, 1).Value = "Tỷ suất lợi nhuận:";
                    worksheet.Cell(row, 1).Style.Font.Bold = true;
                    decimal margin = (totalRevenue > 0) ? ((totalProfit / totalRevenue) * 100) : 0;
                    worksheet.Cell(row, 2).Value = margin.ToString("0.00") + "%";
                    worksheet.Cell(row, 2).Style.Font.Bold = true;
                    worksheet.Cell(row, 2).Style.Font.FontColor = XLColor.FromHtml("#7e57c2");

                    // Auto-fit columns
                    worksheet.Column(1).Width = 8;
                    worksheet.Column(2).Width = 20;
                    worksheet.Column(3).Width = 25;
                    worksheet.Column(4).Width = 25;

                    // Lưu file Excel
                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);
                        var fileName = $"ThongKe_DoanhThu_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Lỗi xuất Excel: " + ex.Message;
                return RedirectToAction("Index");
            }
        }

        // Thêm hàm Dispose để giải phóng tài nguyên DB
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