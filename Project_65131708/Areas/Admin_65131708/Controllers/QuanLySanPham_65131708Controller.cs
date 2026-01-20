using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;
using Project_65131708.Controllers;

namespace Project_65131708.Areas.Admin_65131708.Controllers
{
    public class QuanLySanPham_65131708Controller : Controller
    {
        private readonly Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();

        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // 1. FAILSAFE: Check Area Context (Tránh lỗi truy cập từ URL sai Area)
            var area = filterContext.RouteData.DataTokens["area"] as string;
            if (string.IsNullOrEmpty(area) || !area.Equals("Admin_65131708", StringComparison.OrdinalIgnoreCase))
            {
                // Nếu đang ở URL sai (ví dụ User_65131708/QuanLySanPham...), đá về trang User
                filterContext.Result = RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
                return;
            }

            // 2. Check Authentication & Authorization
            string role = Session["UserRole"] as string;

            // Chưa đăng nhập -> Login Admin
            if (Session["UserID"] == null)
            {
                filterContext.Result = RedirectToAction("LoginAdmin", "TaiKhoan_65131708", new { area = "" });
                return;
            }

            // Đã đăng nhập nhưng không phải Admin
            if (!string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                // Nếu là Poster -> Đá về trang Poster
                if (string.Equals(role, "Poster", StringComparison.OrdinalIgnoreCase))
                {
                    filterContext.Result = RedirectToAction("Index", "QuanLyCongThucPoster_65131708", new { area = "Poster_65131708" });
                    return;
                }

                // Còn lại (User, Visitors...) -> Đá về trang User
                filterContext.Result = RedirectToAction("Index", "Home_65131708", new { area = "User_65131708" });
                return;
            }

            base.OnActionExecuting(filterContext);
        }

        private const string TRANG_THAI_HOAN_THANH = "Hoàn thành";

        #region === HELPER  ===
        private long? GetCurrentUserId()
        {
            var sessionUserID = Session["UserID"];
            if (sessionUserID == null) return null;
            if (long.TryParse(sessionUserID.ToString(), out long userId))
            {
                return userId;
            }
            return null;
        }

        private void UpdateNguyenLieuStats(NguyenLieu item)
        {
            if (item == null) return;

            decimal? tongSoLuongDecimal = db.DonHang_ChiTiet
                .Where(ct => ct.NguyenLieuID == item.NguyenLieuID)
                .Where(ct => ct.DonHang.TrangThai == TRANG_THAI_HOAN_THANH)
               .Select(ct => ct.SoLuong)
               .DefaultIfEmpty(0M)
               .Sum();

            int luotMuaMoi = (int)(tongSoLuongDecimal ?? 0M);

            int soLuongTonMoiInt = 0;
            if (db.PhanLoais.Any(p => p.NguyenLieuID == item.NguyenLieuID))
            {
                soLuongTonMoiInt = db.PhanLoais
                                         .Where(p => p.NguyenLieuID == item.NguyenLieuID)
                                         .Sum(p => p.SoLuongTon);
            }
            else
            {
                soLuongTonMoiInt = (int)(item.SoLuong ?? 0);
            }

            item.LuotMua = luotMuaMoi;
            item.SoLuong = soLuongTonMoiInt;
        }
        #endregion

        #region === CRUD Admin (NGUYÊN LIỆU) ===

        // GET: QuanLySanPham_65131708/Index 
        public ActionResult Index(string search)
        {
            if (Session["UserRole"] as string != "Admin")
            {
                ViewBag.Campaigns = new List<CampaignModel>();
                return View(new List<NguyenLieu>());
            }

            var query = db.NguyenLieux.Include(n => n.DanhMucNguyenLieu).Where(n => n.IsDeleted == false);

            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(n => n.TenNguyenLieu.Contains(search)
                                   || (n.DanhMucNguyenLieu != null && n.DanhMucNguyenLieu.TenDanhMuc.Contains(search)));
                ViewBag.CurrentSearch = search;
            }

            var listNguyenLieu = query.OrderByDescending(n => n.NguyenLieuID).ToList();

            // --- FIX LỖI RUNTIME BINDER BẰNG CÁCH DÙNG CLASS ---
            // 1. Lấy dữ liệu thô từ DB trước
            var rawCampaigns = db.KhuyenMais
                .Where(k => k.NgayKetThuc > DateTime.Now) // Chỉ lấy cái đang hoặc sắp diễn ra
                .GroupBy(k => new { k.TenChuongTrinh, k.NgayBatDau, k.NgayKetThuc, k.TiLeGiamGia })
                .Select(g => new
                {
                    Ten = g.Key.TenChuongTrinh,
                    Start = g.Key.NgayBatDau,
                    End = g.Key.NgayKetThuc,
                    Discount = g.Key.TiLeGiamGia,
                    Count = g.Count() // Số lượng sản phẩm trong chiến dịch
                })
                .OrderBy(x => x.Start)
                .ToList();

            // 2. Chuyển sang Public Class (CampaignModel) để View đọc được
            var campaigns = rawCampaigns.Select(x => new CampaignModel
            {
                Ten = x.Ten,
                Start = x.Start,
                End = x.End,
                Discount = x.Discount,
                Count = x.Count
            }).ToList();

            ViewBag.Campaigns = campaigns;
            // --------------------------------------------------

            return View(listNguyenLieu);
        }

        // GET: Create 
        public ActionResult Create()
        {
            if (Session["UserRole"] as string != "Admin")
            {
                TempData["Error"] = "Chỉ Quản Trị Viên mới được tạo nguyên liệu mới.";
                return RedirectToAction("Index");
            }
            ViewBag.DanhMucID = new SelectList(db.DanhMucNguyenLieux.Where(d => d.IsDeleted == false), "DanhMucID", "TenDanhMuc");
            var model = new NguyenLieu { Gia = 0, SoLuong = 0, HinhAnh = "placeholder.png" };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        // ✅ THÊM MoTa VÀO BIND
        public ActionResult Create([Bind(Include = "TenNguyenLieu,DanhMucID,DonVi,Gia,GiaCu,HinhAnh,SoLuong,MoTa")] NguyenLieu nguyenLieu,
                                   HttpPostedFileBase HinhAnhUpload,
                                   // Nhận danh sách phân loại từ View
                                   List<string> TenPhanLoai,
                                   List<decimal> GiaPhanLoai,
                                   List<int> SoLuongTonPhanLoai,
                                   IEnumerable<HttpPostedFileBase> HinhAnhPhanLoai)
        {
            if (Session["UserRole"] as string != "Admin")
                return Json(new { success = false, message = "Chỉ Quản Trị Viên mới được thực hiện hành động này." });

            if (string.IsNullOrWhiteSpace(nguyenLieu.TenNguyenLieu))
                ModelState.AddModelError("TenNguyenLieu", "Tên nguyên liệu không được để trống.");
            if (nguyenLieu.DanhMucID == 0) ModelState.AddModelError("DanhMucID", "Vui lòng chọn danh mục.");

            // 1. Xử lý ảnh chính của sản phẩm
            if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
            {
                var uploadFolder = Server.MapPath("~/Images/NguyenLieu/");
                if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);
                var fileName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + Path.GetFileName(HinhAnhUpload.FileName);
                var path = Path.Combine(uploadFolder, fileName);
                HinhAnhUpload.SaveAs(path);
                nguyenLieu.HinhAnh = fileName;
            }
            else
            {
                nguyenLieu.HinhAnh = "placeholder.png";
            }

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        // 2. Lưu sản phẩm chính trước để lấy NguyenLieuID
                        nguyenLieu.IsDeleted = false;
                        nguyenLieu.NgayTao = DateTime.Now;
                        // Nếu có phân loại, set số lượng tạm bằng 0, lát tính tổng sau
                        if (TenPhanLoai != null && TenPhanLoai.Count > 0) nguyenLieu.SoLuong = 0;

                        db.NguyenLieux.Add(nguyenLieu);
                        db.SaveChanges(); // Đã có nguyenLieu.NguyenLieuID

                        // 3. Xử lý danh sách Phân Loại (nếu có)
                        int tongTonKho = 0;
                        if (TenPhanLoai != null && TenPhanLoai.Count > 0)
                        {
                            var listFile = HinhAnhPhanLoai != null ? HinhAnhPhanLoai.ToList() : new List<HttpPostedFileBase>();
                            var uploadFolderPL = Server.MapPath("~/Images/PhanLoai/");
                            if (!Directory.Exists(uploadFolderPL)) Directory.CreateDirectory(uploadFolderPL);

                            for (int i = 0; i < TenPhanLoai.Count; i++)
                            {
                                if (!string.IsNullOrWhiteSpace(TenPhanLoai[i]))
                                {
                                    var pl = new PhanLoai
                                    {
                                        NguyenLieuID = nguyenLieu.NguyenLieuID,
                                        TenPhanLoai = TenPhanLoai[i],
                                        Gia = (GiaPhanLoai != null && GiaPhanLoai.Count > i) ? GiaPhanLoai[i] : 0,
                                        SoLuongTon = (SoLuongTonPhanLoai != null && SoLuongTonPhanLoai.Count > i) ? SoLuongTonPhanLoai[i] : 0
                                    };

                                    // Xử lý ảnh từng phân loại
                                    if (listFile.Count > i && listFile[i] != null && listFile[i].ContentLength > 0)
                                    {
                                        var fileNamePL = Guid.NewGuid().ToString().Substring(0, 8) + "_" + Path.GetFileName(listFile[i].FileName);
                                        var pathPL = Path.Combine(uploadFolderPL, fileNamePL);
                                        listFile[i].SaveAs(pathPL);
                                        pl.HinhAnh = "~/Images/PhanLoai/" + fileNamePL;
                                    }

                                    db.PhanLoais.Add(pl);
                                    tongTonKho += pl.SoLuongTon;
                                }
                            }

                            // Cập nhật lại tổng tồn kho của cha bằng tổng tồn kho các con
                            nguyenLieu.SoLuong = tongTonKho;
                            db.Entry(nguyenLieu).State = EntityState.Modified;

                            db.SaveChanges();
                        }

                        transaction.Commit();
                        return Json(new { success = true, message = $"Đã thêm thành công: {nguyenLieu.TenNguyenLieu}" });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
                    }
                }
            }

            ViewBag.DanhMucID = new SelectList(db.DanhMucNguyenLieux, "DanhMucID", "TenDanhMuc", nguyenLieu.DanhMucID);
            return View(nguyenLieu);
        }

        // GET: Edit 
        public ActionResult Edit(long? id)
        {
            if (Session["UserRole"] as string != "Admin")
            {
                TempData["Error"] = "Chỉ Quản Trị Viên mới được chỉnh sửa nguyên liệu.";
                return RedirectToAction("Index");
            }

            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var nguyenLieu = db.NguyenLieux
                                     .Include(n => n.PhanLoais)
                                     .Include(n => n.DanhMucNguyenLieu)
                                     .FirstOrDefault(n => n.NguyenLieuID == id && n.IsDeleted == false);

            if (nguyenLieu == null) return HttpNotFound();

            ViewBag.DanhMucID = new SelectList(db.DanhMucNguyenLieux.Where(d => d.IsDeleted == false), "DanhMucID", "TenDanhMuc", nguyenLieu.DanhMucID);
            return View(nguyenLieu);
        }

        // POST: Edit (ĐÃ SỬA: Cho phép thêm/sửa Phân loại)
        [HttpPost]
        [ValidateAntiForgeryToken]
        // ✅ THÊM MoTa VÀO BIND
        public ActionResult Edit([Bind(Include = "NguyenLieuID,TenNguyenLieu,DanhMucID,DonVi,Gia,GiaCu,HinhAnh,SoLuong,IsDeleted,MoTa")] NguyenLieu nguyenLieu,
                                 HttpPostedFileBase HinhAnhUpload,
                                 // Nhận thêm phân loại MỚI từ form edit
                                 List<string> TenPhanLoai,
                                 List<decimal> GiaPhanLoai,
                                 List<int> SoLuongTonPhanLoai,
                                 IEnumerable<HttpPostedFileBase> HinhAnhPhanLoai)
        {
            if (Session["UserRole"] as string != "Admin") return Json(new { success = false, message = "Không có quyền truy cập." });

            if (string.IsNullOrWhiteSpace(nguyenLieu.TenNguyenLieu)) ModelState.AddModelError("TenNguyenLieu", "Tên nguyên liệu không được để trống.");
            if (nguyenLieu.DanhMucID == 0) ModelState.AddModelError("DanhMucID", "Vui lòng chọn danh mục.");

            // 1. Xử lý ảnh chính sản phẩm
            if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
            {
                var uploadFolder = Server.MapPath("~/Images/NguyenLieu/");
                if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);
                var fileName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + Path.GetFileName(HinhAnhUpload.FileName);
                var path = Path.Combine(uploadFolder, fileName);
                HinhAnhUpload.SaveAs(path);
                nguyenLieu.HinhAnh = fileName;
            }

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        var existingItem = db.NguyenLieux.AsNoTracking().FirstOrDefault(n => n.NguyenLieuID == nguyenLieu.NguyenLieuID);
                        if (existingItem != null)
                        {
                            nguyenLieu.LuotXem = existingItem.LuotXem;
                            nguyenLieu.LuotMua = existingItem.LuotMua;
                            nguyenLieu.IsDeleted = existingItem.IsDeleted;
                            nguyenLieu.NgayTao = existingItem.NgayTao;
                            if (string.IsNullOrEmpty(nguyenLieu.HinhAnh)) nguyenLieu.HinhAnh = existingItem.HinhAnh;
                        }

                        // 2. Xử lý thêm các phân loại MỚI (nếu người dùng thêm dòng trong lúc edit)
                        if (TenPhanLoai != null && TenPhanLoai.Count > 0)
                        {
                            var listFile = HinhAnhPhanLoai != null ? HinhAnhPhanLoai.ToList() : new List<HttpPostedFileBase>();
                            var uploadFolderPL = Server.MapPath("~/Images/PhanLoai/");
                            if (!Directory.Exists(uploadFolderPL)) Directory.CreateDirectory(uploadFolderPL);

                            for (int i = 0; i < TenPhanLoai.Count; i++)
                            {
                                if (!string.IsNullOrWhiteSpace(TenPhanLoai[i]))
                                {
                                    var pl = new PhanLoai
                                    {
                                        NguyenLieuID = nguyenLieu.NguyenLieuID,
                                        TenPhanLoai = TenPhanLoai[i],
                                        Gia = (GiaPhanLoai != null && GiaPhanLoai.Count > i) ? GiaPhanLoai[i] : 0,
                                        SoLuongTon = (SoLuongTonPhanLoai != null && SoLuongTonPhanLoai.Count > i) ? SoLuongTonPhanLoai[i] : 0
                                    };

                                    if (listFile.Count > i && listFile[i] != null && listFile[i].ContentLength > 0)
                                    {
                                        var fileNamePL = Guid.NewGuid().ToString().Substring(0, 8) + "_" + Path.GetFileName(listFile[i].FileName);
                                        var pathPL = Path.Combine(uploadFolderPL, fileNamePL);
                                        listFile[i].SaveAs(pathPL);
                                        pl.HinhAnh = "~/Images/PhanLoai/" + fileNamePL;
                                    }
                                    db.PhanLoais.Add(pl);
                                }
                            }
                            db.SaveChanges(); // Lưu phân loại mới
                        }

                        // 3. Cập nhật thông tin chính và Tính lại tổng tồn kho
                        // Tính tổng tồn kho từ bảng PhanLoai (cả cũ và mới)
                        int tongTonKhoTuPhanLoai = db.PhanLoais.Where(p => p.NguyenLieuID == nguyenLieu.NguyenLieuID).Sum(p => (int?)p.SoLuongTon) ?? 0;

                        // Nếu có phân loại, dùng tổng tồn kho phân loại. Nếu không có phân loại nào, dùng số lượng người dùng nhập.
                        if (db.PhanLoais.Any(p => p.NguyenLieuID == nguyenLieu.NguyenLieuID))
                        {
                            nguyenLieu.SoLuong = tongTonKhoTuPhanLoai;
                        }

                        db.Entry(nguyenLieu).State = EntityState.Modified;
                        db.SaveChanges();

                        transaction.Commit();
                        return Json(new { success = true, message = $"Đã cập nhật '{nguyenLieu.TenNguyenLieu}' thành công!" });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
                    }
                }
            }

            ViewBag.DanhMucID = new SelectList(db.DanhMucNguyenLieux, "DanhMucID", "TenDanhMuc", nguyenLieu.DanhMucID);
            return View(nguyenLieu);
        }

        // GET: Details
        public ActionResult Details(long? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var item = db.NguyenLieux
                .Include(n => n.DanhMucNguyenLieu)
                .Include(n => n.PhanLoais)
                .Include(n => n.DanhGias)
                .FirstOrDefault(n => n.NguyenLieuID == id && n.IsDeleted == false);
            
            if (item == null) return HttpNotFound();

            // Kiểm tra Flash Sale đang hoạt động
            var activeSale = db.KhuyenMais
                .Where(k => k.NguyenLieuID == id && k.NgayBatDau <= DateTime.Now && k.NgayKetThuc > DateTime.Now)
                .OrderByDescending(k => k.TiLeGiamGia)
                .FirstOrDefault();

            if (activeSale != null)
            {
                ViewBag.IsSale = true;
                ViewBag.SalePrice = activeSale.GiaSauGiam;
                ViewBag.Discount = activeSale.TiLeGiamGia;
                ViewBag.CampaignName = activeSale.TenChuongTrinh;
                ViewBag.SaleStart = activeSale.NgayBatDau;
                ViewBag.SaleEnd = activeSale.NgayKetThuc;
            }
            else
            {
                ViewBag.IsSale = false;
            }

            ViewBag.IsAdmin = (Session["UserRole"] as string == "Admin");
            return View(item);
        }

        // GET: Delete 
        public ActionResult Delete(long? id)
        {
            if (Session["UserRole"] as string != "Admin")
            {
                TempData["Error"] = "Chỉ Quản Trị Viên mới được xem trang xóa.";
                return RedirectToAction("Index");
            }
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var item = db.NguyenLieux.Include(n => n.DanhMucNguyenLieu).FirstOrDefault(n => n.NguyenLieuID == id && n.IsDeleted == false);
            if (item == null) return HttpNotFound();

            // === LOGIC MỚI: KIỂM TRA FLASH SALE ===
            // Tìm xem sản phẩm này có đang chạy Flash Sale không (Thời gian hiện tại nằm trong khoảng Bắt Đầu - Kết Thúc)
            var activeSale = db.KhuyenMais
                .Where(k => k.NguyenLieuID == id && k.NgayBatDau <= DateTime.Now && k.NgayKetThuc > DateTime.Now)
                .OrderByDescending(k => k.TiLeGiamGia)
                .FirstOrDefault();

            if (activeSale != null)
            {
                ViewBag.IsSale = true;
                ViewBag.SalePrice = activeSale.GiaSauGiam;
                ViewBag.Discount = activeSale.TiLeGiamGia;
                ViewBag.CampaignName = activeSale.TenChuongTrinh;
            }
            else
            {
                ViewBag.IsSale = false;
            }
            // ======================================

            ViewBag.IsAdmin = (Session["UserRole"] as string == "Admin");
            return View(item);
        }

        // POST: Delete 
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(long id)
        {
            if (Session["UserRole"] as string != "Admin") return Json(new { success = false, message = "Bạn không có quyền xóa!" });

            var item = db.NguyenLieux.Find(id);
            if (item == null) return Json(new { success = false, message = "Không tìm thấy nguyên liệu này." });

            try
            {
                string deletedName = item.TenNguyenLieu;
                item.IsDeleted = true;
                db.Entry(item).State = EntityState.Modified;
                db.SaveChanges();
                return Json(new { success = true, message = $"Đã xóa thành công nguyên liệu: {deletedName}" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        #endregion

        #region === QUẢN LÝ DANH MỤC  ===
        public ActionResult CreateDanhMuc()
        {
            if (Session["UserRole"] as string != "Admin") return RedirectToAction("Index");
            ViewBag.ParentID = new SelectList(db.DanhMucNguyenLieux.Where(d => d.IsDeleted == false), "DanhMucID", "TenDanhMuc");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CreateDanhMuc([Bind(Include = "TenDanhMuc,ParentID")] DanhMucNguyenLieu danhMuc, HttpPostedFileBase IconUpload)
        {
            if (Session["UserRole"] as string != "Admin") return Json(new { success = false, message = "Bạn không có quyền." });
            if (string.IsNullOrWhiteSpace(danhMuc.TenDanhMuc)) ModelState.AddModelError("TenDanhMuc", "Tên danh mục không được để trống.");

            if (IconUpload != null && IconUpload.ContentLength > 0)
            {
                var uploadFolder = Server.MapPath("~/Images/DanhMuc/");
                if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);
                var fileName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + Path.GetFileName(IconUpload.FileName);
                IconUpload.SaveAs(Path.Combine(uploadFolder, fileName));
                danhMuc.Icon = fileName;
            }
            else { danhMuc.Icon = "default_category.png"; }

            if (ModelState.IsValid)
            {
                danhMuc.IsDeleted = false;
                danhMuc.NgayTao = DateTime.Now;
                db.DanhMucNguyenLieux.Add(danhMuc);
                db.SaveChanges();
                return Json(new { success = true, message = $"Đã thêm danh mục: {danhMuc.TenDanhMuc}" });
            }
            ViewBag.ParentID = new SelectList(db.DanhMucNguyenLieux.Where(d => d.IsDeleted == false), "DanhMucID", "TenDanhMuc", danhMuc.ParentID);
            return View(danhMuc);
        }

        public ActionResult EditDanhMuc(long? id)
        {
            if (Session["UserRole"] as string != "Admin") return RedirectToAction("Index");
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            var danhMuc = db.DanhMucNguyenLieux.Find(id);
            if (danhMuc == null || danhMuc.IsDeleted) return HttpNotFound();
            ViewBag.ParentID = new SelectList(db.DanhMucNguyenLieux.Where(d => d.IsDeleted == false && d.DanhMucID != id), "DanhMucID", "TenDanhMuc", danhMuc.ParentID);
            return View(danhMuc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditDanhMuc([Bind(Include = "DanhMucID,TenDanhMuc,ParentID")] DanhMucNguyenLieu danhMuc, HttpPostedFileBase IconUpload)
        {
            if (Session["UserRole"] as string != "Admin") return Json(new { success = false, message = "Bạn không có quyền." });
            if (string.IsNullOrWhiteSpace(danhMuc.TenDanhMuc)) ModelState.AddModelError("TenDanhMuc", "Tên danh mục không được để trống.");
            if (danhMuc.ParentID == danhMuc.DanhMucID) ModelState.AddModelError("ParentID", "Danh mục không thể là cha của chính nó.");

            if (IconUpload != null && IconUpload.ContentLength > 0)
            {
                var uploadFolder = Server.MapPath("~/Images/DanhMuc/");
                if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);
                var fileName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + Path.GetFileName(IconUpload.FileName);
                IconUpload.SaveAs(Path.Combine(uploadFolder, fileName));
                danhMuc.Icon = fileName;
            }

            if (ModelState.IsValid)
            {
                var existingItem = db.DanhMucNguyenLieux.AsNoTracking().FirstOrDefault(d => d.DanhMucID == danhMuc.DanhMucID);
                if (existingItem != null)
                {
                    danhMuc.IsDeleted = existingItem.IsDeleted;
                    danhMuc.NgayTao = existingItem.NgayTao;
                    if (string.IsNullOrEmpty(danhMuc.Icon)) danhMuc.Icon = existingItem.Icon;
                }
                db.Entry(danhMuc).State = EntityState.Modified;
                db.SaveChanges();
                return Json(new { success = true, message = $"Đã cập nhật danh mục: {danhMuc.TenDanhMuc}" });
            }
            ViewBag.ParentID = new SelectList(db.DanhMucNguyenLieux.Where(d => d.IsDeleted == false && d.DanhMucID != danhMuc.DanhMucID), "DanhMucID", "TenDanhMuc", danhMuc.ParentID);
            return View(danhMuc);
        }
        #endregion

        #region === Phân loại & Review Handlers (Admin)  ===

      
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddPhanLoai(FormCollection form, HttpPostedFileBase HinhAnhPhanLoai)
        {
            if (Session["UserRole"] as string != "Admin") return Json(new { success = false, message = "Không có quyền." });
            try
            {
                long nguyenLieuID = long.Parse(form["NguyenLieuID"]);
                PhanLoai phanLoaiMoi = new PhanLoai
                {
                    NguyenLieuID = nguyenLieuID,
                    TenPhanLoai = form["TenPhanLoai"],
                    Gia = decimal.Parse(form["Gia"]),
                    SoLuongTon = int.Parse(form["SoLuongTon"])
                };

                if (HinhAnhPhanLoai != null && HinhAnhPhanLoai.ContentLength > 0)
                {
                    var uploadFolder = Server.MapPath("~/Images/PhanLoai/");
                    if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);
                    string fileName = Guid.NewGuid().ToString().Substring(0, 8) + Path.GetExtension(HinhAnhPhanLoai.FileName);
                    HinhAnhPhanLoai.SaveAs(Path.Combine(uploadFolder, fileName));
                    phanLoaiMoi.HinhAnh = "~/Images/PhanLoai/" + fileName;
                }

                db.PhanLoais.Add(phanLoaiMoi);
                db.SaveChanges();

                var nguyenLieuGoc = db.NguyenLieux.Find(nguyenLieuID);
                if (nguyenLieuGoc != null)
                {
                    UpdateNguyenLieuStats(nguyenLieuGoc);
                    db.Entry(nguyenLieuGoc).State = EntityState.Modified;
                    db.SaveChanges();
                }
                return Json(new { success = true, message = "Thêm phân loại mới thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeletePhanLoai(long phanLoaiID)
        {
            if (Session["UserRole"] as string != "Admin") return Json(new { success = false, message = "Không có quyền." });
            try
            {
                var phanLoai = db.PhanLoais.Find(phanLoaiID);
                if (phanLoai != null)
                {
                    long nguyenLieuID = phanLoai.NguyenLieuID;
                    if (!string.IsNullOrEmpty(phanLoai.HinhAnh))
                    {
                        string path = Server.MapPath(phanLoai.HinhAnh);
                        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                    }
                    db.PhanLoais.Remove(phanLoai);
                    db.SaveChanges();

                    var nguyenLieuGoc = db.NguyenLieux.Find(nguyenLieuID);
                    if (nguyenLieuGoc != null)
                    {
                        UpdateNguyenLieuStats(nguyenLieuGoc);
                        db.Entry(nguyenLieuGoc).State = EntityState.Modified;
                        db.SaveChanges();
                    }
                    return Json(new { success = true, message = "Đã xóa phân loại thành công!" });
                }
                return Json(new { success = false, message = "Không tìm thấy phân loại." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Không thể xóa phân loại này (đang có trong đơn hàng)." });
            }
        }
        #endregion

        #region === 🔥 FLASH SALE HANDLER & DOI LICH & HUY 🔥 ===
        [HttpPost]
        public ActionResult KichHoatFlashSale(int discount, string target, string name, DateTime? start, DateTime? end, int limit = 0)
        {
            if (Session["UserRole"] as string != "Admin") return Json(new { success = false, message = "Bạn không có quyền." });
            if (!start.HasValue || !end.HasValue) return Json(new { success = false, message = "Vui lòng chọn thời gian." });
            if (start.Value >= end.Value) return Json(new { success = false, message = "Ngày kết thúc phải lớn hơn ngày bắt đầu." });

            try
            {
                if (discount < 0 || discount > 100) return Json(new { success = false, message = "Mức giảm giá không hợp lệ." });

                var allProducts = db.NguyenLieux.Where(n => n.IsDeleted == false).ToList();
                List<NguyenLieu> productsToApply = new List<NguyenLieu>();

                if (target == "all") productsToApply = allProducts;
                else if (target == "stock") productsToApply = allProducts.Where(x => (x.SoLuong ?? 0) > 50).ToList();
                else if (target == "random")
                {
                    Random rnd = new Random();
                    productsToApply = allProducts.Where(x => rnd.Next(0, 2) == 1).ToList();
                }
                else if (target.StartsWith("category_"))
                {
                    string idStr = target.Replace("category_", "");
                    if (long.TryParse(idStr, out long catId)) productsToApply = allProducts.Where(x => x.DanhMucID == catId).ToList();
                }
                else if (target.StartsWith("product_"))
                {
                    string idStr = target.Replace("product_", "");
                    if (long.TryParse(idStr, out long prodId)) productsToApply = allProducts.Where(x => x.NguyenLieuID == prodId).ToList();
                }

                int count = 0;
                foreach (var item in productsToApply)
                {
                    if (item.Gia.HasValue && item.Gia.Value > 0)
                    {
                        decimal soTienGiam = item.Gia.Value * discount / 100;
                        decimal giaSauGiam = item.Gia.Value - soTienGiam;
                        KhuyenMai km = new KhuyenMai
                        {
                            NguyenLieuID = item.NguyenLieuID,
                            TenChuongTrinh = name,
                            TiLeGiamGia = discount,
                            GiaSauGiam = giaSauGiam,
                            NgayBatDau = start.Value,
                            NgayKetThuc = end.Value,
                            SoLuongGioiHan = limit,
                            SoLuongDaBan = 0
                        };
                        db.KhuyenMais.Add(km);
                        count++;
                    }
                }
                db.SaveChanges();
                return Json(new { success = true, message = $"Đã kích hoạt chiến dịch '{name}' thành công!\nÁp dụng giảm {discount}% cho {count} sản phẩm." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        [HttpPost]
        public ActionResult DoiLichFlashSale(string id, string name, DateTime start, DateTime end, string mode)
        {
            if (Session["UserRole"] as string != "Admin") return Json(new { success = false, message = "Không có quyền truy cập." });

            // Validate thời gian
            if (start >= end) return Json(new { success = false, message = "Thời gian kết thúc phải sau thời gian bắt đầu." });

            try
            {
                List<KhuyenMai> itemsToUpdate = new List<KhuyenMai>();

                // TRƯỜNG HỢP 1: Dời lịch hàng loạt theo Tên Chiến Dịch (Mode = batch)
                if (mode == "batch" && !string.IsNullOrEmpty(name))
                {
                    // Tìm tất cả các record có cùng tên chương trình và đang còn hiệu lực (hoặc sắp diễn ra)
                    // Lưu ý: Cần cẩn thận nếu có nhiều chương trình trùng tên nhưng khác đợt. 
                    // Ở đây giả định tên chương trình là duy nhất cho mỗi đợt.
                    itemsToUpdate = db.KhuyenMais.Where(k => k.TenChuongTrinh == name && k.NgayKetThuc > DateTime.Now).ToList();
                }
                // TRƯỜNG HỢP 2: Dời lịch 1 sản phẩm cụ thể (Mode = single hoặc mặc định)
                else
                {
                    if (long.TryParse(id, out long kmId))
                    {
                        var km = db.KhuyenMais.Find(kmId);
                        if (km != null) itemsToUpdate.Add(km);
                    }
                }

                if (itemsToUpdate.Count == 0)
                {
                    return Json(new { success = false, message = "Không tìm thấy chương trình khuyến mãi nào để cập nhật." });
                }

                // Thực hiện cập nhật
                foreach (var item in itemsToUpdate)
                {
                    item.NgayBatDau = start;
                    item.NgayKetThuc = end;
                    db.Entry(item).State = EntityState.Modified;
                }

                db.SaveChanges();
                return Json(new { success = true, message = $"Đã cập nhật lịch thành công cho {itemsToUpdate.Count} mục!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // --- NEW: Hủy Chiến Dịch ---
        [HttpPost]
        public ActionResult HuyChienDich(string name)
        {
            if (Session["UserRole"] as string != "Admin") return Json(new { success = false, message = "Không có quyền truy cập." });

            try
            {
                // Tìm tất cả khuyến mãi có tên này
                var itemsToDelete = db.KhuyenMais.Where(k => k.TenChuongTrinh == name).ToList();
                int count = itemsToDelete.Count;

                if (count == 0)
                {
                    return Json(new { success = false, message = "Không tìm thấy chiến dịch nào có tên này." });
                }

                db.KhuyenMais.RemoveRange(itemsToDelete);
                db.SaveChanges();

                return Json(new { success = true, message = $"Đã hủy thành công chiến dịch '{name}' ({count} sản phẩm đã được khôi phục giá gốc)." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
        #endregion

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }


}