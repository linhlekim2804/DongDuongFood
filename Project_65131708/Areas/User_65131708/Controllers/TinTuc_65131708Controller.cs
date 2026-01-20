using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;
using System.Net.Mail;
using PagedList; 

namespace Project_65131708.Areas.User_65131708.Controllers
{
    public class TinTuc_65131708Controller : Controller
    {
        private Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();

        public ActionResult Index(string search, int? page)
        {
            var query = db.TinTucs.Include(t => t.User)
                          .Where(t => t.TrangThai == 1
                                   && !t.TieuDe.Contains("Bản nháp")
                                   && !t.MoTaNgan.Contains("chờ duyệt"));

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(t => t.TieuDe.Contains(search) || t.MoTaNgan.Contains(search));
                ViewBag.CurrentSearch = search;
            }

            query = query.OrderByDescending(t => t.NgayDang);

            int pageSize = 8;
            int pageNumber = (page ?? 1);

            return View("~/Areas/User_65131708/Views/TinTuc_65131708/Index.cshtml", query.ToPagedList(pageNumber, pageSize));
        }
        public ActionResult Details(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var tinTuc = db.TinTucs.Include(t => t.User).FirstOrDefault(t => t.TinTucID == id);

            if (tinTuc == null || tinTuc.TrangThai != 1)
            {
                return HttpNotFound();
            }

            tinTuc.LuotXem++;
            db.Entry(tinTuc).State = EntityState.Modified;
            db.SaveChanges();

            ViewBag.TinLienQuan = db.TinTucs
                .Where(t => t.TrangThai == 1 && t.TinTucID != id.Value)
                .OrderByDescending(t => t.NgayDang)
                .Take(4)
                .ToList();

            return View("~/Areas/User_65131708/Views/TinTuc_65131708/Details.cshtml", tinTuc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SendComment(long TinTucID, string YourName, string YourEmail, string CommentContent)
        {
            var tinTuc = db.TinTucs.Find(TinTucID);
            if (tinTuc == null) return RedirectToAction("Index");

            try
            {
                MailMessage mail = new MailMessage();
                mail.From = new MailAddress("linh.lk.65cntt@ntu.edu.vn"); 
                mail.To.Add("linh.lk.65cntt@ntu.edu.vn"); 
                mail.Subject = "[Bình Luận Mới] - " + tinTuc.TieuDe;
                mail.Body = $"<p><strong>Người gửi:</strong> {YourName} ({YourEmail})</p><p><strong>Nội dung:</strong></p><blockquote>{CommentContent}</blockquote>";
                mail.IsBodyHtml = true;

                SmtpClient smtp = new SmtpClient("smtp.gmail.com", 587);
                smtp.EnableSsl = true;
                smtp.UseDefaultCredentials = false;
                smtp.Credentials = new NetworkCredential("linh.lk.65cntt@ntu.edu.vn", "trsm cenk uzvn mdld"); // App Password

                smtp.Send(mail);
                TempData["Success"] = "Gửi bình luận thành công!";
            }
            catch (Exception)
            {
                TempData["Error"] = "Có lỗi khi gửi bình luận.";
            }
            return RedirectToAction("Details", new { id = TinTucID });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
