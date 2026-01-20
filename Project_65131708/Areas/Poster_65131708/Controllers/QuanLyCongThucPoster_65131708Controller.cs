using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;
using Project_65131708.Attributes;
using PagedList;

namespace Project_65131708.Areas.Poster_65131708.Controllers
{
    public class QuanLyCongThucPoster_65131708Controller : Controller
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

        // Helper l?y UserID hi?n t?i
        private long? CurrentUserID
        {
            get
            {
                if (Session["UserID"] != null && long.TryParse(Session["UserID"].ToString(), out long id))
                    return id;
                return null;
            }
        }

        public ActionResult Index(string search, string statusFilter, int? loaiMonID, int? mucDoID, int? page)
        {
           

            long? uid = CurrentUserID;
            if (uid == null) return RedirectToAction("Login", "TaiKhoan_65131708", new { area = "" });

            var query = db.MonAns
                .Include(m => m.LoaiMon)
                .Include(m => m.MucDo)
                .Where(m => m.NguoiTaoID == uid && m.TrangThai != -1);

            // 3. SQL Filters
            if (!string.IsNullOrEmpty(statusFilter))
            {
                int status = int.Parse(statusFilter);
                query = query.Where(m => m.TrangThai == status);
            }
            if (loaiMonID.HasValue) query = query.Where(m => m.LoaiMonID == loaiMonID);
            if (mucDoID.HasValue) query = query.Where(m => m.MucDoID == mucDoID);

            // Pre-filter Search (SQL Contains)
            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(m => m.TenMon.Contains(search));
            }

            // Ordering
            query = query.OrderByDescending(m => m.NgayTao);

            // 4. Execute to List for In-Memory Regex
            var resultList = query.ToList();

            // 5. In-Memory Refinement: Token-based Search (More robust than Regex)
            if (!string.IsNullOrEmpty(search))
            {
                char[] delimiters = { ' ', '.', ',', ':', ';', '!', '?', '-', '_', '(', ')', '[', ']', '{', '}', '"', '\'', '\t', '\n', '\r' };
                resultList = resultList.Where(m => 
                    m.TenMon.Split(delimiters, StringSplitOptions.RemoveEmptyEntries)
                           .Any(word => word.Equals(search, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            // 6. ViewBags
            ViewBag.LoaiMonList = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai", loaiMonID);
            ViewBag.MucDoList = new SelectList(db.MucDoes, "MucDoID", "TenMucDo", mucDoID);
            ViewBag.CurrentStatus = statusFilter;
            ViewBag.CurrentLoaiMon = loaiMonID;
            ViewBag.CurrentMucDo = mucDoID;

            int pageSize = 5;
            int pageNumber = (page ?? 1);

            return View(resultList.ToPagedList(pageNumber, pageSize));
        }

        // ====================================================================
        // GET: Details
        // ====================================================================
        public ActionResult Details(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            // Ch? xem du?c bài c?a mình
            var monAn = db.MonAns
                .Include(m => m.MonAn_NguyenLieu.Select(nl => nl.NguyenLieu))
                .Include(m => m.CongThucs)
                .FirstOrDefault(m => m.MonAnID == id && m.NguoiTaoID == CurrentUserID);

            if (monAn == null) return HttpNotFound();

            // =========================================================
            // ?? LOGIC KI?M TRA QUY?NÐÁNH GIÁ - MÓN AN (POSTER) ??
            // =========================================================
            bool isUserLoggedIn = Session["UserID"] != null;
            ViewBag.HasPurchased = isUserLoggedIn; // Poster dã login thì du?c dánh giá
            // =========================================================

            return View(monAn);
        }

        // ====================================================================
        // CREATE
        // ====================================================================
        public ActionResult Create()
        {

            ViewBag.NguyenLieuList = new SelectList(db.NguyenLieux.OrderBy(n => n.TenNguyenLieu), "NguyenLieuID", "TenNguyenLieu");
            ViewBag.LoaiMonID = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai");
            ViewBag.MucDoID = new SelectList(db.MucDoes, "MucDoID", "TenMucDo");
            var monAn = new MonAn();
            monAn.CongThucs = new List<CongThuc>();
            monAn.MonAn_NguyenLieu = new List<MonAn_NguyenLieu>();
            return View(monAn);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(MonAn monAn, HttpPostedFileBase HinhAnhUpload,
                                   int[] nguyenLieuIDs, string[] tenNguyenLieus, string[] soLuongs,
                                   string[] buocCongThucs, string[] donVis)
        {

            ModelState.Remove("NguoiTaoID");

            if (ModelState.IsValid)
            {
                // 1. X? lý hình ?nh
                if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                {
                    string fileName = Path.GetFileName(HinhAnhUpload.FileName);
                    string path = Path.Combine(Server.MapPath("~/Images/"), fileName);
                    HinhAnhUpload.SaveAs(path);
                    monAn.HinhAnh = fileName;
                }

                monAn.NguoiTaoID = CurrentUserID;
                monAn.NgayTao = DateTime.Now;
                monAn.LuotXem = 0;
                monAn.TrangThai = 0;

                db.MonAns.Add(monAn);
                db.SaveChanges(); 

                #region X? lý Nguyên Li?u & Công Th?c
                if (soLuongs != null)
                {
                    for (int i = 0; i < soLuongs.Length; i++)
                    {
                        string tenNL = (tenNguyenLieus != null && i < tenNguyenLieus.Length) ? tenNguyenLieus[i] : null;
                        int? idNL = (nguyenLieuIDs != null && i < nguyenLieuIDs.Length) ? (int?)nguyenLieuIDs[i] : null;

                        if (decimal.TryParse(soLuongs[i], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal sl))
                        {
                            int finalID = 0;
                            string dv = (donVis != null && i < donVis.Length) ? donVis[i] : null;

                            if (!string.IsNullOrEmpty(tenNL))
                            {
                                var existing = db.NguyenLieux.FirstOrDefault(n => n.TenNguyenLieu == tenNL && n.DonVi == dv);
                                if (existing == null)
                                {
                                    // L?y danh m?c m?c d?nh (d?u tiên) d? tránh l?i FK
                                    var defaultCat = db.DanhMucNguyenLieux.FirstOrDefault();
                                    long catID = defaultCat != null ? defaultCat.DanhMucID : 1; 

                                    var newNL = new NguyenLieu { 
                                        TenNguyenLieu = tenNL, 
                                        DonVi = dv, 
                                        NgayTao = DateTime.Now,
                                        DanhMucID = catID // Thêm dòng này d? fix l?i
                                    };
                                    db.NguyenLieux.Add(newNL); db.SaveChanges();
                                    finalID = (int)newNL.NguyenLieuID;
                                }
                                else finalID = (int)existing.NguyenLieuID;
                            }
                            else if (idNL.HasValue) finalID = idNL.Value;

                            if (finalID > 0) db.MonAn_NguyenLieu.Add(new MonAn_NguyenLieu { MonAnID = monAn.MonAnID, NguyenLieuID = finalID, SoLuong = sl });
                        }
                    }
                }
                if (buocCongThucs != null)
                {
                    for (int i = 0; i < buocCongThucs.Length; i++)
                    {
                        if (!string.IsNullOrWhiteSpace(buocCongThucs[i]))
                            db.CongThucs.Add(new CongThuc { MonAnID = monAn.MonAnID, MoTa = buocCongThucs[i], BuocSo = i + 1 });
                    }
                }
                #endregion

                db.SaveChanges();

                // 4. GỬI THÔNG BÁO CHO ADMIN
                string posterName = Session["HoTen"] as string ?? Session["Username"] as string ?? "Một Poster";
                string tieuDe = "Món mới chờ duyệt";
                string noiDung = $"Bếp của <strong>{posterName}</strong> vừa lên món <strong>{monAn.TenMon}</strong> siêu hấp dẫn. Admin nếm thử và duyệt ngay nha! 😋🥘";
                string link = Url.Action("Details", "QuanLyCongThuc_65131708", new { id = monAn.MonAnID, area = "Admin_65131708" }, Request.Url.Scheme);

                GuiThongBaoChoAdmin(db, tieuDe, noiDung, "DuyetBai", link);
                db.SaveChanges(); // Save notification

                TempData["Success"] = "Ðăng bài thành công! Vui lòng chờ Admin duyệt.";
                return RedirectToAction("Index");
            }

            ViewBag.NguyenLieuList = new SelectList(db.NguyenLieux, "NguyenLieuID", "TenNguyenLieu");
            ViewBag.LoaiMonID = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai", monAn.LoaiMonID);
            ViewBag.MucDoID = new SelectList(db.MucDoes, "MucDoID", "TenMucDo", monAn.MucDoID);
            return View(monAn);
        }


        // ====================================================================
        // GET: EDIT
        // ====================================================================
        public ActionResult Edit(long id)
        {
            var monAn = db.MonAns
             .Include(m => m.MonAn_NguyenLieu.Select(x => x.NguyenLieu))
             .Include(m => m.User)
             .Include(m => m.CongThucs)
             .FirstOrDefault(m => m.MonAnID == id);

            if (monAn == null) return HttpNotFound();

            string currentUserRole = Session["UserRole"] as string;
            long? currentUserID = Session["UserID"] as long?;

            if (monAn.NguoiTaoID != currentUserID)
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden, "Bạn không có quyền sửa món ăn này.");
            }

            ViewBag.NguyenLieuList = new SelectList(db.NguyenLieux.OrderBy(n => n.TenNguyenLieu), "NguyenLieuID", "TenNguyenLieu");
            ViewBag.LoaiMonID = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai", monAn.LoaiMonID);
            ViewBag.MucDoID = new SelectList(db.MucDoes, "MucDoID", "TenMucDo", monAn.MucDoID);

            return View(monAn);
        }

        // POST: EDIT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(MonAn monAn, HttpPostedFileBase HinhAnhUpload,
                                 int[] nguyenLieuIDs, string[] tenNguyenLieus, string[] soLuongs,
                                 string[] buocCongThucs, string[] donVis)
        {
            string currentUserRole = Session["UserRole"] as string;
            long? currentUserID = Session["UserID"] as long?;
            var monAnGoc = db.MonAns.AsNoTracking().FirstOrDefault(m => m.MonAnID == monAn.MonAnID);

            if (monAnGoc.NguoiTaoID != currentUserID)
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden, "Bạn không có quyền thực hiện hành động này.");
            }

            if (monAnGoc != null)
            {
                if (HinhAnhUpload == null || HinhAnhUpload.ContentLength == 0)
                {
                    monAn.HinhAnh = monAnGoc.HinhAnh;
                }
                monAn.NguoiTaoID = monAnGoc.NguoiTaoID;
                monAn.LuotXem = monAnGoc.LuotXem;
            }

            if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
            {
                var fileName = System.IO.Path.GetFileName(HinhAnhUpload.FileName);
                var path = System.IO.Path.Combine(Server.MapPath("~/Images"), fileName);
                HinhAnhUpload.SaveAs(path);
                monAn.HinhAnh = fileName;
            }

            if (ModelState.IsValid)
            {


                #region Xử lý Nguyên Liệu
                var nguyenLieuCu = db.MonAn_NguyenLieu.Where(m => m.MonAnID == monAn.MonAnID);
                db.MonAn_NguyenLieu.RemoveRange(nguyenLieuCu);
                if (soLuongs != null)
                {
                    for (int i = 0; i < soLuongs.Length; i++)
                    {
                        string tenNguyenLieu = null;
                        int? idNguyenLieu = null;
                        if (tenNguyenLieus != null && i < tenNguyenLieus.Length && !string.IsNullOrWhiteSpace(tenNguyenLieus[i]))
                        {
                            tenNguyenLieu = tenNguyenLieus[i].Trim();
                        }
                        else if (nguyenLieuIDs != null && i < nguyenLieuIDs.Length)
                        {
                            idNguyenLieu = nguyenLieuIDs[i];
                        }

                        if (decimal.TryParse(soLuongs[i], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal soLuongDecimal))
                        {
                            int nguyenLieuIDThucTe = 0;
                            string donVi = (donVis != null && i < donVis.Length) ? donVis[i] : null;
                            if (!string.IsNullOrEmpty(tenNguyenLieu))
                            {
                                var tonTai = db.NguyenLieux.FirstOrDefault(n => n.TenNguyenLieu == tenNguyenLieu && n.DonVi == donVi);
                                if (tonTai == null)
                                {
                                    // L?y danh m?c m?c d?nh
                                    var defaultCat = db.DanhMucNguyenLieux.FirstOrDefault();
                                    long catID = defaultCat != null ? defaultCat.DanhMucID : 1;

                                    var nlMoi = new NguyenLieu { 
                                        TenNguyenLieu = tenNguyenLieu, 
                                        DonVi = donVi, 
                                        NgayTao = DateTime.Now,
                                        DanhMucID = catID
                                    };
                                    db.NguyenLieux.Add(nlMoi);
                                    db.SaveChanges();
                                    nguyenLieuIDThucTe = (int)nlMoi.NguyenLieuID;
                                }
                                else
                                {
                                    nguyenLieuIDThucTe = (int)tonTai.NguyenLieuID;
                                }
                            }
                            else if (idNguyenLieu.HasValue)
                            {
                                nguyenLieuIDThucTe = idNguyenLieu.Value;
                            }

                            if (nguyenLieuIDThucTe > 0)
                            {
                                var nlMoiMon = new MonAn_NguyenLieu
                                {
                                    MonAnID = monAn.MonAnID,
                                    NguyenLieuID = nguyenLieuIDThucTe,
                                    SoLuong = soLuongDecimal
                                };
                                db.MonAn_NguyenLieu.Add(nlMoiMon);
                            }
                        }
                    }
                }
                #endregion

                #region Xử lý Công Thức
                var congThucCu = db.CongThucs.Where(m => m.MonAnID == monAn.MonAnID);
                db.CongThucs.RemoveRange(congThucCu);
                if (buocCongThucs != null)
                {
                    for (int i = 0; i < buocCongThucs.Length; i++)
                    {
                        if (!string.IsNullOrWhiteSpace(buocCongThucs[i]))
                        {
                            var ctMoi = new CongThuc
                            {
                                MonAnID = monAn.MonAnID,
                                MoTa = buocCongThucs[i],
                                BuocSo = i + 1
                            };
                            db.CongThucs.Add(ctMoi);
                        }
                    }
                }
                #endregion

                if (monAn.TrangThai == 0)
                {
                    // 4. GỬI THÔNG BÁO CHO ADMIN
                    string posterName = Session["HoTen"] as string ?? Session["Username"] as string ?? "Một Poster";

                    string tieuDe = "Cập nhật món ăn";

                    string noiDung = $"Bếp trưởng <strong>{posterName}</strong> vừa điều chỉnh công thức món <strong>{monAn.TenMon}</strong>. Admin kiểm tra lại nhé! 📝👨‍🍳";

                    // Link trỏ về trang chi tiết Admin để Admin duyệt
                    string link = Url.Action("Details", "QuanLyCongThuc_65131708", new { id = monAn.MonAnID, area = "Admin_65131708" }, Request.Url.Scheme);
                    GuiThongBaoChoAdmin(db, tieuDe, noiDung, "DuyetBai", link);
                }

                db.Entry(monAn).State = System.Data.Entity.EntityState.Modified;
                db.Entry(monAn).Property(x => x.NgayTao).IsModified = false;
                db.Entry(monAn).Property(x => x.NguoiTaoID).IsModified = false;
                db.Entry(monAn).Property(x => x.LuotXem).IsModified = false;

                if (currentUserRole != "Admin")
                {
                    monAn.TrangThai = 0;
                }
                else
                {
                    db.Entry(monAn).Property(x => x.TrangThai).IsModified = false;
                }

                db.SaveChanges();

                if (monAn.TrangThai == 0)
                {
                    TempData["ReviewSuccess"] = "Cập nhật thành công! Món ăn đã được gửi lại để chờ Admin duyệt.";
                    return RedirectToAction(currentUserRole == "Poster" ? "Index" : "Index");
                }

                return RedirectToAction("Details", new { id = monAn.MonAnID });
            }

            ViewBag.NguyenLieuList = new SelectList(db.NguyenLieux.OrderBy(n => n.TenNguyenLieu), "NguyenLieuID", "TenNguyenLieu");
            ViewBag.LoaiMonID = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai", monAn.LoaiMonID);
            ViewBag.MucDoID = new SelectList(db.MucDoes, "MucDoID", "TenMucDo", monAn.MucDoID);
            return View(monAn);
        }

        // ====================================================================
        // DELETE
        // ====================================================================
        public ActionResult Delete(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var item = db.MonAns.FirstOrDefault(m => m.MonAnID == id && m.NguoiTaoID == CurrentUserID);
            if (item == null) return HttpNotFound();

            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(long id)
        {
            var item = db.MonAns.FirstOrDefault(m => m.MonAnID == id && m.NguoiTaoID == CurrentUserID);
            if (item == null) return HttpNotFound();

            item.TrangThai = -1;
            item.NgayTao = DateTime.Now; 
            db.Entry(item).State = System.Data.Entity.EntityState.Modified;
            db.SaveChanges();

            TempData["Success"] = "Ðã xóa bài viết.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleVisibility(int id)
        {
            var monAn = db.MonAns.FirstOrDefault(m => m.MonAnID == id && m.NguoiTaoID == CurrentUserID);
            if (monAn != null)
            {
                if (monAn.TrangThai == 1) monAn.TrangThai = 3;
                else if (monAn.TrangThai == 3) monAn.TrangThai = 1;

                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // ====================================================================
        // HELPER LOGIC THÔNG BÁO (PRIVATE)
        // ====================================================================
        private void TaoThongBao(Project_65131708.Models.QLKDNLTPDD_65131708Entities dbContext, long maNguoiNhan, string tieuDe, string noiDung, string loaiThongBao, string LienKet = null)
        {
            var thongBao = new ThongBao 
            { 
                UserID = maNguoiNhan, 
                TieuDe = tieuDe, 
                NoiDung = noiDung, 
                LoaiThongBao = loaiThongBao, 
                LienKet = LienKet, 
                DaDoc = false, 
                NgayTao = DateTime.Now 
            };
            dbContext.ThongBaos.Add(thongBao);
        }

        private void GuiThongBaoChoAdmin(Project_65131708.Models.QLKDNLTPDD_65131708Entities dbContext, string tieuDe, string noiDung, string loaiThongBao, string linkUrl = null)
        {
            var admins = dbContext.Users.Where(u => u.Role.RoleName.Contains("Admin") || u.Role.RoleName.Contains("Quản")).Select(u => u.UserID).ToList();
            foreach (var id in admins) 
            { 
                TaoThongBao(dbContext, id, tieuDe, noiDung, loaiThongBao, linkUrl); 
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
