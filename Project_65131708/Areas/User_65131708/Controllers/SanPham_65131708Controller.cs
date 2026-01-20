using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;
using Project_65131708.Attributes;
using Project_65131708.Areas.Admin_65131708.Controllers;

namespace Project_65131708.Areas.User_65131708.Controllers
{
    public class SanPham_65131708Controller : Controller
    {
        private readonly Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();

        private const string TRANG_THAI_HOAN_THANH = "Hoàn thành";

        #region === HELPER (Get Cart, UserID) ===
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

        private GioHang GetOrCreateCurrentUserCart()
        {
            long? currentUserID = GetCurrentUserId();
            if (currentUserID == null) return null;

            GioHang cart = db.GioHangs.FirstOrDefault(g => g.UserID == currentUserID.Value);

            if (cart == null)
            {
                cart = new GioHang
                {
                    UserID = currentUserID.Value,
                    NgayTao = DateTime.Now
                };
                db.GioHangs.Add(cart);
                db.SaveChanges();
            }
            return cart;
        }

        private int GetCartItemsCount()
        {
            long? currentUserID = GetCurrentUserId();
            if (currentUserID == null) return 0;

            var cart = db.GioHangs.FirstOrDefault(g => g.UserID == currentUserID.Value);
            if (cart == null) return 0;

            return db.GioHang_ChiTiet.Count(c => c.GioHangID == cart.GioHangID);
        }
        #endregion

        #region === Chức năng USER (Index, Details, AddToCart) ===

        // GET: SanPham_65131708/Index
        public ActionResult Index(string search, long? danhMucId, decimal? giaMin = null, decimal? giaMax = null)
        {
            IQueryable<NguyenLieu> query = db.NguyenLieux
                .Include(n => n.DanhMucNguyenLieu)
                .Include(n => n.KhuyenMais)
                .Where(n => n.IsDeleted == false);

            ViewBag.ListDanhMuc = db.DanhMucNguyenLieux
                                     .Where(x => x.ParentID == null && x.IsDeleted == false)
                                     .OrderBy(x => x.TenDanhMuc)
                                     .ToList();

            if (danhMucId.HasValue)
            {
                query = query.Where(n => n.DanhMucID == danhMucId
                                      || n.DanhMucNguyenLieu.ParentID == danhMucId);
            }

            if (giaMin.HasValue)
            {
                if (giaMin.Value < 0) giaMin = 0;
                query = query.Where(n => n.Gia >= giaMin.Value);
            }

            if (giaMax.HasValue)
            {
                if (giaMax.Value < 0) giaMax = 0;
                query = query.Where(n => n.Gia <= giaMax.Value);
            }

            if (!string.IsNullOrEmpty(search))
            {
                string searchTrimmed = search.Trim();
                query = query.Where(n =>
                    n.TenNguyenLieu.Contains(searchTrimmed) ||
                    (n.DonVi != null && n.DonVi.Contains(searchTrimmed))
                );
            }

            var nguyenLieuList = query.OrderByDescending(n => n.NgayTao).ToList();

            ViewBag.CurrentSearch = search;
            ViewBag.CurrentDanhMucID = danhMucId;
            ViewBag.CurrentGiaMin = giaMin;
            ViewBag.CurrentGiaMax = giaMax;
            ViewBag.IsAdmin = (Session["UserRole"] as string == "Admin");

            // Campaign Banner Logic
            var activeCampaigns = db.KhuyenMais
                .Where(k => k.NgayKetThuc > DateTime.Now)
                .GroupBy(k => new { k.TenChuongTrinh, k.NgayBatDau, k.NgayKetThuc })
                .Select(g => new CampaignModel
                {
                    Ten = g.Key.TenChuongTrinh,
                    Start = g.Key.NgayBatDau,
                    End = g.Key.NgayKetThuc,
                    Discount = g.Max(k => k.TiLeGiamGia),
                    Count = g.Count()
                })
                .OrderBy(x => x.Start)
                .ToList();

            ViewBag.ActiveCampaigns = activeCampaigns;

            return View("~/Areas/User_65131708/Views/SanPham_65131708/Index.cshtml", nguyenLieuList);
        }

        // GET: SanPham_65131708/Details/5
        public ActionResult Details(long? id, long? chiTietID)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var item = db.NguyenLieux
                .Include(n => n.DanhMucNguyenLieu)
                .Include(n => n.KhuyenMais)
                .Include(n => n.DanhGias.Select(dg => dg.User))
                .FirstOrDefault(n => n.NguyenLieuID == id && n.IsDeleted == false);

            if (item == null) return HttpNotFound();

            if (item.DanhGias != null)
            {
                item.DanhGias = item.DanhGias
                    .Where(dg => dg.TrangThai == null || dg.TrangThai >= 0)
                    .OrderByDescending(dg => dg.NgayDanhGia)
                    .ToList();
            }

            ViewBag.IsAdmin = (Session["UserRole"] as string == "Admin");

            var phanLoais = db.PhanLoais.Where(p => p.NguyenLieuID == id).ToList();
            ViewBag.PhanLoais = phanLoais;
            var activeSale = item.KhuyenMais
                .Where(k => k.NgayBatDau <= DateTime.Now && k.NgayKetThuc > DateTime.Now)
                .OrderByDescending(k => k.TiLeGiamGia)
                .FirstOrDefault();

            if (activeSale != null)
            {
                ViewBag.IsSale = true;
                ViewBag.SalePrice = activeSale.GiaSauGiam;
                ViewBag.Discount = activeSale.TiLeGiamGia;
                ViewBag.CampaignName = activeSale.TenChuongTrinh;
                ViewBag.SaleEndTime = activeSale.NgayKetThuc;
            }
            else
            {
                ViewBag.IsSale = false;
            }

            // =========================================================
            // ?? PH?N S?A L?I (FIX): Ki?m tra quy?n dánh giá ??
            // =========================================================
            bool daMuaHang = false;
            long? currentUserId = GetCurrentUserId();

            if (currentUserId != null)
            {
                daMuaHang = db.DonHangs
                    .Any(dh => dh.UserID == currentUserId.Value
                             && dh.TrangThai == TRANG_THAI_HOAN_THANH
                             && dh.DonHang_ChiTiet.Any(ct => ct.NguyenLieuID == id));

                bool daDanhGia = db.DanhGias.Any(dg => dg.NguyenLieuID == id && dg.UserID == currentUserId.Value);

                ViewBag.HasPurchased = daMuaHang;

                ViewBag.DuocPhepDanhGia = daMuaHang && !daDanhGia;
                ViewBag.ThongBaoLyDo = daDanhGia ? "Bạn đã đánh giá sản phẩm này rồi." : "Bạn cần mua sản phẩm này để đánh giá.";
            }
            else
            {
                ViewBag.HasPurchased = false; 
                ViewBag.DuocPhepDanhGia = false;
                ViewBag.ThongBaoLyDo = "Bạn cần đăng nhập và mua hàng để đánh giá.";
            }
            // =========================================================

            if (chiTietID.HasValue) ViewBag.ChiTietID = chiTietID.Value;

            return View("~/Areas/User_65131708/Views/SanPham_65131708/Details.cshtml", item);
        }

        #endregion

        #region === AJAX Actions (AddToCart, View Count) ===

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult TangLuotXem(long id)
        {
            try
            {
                var item = db.NguyenLieux.FirstOrDefault(n => n.NguyenLieuID == id && n.IsDeleted == false);
                if (item != null)
                {
                    item.LuotXem = (item.LuotXem ?? 0) + 1;
                    db.Entry(item).State = EntityState.Modified;
                    db.SaveChanges();
                    return Json(new { success = true, luotXem = item.LuotXem ?? 0 });
                }
            }
            catch (Exception) { }
            return Json(new { success = false });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult CapNhatSoLuong(long id, int soLuongMua, string hanhDong, long? phanLoaiID)
        {
            try
            {
                var userId = GetCurrentUserId();
                if (userId == null) return Json(new { success = false, message = "Vui lòng đăng nhập để thêm vào giỏ hàng." });

                long nguyenLieuID_toSave = id;
                long? phanLoaiID_toSave = null;
                decimal giaBan = 0;
                int tonKhoHienTai = 0;
                string donVi = "";
                string tenSanPham = "";

                var activeSale = db.KhuyenMais
                    .Where(k => k.NguyenLieuID == id
                             && k.NgayBatDau <= DateTime.Now
                             && k.NgayKetThuc > DateTime.Now)
                    .OrderByDescending(k => k.TiLeGiamGia)
                    .FirstOrDefault();

                int phanTramGiam = activeSale != null ? (activeSale.TiLeGiamGia ?? 0) : 0;
                bool coKhuyenMai = phanTramGiam > 0;

                if (phanLoaiID.HasValue)
                {
                    var phanLoai = db.PhanLoais
                                     .Include(p => p.NguyenLieu)
                                     .FirstOrDefault(p => p.PhanLoaiID == phanLoaiID.Value);

                    if (phanLoai == null || phanLoai.NguyenLieuID != id)
                        return Json(new { success = false, message = "Không tìm th?y phân lo?i s?n ph?m." });

                    phanLoaiID_toSave = phanLoai.PhanLoaiID;
                    nguyenLieuID_toSave = phanLoai.NguyenLieuID;
                    decimal giaGocPhanLoai = phanLoai.Gia;

                    if (coKhuyenMai)
                    {
                        decimal soTienGiam = giaGocPhanLoai * phanTramGiam / 100;
                        giaBan = giaGocPhanLoai - soTienGiam;
                    }
                    else
                    {
                        giaBan = giaGocPhanLoai;
                    }

                    tonKhoHienTai = phanLoai.SoLuongTon;
                    tenSanPham = $"{phanLoai.NguyenLieu.TenNguyenLieu} ({phanLoai.TenPhanLoai})";
                    donVi = phanLoai.NguyenLieu.DonVi ?? "";
                }
                else
                {
                    var nguyenLieu = db.NguyenLieux.FirstOrDefault(n => n.NguyenLieuID == id && n.IsDeleted == false);
                    if (nguyenLieu == null) return Json(new { success = false, message = "Không tìm th?y s?n ph?m." });

                    phanLoaiID_toSave = null;
                    nguyenLieuID_toSave = nguyenLieu.NguyenLieuID;
                    decimal giaGocNguyenLieu = nguyenLieu.Gia ?? 0;

                    if (coKhuyenMai)
                    {
                        if (activeSale.GiaSauGiam.HasValue && activeSale.GiaSauGiam.Value > 0)
                        {
                            giaBan = activeSale.GiaSauGiam.Value;
                        }
                        else
                        {
                            decimal soTienGiam = giaGocNguyenLieu * phanTramGiam / 100;
                            giaBan = giaGocNguyenLieu - soTienGiam;
                        }
                    }
                    else
                    {
                        giaBan = giaGocNguyenLieu;
                    }

                    tonKhoHienTai = nguyenLieu.SoLuong ?? 0;
                    tenSanPham = nguyenLieu.TenNguyenLieu;
                    donVi = nguyenLieu.DonVi ?? "";
                }

                if (hanhDong == "muangay")
                {
                    var buyNowItem = new
                    {
                        NguyenLieuID = nguyenLieuID_toSave,
                        PhanLoaiID = phanLoaiID_toSave,
                        SoLuong = soLuongMua,
                        GiaBan = giaBan,
                        TenSanPham = tenSanPham,
                        TonKho = tonKhoHienTai
                    };

                    Session["BuyNowItem"] = buyNowItem;
                    return Json(new { success = true, addedItems = soLuongMua, isBuyNow = true });
                }
                else
                {
                    var cart = GetOrCreateCurrentUserCart();
                    if (cart == null) return Json(new { success = false, message = "Vui lòng dang nh?p d? thêm vào gi? hàng." });

                    var existingItem = db.GioHang_ChiTiet.FirstOrDefault(
                        c => c.GioHangID == cart.GioHangID
                          && c.NguyenLieuID == nguyenLieuID_toSave
                          && c.PhanLoaiID == phanLoaiID_toSave
                    );

                    decimal currentInCart = (existingItem != null) ? (existingItem.SoLuong ?? 0) : 0;

                    if (tonKhoHienTai < (currentInCart + soLuongMua))
                    {
                        return Json(new
                        {
                            success = false,
                            message = $"Tồn kho không đủ. Bạn đã có {currentInCart} {donVi} trong giỏ, kho còn {tonKhoHienTai} {donVi}."
                        });
                    }

                    if (existingItem != null)
                    {
                        existingItem.SoLuong = currentInCart + soLuongMua;
                        existingItem.GiaLucThem = giaBan;
                        db.Entry(existingItem).State = EntityState.Modified;
                    }
                    else
                    {
                        var newItem = new GioHang_ChiTiet
                        {
                            GioHangID = cart.GioHangID,
                            NguyenLieuID = nguyenLieuID_toSave,
                            PhanLoaiID = phanLoaiID_toSave,
                            SoLuong = soLuongMua,
                            GiaLucThem = giaBan
                        };
                        db.GioHang_ChiTiet.Add(newItem);
                    }

                    db.SaveChanges();
                    return Json(new { success = true, addedItems = soLuongMua, isBuyNow = false, cartCount = GetCartItemsCount() });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi thông báo: " + ex.Message });
            }
        }
        #endregion

        #region === Review Handlers (User) ===

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddReview(FormCollection form, HttpPostedFileBase HinhAnhUpload)
        {
            long nguyenLieuID = 0;
            try
            {
                long? currentUserId = GetCurrentUserId();
                if (currentUserId == null)
                {
                    TempData["ReviewError"] = "Bạn cần đăng nhập để đánh giá.";
                    if (long.TryParse(form["NguyenLieuID"], out nguyenLieuID))
                        return RedirectToAction("Details", new { id = nguyenLieuID });
                    return RedirectToAction("Index");
                }

                if (!long.TryParse(form["NguyenLieuID"], out nguyenLieuID))
                    return new HttpStatusCodeResult(HttpStatusCode.BadRequest, "Không tìm thấy nguyên liệu.");

                bool daMuaHang = db.DonHangs
                    .Any(dh => dh.UserID == currentUserId.Value
                             && dh.TrangThai == TRANG_THAI_HOAN_THANH
                             && dh.DonHang_ChiTiet.Any(ct => ct.NguyenLieuID == nguyenLieuID));

                bool daDanhGia = db.DanhGias.Any(dg => dg.NguyenLieuID == nguyenLieuID && dg.UserID == currentUserId.Value);

                if (!daMuaHang || daDanhGia)
                {
                    TempData["ReviewError"] = "Bạn không có quyền đánh giá sản phẩm này hoặc đã đánh giá rồi.";
                    return RedirectToAction("Details", new { id = nguyenLieuID });
                }

                int soSao = 0;
                if (!int.TryParse(form["SoSao"], out soSao) || soSao < 1 || soSao > 5)
                {
                    TempData["ReviewError"] = "Vui lòng chọn số sao hợp lệ.";
                    return RedirectToAction("Details", new { id = nguyenLieuID });
                }

                DanhGia danhGiaMoi = new DanhGia
                {
                    NguyenLieuID = nguyenLieuID,
                    UserID = currentUserId.Value,
                    NoiDung = form["NoiDung"],
                    SoSao = soSao,
                    NgayDanhGia = DateTime.Now
                };

                if (HinhAnhUpload != null && HinhAnhUpload.ContentLength > 0)
                {
                    var uploadFolder = Server.MapPath("~/Images/Reviews/");
                    if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);
                    string fileName = Path.GetFileNameWithoutExtension(HinhAnhUpload.FileName);
                    string ext = Path.GetExtension(HinhAnhUpload.FileName);
                    string uniqueFileName = fileName + "_" + Guid.NewGuid().ToString().Substring(0, 8) + ext;
                    string path = Path.Combine(uploadFolder, uniqueFileName);
                    HinhAnhUpload.SaveAs(path);
                    danhGiaMoi.HinhAnhURL = uniqueFileName;
                }

                db.DanhGias.Add(danhGiaMoi);

                if (long.TryParse(form["chiTietID"], out long chiTietID_fromForm) && chiTietID_fromForm > 0)
                {
                    var chiTietDonHang = db.DonHang_ChiTiet.Find(chiTietID_fromForm);
                    if (chiTietDonHang != null && chiTietDonHang.NguyenLieuID == nguyenLieuID)
                    {
                        chiTietDonHang.DaDanhGia = true;
                        db.Entry(chiTietDonHang).State = EntityState.Modified;
                    }
                }

                db.SaveChanges();

                TempData["ReviewSuccess"] = "Gửi đánh giá thành công! Cảm ơn bạn.";
                return RedirectToAction("Details", new { id = nguyenLieuID });
            }
            catch (Exception ex)
            {
                TempData["ReviewError"] = "Lỗi: " + ex.Message;
                if (nguyenLieuID > 0) return RedirectToAction("Details", new { id = nguyenLieuID });
                return RedirectToAction("Index");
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
