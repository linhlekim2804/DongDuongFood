using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Attributes;

namespace Project_65131708.Areas.Poster_65131708.Controllers
{
    public class HomePoster_65131708Controller : Controller
    {
        private Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // 1. FAILSAFE: Check Area Context
            var area = filterContext.RouteData.DataTokens["area"] as string;
            if (string.IsNullOrEmpty(area) || !area.Equals("Poster_65131708", StringComparison.OrdinalIgnoreCase))
            {
                filterContext.Result = RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
                return;
            }

            // 2. Check Authentication & Authorization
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

        // GET: HomePoster_65131708
        public ActionResult Index()
        {
            // (Check đã được xử lý bởi OnActionExecuting)

            // --- GET DASHBOARD STATS ---
            try
            {
                long userId = 0;
                if (Session["UserID"] != null) long.TryParse(Session["UserID"].ToString(), out userId);

                // 1. Stats
                ViewBag.TotalRecipes = db.MonAns.Count(x => x.NguoiTaoID == userId);
                ViewBag.TotalReviews = db.DanhGias.Count(x => x.MonAn.NguoiTaoID == userId);
                ViewBag.TotalNews = db.TinTucs.Count(x => x.NguoiDangID == userId);

                // 2. Activities Timeline (Recipes + News)
                var activities = new List<PosterActivityViewModel>();

                // Get recent recipes
                var recentRecipes = db.MonAns
                    .Where(m => m.NguoiTaoID == userId)
                    .OrderByDescending(m => m.NgayTao)
                    .Take(5)
                    .ToList();
            
                foreach (var item in recentRecipes)
                {
                    string status = "";
                    string statusClass = "";
                    string description = "Bạn đã thêm món mới";
                    string icon = "bi-egg-fried";
                    string color = "primary";

                    if (item.TrangThai == -1) // Deleted
                    {
                        status = "Đã xóa";
                        statusClass = "danger";
                        description = "Bạn đã xóa bài viết";
                        icon = "bi-trash";
                        color = "danger";
                    }
                    else if (item.TrangThai == 1)
                    {
                        status = "Đã duyệt";
                        statusClass = "success";
                    }
                    else 
                    {
                        status = "Chờ duyệt";
                        statusClass = "warning";
                    }

                    activities.Add(new PosterActivityViewModel
                    {
                        Time = item.NgayTao,
                        Type = "Recipe",
                        Description = description,
                        TargetName = item.TenMon,
                        Status = status,
                        StatusClass = statusClass,
                        Icon = icon,
                        Color = color
                    });
                }

                // Get recent news
                var recentNews = db.TinTucs
                    .Where(t => t.NguoiDangID == userId)
                    .OrderByDescending(t => t.NgayDang)
                    .Take(5)
                    .ToList();

                foreach (var item in recentNews)
                {
                    activities.Add(new PosterActivityViewModel
                    {
                        Time = item.NgayDang,
                        Type = "News",
                        Description = "Bạn đã đăng bài viết",
                        TargetName = item.TieuDe,
                        Status = item.TrangThai == 1 ? "Đã duyệt" : "Chờ duyệt",
                        StatusClass = item.TrangThai == 1 ? "success" : "warning",
                        Icon = "bi-newspaper",
                        Color = "info"
                    });
                }

                // Sort and Take top 10
                ViewBag.Activities = activities.OrderByDescending(x => x.Time).Take(10).ToList();
            }
            catch (Exception)
            {
                // Failsafe
                ViewBag.TotalRecipes = 0;
                ViewBag.TotalReviews = 0;
                ViewBag.TotalNews = 0;
                ViewBag.Activities = new List<PosterActivityViewModel>();
            }

            return View("~/Areas/Poster_65131708/Views/HomePoster_65131708/Index.cshtml");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }

    public class PosterActivityViewModel
    {
        public DateTime Time { get; set; }
        public string Type { get; set; }
        public string Description { get; set; } // "You added..."
        public string TargetName { get; set; } // "Salad..."
        public string Status { get; set; } // "Approved"
        public string StatusClass { get; set; } // "success/warning"
        public string Icon { get; set; } // "bi-start"
        public string Color { get; set; } // "primary"

        public string TimeDisplay
        {
            get
            {
                var diff = DateTime.Now - Time;
                if (diff.TotalMinutes < 1) return "Vừa xong";
                if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} phút trước";
                if (diff.TotalHours < 24) return $"{(int)diff.TotalHours} giờ trước";
                if (diff.TotalDays < 7) return $"{(int)diff.TotalDays} ngày trước";
                return Time.ToString("dd/MM/yyyy");
            }
        }
    }
}
