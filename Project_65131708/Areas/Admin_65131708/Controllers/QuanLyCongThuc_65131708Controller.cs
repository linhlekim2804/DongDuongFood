using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;
using Project_65131708.Controllers;

namespace Project_65131708.Areas.Admin_65131708.Controllers
{
    public class QuanLyCongThuc_65131708Controller : Controller
    {
        private Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            string role = Session["UserRole"] as string;
            if (Session["UserID"] != null && !string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase))
                {
                    filterContext.Result = RedirectToAction("Index", "QuanLyCongThucPoster_65131708", new { area = "Poster_65131708" });
                    return;
                }

                filterContext.Result = RedirectToAction("Index", "AdminHome_65131708", new { area = "Admin_65131708" });
                return;
            }

            base.OnActionExecuting(filterContext);
        }

        // ====================================================================
        // GET: QuanLyCongThuc_65131708/Index (Trang quản lý dành cho Admin)
        // ====================================================================
        public ActionResult Index(string statusFilter, int? loaiMonID, int? mucDoID, string hotFilter)
        {
            // 1. Kiểm tra quyền Admin
            // 1. Kiểm tra quyền Admin
            if (Session["UserRole"] as string != "Admin")
            {
                ViewBag.LoaiMonList = new SelectList(new List<LoaiMon>(), "LoaiMonID", "TenLoai");
                ViewBag.MucDoList = new SelectList(new List<MucDo>(), "MucDoID", "TenMucDo");
                return View(new List<MonAn>());
            }

            // 2. Lấy danh sách kèm thông tin liên quan
            var query = db.MonAns
                .Include(m => m.User)
                .Include(m => m.LoaiMon)
                .Include(m => m.MucDo)
                .AsQueryable();

            // 3.1. Lọc theo trạng thái (0: Chờ duyệt, 1: Đã duyệt, 2: Từ chối)
            if (!string.IsNullOrEmpty(statusFilter))
            {
                int status = int.Parse(statusFilter);
                query = query.Where(m => m.TrangThai == status);
            }

            // 3.2. Lọc theo Loại Món (Dựa trên Model LoaiMon)
            if (loaiMonID.HasValue)
            {
                query = query.Where(m => m.LoaiMonID == loaiMonID);
            }

            // 3.3. Lọc theo Mức Độ (Dựa trên Model MucDo)
            if (mucDoID.HasValue)
            {
                query = query.Where(m => m.MucDoID == mucDoID);
            }

            // 3.4. Lọc theo HOT (dựa trên số lượt xem)
            if (!string.IsNullOrEmpty(hotFilter))
            {
                if (hotFilter == "hot")
                {
                    // HOT: >= 50 lượt xem
                    query = query.Where(m => m.LuotXem >= 50);
                }
                else if (hotFilter == "very_hot")
                {
                    // Siêu HOT: >= 100 lượt xem
                    query = query.Where(m => m.LuotXem >= 100);
                }
                else if (hotFilter == "trending")
                {
                    // Đang trending: >= 20 lượt xem
                    query = query.Where(m => m.LuotXem >= 20);
                }
            }

            // 4. Sắp xếp: Ưu tiên "Chờ duyệt" (0) lên đầu, sau đó đến ID mới nhất
            // Nếu lọc HOT thì sắp xếp theo lượt xem giảm dần
            if (!string.IsNullOrEmpty(hotFilter))
            {
                var listMonAn = query.OrderByDescending(m => m.LuotXem)
                    .ThenByDescending(m => m.MonAnID)
                    .ToList();
                
                // Lưu thông tin sorted để hiển thị
                ViewBag.CurrentHotFilter = hotFilter;
                ViewBag.LoaiMonList = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai", loaiMonID);
                ViewBag.MucDoList = new SelectList(db.MucDoes, "MucDoID", "TenMucDo", mucDoID);
                ViewBag.CurrentStatus = statusFilter;
                ViewBag.CurrentLoaiMon = loaiMonID;
                ViewBag.CurrentMucDo = mucDoID;
                
                return View(listMonAn);
            }
            else
            {
                var listMonAn = query.OrderBy(m => m.TrangThai)
                    .ThenByDescending(m => m.MonAnID)
                    .ToList();

                // 5. Chuẩn bị dữ liệu cho DropdownList lọc bên View
                ViewBag.LoaiMonList = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai", loaiMonID);
                ViewBag.MucDoList = new SelectList(db.MucDoes, "MucDoID", "TenMucDo", mucDoID);

                // Lưu lại giá trị đã chọn để giữ trạng thái sau khi reload trang
                ViewBag.CurrentStatus = statusFilter;
                ViewBag.CurrentLoaiMon = loaiMonID;
                ViewBag.CurrentMucDo = mucDoID;
                ViewBag.CurrentHotFilter = "";

                return View(listMonAn);
            }
        }

        // ====================================================================
        // GET: Details
        // ====================================================================
        public ActionResult Details(int? id)
        {
            var monAn = db.MonAns
             .Include(m => m.User)
             .Include(m => m.LoaiMon)
             .Include(m => m.MucDo)
             .Include(m => m.MonAn_NguyenLieu.Select(nl => nl.NguyenLieu))
             .Include(m => m.CongThucs)
             .Include(m => m.DanhGias.Select(dg => dg.User))
             .FirstOrDefault(m => m.MonAnID == id);

            if (monAn == null)
            {
                return HttpNotFound();
            }

            // =========================================================
            // 🔥 LOGIC KIỂM TRA QUYỀN ĐÁNH GIÁ - MÓN ĂN (ADMIN) 🔥
            // =========================================================
            bool isUserLoggedIn = Session["UserID"] != null;
            ViewBag.HasPurchased = isUserLoggedIn; // Admin đã login thì được đánh giá
            // =========================================================

            // Tăng lượt xem
            monAn.LuotXem = (monAn.LuotXem ?? 0) + 1;
            db.Entry(monAn).State = System.Data.Entity.EntityState.Modified;
            db.Entry(monAn).Property(x => x.NgayTao).IsModified = false;

            db.SaveChanges();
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

            if (currentUserRole != "Admin" && currentUserRole != "Poster" && monAn.NguoiTaoID != currentUserID)
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden, "Bạn không có quyền sửa món ăn này.");
            }

            ViewBag.NguyenLieuList = new SelectList(db.NguyenLieux.OrderBy(n => n.TenNguyenLieu), "NguyenLieuID", "TenNguyenLieu");
            ViewBag.LoaiMonList = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai", monAn.LoaiMonID);
            ViewBag.MucDoList = new SelectList(db.MucDoes, "MucDoID", "TenMucDo", monAn.MucDoID);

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

            if (currentUserRole != "Admin" && currentUserRole != "Poster" && monAnGoc.NguoiTaoID != currentUserID)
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
                db.Entry(monAn).State = System.Data.Entity.EntityState.Modified;
                db.Entry(monAn).Property(x => x.NgayTao).IsModified = false;
                db.Entry(monAn).Property(x => x.NguoiTaoID).IsModified = false;
                db.Entry(monAn).Property(x => x.LuotXem).IsModified = false;

                if (currentUserRole != "Admin")
                {
                    monAn.TrangThai = 0; // Sửa xong phải duyệt lại nếu không phải Admin
                }
                else
                {
                    db.Entry(monAn).Property(x => x.TrangThai).IsModified = false;
                }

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
                                    var nlMoi = new NguyenLieu { TenNguyenLieu = tenNguyenLieu, DonVi = donVi, NgayTao = DateTime.Now };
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
                    string posterName = Session["Username"] as string ?? "Một Poster";
                    string tieuDe = "Bài đăng chờ duyệt lại";
                    string noiDung = $"{posterName} vừa cập nhật món '{monAn.TenMon}' và đang chờ bạn duyệt lại.";
                    string link = Url.Action("Details", "QuanLyCongThuc_65131708", new { id = monAn.MonAnID }, Request.Url.Scheme);
                    ThongBaos_65131708Controller.GuiThongBaoChoAdmin(db, tieuDe, noiDung, "DuyetBai", link);
                }

                db.SaveChanges();

                // Thông báo dựa trên role, không phải TrangThai
                if (currentUserRole != "Admin")
                {
                    TempData["ReviewSuccess"] = "Cập nhật thành công! Món ăn đã được gửi lại để chờ Admin duyệt.";
                }
                else
                {
                    TempData["Success"] = "Món ăn đã được cập nhật thành công!";
                }
                
                return RedirectToAction("Index");
            }

            ViewBag.NguyenLieuList = new SelectList(db.NguyenLieux.OrderBy(n => n.TenNguyenLieu), "NguyenLieuID", "TenNguyenLieu");
            ViewBag.LoaiMonList = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai", monAn.LoaiMonID);
            ViewBag.MucDoList = new SelectList(db.MucDoes, "MucDoID", "TenMucDo", monAn.MucDoID);
            return View(monAn);
        }

        // ====================================================================
        // GET: CREATE
        // ====================================================================
        public ActionResult Create()
        {
            ViewBag.NguyenLieuList = new SelectList(db.NguyenLieux.OrderBy(n => n.TenNguyenLieu), "NguyenLieuID", "TenNguyenLieu");
            ViewBag.LoaiMonList = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai");
            ViewBag.MucDoList = new SelectList(db.MucDoes, "MucDoID", "TenMucDo");

            return View(new MonAn());
        }

        // POST: CREATE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(MonAn monAn, HttpPostedFileBase HinhAnhUpload,
                                   int[] nguyenLieuIDs, string[] tenNguyenLieus, string[] soLuongs,
                                   string[] buocCongThucs, string[] donVis)
        {

            ModelState.Remove("NguoiTaoID");

            if (ModelState.IsValid)
            {
                if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                {
                    string fileName = Path.GetFileName(HinhAnhUpload.FileName);
                    string path = Path.Combine(Server.MapPath("~/Images/"), fileName);
                    HinhAnhUpload.SaveAs(path);
                    monAn.HinhAnh = fileName;
                }

                if (Session["UserID"] != null)
                    monAn.NguoiTaoID = (long)Session["UserID"];

                string currentUserRole = Session["UserRole"] as string;
                monAn.TrangThai = (currentUserRole == "Admin") ? 1 : 0;
                monAn.NgayTao = DateTime.Now;

                db.MonAns.Add(monAn);
                db.SaveChanges();

                if (monAn.TrangThai == 0)
                {
                    string posterName = Session["Username"] as string ?? "Một Poster";
                    string tieuDe = "Bài đăng mới chờ duyệt";
                    string noiDung = $"{posterName} vừa đăng món '{monAn.TenMon}' và đang chờ bạn duyệt.";
                    string link = Url.Action("Details", "QuanLyCongThuc_65131708", new { id = monAn.MonAnID }, Request.Url.Scheme);
                    ThongBaos_65131708Controller.GuiThongBaoChoAdmin(db, tieuDe, noiDung, "DuyetBai", link);
                }

                #region Xử lý Nguyên Liệu & Công Thức (Tương tự Edit)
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
                                    var newNL = new NguyenLieu { TenNguyenLieu = tenNL, DonVi = dv, NgayTao = DateTime.Now };
                                    db.NguyenLieux.Add(newNL); db.SaveChanges();
                                    finalID = (int)newNL.NguyenLieuID;
                                }
                                else finalID = (int)existing.NguyenLieuID;
                            }
                            else if (idNL.HasValue) finalID = idNL.Value;

                            if (finalID > 0)
                            {
                                db.MonAn_NguyenLieu.Add(new MonAn_NguyenLieu { MonAnID = monAn.MonAnID, NguyenLieuID = finalID, SoLuong = sl });
                            }
                        }
                    }
                }
                if (buocCongThucs != null)
                {
                    for (int i = 0; i < buocCongThucs.Length; i++)
                    {
                        if (!string.IsNullOrWhiteSpace(buocCongThucs[i]))
                        {
                            db.CongThucs.Add(new CongThuc { MonAnID = monAn.MonAnID, MoTa = buocCongThucs[i], BuocSo = i + 1 });
                        }
                    }
                }
                #endregion

                db.SaveChanges();
                if (monAn.TrangThai == 0)
                {
                    TempData["ReviewSuccess"] = "Đăng món ăn thành công! Đang chờ Admin duyệt.";
                    return RedirectToAction("Index"); 
                }
                return RedirectToAction("Details", "CongThuc_65131708", new { id = monAn.MonAnID, area = "User_65131708" });
            }

            ViewBag.LoaiMonList = new SelectList(db.LoaiMons, "LoaiMonID", "TenLoai", monAn.LoaiMonID);
            ViewBag.MucDoList = new SelectList(db.MucDoes, "MucDoID", "TenMucDo", monAn.MucDoID);
            return View(monAn);
        }

        // ====================================================================
        // DELETE
        // ====================================================================
        public ActionResult Delete(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var item = db.MonAns.Find(id);
            if (item == null) return HttpNotFound();

            string currentUserRole = Session["UserRole"] as string;
            long? currentUserID = Session["UserID"] as long?;

            if (currentUserRole != "Admin" && item.NguoiTaoID != currentUserID)
            {
                return new HttpStatusCodeResult(HttpStatusCode.Forbidden, "Bạn không có quyền xóa món ăn này.");
            }

            if (item.NguoiTaoID == currentUserID && currentUserRole != "Admin" && item.TrangThai != 0)
            {
                TempData["Error"] = "Món ăn đã được xử lý nên không thể xóa trực tiếp.";
                return RedirectToAction("Index"); 
            }

            ViewBag.IsAdmin = (currentUserRole == "Admin");
            return View(item);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(long id)
        {
            var item = db.MonAns.Find(id);
            if (item == null) return HttpNotFound();

            if (!string.IsNullOrEmpty(item.HinhAnh))
            {
                var path = Server.MapPath("~/Images/" + item.HinhAnh);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }

            db.CongThucs.RemoveRange(db.CongThucs.Where(ct => ct.MonAnID == id));
            db.MonAn_NguyenLieu.RemoveRange(db.MonAn_NguyenLieu.Where(nl => nl.MonAnID == id));
            db.DanhGias.RemoveRange(db.DanhGias.Where(dg => dg.MonAnID == id));

            db.MonAns.Remove(item);
            db.SaveChanges();

            TempData["Success"] = "Xóa thành công!";
            return RedirectToAction("Index");
        }

        // ====================================================================
        // APPROVE / REJECT (ADMIN)
        // ====================================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Approve(long id)
        {
            if (Session["UserRole"] as string != "Admin") return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            var monAn = db.MonAns.Find(id);
            if (monAn != null && monAn.TrangThai == 0)
            {
                monAn.TrangThai = 1;
                if (monAn.NguoiTaoID.HasValue)
                {
                    string tieuDe = "Món ăn của bạn đã được duyệt!";
                    string noiDung = $"Chúc mừng! Món ăn '{monAn.TenMon}' của bạn đã được hiển thị.";
                    string link = Url.Action("Details", "QuanLyCongThucPoster_65131708", new { id = monAn.MonAnID, area = "Poster_65131708" }, Request.Url.Scheme);
                    TaoThongBao(db, monAn.NguoiTaoID.Value, tieuDe, noiDung, "DuyetBai", link);
                }
                db.SaveChanges();
                TempData["SuccessMessage"] = "Đã duyệt món: " + monAn.TenMon;
            }
            return RedirectToAction("Index");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ToggleVisibility(int id)
        {
            var monAn = db.MonAns.Find(id); // Giả sử db là context của bạn
            if (monAn != null)
            {
                // Nếu đang Duyệt (1) thì thành Ẩn (3), ngược lại nếu đang Ẩn (3) thì về Duyệt (1)
                if (monAn.TrangThai == 1)
                {
                    monAn.TrangThai = 3; // 3 là trạng thái Ẩn
                }
                else if (monAn.TrangThai == 3)
                {
                    monAn.TrangThai = 1; // Quay về trạng thái Đã duyệt
                }
                db.SaveChanges();
                TempData["Success"] = "Cập nhật trạng thái hiển thị thành công!";
            }
            return RedirectToAction("Index");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reject(long id)
        {
            if (Session["UserRole"] as string != "Admin") return new HttpStatusCodeResult(HttpStatusCode.Forbidden);
            var monAn = db.MonAns.Find(id);
            if (monAn != null && monAn.TrangThai == 0)
            {
                monAn.TrangThai = 2;
                if (monAn.NguoiTaoID.HasValue)
                {
                    string tieuDe = "Món ăn của bạn đã bị từ chối";
                    string noiDung = $"Rất tiếc, món ăn '{monAn.TenMon}' đã bị từ chối. Vui lòng xem nhận xét và chỉnh sửa lại.";
                    // Fix: Trỏ về trang Details của Poster (thay vì Edit) để xem lại
                    string link = Url.Action("Details", "QuanLyCongThucPoster_65131708", new { id = monAn.MonAnID, area = "Poster_65131708" }, Request.Url.Scheme);
                    TaoThongBao(db, monAn.NguoiTaoID.Value, tieuDe, noiDung, "TuChoi", link);
                }
                db.SaveChanges();
                TempData["Error"] = "Đã từ chối món: " + monAn.TenMon;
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

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}