using System;
using System.Linq;
using System.Web.Mvc;
using Project_65131708.Models;
using Project_65131708.Controllers;


namespace Project_65131708.Areas.Admin_65131708.Controllers
{

    public class AdminHome_65131708Controller : Controller
    {
        private readonly QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();

        // GET: AdminHome_65131708
        public ActionResult Index()
        {
            // ==========================================
            // FAILSAFE: KHẮC PHỤC LỖI "VIEW NOT FOUND" KHI TRUY CẬP TỪ ROOT URL
            // Nếu route không có Area, redirect về đúng Area
            // ==========================================
            if (RouteData.DataTokens["area"] == null)
            {
                return RedirectToAction("Index", "AdminHome_65131708", new { area = "Admin_65131708" });
            }

            try
            {
                // ==========================================
                // THỐNG KÊ CƠ BẢN (Dựa trên SQL Schema)
                // ==========================================

                // 1. Tổng số đơn hàng
                ViewBag.TotalOrders = db.DonHangs.Count();

                // 2. Tổng doanh thu
                // SỬA LỖI: Trong SQL bạn lưu là N'Hoàn thành', không phải số "3"
                ViewBag.TotalRevenue = db.DonHangs
                    .Where(d => d.TrangThai == "Hoàn thành")
                    .Sum(d => (decimal?)d.TongTien) ?? 0;

                // 3. Tổng thành viên (Users)
                ViewBag.TotalUsers = db.Users.Count();

                // 4. Tổng sản phẩm (Nguyên liệu)
                ViewBag.TotalProducts = db.NguyenLieux.Count();

                // ==========================================
                // DỮ LIỆU MỚI NHẤT
                // ==========================================

                // Đơn hàng gần đây (Lấy 5 đơn mới nhất)
                ViewBag.RecentOrders = db.DonHangs
                    .OrderByDescending(d => d.NgayDatHang)
                    .Take(5)
                    .ToList();

                // Tin tức mới đăng (Lấy 5 bài mới nhất)
                ViewBag.RecentNews = db.TinTucs
                    .OrderByDescending(t => t.NgayDang)
                    .Take(5)
                    .ToList();

                // Sản phẩm mới (Lấy 5 nguyên liệu mới nhất)
                ViewBag.RecentProducts = db.NguyenLieux
                    .OrderByDescending(n => n.NguyenLieuID)
                    .Take(5)
                    .ToList();

                // ==========================================
                // TRẠNG THÁI CẦN XỬ LÝ
                // ==========================================

                // Đơn hàng chờ xử lý
                // SỬA LỖI: Trong SQL bạn lưu là N'Chờ xác nhận', không phải số "0"
                ViewBag.PendingOrders = db.DonHangs
                    .Count(d => d.TrangThai == "Chờ xác nhận");

                // Bài viết chờ duyệt
                // ĐÚNG: Trong SQL bảng TinTuc cột TrangThai là INT (0: Chờ, 1: Duyệt)
                ViewBag.PendingPosts = db.TinTucs
                    .Count(t => t.TrangThai == 0);

                return View();
            }
            catch (Exception ex)
            {
                // Ghi log lỗi nếu cần thiết
                ViewBag.Error = "Không thể tải dữ liệu dashboard: " + ex.Message;
                return View();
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