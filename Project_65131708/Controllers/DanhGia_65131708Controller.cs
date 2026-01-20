using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;
using System.IO;
using Project_65131708.Services;
using PagedList;

namespace Project_65131708.Controllers
{
    public class DanhGia_65131708Controller : Controller
    {
        private Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();

        //
        // GET: /DanhGia_65131708/Create?monAnId=1&nguyenLieuId=2&chiTietID=123
        //
        public ActionResult Create(long? monAnId, long? nguyenLieuId, long? chiTietID)
        {
            // 1. Kiểm tra đăng nhập
            long? currentUserID = Session["UserID"] as long?;
            if (currentUserID == null)
            {
                TempData["ReviewError"] = "Bạn cần đăng nhập để viết đánh giá.";
                return RedirectToAction("Login", "TaiKhoan_65131708");
            }

            // 2. Xác định đối tượng đánh giá và kiểm tra tồn tại
            object model = null;
            if (monAnId.HasValue)
            {
                var monAn = db.MonAns.Find(monAnId);
                if (monAn == null) return HttpNotFound();
                
                // Kiểm tra đã đánh giá chưa
                bool daDanhGia = db.DanhGias.Any(d => d.UserID == currentUserID && d.MonAnID == monAnId);
                if (daDanhGia)
                {
                    TempData["ReviewError"] = "Bạn đã đánh giá món ăn này rồi.";
                    return RedirectToAction("Details", "CongThuc_65131708", new { id = monAnId });
                }
                
                ViewBag.TenSanPham = monAn.TenMon;
                ViewBag.HinhAnh = monAn.HinhAnh;
                ViewBag.MonAnID = monAnId;
                ViewBag.LoaiSanPham = "MonAn";
                model = monAn;
            }
            else if (nguyenLieuId.HasValue)
            {
                var nguyenLieu = db.NguyenLieux.Find(nguyenLieuId);
                if (nguyenLieu == null) return HttpNotFound();

                // Kiểm tra đã đánh giá chưa
                bool daDanhGia = db.DanhGias.Any(d => d.UserID == currentUserID && d.NguyenLieuID == nguyenLieuId);
                if (daDanhGia)
                {
                    TempData["ReviewError"] = "Bạn đã đánh giá sản phẩm này rồi.";
                    return RedirectToAction("Details", "SanPham_65131708", new { id = nguyenLieuId });
                }

                ViewBag.TenSanPham = nguyenLieu.TenNguyenLieu;
                ViewBag.HinhAnh = "NguyenLieu/" + nguyenLieu.HinhAnh; // Lưu ý đường dẫn ảnh
                ViewBag.NguyenLieuID = nguyenLieuId;
                ViewBag.LoaiSanPham = "NguyenLieu";
                model = nguyenLieu;
            }
            else
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            // Pass chiTietID to ViewBag so form can submit it back
            ViewBag.ChiTietID = chiTietID;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddReview(FormCollection form, HttpPostedFileBase HinhAnhUpload)
        {
            long monAnID = 0;
            long nguyenLieuID = 0;

            try
            {
                // 1. Lấy ID an toàn (Không bị lỗi crash nếu thiếu 1 trong 2)
                long.TryParse(form["MonAnID"], out monAnID);
                long.TryParse(form["NguyenLieuID"], out nguyenLieuID);

                // 2. Kiểm tra đăng nhập
                long? currentUserID = Session["UserID"] as long?;
                if (currentUserID == null)
                {
                    TempData["ReviewError"] = "Bạn cần đăng nhập để thực hiện việc này.";

                    // Redirect về đúng trang user đang dùng
                    if (monAnID > 0) return RedirectToAction("Details", "CongThuc_65131708", new { id = monAnID });
                    if (nguyenLieuID > 0) return RedirectToAction("Details", "SanPham_65131708", new { id = nguyenLieuID });

                    return RedirectToAction("Index", "Home_65131708");
                }

                // 3. Kiểm tra chọn sao
                int soSaoDaChon = 0;
                if (!int.TryParse(form["SoSao"], out soSaoDaChon) || soSaoDaChon < 1 || soSaoDaChon > 5)
                {
                    TempData["ReviewError"] = "Vui lòng chọn đánh giá từ 1 đến 5 sao.";
                    if (monAnID > 0) return RedirectToAction("Details", "CongThuc_65131708", new { id = monAnID });
                    if (nguyenLieuID > 0) return RedirectToAction("Details", "SanPham_65131708", new { id = nguyenLieuID });
                    return RedirectToAction("Index", "Home_65131708");
                }

                // 4. Xử lý nội dung
                string noiDungNhap = form["NoiDung"];
                string noiDungLuu = string.IsNullOrEmpty(noiDungNhap) ? "" : noiDungNhap.Trim();

                // === KIỂM TRA TỪ VI PHẠM ===
                var profanityService = new ProfanityFilterService(db);
                var checkResult = profanityService.CheckContent(noiDungLuu);

                // 5. Tạo đối tượng đánh giá (Linh hoạt cho cả Món ăn & Nguyên liệu)
                var danhGia = new DanhGia
                {
                    MonAnID = (monAnID > 0) ? (long?)monAnID : null,
                    NguyenLieuID = (nguyenLieuID > 0) ? (long?)nguyenLieuID : null,
                    UserID = currentUserID.Value,
                    SoSao = soSaoDaChon,
                    NoiDung = noiDungLuu,
                    NgayDanhGia = DateTime.Now
                };

                // Gán trạng thái kiểm duyệt
                if (checkResult.ContainsProfanity)
                {
                    danhGia.TrangThai = -1; // Bị cấm
                    danhGia.GhiChuKiemDuyet = "Chứa từ vi phạm: " + string.Join(", ", checkResult.ViolatedWords);
                }
                else
                {
                    danhGia.TrangThai = 0; // Bình thường
                }

                // 6. Xử lý ảnh upload
                if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                {
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var ext = Path.GetExtension(HinhAnhUpload.FileName).ToLower();
                    if (!allowedExtensions.Contains(ext))
                    {
                        TempData["ReviewError"] = "Chỉ chấp nhận file ảnh (.jpg, .jpeg, .png, .gif).";
                        if (monAnID > 0) return RedirectToAction("Details", "CongThuc_65131708", new { id = monAnID });
                        return RedirectToAction("Details", "SanPham_65131708", new { id = nguyenLieuID });
                    }

                    string fileName = Path.GetFileNameWithoutExtension(HinhAnhUpload.FileName);
                    string uniqueFileName = fileName + "_" + Guid.NewGuid().ToString().Substring(0, 8) + ext;
                    string savePath = Path.Combine(Server.MapPath("~/Images/Reviews/"), uniqueFileName);
                    HinhAnhUpload.SaveAs(savePath);
                    danhGia.HinhAnhURL = uniqueFileName;
                }

                // 7. Lưu vào DB
                db.DanhGias.Add(danhGia);

        
                // Cập nhật trạng thái "Đã đánh giá" cho chi tiết đơn hàng (nếu có)
                if (long.TryParse(form["chiTietID"], out long chiTietID_fromForm) && chiTietID_fromForm > 0)
                {
                    var chiTietDonHang = db.DonHang_ChiTiet.Find(chiTietID_fromForm);
                    if (chiTietDonHang != null)
                    {
                        // Kiểm tra xem review này có khớp với item trong đơn hàng không
                        bool isValidReview = false;
                        
                        // Nếu đánh giá nguyên liệu, check NguyenLieuID
                        if (nguyenLieuID > 0 && chiTietDonHang.NguyenLieuID == nguyenLieuID)
                        {
                            isValidReview = true;
                        }
                        // Nếu đánh giá món ăn, check MonAnID (nếu có trong model)
                        // Note: DonHang_ChiTiet có thể không có MonAnID, tùy thiết kế DB
                        
                        if (isValidReview)
                        {
                            chiTietDonHang.DaDanhGia = true;
                            db.Entry(chiTietDonHang).State = EntityState.Modified;
                        }
                    }
                }

                db.SaveChanges();

                // 8. Thông báo kết quả
                if (checkResult.ContainsProfanity)
                {
                    SendProfanityNotificationToAdmin(danhGia, checkResult.ViolatedWords);
                    TempData["ReviewProfanity"] = "Đánh giá đang chờ duyệt do chứa nội dung nhạy cảm.";
                }
                else
                {
                    TempData["ReviewSuccess"] = "Gửi đánh giá thành công! Cảm ơn bạn.";
                }

                // 9. Redirect về đúng trang
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = true, message = "Gửi đánh giá thành công!" });
                }

                if (monAnID > 0) return RedirectToAction("Details", "CongThuc_65131708", new { id = monAnID });
                return RedirectToAction("Details", "SanPham_65131708", new { id = nguyenLieuID });
            }
            catch (Exception ex)
            {
                TempData["ReviewError"] = "Lỗi hệ thống: " + ex.Message;
                // Cố gắng redirect về đúng chỗ kể cả khi lỗi
                if (monAnID > 0) return RedirectToAction("Details", "CongThuc_65131708", new { id = monAnID });
                if (nguyenLieuID > 0) return RedirectToAction("Details", "SanPham_65131708", new { id = nguyenLieuID });

                return RedirectToAction("Index", "Home_65131708");
            }
        }


        // API: Get review detail for modal
        [HttpGet]
        public ActionResult GetReviewDetail(long? nguyenLieuId, long? monAnId)
        {
            long? currentUserID = Session["UserID"] as long?;
            if (currentUserID == null) return Json(new { success = false, message = "Unauthorized" }, JsonRequestBehavior.AllowGet);

            DanhGia review = null;
            if (nguyenLieuId.HasValue)
            {
                review = db.DanhGias.FirstOrDefault(d => d.UserID == currentUserID && d.NguyenLieuID == nguyenLieuId);
            }
            else if (monAnId.HasValue)
            {
                review = db.DanhGias.FirstOrDefault(d => d.UserID == currentUserID && d.MonAnID == monAnId);
            }

            if (review == null) return Json(new { success = false, message = "Not found" }, JsonRequestBehavior.AllowGet);

            return Json(new {
                success = true,
                data = new {
                    soSao = review.SoSao,
                    noiDung = review.NoiDung,
                    ngayDanhGia = review.NgayDanhGia.HasValue ? review.NgayDanhGia.Value.ToString("dd/MM/yyyy HH:mm") : "",
                    hinhAnh = review.HinhAnhURL,
                    phanHoi = review.PhanHoiTuAdmin,
                    ngayPhanHoi = review.NgayPhanHoi.HasValue ? review.NgayPhanHoi.Value.ToString("dd/MM/yyyy HH:mm") : null
                }
            }, JsonRequestBehavior.AllowGet);
        }

        //
        // POST: /DanhGia_65131708/Edit/5
        //
        //
        // GET: /DanhGia_65131708/Edit/5
        //
        public ActionResult Edit(long? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            DanhGia danhGia = db.DanhGias.Find(id);
            if (danhGia == null)
            {
                return HttpNotFound();
            }

            // --- Kiểm tra quyền ---
            long? currentUserID = Session["UserID"] as long?;
            string currentUserRole = Session["UserRole"] as string;

            if (danhGia.UserID != currentUserID && currentUserRole != "Admin")
            {
                TempData["ReviewError"] = "Bạn không có quyền sửa bình luận này.";
                if (danhGia.MonAnID != null)
                    return RedirectToAction("Details", "CongThuc_65131708", new { id = danhGia.MonAnID });
                else
                    return RedirectToAction("LichSuDanhGia");
            }

            // Pass ID needed for "Cancel" button redirection
            ViewBag.MonAnID = danhGia.MonAnID;
            ViewBag.NguyenLieuID = danhGia.NguyenLieuID;
            
            return View(danhGia);
        }

        //
        // POST: /DanhGia_65131708/Edit/5
        //
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "DanhGiaID,SoSao,NoiDung")] DanhGia danhGia, HttpPostedFileBase HinhAnhUpload, bool XoaHinhAnh = false)
        {
            var danhGiaToUpdate = db.DanhGias.Find(danhGia.DanhGiaID);
            if (danhGiaToUpdate == null)
            {
                return HttpNotFound();
            }

            // --- Kiểm tra quyền ---
            long? currentUserID = Session["UserID"] as long?;
            string currentUserRole = Session["UserRole"] as string;

            if (danhGiaToUpdate.UserID != currentUserID && currentUserRole != "Admin")
            {
                TempData["ReviewError"] = "Bạn không có quyền sửa bình luận này.";
                if (danhGiaToUpdate.MonAnID != null)
                    return RedirectToAction("Details", "CongThuc_65131708", new { id = danhGiaToUpdate.MonAnID });
                else
                    return RedirectToAction("LichSuDanhGia");
            }
         
            if (danhGia.SoSao < 1 || danhGia.SoSao > 5)
            {
                ModelState.AddModelError("SoSao", "Số sao không hợp lệ");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    string oldImage = danhGiaToUpdate.HinhAnhURL;

                    if (XoaHinhAnh)
                    {
                        if (!string.IsNullOrEmpty(oldImage))
                        {
                            DeleteFile(oldImage);
                        }
                        danhGiaToUpdate.HinhAnhURL = null;
                    }
                    else if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                    {
                        if (!string.IsNullOrEmpty(oldImage))
                        {
                            DeleteFile(oldImage);
                        }
                        string fileName = Path.GetFileNameWithoutExtension(HinhAnhUpload.FileName);
                        string uniqueFileName = fileName + "_" + Guid.NewGuid().ToString().Substring(0, 8) + Path.GetExtension(HinhAnhUpload.FileName);
                        string savePath = Path.Combine(Server.MapPath("~/Images/Reviews/"), uniqueFileName);
                        HinhAnhUpload.SaveAs(savePath);
                        danhGiaToUpdate.HinhAnhURL = uniqueFileName;
                    }

                    // Cập nhật các trường khác
                    danhGiaToUpdate.SoSao = danhGia.SoSao;

                    // --- SỬA: Cho phép nội dung rỗng ---
                    danhGiaToUpdate.NoiDung = (danhGia.NoiDung ?? "").Trim();
                    // ----------------------------------

                    db.SaveChanges();

                    TempData["ReviewSuccess"] = "Cập nhật bình luận thành công!";

                    // Redirect thông minh: Nếu là Món Ăn về Món Ăn, nếu Nguyên Liệu thì về Lịch Sử (hoặc trang NL)
                    if (danhGiaToUpdate.MonAnID != null)
                    {
                        return RedirectToAction("Details", "CongThuc_65131708", new { id = danhGiaToUpdate.MonAnID });
                    }
                    else
                    {
                        return RedirectToAction("LichSuDanhGia");
                    }
                }
                catch (Exception ex)
                {
                    TempData["ReviewError"] = "Lỗi khi cập nhật: " + ex.Message;
                }
            }

            if (Request.IsAjaxRequest())
            {
                 // Nếu thành công và là AJAX
                 if (ModelState.IsValid)
                    return Json(new { success = true, message = "Cập nhật thành công!" });
                 
                 // Nếu lỗi validation, trả về view (Global JS sẽ inject vào modal)
                 ViewBag.MonAnID = danhGia.MonAnID;
                 return View(danhGia);
            }

            ViewBag.MonAnID = danhGiaToUpdate.MonAnID;
            return View(danhGiaToUpdate);
        }

        //
        // GET: /DanhGia_65131708/Delete/5
        //
        public ActionResult Delete(long? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            }
            DanhGia danhGia = db.DanhGias.Find(id);
            if (danhGia == null)
            {
                return HttpNotFound();
            }

            // --- Kiểm tra quyền ---
            long? currentUserID = Session["UserID"] as long?;
            string currentUserRole = Session["UserRole"] as string;

            if (danhGia.UserID != currentUserID && currentUserRole != "Admin")
            {
                TempData["ReviewError"] = "Bạn không có quyền xóa bình luận này.";
                if (danhGia.MonAnID != null)
                    return RedirectToAction("Details", "CongThuc_65131708", new { id = danhGia.MonAnID });
                else
                    return RedirectToAction("LichSuDanhGia");
            }
            // --- Hết kiểm tra quyền ---

            return View(danhGia);
        }

        //
        // POST: /DanhGia_65131708/Delete/5
        //
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(long id)
        {
            DanhGia danhGia = db.DanhGias.Find(id);

            // --- Kiểm tra quyền ---
            long? currentUserID = Session["UserID"] as long?;
            string currentUserRole = Session["UserRole"] as string;

            if (danhGia.UserID != currentUserID && currentUserRole != "Admin")
            {
                TempData["ReviewError"] = "Bạn không có quyền xóa bình luận này.";
                if (danhGia.MonAnID != null)
                    return RedirectToAction("Details", "CongThuc_65131708", new { id = danhGia.MonAnID });
                else
                    return RedirectToAction("LichSuDanhGia");
            }
            // --- Hết kiểm tra quyền ---

            long? monAnID = danhGia.MonAnID;
            long? nguyenLieuID = danhGia.NguyenLieuID;
            string hinhAnhCanXoa = danhGia.HinhAnhURL;

            db.DanhGias.Remove(danhGia);
            db.SaveChanges();

            if (!string.IsNullOrEmpty(hinhAnhCanXoa))
            {
                DeleteFile(hinhAnhCanXoa);
            }

            TempData["ReviewSuccess"] = "Đã xóa bình luận thành công.";

            if (Request.IsAjaxRequest())
            {
                return Json(new { success = true, message = "Đã xóa bình luận thành công." });
            }

            // Logic điều hướng: Nếu là đánh giá Món Ăn -> Về trang chi tiết Món Ăn
            if (monAnID != null)
            {
                return RedirectToAction("Details", "CongThuc_65131708", new { id = monAnID });
            }
            // Nếu là đánh giá Nguyên Liệu -> Về trang chi tiết Nguyên Liệu (Giả sử bạn có Controller này)
            else if (nguyenLieuID != null)
            {
                return RedirectToAction("Details", "SanPham_65131708", new { id = nguyenLieuID });
            }

            // Mặc định về lịch sử
            return RedirectToAction("LichSuDanhGia");
        }

        //
        // GET: /DanhGia_65131708/LichSuDanhGia
        // (Action xem lịch sử đánh giá CẢ MÓN ĂN VÀ NGUYÊN LIỆU)
        //
        public ActionResult LichSuDanhGia()
        {
            // 1. Kiểm tra đăng nhập (giữ nguyên)
            long? currentUserID = Session["UserID"] as long?;
            if (currentUserID == null)
            {
                TempData["ReviewError"] = "Bạn cần đăng nhập để xem lịch sử đánh giá.";
                return RedirectToAction("Login", "TaiKhoan_65131708");
            }

            // 2. Lấy tất cả đánh giá của user
            var lichSuDanhGia = db.DanhGias
                                     .Include(dg => dg.MonAn)      // Tải thông tin Món Ăn
                                     .Include(dg => dg.NguyenLieu)  // Tải thông tin Nguyên Liệu
                                     .Where(dg => dg.UserID == currentUserID.Value)
                                     .OrderByDescending(dg => dg.NgayDanhGia)
                                     .ToList();

            // 3. Trả về View (giữ nguyên)
            return View(lichSuDanhGia);
        }

        //
        // GET: /DanhGia_65131708/PosterIndex
        // Poster: Quản lý đánh giá các món ăn của mình
        //
        public ActionResult PosterIndex(string search, int? rating, int? page)
        {
            // 1. Kiểm tra quyền Poster
            string currentUserRole = Session["UserRole"] as string;
            long? currentUserID = Session["UserID"] as long?;

            if (currentUserRole != "Poster" || currentUserID == null)
            {
                return RedirectToAction("Index", "Home_65131708");
            }

            // 2. Query: Chỉ lấy đánh giá thuộc về Món Ăn do Poster này tạo
            var query = db.DanhGias
                .Include(d => d.User)
                .Include(d => d.MonAn)
                .Where(d => d.MonAn != null && d.MonAn.NguoiTaoID == currentUserID);

            // Filter by search (người đánh giá hoặc nội dung hoặc tên món)
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(d =>
                    d.User.HoTen.Contains(search) ||
                    d.NoiDung.Contains(search) ||
                    d.MonAn.TenMon.Contains(search)
                );
            }

            // Filter by rating
            if (rating.HasValue && rating.Value >= 1 && rating.Value <= 5)
            {
                query = query.Where(d => d.SoSao == rating.Value);
            }

            // Thống kê sơ bộ (trước khi phân trang)
            ViewBag.TotalReviews = query.Count();
            ViewBag.AverageRating = query.Any() ? Math.Round(query.Average(d => d.SoSao) ?? 0, 1) : 0;

            // Sort & Pagination
            var listDanhGia = query.OrderByDescending(d => d.NgayDanhGia);
            
            int pageSize = 6; // Grid 2 hoặc 3 cột thì 6 là đẹp
            int pageNumber = (page ?? 1);

            ViewBag.Search = search;
            ViewBag.CurrentRating = rating;

            return View(listDanhGia.ToPagedList(pageNumber, pageSize));
        }

        //
        // GET: /DanhGia_65131708/AdminIndex
        // Admin: Quản lý tất cả đánh giá
        //
        public ActionResult AdminIndex(string search, int? rating, string type, string responseStatus)
        {
            // Kiểm tra quyền Admin
            string currentUserRole = Session["UserRole"] as string;
            if (currentUserRole != "Admin")
            {
                TempData["Error"] = "Bạn không có quyền truy cập trang này.";
                return RedirectToAction("Index", "AdminHome_65131708");
            }

            var query = db.DanhGias
                .Include(d => d.User)
                .Include(d => d.MonAn)
                .Include(d => d.NguyenLieu)
                .AsQueryable();

            // Filter by search (user name or review content)
            if (!string.IsNullOrEmpty(search))
            {
                search = search.Trim();
                query = query.Where(d =>
                    d.User.HoTen.Contains(search) ||
                    (!string.IsNullOrEmpty(d.NoiDung) && d.NoiDung.Contains(search)) ||
                    (d.MonAn != null && d.MonAn.TenMon.Contains(search)) ||
                    (d.NguyenLieu != null && d.NguyenLieu.TenNguyenLieu.Contains(search))
                );
            }

            // Filter by rating
            if (rating.HasValue && rating.Value >= 1 && rating.Value <= 5)
            {
                query = query.Where(d => d.SoSao == rating.Value);
            }

            // Filter by type (MonAn or NguyenLieu)
            if (!string.IsNullOrEmpty(type))
            {
                if (type == "MonAn")
                    query = query.Where(d => d.MonAnID != null);
                else if (type == "NguyenLieu")
                    query = query.Where(d => d.NguyenLieuID != null);
            }

            // Filter by response status
            if (!string.IsNullOrEmpty(responseStatus))
            {
                if (responseStatus == "ChuaPhanHoi")
                    query = query.Where(d => string.IsNullOrEmpty(d.PhanHoiTuAdmin));
                else if (responseStatus == "DaPhanHoi")
                    query = query.Where(d => !string.IsNullOrEmpty(d.PhanHoiTuAdmin));
            }

            var danhSachDanhGia = query.OrderByDescending(d => d.NgayDanhGia).ToList();

            // Thống kê
            ViewBag.TotalReviews = db.DanhGias.Count();
            ViewBag.AverageRating = db.DanhGias.Average(d => d.SoSao) ?? 0;
            ViewBag.Rating5 = db.DanhGias.Count(d => d.SoSao == 5);
            ViewBag.Rating4 = db.DanhGias.Count(d => d.SoSao == 4);
            ViewBag.Rating3 = db.DanhGias.Count(d => d.SoSao == 3);
            ViewBag.Rating2 = db.DanhGias.Count(d => d.SoSao == 2);
            ViewBag.Rating1 = db.DanhGias.Count(d => d.SoSao == 1);

            ViewBag.Search = search;
            ViewBag.Rating = rating;
            ViewBag.Type = type;
            ViewBag.ResponseStatus = responseStatus;

            return View(danhSachDanhGia);
        }

        //
        // POST: /DanhGia_65131708/SaveResponse
        // Admin: Lưu phản hồi cho đánh giá
        //
        [HttpPost]
        public ActionResult SaveResponse(long reviewId, string responseText)
        {
            // Kiểm tra quyền Admin hoặc Poster
            string currentUserRole = Session["UserRole"] as string;
            long? currentUserID = Session["UserID"] as long?;

            if (currentUserRole != "Admin" && currentUserRole != "Poster")
            {
                return Json(new { success = false, message = "Không có quyền." });
            }

            try
            {
                // Include MonAn để check quyền sở hữu nếu là Poster
                var review = db.DanhGias.Include(d => d.MonAn).FirstOrDefault(d => d.DanhGiaID == reviewId);
                
                if (review == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đánh giá" });
                }

                // Nếu là Poster, kiểm tra xem món ăn này có phải của họ không
                if (currentUserRole == "Poster")
                {
                    // Chỉ được phản hồi đánh giá món ăn (MonAn != null) và phải là người tạo món đó
                    if (review.MonAn == null || review.MonAn.NguoiTaoID != currentUserID)
                    {
                        return Json(new { success = false, message = "Bạn chỉ có thể phản hồi đánh giá cho món ăn của mình." });
                    }
                }

                review.PhanHoiTuAdmin = responseText;
                db.SaveChanges();

                return Json(new { success = true, message = "Đã lưu phản hồi thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        //
        // POST: /DanhGia_65131708/ApproveReview
        // Admin: Duyệt đánh giá bị vi phạm
        //
        [HttpPost]
        public ActionResult ApproveReview(long reviewId)
        {
            // Kiểm tra quyền Admin
            string currentUserRole = Session["UserRole"] as string;
            if (currentUserRole != "Admin")
            {
                return Json(new { success = false, message = "Không có quyền." });
            }

            try
            {
                var review = db.DanhGias.Find(reviewId);
                if (review == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đánh giá" });
                }

                // Chuyển từ vi phạm (-1) về bình thường (0)
                review.TrangThai = 0;
                review.GhiChuKiemDuyet = "Đã duyệt bởi Admin";
                db.SaveChanges();

                return Json(new { success = true, message = "Đã duyệt đánh giá thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        //
        // POST: /DanhGia_65131708/AdminDeleteReview
        // Admin: Xóa đánh giá từ AdminIndex
        //
        [HttpPost]
        public ActionResult AdminDeleteReview(long reviewId)
        {
            // Kiểm tra quyền Admin
            string currentUserRole = Session["UserRole"] as string;
            if (currentUserRole != "Admin")
            {
                return Json(new { success = false, message = "Không có quyền." });
            }

            try
            {
                var review = db.DanhGias.Find(reviewId);
                if (review == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đánh giá" });
                }

                // Xóa hình ảnh nếu có
                if (!string.IsNullOrEmpty(review.HinhAnhURL))
                {
                    DeleteFile(review.HinhAnhURL);
                }

                db.DanhGias.Remove(review);
                db.SaveChanges();

                return Json(new { success = true, message = "Đã xóa đánh giá thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        //
        // POST: /DanhGia_65131708/BulkDelete
        // Admin: Xóa nhiều đánh giá
        //
        [HttpPost]
        public JsonResult BulkDelete(List<long> ids)
        {
            // Kiểm tra quyền Admin
            string currentUserRole = Session["UserRole"] as string;
            if (currentUserRole != "Admin")
            {
                return Json(new { success = false, message = "Không có quyền." });
            }

            try
            {
                if (ids == null || ids.Count == 0)
                {
                    return Json(new { success = false, message = "Chưa chọn đánh giá nào." });
                }

                var danhGiaToDelete = db.DanhGias.Where(d => ids.Contains(d.DanhGiaID)).ToList();
                
                foreach (var danhGia in danhGiaToDelete)
                {
                    // Xóa hình ảnh nếu có
                    if (!string.IsNullOrEmpty(danhGia.HinhAnhURL))
                    {
                        DeleteFile(danhGia.HinhAnhURL);
                    }
                    db.DanhGias.Remove(danhGia);
                }

                db.SaveChanges();
                return Json(new { success = true, message = $"Đã xóa {danhGiaToDelete.Count} đánh giá." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // --- Hàm hỗ trợ xóa file ---
        private void DeleteFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return;
            try
            {
                string path = Path.Combine(Server.MapPath("~/Images/Reviews/"), fileName);
                if (System.IO.File.Exists(path))
                {
                    System.IO.File.Delete(path);
                }
            }
            catch (Exception)
            {
                // (Bỏ qua lỗi xóa file)
            }
        }

        // --- Hàm gửi thông báo cho Admin khi phát hiện từ vi phạm ---
        private void SendProfanityNotificationToAdmin(DanhGia danhGia, List<string> violatedWords)
        {
            try
            {
                // Lấy danh sách tất cả Admin (RoleID = 1)
                var admins = db.Users.Where(u => u.RoleID == 1).ToList();

                foreach (var admin in admins)
                {
                    var thongBao = new ThongBao
                    {
                        UserID = admin.UserID,
                        TieuDe = "⚠️ Phát hiện đánh giá vi phạm",
                        NoiDung = $"Đánh giá #{danhGia.DanhGiaID} của user ID {danhGia.UserID} chứa từ vi phạm: {string.Join(", ", violatedWords)}. Vui lòng kiểm tra và xử lý.",
                        LoaiThongBao = "warning",
                        DaDoc = false,
                        NgayTao = DateTime.Now,
                        LienKet = Url.Action("AdminIndex", "QuanLyDanhGia_65131708")
                    };
                    db.ThongBaos.Add(thongBao);
                }
                db.SaveChanges();
            }
            catch (Exception)
            {
                // Bỏ qua lỗi gửi thông báo, không ảnh hưởng đến việc lưu đánh giá
            }
        }

        // API: Đếm tổng số đánh giá (cho badge sidebar)
        [HttpGet]
        public JsonResult GetReviewCount()
        {
            try
            {
                // Chỉ đếm đánh giá chưa có phản hồi
                var query = db.DanhGias.Where(d => string.IsNullOrEmpty(d.PhanHoiTuAdmin));
                
                string currentUserRole = Session["UserRole"] as string;
                long? currentUserID = Session["UserID"] as long?;

                if (currentUserRole == "Poster" && currentUserID.HasValue)
                {
                    // Nếu là Poster, chỉ đếm đánh giá thuộc món ăn của mình
                     query = query.Where(d => d.MonAn != null && d.MonAn.NguoiTaoID == currentUserID);
                }

                int totalReviews = query.Count();
                return Json(new { success = true, count = totalReviews }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }


        // 3. Phương thức Dispose 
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
