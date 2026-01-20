using System.Web.Mvc;

namespace Project_65131708.Areas.Poster_65131708
{
    public class Poster_65131708AreaRegistration : AreaRegistration 
    {
        public override string AreaName 
        {
            get 
            {
                return "Poster_65131708";
            }
        }

        public override void RegisterArea(AreaRegistrationContext context) 
        {
            context.MapRoute(
                "Poster_65131708_default",
                "Poster_65131708/{controller}/{action}/{id}",
                new { controller = "HomePoster_65131708", action = "Index", id = UrlParameter.Optional },
                new[] { "Project_65131708.Areas.Poster_65131708.Controllers", "Project_65131708.Areas.User_65131708.Controllers", "Project_65131708.Attributes" }
            );
        }
    }
}
