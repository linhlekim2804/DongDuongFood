using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace Project_65131708
{
    /// <summary>
    /// Global Authorization Filter để kiểm tra quyền truy cập vào Admin và Poster areas
    /// </summary>
    public class AreaAuthorize_65131708Filter : IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationContext filterContext)
        {
            // Lấy area name từ RouteData
            var area = filterContext.RouteData.DataTokens["area"] as string;
            
            // Chỉ kiểm tra nếu là Admin hoặc Poster area
            if (string.IsNullOrEmpty(area) || 
                (!area.Equals("Admin_65131708", StringComparison.OrdinalIgnoreCase) && 
                 !area.Equals("Poster_65131708", StringComparison.OrdinalIgnoreCase)))
            {
                return; // Không cần kiểm tra cho User area hoặc main area
            }

            var session = filterContext.HttpContext.Session;
            var userRole = session?["UserRole"] as string;
            var userID = session?["UserID"];

            // ========================================================
            // KIỂM TRA ADMIN AREA
            // ========================================================
            if (area.Equals("Admin_65131708", StringComparison.OrdinalIgnoreCase))
            {
                // Chưa đăng nhập → Redirect về Admin Login
                if (userID == null)
                {
                    filterContext.Result = new RedirectToRouteResult(
                        new RouteValueDictionary(new
                        {
                            controller = "TaiKhoan_65131708",
                            action = "LoginAdmin",
                            area = ""
                        })
                    );
                    return;
                }

                // Đã đăng nhập nhưng không phải Admin
                if (!string.Equals(userRole, "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    // Nếu là Poster → Chuyển về Poster area tương ứng
                    if (string.Equals(userRole, "Poster", StringComparison.OrdinalIgnoreCase))
                    {
                        var controller = filterContext.RouteData.Values["controller"] as string;
                        
                        // Map Admin controller sang Poster controller tương ứng
                        if (controller != null && controller.Contains("QuanLyCongThuc"))
                        {
                            filterContext.Result = new RedirectToRouteResult(
                                new RouteValueDictionary(new
                                {
                                    controller = "QuanLyCongThucPoster_65131708",
                                    action = "Index",
                                    area = "Poster_65131708"
                                })
                            );
                        }
                        else
                        {
                            filterContext.Result = new RedirectToRouteResult(
                                new RouteValueDictionary(new
                                {
                                    controller = "PosterHome_65131708",
                                    action = "Index",
                                    area = "Poster_65131708"
                                })
                            );
                        }
                        return;
                    }

                    // User khác → Chuyển về User Home
                    filterContext.HttpContext.Session["ErrorMessage"] = "Bạn không có quyền truy cập vào trang quản trị!";
                    filterContext.Result = new RedirectToRouteResult(
                        new RouteValueDictionary(new
                        {
                            controller = "Home_65131708",
                            action = "Index",
                            area = "User_65131708"
                        })
                    );
                    return;
                }
            }

            // ========================================================
            // KIỂM TRA POSTER AREA
            // ========================================================
            if (area.Equals("Poster_65131708", StringComparison.OrdinalIgnoreCase))
            {
                // Chưa đăng nhập → Redirect về Admin Login
                if (userID == null)
                {
                    filterContext.Result = new RedirectToRouteResult(
                        new RouteValueDictionary(new
                        {
                            controller = "TaiKhoan_65131708",
                            action = "LoginAdmin",
                            area = ""
                        })
                    );
                    return;
                }

                // Đã đăng nhập nhưng không phải Poster hoặc Admin
                if (!string.Equals(userRole, "Poster", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(userRole, "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    filterContext.HttpContext.Session["ErrorMessage"] = "Bạn không có quyền truy cập vào trang Poster!";
                    filterContext.Result = new RedirectToRouteResult(
                        new RouteValueDictionary(new
                        {
                            controller = "Home_65131708",
                            action = "Index",
                            area = "User_65131708"
                        })
                    );
                    return;
                }
            }
        }
    }

    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            
            // Thêm Global Authorization Filter để kiểm tra quyền truy cập areas
            filters.Add(new AreaAuthorize_65131708Filter());
        }
    }
}
