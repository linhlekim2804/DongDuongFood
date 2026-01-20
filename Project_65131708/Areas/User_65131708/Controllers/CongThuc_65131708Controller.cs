using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;

namespace Project_65131708.Areas.User_65131708.Controllers
{
    public class CongThuc_65131708Controller : Controller
    {
        private QLKDNLTPDD_65131708Entities db = new QLKDNLTPDD_65131708Entities();

        // GET: User_65131708/CongThuc_65131708
        public ActionResult Index(string search, long? loaiMonId, long? mucDoId)
        {
            var monAns = db.MonAns.Include(m => m.LoaiMon).Include(m => m.MucDo).Include(m => m.User)
                            .Where(m => m.TrangThai == 1); // Chỉ hiện món đã duyệt

            if (!string.IsNullOrEmpty(search))
            {
                monAns = monAns.Where(m => m.TenMon.Contains(search));
            }

            if (loaiMonId.HasValue)
            {
                monAns = monAns.Where(m => m.LoaiMonID == loaiMonId);
            }

            if (mucDoId.HasValue)
            {
                monAns = monAns.Where(m => m.MucDoID == mucDoId);
            }

            ViewBag.LoaiMons = db.LoaiMons.ToList();
            ViewBag.MucDos = db.MucDoes.ToList();

            return View("~/Areas/User_65131708/Views/CongThuc_65131708/Index.cshtml", monAns.OrderByDescending(m => m.NgayTao).ToList());
        }

        // GET: User_65131708/CongThuc_65131708/Details/5
        public ActionResult Details(long? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            MonAn monAn = db.MonAns.Find(id);
            if (monAn == null)
            {
                return HttpNotFound();
            }

            // Tăng lượt xem
            try
            {
                db.Database.ExecuteSqlCommand("UPDATE MonAn SET LuotXem = ISNULL(LuotXem, 0) + 1 WHERE MonAnID = @p0", id);
                // Reload entity để cập nhật lượt xem mới nếu cần, hoặc bỏ qua để tối ưu
                db.Entry(monAn).Reload(); 
            }
            catch { }

            return View("~/Areas/User_65131708/Views/CongThuc_65131708/Details.cshtml", monAn);
        }

        public ActionResult Create()
        {
            if (Session["UserID"] == null)
            {
                 return RedirectToAction("Login", "TaiKhoan_65131708", new { area = "" });
            }
            ViewBag.LoaiMonID = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai");
            ViewBag.MucDoID = new SelectList(db.MucDoes, "MucDoID", "TenMucDo");
            return View("~/Areas/User_65131708/Views/CongThuc_65131708/Create.cshtml");
        }

        // POST: User_65131708/CongThuc_65131708/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult Create([Bind(Include = "MonAnID,TenMon,MoTa,HinhAnh,VideoURL,KhauPhan,ThoiGianNau,MucDoID,LoaiMonID")] MonAn monAn, HttpPostedFileBase hinhAnhUpload)
        {
            if (Session["UserID"] == null)
            {
                return RedirectToAction("Login", "TaiKhoan_65131708", new { area = "" });
            }

            if (ModelState.IsValid)
            {
                try 
                {
                    monAn.NguoiTaoID = long.Parse(Session["UserID"].ToString());
                    monAn.NgayTao = DateTime.Now;
                    monAn.TrangThai = 0; // Chờ duyệt
                    monAn.LuotXem = 0;

                    if (hinhAnhUpload != null && hinhAnhUpload.ContentLength > 0)
                    {
                        string fileName = System.IO.Path.GetFileName(hinhAnhUpload.FileName);
                        string path = System.IO.Path.Combine(Server.MapPath("~/Images/"), fileName);
                        hinhAnhUpload.SaveAs(path);
                        monAn.HinhAnh = fileName;
                    }
                    else
                    {
                        monAn.HinhAnh = "default.jpg";
                    }

                    db.MonAns.Add(monAn);
                    db.SaveChanges();
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi khi lưu món ăn: " + ex.Message);
                }
            }

            ViewBag.LoaiMonID = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai", monAn.LoaiMonID);
            ViewBag.MucDoID = new SelectList(db.MucDoes, "MucDoID", "TenMucDo", monAn.MucDoID);
            return View("~/Areas/User_65131708/Views/CongThuc_65131708/Create.cshtml", monAn);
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
