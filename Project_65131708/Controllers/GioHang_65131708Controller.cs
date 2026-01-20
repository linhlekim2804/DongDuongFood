using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using Project_65131708.Models;

namespace Project_65131708.Controllers
{
    public class GioHang_65131708Controller : Controller
    {
        private Project_65131708.Models.QLKDNLTPDD_65131708Entities db = new Project_65131708.Models.QLKDNLTPDD_65131708Entities();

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

        public class ItemDetails
        {
            public decimal Price { get; set; }
            public string DisplayName { get; set; }
            public string ImageName { get; set; }
            public decimal Stock { get; set; }
            public bool IsDiscounted { get; set; }
            public decimal OriginalPrice { get; set; }
        }

        private GioHang GetOrCreateCurrentUserCart()
        {
            var currentUserID = GetCurrentUserId();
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

        private decimal TinhPhiShip(decimal tongTienHang, string diaChi)
        {
            if (tongTienHang >= 300000) return 0;
            if (!string.IsNullOrEmpty(diaChi))
            {
                string s = diaChi.ToLower();
                if (s.Contains("đồi chè") || s.Contains("cầu đất")) return 0;
                if (s.Contains("lâm đồng") || s.Contains("đà lạt") || s.Contains("đức trọng") || s.Contains("lạc dương") || s.Contains("bảo lộc") || s.Contains("di linh") ||
                    s.Contains("đơn dương") || s.Contains("lâm hà"))
                {
                    if (s.Contains("phường 1") || s.Contains("phường 2") || s.Contains("hòa bình")) return 15000;
                    return 25000;
                }
            }
            return 30000;
        }

        private ItemDetails GetItemDetails(GioHang_ChiTiet item)
        {
            if (item == null) return new ItemDetails();

            var now = DateTime.Now;
            var nl = item.NguyenLieu;
            if (nl == null && item.NguyenLieuID > 0)
            {
                nl = db.NguyenLieux.Find(item.NguyenLieuID);
            }

            PhanLoai pl = item.PhanLoai;
            if (pl == null && item.PhanLoaiID.HasValue)
            {
                pl = db.PhanLoais.Find(item.PhanLoaiID.Value);
            }

            var activeSale = (nl == null)
                ? null
                : db.KhuyenMais
                    .Where(k => k.NguyenLieuID == nl.NguyenLieuID && k.NgayBatDau <= now && k.NgayKetThuc > now)
                    .OrderByDescending(k => k.TiLeGiamGia)
                    .FirstOrDefault();

            int discount = activeSale != null ? (activeSale.TiLeGiamGia ?? 0) : 0;
            bool hasDiscount = discount > 0;

            decimal originalPrice = 0;
            decimal price = 0;
            decimal stock = 0;
            string displayName = nl?.TenNguyenLieu ?? "Sản phẩm";
            string imageName = nl?.HinhAnh ?? "default-image.png";

            if (pl != null && item.PhanLoaiID.HasValue)
            {
                originalPrice = pl.Gia;
                price = originalPrice;
                if (hasDiscount)
                {
                    price = originalPrice - (originalPrice * discount / 100m);
                }

                stock = pl.SoLuongTon;
                displayName = (nl != null) ? $"{nl.TenNguyenLieu} ({pl.TenPhanLoai})" : pl.TenPhanLoai;

                if (!string.IsNullOrEmpty(pl.HinhAnh))
                {
                    imageName = pl.HinhAnh;
                }
            }
            else
            {
                originalPrice = nl?.Gia ?? 0;
                price = originalPrice;

                if (hasDiscount)
                {
                    if (activeSale != null && activeSale.GiaSauGiam.HasValue && activeSale.GiaSauGiam.Value > 0 && activeSale.GiaSauGiam.Value < originalPrice)
                    {
                        price = activeSale.GiaSauGiam.Value;
                    }
                    else
                    {
                        price = originalPrice - (originalPrice * discount / 100m);
                    }
                }

                stock = nl?.SoLuong ?? 0;
            }

            if (!string.IsNullOrEmpty(imageName))
            {
                if (imageName.StartsWith("/"))
                {
                    imageName = "~" + imageName;
                }
                else if (imageName.Contains("/") && !imageName.StartsWith("~/"))
                {
                    imageName = "~/" + imageName.TrimStart('~', '/');
                }
            }

            return new ItemDetails
            {
                Price = price,
                OriginalPrice = originalPrice,
                IsDiscounted = hasDiscount && price < originalPrice,
                DisplayName = displayName,
                ImageName = imageName,
                Stock = stock
            };
        }

        public ActionResult Index()
        {
            var cart = GetOrCreateCurrentUserCart();
            if (cart == null)
            {
                return RedirectToAction("Index", "Home_65131708", new { returnUrl = Url.Action("Index", "GioHang_65131708") });
            }

            var cartItems = db.GioHang_ChiTiet
                .Include(c => c.NguyenLieu.DanhMucNguyenLieu)
                .Include(c => c.PhanLoai)
                .Where(c => c.GioHangID == cart.GioHangID)
                .ToList();

            decimal tongTienHang = 0;
            var itemDetailsDict = new Dictionary<string, ItemDetails>();

            foreach (var item in cartItems)
            {
                var details = GetItemDetails(item);
                string key = item.NguyenLieuID.ToString() + (item.PhanLoaiID.HasValue ? ("-" + item.PhanLoaiID.Value.ToString()) : "");
                itemDetailsDict[key] = details;
                tongTienHang += details.Price * (item.SoLuong ?? 0);
            }

            var user = db.Users.Find(cart.UserID);
            decimal phiShip = TinhPhiShip(tongTienHang, user?.DiaChi);

            ViewBag.TongTienHang = tongTienHang;
            ViewBag.PhiShip = phiShip;
            ViewBag.TongTien = tongTienHang + phiShip;
            ViewBag.IsAdmin = (Session["UserRole"] != null && Session["UserRole"].ToString() == "Admin");
            ViewBag.ItemDetails = itemDetailsDict;

            return View(cartItems);
        }

        [HttpPost]
        public ActionResult ThemVaoGio(long nguyenLieuID, decimal soLuong = 1, long? phanLoaiID = null)
        {
            var cart = GetOrCreateCurrentUserCart();
            if (cart == null) return Json(new { success = false, message = "Vui lòng đăng nhập." });

            var nguyenLieu = db.NguyenLieux.Find(nguyenLieuID);
            if (nguyenLieu == null) return Json(new { success = false, message = "Nguyên liệu không tồn tại." });

            decimal stockAvailable = nguyenLieu.SoLuong ?? 0;
            if (phanLoaiID.HasValue)
            {
                var phanLoai = db.PhanLoais.Find(phanLoaiID.Value);
                if (phanLoai == null || phanLoai.NguyenLieuID != nguyenLieuID)
                    return Json(new { success = false, message = "Phân loại không hợp lệ." });
                stockAvailable = phanLoai.SoLuongTon;
            }

            var existingItem = db.GioHang_ChiTiet
                .FirstOrDefault(c => c.GioHangID == cart.GioHangID && c.NguyenLieuID == nguyenLieuID && c.PhanLoaiID == phanLoaiID);

            decimal currentInCart = existingItem?.SoLuong ?? 0;
            if (stockAvailable < (currentInCart + soLuong))
            {
                return Json(new { success = false, message = "Tồn kho không đủ." });
            }

            if (existingItem != null)
            {
                existingItem.SoLuong = currentInCart + soLuong;
                var temp = new GioHang_ChiTiet { NguyenLieuID = nguyenLieuID, PhanLoaiID = phanLoaiID, NguyenLieu = nguyenLieu };
                temp.PhanLoai = phanLoaiID.HasValue ? db.PhanLoais.Find(phanLoaiID.Value) : null;
                existingItem.GiaLucThem = GetItemDetails(temp).Price;
                db.Entry(existingItem).State = EntityState.Modified;
            }
            else
            {
                var temp = new GioHang_ChiTiet { NguyenLieuID = nguyenLieuID, PhanLoaiID = phanLoaiID, NguyenLieu = nguyenLieu };
                temp.PhanLoai = phanLoaiID.HasValue ? db.PhanLoais.Find(phanLoaiID.Value) : null;
                db.GioHang_ChiTiet.Add(new GioHang_ChiTiet
                {
                    GioHangID = cart.GioHangID,
                    NguyenLieuID = nguyenLieuID,
                    SoLuong = soLuong,
                    PhanLoaiID = phanLoaiID,
                    GiaLucThem = GetItemDetails(temp).Price
                });
            }

            db.SaveChanges();
            return Json(new { success = true, message = "Đã thêm vào giỏ!", totalItems = GetCartItemsCount() });
        }

        [HttpPost]
        public ActionResult CapNhatSoLuong(long nguyenLieuID, decimal soLuong, long? phanLoaiID = null)
        {
            var cart = GetOrCreateCurrentUserCart();
            if (cart == null) return Json(new { success = false, message = "Lỗi phiên." });

            var item = db.GioHang_ChiTiet
                .Include(c => c.NguyenLieu)
                .Include(c => c.PhanLoai)
                .FirstOrDefault(c => c.GioHangID == cart.GioHangID && c.NguyenLieuID == nguyenLieuID && c.PhanLoaiID == phanLoaiID);

            if (item == null) return Json(new { success = false, message = "Không tìm thấy sản phẩm." });

            var details = GetItemDetails(item);
            if (soLuong > details.Stock)
            {
                return Json(new { success = false, message = "Tồn kho không đủ." });
            }

            if (soLuong <= 0)
            {
                db.GioHang_ChiTiet.Remove(item);
            }
            else
            {
                item.SoLuong = soLuong;
                item.GiaLucThem = details.Price;
                db.Entry(item).State = EntityState.Modified;
            }

            db.SaveChanges();

            var cartItems = db.GioHang_ChiTiet.Include(c => c.NguyenLieu).Include(c => c.PhanLoai).Where(c => c.GioHangID == cart.GioHangID).ToList();
            decimal newTotalHang = 0;
            foreach (var cartItem in cartItems)
            {
                newTotalHang += GetItemDetails(cartItem).Price * (cartItem.SoLuong ?? 0);
            }
            var user = db.Users.Find(cart.UserID);
            decimal currentPhiShip = TinhPhiShip(newTotalHang, user?.DiaChi);
            decimal newTotalThanhToan = newTotalHang + currentPhiShip;

            return Json(new
            {
                success = true,
                message = "Đã cập nhật.",
                newTotalHang = newTotalHang.ToString("N0"),
                phiShip = currentPhiShip.ToString("N0"),
                newTotal = newTotalThanhToan.ToString("N0"),
                totalItems = cartItems.Count()
            });
        }

        [HttpPost]
        public ActionResult XoaKhoiGio(long nguyenLieuID, long? phanLoaiID = null)
        {
            var cart = GetOrCreateCurrentUserCart();
            if (cart == null) return Json(new { success = false, message = "Lỗi phiên." });

            var item = db.GioHang_ChiTiet
                .FirstOrDefault(c => c.GioHangID == cart.GioHangID && c.NguyenLieuID == nguyenLieuID && c.PhanLoaiID == phanLoaiID);

            if (item != null)
            {
                db.GioHang_ChiTiet.Remove(item);
                db.SaveChanges();
            }

            var cartItems = db.GioHang_ChiTiet.Include(c => c.NguyenLieu).Include(c => c.PhanLoai).Where(c => c.GioHangID == cart.GioHangID).ToList();
            decimal newTotalHang = 0;
            foreach (var cartItem in cartItems)
            {
                newTotalHang += GetItemDetails(cartItem).Price * (cartItem.SoLuong ?? 0);
            }

            var user = db.Users.Find(cart.UserID);
            decimal currentPhiShip = TinhPhiShip(newTotalHang, user?.DiaChi);
            decimal newTotalThanhToan = newTotalHang + currentPhiShip;

            return Json(new
            {
                success = true,
                message = "Đã xóa.",
                newTotalHang = newTotalHang.ToString("N0"),
                phiShip = currentPhiShip.ToString("N0"),
                newTotal = newTotalThanhToan.ToString("N0"),
                totalItems = cartItems.Count()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MuaNgay(long nguyenLieuID, decimal soLuong = 1, long? phanLoaiID = null)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Json(new { success = false, message = "Vui lòng đăng nhập." });

            var nl = db.NguyenLieux.Find(nguyenLieuID);
            if (nl == null) return Json(new { success = false, message = "Lỗi SP." });

            PhanLoai pl = null;
            if (phanLoaiID.HasValue)
            {
                pl = db.PhanLoais.Find(phanLoaiID.Value);
                if (pl == null || pl.NguyenLieuID != nguyenLieuID)
                    return Json(new { success = false, message = "Phân loại không hợp lệ." });
            }

            var tempItem = new GioHang_ChiTiet { NguyenLieuID = nguyenLieuID, PhanLoaiID = phanLoaiID, NguyenLieu = nl, PhanLoai = pl };
            var details = GetItemDetails(tempItem);

            if (details.Stock < soLuong) return Json(new { success = false, message = "Hết hàng." });

            Session["BuyNowItem"] = new
            {
                NguyenLieuID = nguyenLieuID,
                PhanLoaiID = phanLoaiID,
                SoLuong = soLuong,
                GiaBan = details.Price,
                TenSanPham = details.DisplayName,
                TonKho = details.Stock
            };

            return Json(new { success = true, redirectToUrl = Url.Action("CheckoutBuyNow", "GioHang_65131708", new { area = "" }) });
        }

        public ActionResult CheckoutBuyNow()
        {
            var userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Index", "Home_65131708");

            dynamic buyNow = Session["BuyNowItem"];
            if (buyNow == null)
            {
                TempData["ErrorMessage"] = "Không có sản phẩm Mua ngay.";
                return RedirectToAction("Index");
            }

            long nguyenLieuID = (long)buyNow.NguyenLieuID;
            long? phanLoaiID = buyNow.PhanLoaiID == null ? (long?)null : (long)buyNow.PhanLoaiID;
            decimal soLuong = Convert.ToDecimal(buyNow.SoLuong);

            var nl = db.NguyenLieux.Find(nguyenLieuID);
            if (nl == null)
            {
                TempData["ErrorMessage"] = "Sản phẩm không tồn tại.";
                return RedirectToAction("Index");
            }

            PhanLoai pl = null;
            if (phanLoaiID.HasValue)
            {
                pl = db.PhanLoais.Find(phanLoaiID.Value);
            }

            var buyNowItem = new GioHang_ChiTiet
            {
                GioHangID = 0,
                NguyenLieuID = nguyenLieuID,
                SoLuong = soLuong,
                PhanLoaiID = phanLoaiID,
                NguyenLieu = nl,
                PhanLoai = pl,
                GiaLucThem = Convert.ToDecimal(buyNow.GiaBan)
            };

            var items = new List<GioHang_ChiTiet> { buyNowItem };

            decimal tongTienHang = 0;
            var itemDetailsDict = new Dictionary<string, ItemDetails>();
            foreach (var item in items)
            {
                var details = GetItemDetails(item);
                string key = item.NguyenLieuID.ToString() + (item.PhanLoaiID.HasValue ? ("-" + item.PhanLoaiID.Value.ToString()) : "");
                itemDetailsDict[key] = details;
                tongTienHang += details.Price * (item.SoLuong ?? 0);
            }

            var user = db.Users.Find(userId.Value);
            decimal currentPhiShip = TinhPhiShip(tongTienHang, user?.DiaChi);

            ViewBag.TongTienHang = tongTienHang;
            ViewBag.PhiShip = currentPhiShip;
            ViewBag.TongTien = tongTienHang + currentPhiShip;
            ViewBag.User = user;
            ViewBag.ItemDetails = itemDetailsDict;
            ViewBag.IsBuyNow = true;

            return View("Checkout", items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatHangBuyNow(string TenNguoiNhan, string DiaChiGiao, string SoDienThoai, string PhuongThucTT, string GhiChu, long? UserBankId = null)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return RedirectToAction("Index", "Home_65131708");

            dynamic buyNow = Session["BuyNowItem"];
            if (buyNow == null)
            {
                TempData["ErrorMessage"] = "Không có sản phẩm Mua ngay.";
                return RedirectToAction("Index");
            }

            long nguyenLieuID = (long)buyNow.NguyenLieuID;
            long? phanLoaiID = buyNow.PhanLoaiID == null ? (long?)null : (long)buyNow.PhanLoaiID;
            decimal soLuongMua = Convert.ToDecimal(buyNow.SoLuong);

            var nl = db.NguyenLieux.Find(nguyenLieuID);
            if (nl == null)
            {
                TempData["ErrorMessage"] = "Sản phẩm không tồn tại.";
                return RedirectToAction("Index");
            }

            PhanLoai pl = null;
            if (phanLoaiID.HasValue)
            {
                pl = db.PhanLoais.Find(phanLoaiID.Value);
            }

            var buyNowItem = new GioHang_ChiTiet
            {
                GioHangID = 0,
                NguyenLieuID = nguyenLieuID,
                SoLuong = soLuongMua,
                PhanLoaiID = phanLoaiID,
                NguyenLieu = nl,
                PhanLoai = pl,
                GiaLucThem = Convert.ToDecimal(buyNow.GiaBan)
            };

            var cartItems = new List<GioHang_ChiTiet> { buyNowItem };

            decimal tongTienHang = 0;
            foreach (var item in cartItems)
            {
                tongTienHang += GetItemDetails(item).Price * (item.SoLuong ?? 0);
            }

            decimal PhiShip = TinhPhiShip(tongTienHang, DiaChiGiao);
            decimal tongThanhToan = tongTienHang + PhiShip;

            string orderStatus = "Chờ xác nhận";
            if (PhuongThucTT == "Ngân hàng")
            {
                orderStatus = UserBankId.HasValue ? "Đã thanh toán" : "Chờ thanh toán";
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    DonHang donHangMoi = new DonHang
                    {
                        UserID = userId.Value,
                        NgayDatHang = DateTime.Now,
                        TongTien = tongThanhToan,
                        TrangThai = orderStatus,
                        PhuongThucTT = PhuongThucTT,
                        DiaChiGiao = DiaChiGiao,
                        GhiChu = GhiChu,
                        TenNguoiNhan = TenNguoiNhan,
                        SoDienThoai = SoDienThoai,
                        PhiShip = PhiShip
                    };

                    db.DonHangs.Add(donHangMoi);
                    db.SaveChanges();

                    string maDonHangDisplay = "HD" + donHangMoi.DonHangID.ToString("D5");

                    foreach (var item in cartItems)
                    {
                        var itemDetails = GetItemDetails(item);
                        if (itemDetails.Stock < soLuongMua)
                            throw new Exception($"Sản phẩm '{itemDetails.DisplayName}' không đủ hàng. Chỉ còn {itemDetails.Stock}.");

                        if (item.PhanLoaiID.HasValue)
                        {
                            var phanLoai = db.PhanLoais.Find(item.PhanLoaiID.Value);
                            if (phanLoai != null) phanLoai.SoLuongTon -= (int)soLuongMua;
                            db.Entry(phanLoai).State = EntityState.Modified;
                        }
                        else
                        {
                            var nguyenLieu = db.NguyenLieux.Find(nguyenLieuID);
                            if (nguyenLieu != null)
                            {
                                nguyenLieu.SoLuong -= (int?)soLuongMua;
                                nguyenLieu.LuotMua = (nguyenLieu.LuotMua ?? 0) + 1;
                                db.Entry(nguyenLieu).State = EntityState.Modified;
                            }
                        }

                        decimal giaBanLucDatHang = itemDetails.Price;

                        var chiTiet = new DonHang_ChiTiet
                        {
                            DonHangID = donHangMoi.DonHangID,
                            NguyenLieuID = nguyenLieuID,
                            SoLuong = soLuongMua,
                            GiaBanLucDatHang = giaBanLucDatHang,
                            PhanLoaiID = item.PhanLoaiID
                        };
                        db.DonHang_ChiTiet.Add(chiTiet);
                    }

                    string userLink = Url.Action("Details", "DonHang_65131708", new { id = donHangMoi.DonHangID }, Request.Url.Scheme);
                    string successMessage;

                    if (orderStatus == "Đã thanh toán")
                    {
                        successMessage = $"Thanh toán cho đơn hàng {maDonHangDisplay} thành công. Vui lòng kiểm tra thời gian nhận hàng dự kiến trong phần chi tiết đơn hàng.";
                        TaoThongBao(db, donHangMoi.UserID, "💳 Đã Thanh Toán", successMessage, "ThanhToan", userLink);
                    }
                    else if (orderStatus == "Chờ thanh toán")
                    {
                        successMessage = $"Đơn hàng {maDonHangDisplay} đã được tạo thành công với trạng thái Chờ thanh toán. Vui lòng xác nhận thanh toán trong thời gian sớm nhất.";
                        TaoThongBao(db, donHangMoi.UserID, "⌛ Chờ Thanh Toán", successMessage, "DonHang", userLink);
                    }
                    else
                    {
                        successMessage = $"Đơn hàng {maDonHangDisplay} đã tạo thành công. Tổng tiền: {donHangMoi.TongTien:N0}đ";
                        TaoThongBao(db, donHangMoi.UserID, "Đặt hàng thành công! 🎉", successMessage, "DonHang", userLink);
                    }

                    string adminLink = Url.Action("Edit", "QuanLyDonHang_65131708", new { id = donHangMoi.DonHangID }, Request.Url.Scheme);
                    GuiThongBaoChoAdmin(db, $"📦 Đơn hàng mới ({orderStatus})",
                        $"Đơn {maDonHangDisplay} - Khách: {Session["UserName"] ?? "Khách"} - Trị giá: {donHangMoi.TongTien:N0}đ",
                        "DonHang", adminLink);

                    db.SaveChanges();
                    transaction.Commit();

                    Session.Remove("BuyNowItem");
                    TempData["SuccessMessage"] = $"Đặt hàng thành công! Mã đơn: {maDonHangDisplay}.";
                    return RedirectToAction("Details", "DonHang_65131708", new { id = donHangMoi.DonHangID });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi đặt hàng: " + ex.Message;
                    return RedirectToAction("CheckoutBuyNow");
                }
            }
        }

        public ActionResult Checkout()
        {
            var cart = GetOrCreateCurrentUserCart();
            if (cart == null) return RedirectToAction("Index", "Home_65131708");
            var cartItems = db.GioHang_ChiTiet
                .Include(c => c.NguyenLieu)
                .Include(c => c.PhanLoai)
                .Where(c => c.GioHangID == cart.GioHangID).ToList();

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng trống.";
                return RedirectToAction("Index");
            }

            decimal tongTienHang = 0;
            var itemDetailsDict = new Dictionary<string, ItemDetails>();

            foreach (var item in cartItems)
            {
                var details = GetItemDetails(item);
                string key = item.NguyenLieuID.ToString() + (item.PhanLoaiID.HasValue ? ("-" + item.PhanLoaiID.Value.ToString()) : "");
                itemDetailsDict[key] = details;
                tongTienHang += details.Price * (item.SoLuong ?? 0);
            }

            var user = db.Users.Find(cart.UserID);
            decimal currentPhiShip = TinhPhiShip(tongTienHang, user?.DiaChi);

            ViewBag.TongTienHang = tongTienHang;
            ViewBag.PhiShip = currentPhiShip;
            ViewBag.TongTien = tongTienHang + currentPhiShip;
            ViewBag.User = user;
            ViewBag.ItemDetails = itemDetailsDict;

            return View(cartItems);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DatHang(string TenNguoiNhan, string DiaChiGiao, string SoDienThoai, string PhuongThucTT, string GhiChu, long? UserBankId = null)
        {
            var cart = GetOrCreateCurrentUserCart();
            if (cart == null) return RedirectToAction("Index", "Home_65131708");

            var cartItems = db.GioHang_ChiTiet
                .Include(c => c.NguyenLieu)
                .Include(c => c.PhanLoai)
                .Where(c => c.GioHangID == cart.GioHangID).ToList();

            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng trống.";
                return RedirectToAction("Index");
            }

            decimal tongTienHang = 0;
            foreach (var item in cartItems)
            {
                tongTienHang += GetItemDetails(item).Price * (item.SoLuong ?? 0);
            }

            decimal PhiShip = TinhPhiShip(tongTienHang, DiaChiGiao);
            decimal tongThanhToan = tongTienHang + PhiShip;

            string orderStatus = "Chờ xác nhận";
            if (PhuongThucTT == "Ngân hàng")
            {
                orderStatus = UserBankId.HasValue ? "Đã thanh toán" : "Chờ thanh toán";
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    DonHang donHangMoi = new DonHang
                    {
                        UserID = cart.UserID,
                        NgayDatHang = DateTime.Now,
                        TongTien = tongThanhToan,
                        TrangThai = orderStatus,
                        PhuongThucTT = PhuongThucTT,
                        DiaChiGiao = DiaChiGiao,
                        GhiChu = GhiChu,
                        TenNguoiNhan = TenNguoiNhan,
                        SoDienThoai = SoDienThoai,
                        PhiShip = PhiShip
                    };

                    db.DonHangs.Add(donHangMoi);
                    db.SaveChanges();

                    string maDonHangDisplay = "HD" + donHangMoi.DonHangID.ToString("D5");

                    foreach (var item in cartItems)
                    {
                        long nguyenLieuID = item.NguyenLieuID;
                        decimal soLuongMua = item.SoLuong ?? 0;

                        var itemDetails = GetItemDetails(item);

                        if (itemDetails.Stock < soLuongMua)
                            throw new Exception($"Sản phẩm '{itemDetails.DisplayName}' không đủ hàng. Chỉ còn {itemDetails.Stock}.");

                        if (item.PhanLoaiID.HasValue)
                        {
                            var phanLoai = db.PhanLoais.Find(item.PhanLoaiID.Value);
                            if (phanLoai != null) phanLoai.SoLuongTon -= (int)soLuongMua;
                            db.Entry(phanLoai).State = EntityState.Modified;
                        }
                        else
                        {
                            var nguyenLieu = db.NguyenLieux.Find(nguyenLieuID);
                            if (nguyenLieu != null)
                            {
                                nguyenLieu.SoLuong -= (int?)soLuongMua;
                                nguyenLieu.LuotMua = (nguyenLieu.LuotMua ?? 0) + 1;
                                db.Entry(nguyenLieu).State = EntityState.Modified;
                            }
                        }

                        decimal giaBanLucDatHang = itemDetails.Price;

                        var chiTiet = new DonHang_ChiTiet
                        {
                            DonHangID = donHangMoi.DonHangID,
                            NguyenLieuID = nguyenLieuID,
                            SoLuong = soLuongMua,
                            GiaBanLucDatHang = giaBanLucDatHang,
                            PhanLoaiID = item.PhanLoaiID
                        };
                        db.DonHang_ChiTiet.Add(chiTiet);
                    }

                    db.GioHang_ChiTiet.RemoveRange(cartItems);
                    db.GioHangs.Remove(cart);

                    string userLink = Url.Action("Details", "DonHang_65131708", new { id = donHangMoi.DonHangID }, Request.Url.Scheme);
                    string successMessage;

                    if (orderStatus == "Đã thanh toán")
                    {
                        successMessage = $"Thanh toán cho đơn hàng {maDonHangDisplay} thành công. Vui lòng kiểm tra thời gian nhận hàng dự kiến trong phần chi tiết đơn hàng.";
                        TaoThongBao(db, donHangMoi.UserID, "💳 Đã Thanh Toán", successMessage, "ThanhToan", userLink);
                    }
                    else if (orderStatus == "Chờ thanh toán")
                    {
                        successMessage = $"Đơn hàng {maDonHangDisplay} đã được tạo thành công với trạng thái Chờ thanh toán. Vui lòng xác nhận thanh toán trong thời gian sớm nhất.";
                        TaoThongBao(db, donHangMoi.UserID, "⌛ Chờ Thanh Toán", successMessage, "DonHang", userLink);
                    }
                    else
                    {
                        successMessage = $"Đơn hàng {maDonHangDisplay} đã tạo thành công. Tổng tiền: {donHangMoi.TongTien:N0}đ";
                        TaoThongBao(db, donHangMoi.UserID, "Đặt hàng thành công! 🎉", successMessage, "DonHang", userLink);
                    }

                    string adminLink = Url.Action("Edit", "QuanLyDonHang_65131708", new { id = donHangMoi.DonHangID }, Request.Url.Scheme);
                    GuiThongBaoChoAdmin(db, $"📦 Đơn hàng mới ({orderStatus})",
                        $"Đơn {maDonHangDisplay} - Khách: {Session["UserName"] ?? "Khách"} - Trị giá: {donHangMoi.TongTien:N0}đ",
                        "DonHang", adminLink);

                    db.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = $"Đặt hàng thành công! Mã đơn: {maDonHangDisplay}.";
                    return RedirectToAction("Details", "DonHang_65131708", new { id = donHangMoi.DonHangID });
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Lỗi đặt hàng: " + ex.Message;
                    return RedirectToAction("Checkout");
                }
            }
        }

        [HttpGet]
        public ActionResult LaySoLuongGioHang()
        {
            return Json(new { totalItems = GetCartItemsCount() }, JsonRequestBehavior.AllowGet);
        }

        private int GetCartItemsCount()
        {
            if (Session["UserID"] == null) return 0;
            long currentUserID = (long)Session["UserID"];
            var cart = db.GioHangs.FirstOrDefault(g => g.UserID == currentUserID);
            return cart == null ? 0 : db.GioHang_ChiTiet.Count(c => c.GioHangID == cart.GioHangID);
        }

        public ActionResult MuaLai(long donHangID)
        {
            var cart = GetOrCreateCurrentUserCart();
            if (cart == null) return RedirectToAction("Index", "Home_65131708");

            var donHangCu = db.DonHangs.FirstOrDefault(dh => dh.DonHangID == donHangID && dh.UserID == cart.UserID);
            if (donHangCu == null) return RedirectToAction("Index", "DonHang_65131708");

            var oldItems = db.DonHang_ChiTiet.Where(ct => ct.DonHangID == donHangID).ToList();
            if (!oldItems.Any()) return RedirectToAction("Index", "DonHang_65131708");

            int addedCount = 0;
            foreach (var item in oldItems)
            {
                var nguyenLieu = db.NguyenLieux.Find(item.NguyenLieuID);
                decimal soLuongMua = item.SoLuong;
                decimal stockAvailable = nguyenLieu?.SoLuong ?? 0;

                if (item.PhanLoaiID.HasValue)
                {
                    var pl = db.PhanLoais.Find(item.PhanLoaiID.Value);
                    if (pl != null) stockAvailable = pl.SoLuongTon;
                }

                if (nguyenLieu == null || stockAvailable <= 0) continue;

                var existingItem = db.GioHang_ChiTiet
                    .FirstOrDefault(c => c.GioHangID == cart.GioHangID &&
                                         c.NguyenLieuID == item.NguyenLieuID &&
                                         c.PhanLoaiID == item.PhanLoaiID);

                decimal currentInCart = existingItem?.SoLuong ?? 0;
                if (stockAvailable < (currentInCart + soLuongMua))
                {
                    soLuongMua = stockAvailable - currentInCart;
                    if (soLuongMua <= 0) continue;
                }

                if (existingItem != null) existingItem.SoLuong += soLuongMua;
                else
                {
                    db.GioHang_ChiTiet.Add(new GioHang_ChiTiet
                    {
                        GioHangID = cart.GioHangID,
                        NguyenLieuID = item.NguyenLieuID,
                        SoLuong = soLuongMua,
                        PhanLoaiID = item.PhanLoaiID
                    });
                }
                addedCount++;
            }
            db.SaveChanges();
            TempData["SuccessMessage"] = $"Đã thêm {addedCount} sản phẩm vào giỏ.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public ActionResult XacNhanDonHang(long donHangID) { return RedirectToAction("AdminIndex"); }

        private void TaoThongBao(Project_65131708.Models.QLKDNLTPDD_65131708Entities dbContext, long maNguoiNhan, string tieuDe, string noiDung, string loaiThongBao, string LienKet = null)
        {
            var thongBao = new ThongBao { UserID = maNguoiNhan, TieuDe = tieuDe, NoiDung = noiDung, LoaiThongBao = loaiThongBao, LienKet = LienKet, DaDoc = false, NgayTao = DateTime.Now };
            dbContext.ThongBaos.Add(thongBao);
        }

        private void GuiThongBaoChoAdmin(Project_65131708.Models.QLKDNLTPDD_65131708Entities dbContext, string tieuDe, string noiDung, string loaiThongBao, string linkUrl = null)
        {
            var admins = dbContext.Users.Where(u => u.Role.RoleName == "Admin").Select(u => u.UserID).ToList();
            foreach (var id in admins) TaoThongBao(dbContext, id, tieuDe, noiDung, loaiThongBao, linkUrl);
        }

        [HttpGet]
        public JsonResult LaySanPhamTuongTu(long danhMucID, long currentItemID = 0)
        {
            var similarItems = db.NguyenLieux
                .Where(nl => nl.DanhMucID == danhMucID && nl.NguyenLieuID != currentItemID)
                .OrderBy(nl => Guid.NewGuid())
                .Take(5)
                .Select(nl => new { nl.NguyenLieuID, nl.TenNguyenLieu, nl.HinhAnh, Gia = nl.Gia ?? 0 })
                .ToList();

            return Json(new { success = true, items = similarItems }, JsonRequestBehavior.AllowGet);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}
