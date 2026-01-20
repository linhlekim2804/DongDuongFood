using System.Web.Mvc;

namespace Project_65131708.Areas.User_65131708
{
    public class User_65131708AreaRegistration : AreaRegistration 
    {
        public override string AreaName 
        {
            get 
            {
                return "User_65131708";
            }
        }

        public override void RegisterArea(AreaRegistrationContext context) 
        {
            context.MapRoute(
                "User_65131708_default",
                "User_65131708/{controller}/{action}/{id}",
                new { action = "Index", id = UrlParameter.Optional },
                new[] { "Project_65131708.Areas.User_65131708.Controllers" }
            );
        }
    }
}
