using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace Project_65131708
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");
            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { area = "User_65131708", controller = "Home_65131708", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "Project_65131708.Controllers", "Project_65131708.Areas.User_65131708.Controllers" }
            );

        }
    }
}
