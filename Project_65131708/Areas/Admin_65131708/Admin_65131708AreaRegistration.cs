using System.Web.Mvc;

namespace Project_65131708.Areas.Admin_65131708
{
    public class Admin_65131708AreaRegistration : AreaRegistration 
    {
        public override string AreaName 
        {
            get 
            {
                return "Admin_65131708";
            }
        }

        public override void RegisterArea(AreaRegistrationContext context) 
        {
            context.MapRoute(
                "Admin_65131708_default",
                "Admin_65131708/{controller}/{action}/{id}",
                new { controller = "AdminHome_65131708", action = "Index", id = UrlParameter.Optional },
                new[] { "Project_65131708.Areas.Admin_65131708.Controllers", "Project_65131708.Areas.User_65131708.Controllers", "Project_65131708.Controllers" }
            );
        }
    }
}