using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace Project_65131708.Areas.User_65131708.Controllers
{
    public class GioiThieu_65131708Controller : Controller
    {
        // GET: GioThieu_65131708
        public ActionResult GioiThieu()
        {
            return View("~/Areas/User_65131708/Views/GioiThieu_65131708/GioiThieu.cshtml");
        }
    }
}
