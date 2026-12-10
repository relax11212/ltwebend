using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ltwebend.Models;

namespace ltwebend.Controllers
{
    public class DefaultController : Controller
    {
        private FruitkhaDBEntities db = new FruitkhaDBEntities();

        // Khi rời trang quản trị về trang web khách hàng, tự động xóa phiên đăng nhập Admin để khi quay lại luôn bắt đăng nhập
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (!filterContext.IsChildAction)
            {
                if (Session["Admin"] != null)
                {
                    Session.Remove("Admin");
                    Session.Remove("HoTen");
                    Session.Remove("AccID");
                    Session.Remove("Quyen");
                }

                filterContext.HttpContext.Response.Cache.SetExpires(DateTime.UtcNow.AddDays(-1));
                filterContext.HttpContext.Response.Cache.SetValidUntilExpires(false);
                filterContext.HttpContext.Response.Cache.SetRevalidation(HttpCacheRevalidation.AllCaches);
                filterContext.HttpContext.Response.Cache.SetCacheability(HttpCacheability.NoCache);
                filterContext.HttpContext.Response.Cache.SetNoStore();
            }

            base.OnActionExecuting(filterContext);
        }

        // GET: Default / Trang chủ
        public ActionResult Index()
        {
            ViewBag.Title = "Trang chủ";
            return View();
        }

        // GET: Default/shopNT / Cửa hàng (Hỗ trợ phân trang 6 sản phẩm/trang, lọc danh mục & tìm kiếm keyword)
        public ActionResult shopNT(int? page, int? maDM, string keyword)
        {
            ViewBag.Title = "Cửa hàng";
            ViewBag.CurrentPage = page ?? 1;
            ViewBag.SelectedMaDM = maDM;
            ViewBag.SearchKeyword = keyword;
            return View();
        }

        // GET: Default/CTSP / Chi tiết sản phẩm (Lấy trực tiếp từ SQL Server SANPHAM)
        public ActionResult CTSP(int id = 1)
        {
            var sp = db.SANPHAM.Include("DANHMUC").FirstOrDefault(p => p.MaSP == id)
                     ?? db.SANPHAM.Include("DANHMUC").FirstOrDefault();
            ViewBag.Title = sp != null ? sp.TenSP : "Chi tiết sản phẩm";
            ViewBag.ProductId = sp != null ? sp.MaSP : id;
            return View(sp);
        }

        // GET: Default/CTSP2 / Trang chi tiết sản phẩm 2 (Táo Xanh)
        public ActionResult CTSP2()
        {
            var sp = db.SANPHAM.Include("DANHMUC").FirstOrDefault(p => p.MaSP == 5)
                     ?? db.SANPHAM.Include("DANHMUC").FirstOrDefault();
            ViewBag.Title = sp != null ? sp.TenSP : "Chi tiết sản phẩm";
            ViewBag.ProductId = sp != null ? sp.MaSP : 5;
            return View("CTSP2", sp);
        }

        // ============================================================
        // QUẢN LÝ GIỎ HÀNG SESSION (THEO CHUẨN MVC QLBANSACH)
        // ============================================================
        private List<GioHangItem> LayGioHang()
        {
            var lstGioHang = Session["GioHang"] as List<GioHangItem>;
            if (lstGioHang == null)
            {
                lstGioHang = new List<GioHangItem>();
                // Khởi tạo sản phẩm mẫu từ CSDL cho lần đầu tiên mở giỏ hàng
                var spMau = db.SANPHAM.Where(p => p.TrangThai == 1).OrderBy(p => p.MaSP).Take(3).ToList();
                foreach (var sp in spMau)
                {
                    lstGioHang.Add(new GioHangItem
                    {
                        MaSP = sp.MaSP,
                        TenSP = sp.TenSP,
                        AnhBia = sp.AnhBia,
                        DonGia = sp.GiaBan ?? 0,
                        DonViTinh = string.IsNullOrEmpty(sp.DonViTinh) ? "Kg" : sp.DonViTinh,
                        SoLuong = 1
                    });
                }
                Session["GioHang"] = lstGioHang;
            }
            return lstGioHang;
        }

        public ActionResult ThemGioHang(int maSP, int soLuong = 1)
        {
            if (soLuong < 1) soLuong = 1;
            var sp = db.SANPHAM.Find(maSP);
            if (sp == null)
            {
                return RedirectToAction("shopNT");
            }

            var lstGioHang = LayGioHang();
            var item = lstGioHang.FirstOrDefault(g => g.MaSP == maSP);
            if (item == null)
            {
                item = new GioHangItem
                {
                    MaSP = sp.MaSP,
                    TenSP = sp.TenSP,
                    AnhBia = sp.AnhBia,
                    DonGia = sp.GiaBan ?? 0,
                    DonViTinh = string.IsNullOrEmpty(sp.DonViTinh) ? "Kg" : sp.DonViTinh,
                    SoLuong = soLuong
                };
                lstGioHang.Add(item);
            }
            else
            {
                item.SoLuong += soLuong;
            }

            Session["GioHang"] = lstGioHang;
            TempData["ThongBaoGioHang"] = "Đã thêm " + soLuong + " " + (sp.DonViTinh ?? "Kg") + " " + sp.TenSP + " vào giỏ hàng!";
            return RedirectToAction("CTDH");
        }

        [HttpPost]
        public JsonResult XoaKhoiGio(int maSP)
        {
            var lstGioHang = LayGioHang();
            var item = lstGioHang.FirstOrDefault(g => g.MaSP == maSP);
            if (item != null)
            {
                lstGioHang.Remove(item);
                Session["GioHang"] = lstGioHang;
            }
            return Json(new { success = true, count = lstGioHang.Count });
        }

        [HttpPost]
        public JsonResult CapNhatGioHangSession(List<CartItemInput> Items)
        {
            var lstGioHang = LayGioHang();
            if (Items != null)
            {
                foreach (var input in Items)
                {
                    var existing = lstGioHang.FirstOrDefault(g => g.MaSP == input.Id);
                    if (existing != null)
                    {
                        existing.SoLuong = Math.Max(1, input.Quantity);
                    }
                }
                Session["GioHang"] = lstGioHang;
            }
            return Json(new { success = true });
        }

        // GET: Default/CTDH / Chi tiết đơn hàng (Giỏ hàng)
        public ActionResult CTDH()
        {
            ViewBag.Title = "Giỏ hàng";
            return View();
        }

        // GET: Default/contact / Liên hệ
        public ActionResult contact()
        {
            ViewBag.Title = "Liên hệ";
            return View();
        }

        // POST: Nhận form gửi liên hệ từ khách hàng (Lưu vào CSDL)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GuiLienHe(LienHe model)
        {
            if (string.IsNullOrWhiteSpace(model.HoTen) || string.IsNullOrWhiteSpace(model.Email))
            {
                TempData["LoiLienHe"] = "Vui lòng nhập đầy đủ họ tên và địa chỉ email.";
                return RedirectToAction("contact");
            }

            model.NgayGui = DateTime.Now;
            db.LienHe.Add(model);
            db.SaveChanges();

            TempData["ThongBaoLienHe"] = "Cảm ơn bạn đã liên hệ! Fruitkha sẽ phản hồi trong thời gian sớm nhất.";
            return RedirectToAction("contact");
        }

        // ============================================================
        // TÍNH NĂNG TÀI KHOẢN KHÁCH HÀNG (ĐĂNG NHẬP / ĐĂNG KÝ / HỒ SƠ / ĐƠN HÀNG)
        // ============================================================
        public ActionResult Login(string tab)
        {
            if (Session["MaKH"] != null)
            {
                return RedirectToAction("TaiKhoan");
            }

            ViewBag.Title = "Đăng nhập & Đăng ký";
            if (!string.IsNullOrEmpty(tab))
            {
                ViewBag.ActiveTab = tab.ToLower();
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangKy(KHACHHANG model, string NhapLaiMK)
        {
            model.HoTen = (model.HoTen ?? "").Trim();
            model.TaiKhoan = (model.TaiKhoan ?? "").Trim();
            model.Email = (model.Email ?? "").Trim();
            model.MatKhau = (model.MatKhau ?? "").Trim();
            model.DienThoaiKH = (model.DienThoaiKH ?? "").Trim();
            model.DiaChiKH = (model.DiaChiKH ?? "").Trim();
            NhapLaiMK = (NhapLaiMK ?? "").Trim();
            bool coLoi = false;

            if (string.IsNullOrEmpty(model.HoTen))
            {
                ViewBag.ErrHoTen = "Vui lòng nhập họ tên";
                coLoi = true;
            }
            if (string.IsNullOrEmpty(model.TaiKhoan))
            {
                ViewBag.ErrTaiKhoan = "Vui lòng nhập tên tài khoản";
                coLoi = true;
            }
            else if (db.KHACHHANG.Any(k => k.TaiKhoan == model.TaiKhoan))
            {
                ViewBag.ErrTaiKhoan = "Tên tài khoản này đã được sử dụng";
                coLoi = true;
            }
            if (string.IsNullOrEmpty(model.Email))
            {
                ViewBag.ErrEmail = "Vui lòng nhập địa chỉ email";
                coLoi = true;
            }
            if (string.IsNullOrEmpty(model.MatKhau))
            {
                ViewBag.ErrMatKhau = "Vui lòng nhập mật khẩu";
                coLoi = true;
            }
            if (string.IsNullOrEmpty(NhapLaiMK))
            {
                ViewBag.ErrNhapLaiMK = "Vui lòng nhập lại mật khẩu";
                coLoi = true;
            }
            else if (model.MatKhau != NhapLaiMK)
            {
                ViewBag.ErrNhapLaiMK = "Mật khẩu xác nhận không khớp";
                coLoi = true;
            }

            if (coLoi)
            {
                ViewBag.ActiveTab = "register";
                return View("Login", model);
            }

            if (model.NgaySinh == null)
            {
                model.NgaySinh = new DateTime(2004, 1, 1);
            }

            db.KHACHHANG.Add(model);
            db.SaveChanges();

            Session["KhachHang"] = model.TaiKhoan;
            Session["HoTenKH"] = model.HoTen;
            Session["MaKH"] = model.MaKH;

            TempData["ThongBaoKH"] = "Đăng ký tài khoản thành công! Chào mừng " + model.HoTen + " đến với Fruitkha.";
            return RedirectToAction("TaiKhoan");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangNhapKH(string TaiKhoan, string MatKhau)
        {
            TaiKhoan = (TaiKhoan ?? "").Trim();
            MatKhau = (MatKhau ?? "").Trim();

            var kh = db.KHACHHANG.FirstOrDefault(k =>
                (k.TaiKhoan == TaiKhoan || k.Email == TaiKhoan || k.DienThoaiKH == TaiKhoan) &&
                k.MatKhau == MatKhau);

            if (kh == null)
            {
                ViewBag.ErrDangNhap = "Tài khoản hoặc mật khẩu không chính xác.";
                ViewBag.ActiveTab = "login";
                return View("Login");
            }

            Session["KhachHang"] = kh.TaiKhoan;
            Session["HoTenKH"] = kh.HoTen;
            Session["MaKH"] = kh.MaKH;

            TempData["ThongBaoKH"] = "Xin chào " + kh.HoTen + ", bạn đã đăng nhập thành công!";
            return RedirectToAction("TaiKhoan");
        }

        public ActionResult DangXuatKH()
        {
            Session.Remove("KhachHang");
            Session.Remove("HoTenKH");
            Session.Remove("MaKH");
            return RedirectToAction("Login");
        }

        // GET: Trang Quản Lý Tài Khoản Dành Cho Khách Hàng
        public ActionResult TaiKhoan(string tab = "profile")
        {
            if (Session["MaKH"] == null)
            {
                return RedirectToAction("Login");
            }

            int maKH = Convert.ToInt32(Session["MaKH"]);
            var kh = db.KHACHHANG.Find(maKH);
            if (kh == null)
            {
                Session.Remove("KhachHang");
                Session.Remove("HoTenKH");
                Session.Remove("MaKH");
                return RedirectToAction("Login");
            }

            var donHangs = db.DONDATHANG
                .Include("CTDONHANG.SANPHAM")
                .Where(d => d.MaKH == maKH)
                .OrderByDescending(d => d.SoDH)
                .ToList();

            ViewBag.Title = "Tài khoản của tôi";
            ViewBag.ActiveTab = string.IsNullOrEmpty(tab) ? "profile" : tab.ToLower();
            ViewBag.DonHangs = donHangs;

            return View(kh);
        }

        // POST: Khách hàng tự cập nhật thông tin cá nhân
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatThongTinKH(KHACHHANG model)
        {
            if (Session["MaKH"] == null)
            {
                return RedirectToAction("Login");
            }

            int maKH = Convert.ToInt32(Session["MaKH"]);
            var kh = db.KHACHHANG.Find(maKH);
            if (kh == null)
            {
                return RedirectToAction("Login");
            }

            if (string.IsNullOrWhiteSpace(model.HoTen))
            {
                TempData["LoiKH"] = "Họ và tên không được để trống.";
                return RedirectToAction("TaiKhoan", new { tab = "profile" });
            }

            kh.HoTen = model.HoTen.Trim();
            kh.Email = (model.Email ?? "").Trim();
            kh.DienThoaiKH = (model.DienThoaiKH ?? "").Trim();
            kh.DiaChiKH = (model.DiaChiKH ?? "").Trim();
            if (model.NgaySinh.HasValue)
            {
                kh.NgaySinh = model.NgaySinh;
            }

            db.SaveChanges();
            Session["HoTenKH"] = kh.HoTen;

            TempData["ThongBaoKH"] = "Cập nhật thông tin tài khoản thành công!";
            return RedirectToAction("TaiKhoan", new { tab = "profile" });
        }

        // POST: Khách hàng đổi mật khẩu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DoiMatKhauKH(string MatKhauCu, string MatKhauMoi, string XacNhanMatKhau)
        {
            if (Session["MaKH"] == null)
            {
                return RedirectToAction("Login");
            }

            int maKH = Convert.ToInt32(Session["MaKH"]);
            var kh = db.KHACHHANG.Find(maKH);
            if (kh == null)
            {
                return RedirectToAction("Login");
            }

            MatKhauCu = (MatKhauCu ?? "").Trim();
            MatKhauMoi = (MatKhauMoi ?? "").Trim();
            XacNhanMatKhau = (XacNhanMatKhau ?? "").Trim();

            if (kh.MatKhau != MatKhauCu)
            {
                TempData["LoiKH"] = "Mật khẩu hiện tại không đúng!";
                return RedirectToAction("TaiKhoan", new { tab = "password" });
            }

            if (string.IsNullOrEmpty(MatKhauMoi) || MatKhauMoi.Length < 4)
            {
                TempData["LoiKH"] = "Mật khẩu mới phải có ít nhất 4 ký tự!";
                return RedirectToAction("TaiKhoan", new { tab = "password" });
            }

            if (MatKhauMoi != XacNhanMatKhau)
            {
                TempData["LoiKH"] = "Mật khẩu xác nhận không khớp!";
                return RedirectToAction("TaiKhoan", new { tab = "password" });
            }

            kh.MatKhau = MatKhauMoi;
            db.SaveChanges();

            TempData["ThongBaoKH"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("TaiKhoan", new { tab = "password" });
        }

        // POST: Khách hàng hủy đơn hàng (khi đơn chưa giao)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult HuyDonHangKH(int soDH)
        {
            if (Session["MaKH"] == null)
            {
                return RedirectToAction("Login");
            }

            int maKH = Convert.ToInt32(Session["MaKH"]);
            var dh = db.DONDATHANG.FirstOrDefault(d => d.SoDH == soDH && d.MaKH == maKH);
            if (dh != null)
            {
                if (dh.TinhTrangGiaoHang == true)
                {
                    TempData["LoiKH"] = "Đơn hàng #" + soDH + " đã được giao nên không thể hủy.";
                }
                else
                {
                    var cts = db.CTDONHANG.Where(c => c.SoDH == soDH).ToList();
                    // Hoàn lại số lượng tồn kho khi hủy đơn
                    foreach (var ct in cts)
                    {
                        var sp = db.SANPHAM.Find(ct.MaSP);
                        if (sp != null && sp.SoLuongTon.HasValue)
                        {
                            sp.SoLuongTon += (ct.SoLuong ?? 0);
                        }
                    }
                    db.CTDONHANG.RemoveRange(cts);
                    db.DONDATHANG.Remove(dh);
                    db.SaveChanges();
                    TempData["ThongBaoKH"] = "Đã hủy đơn hàng #" + soDH + " thành công.";
                }
            }

            return RedirectToAction("TaiKhoan", new { tab = "orders" });
        }

        // ==========================================
        // TÍNH NĂNG ĐẶT HÀNG (CHECKOUT -> CSDL, TÍNH GIÁ TỪ DB & TRỪ TỒN KHO)
        // ==========================================
        [HttpPost]
        public JsonResult DatHang(string HoTen, string DienThoai, string DiaChi, string GhiChu, decimal? TongTien, List<CartItemInput> Items)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(HoTen) || string.IsNullOrWhiteSpace(DienThoai) || string.IsNullOrWhiteSpace(DiaChi))
                {
                    return Json(new { success = false, message = "Vui lòng điền đầy đủ họ tên, số điện thoại và địa chỉ giao hàng." });
                }

                if (Items == null || Items.Count == 0)
                {
                    return Json(new { success = false, message = "Giỏ hàng hiện đang trống!" });
                }

                // Tìm hoặc tạo khách hàng
                int? maKH = Session["MaKH"] != null ? (int?)Convert.ToInt32(Session["MaKH"]) : null;
                if (maKH == null)
                {
                    var khExist = db.KHACHHANG.FirstOrDefault(k => k.DienThoaiKH == DienThoai);
                    if (khExist != null)
                    {
                        maKH = khExist.MaKH;
                    }
                    else
                    {
                        var newKH = new KHACHHANG
                        {
                            HoTen = HoTen.Trim(),
                            DienThoaiKH = DienThoai.Trim(),
                            DiaChiKH = DiaChi.Trim(),
                            MatKhau = "123456"
                        };
                        db.KHACHHANG.Add(newKH);
                        db.SaveChanges();
                        maKH = newKH.MaKH;
                    }
                }
                else
                {
                    var khLogin = db.KHACHHANG.Find(maKH.Value);
                    if (khLogin != null)
                    {
                        if (string.IsNullOrWhiteSpace(khLogin.DienThoaiKH)) khLogin.DienThoaiKH = DienThoai.Trim();
                        if (string.IsNullOrWhiteSpace(khLogin.DiaChiKH)) khLogin.DiaChiKH = DiaChi.Trim();
                        db.SaveChanges();
                    }
                }

                // Tạo đơn đặt hàng
                var dh = new DONDATHANG
                {
                    MaKH = maKH,
                    NgayDat = DateTime.Now,
                    DaThanhToan = false,
                    TinhTrangGiaoHang = false,
                    TongTien = 0,
                    GhiChu = GhiChu
                };
                db.DONDATHANG.Add(dh);
                db.SaveChanges();

                decimal serverSubtotal = 0;

                // Thêm chi tiết đơn hàng & kiểm tra giá thực tế từ CSDL + trừ tồn kho
                foreach (var item in Items)
                {
                    int qty = Math.Max(1, item.Quantity);
                    var sp = db.SANPHAM.Find(item.Id);
                    decimal donGiaThucTe = (sp != null && sp.GiaBan.HasValue) ? sp.GiaBan.Value : item.Price;

                    if (sp != null && sp.SoLuongTon.HasValue)
                    {
                        sp.SoLuongTon = Math.Max(0, sp.SoLuongTon.Value - qty);
                    }

                    serverSubtotal += (donGiaThucTe * qty);

                    var ctdh = new CTDONHANG
                    {
                        SoDH = dh.SoDH,
                        MaSP = item.Id,
                        SoLuong = qty,
                        DonGia = donGiaThucTe
                    };
                    db.CTDONHANG.Add(ctdh);
                }

                decimal shipping = (serverSubtotal > 0 && serverSubtotal < 200000) ? 30000 : 0;
                dh.TongTien = (TongTien.HasValue && TongTien.Value > 0) ? TongTien.Value : (serverSubtotal + shipping);
                db.SaveChanges();

                // Xóa giỏ hàng sau khi đặt thành công
                Session["GioHang"] = new List<GioHangItem>();

                return Json(new
                {
                    success = true,
                    orderId = dh.SoDH,
                    isLoggedIn = Session["MaKH"] != null,
                    message = "Đặt hàng thành công! Mã đơn hàng của bạn là #" + dh.SoDH
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi xử lý đơn hàng: " + ex.Message });
            }
        }

        // ==========================
        // PARTIAL ACTIONS (Child Views)
        // ==========================
        [ChildActionOnly]
        public ActionResult header()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult search()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult hero()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult features()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult product()
        {
            var ds = db.SANPHAM.Where(p => p.TrangThai == 1 && p.NoiBat == 1).OrderBy(p => p.MaSP).Take(3).ToList();
            if (ds.Count == 0)
            {
                ds = db.SANPHAM.Where(p => p.TrangThai == 1).OrderBy(p => p.MaSP).Take(3).ToList();
            }
            return PartialView(ds);
        }

        [ChildActionOnly]
        public ActionResult cartbanner()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult testimonail()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult advertisement()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult shop()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult latest()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult logo()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult footer()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult coopyright()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult PreLoaderCT()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult breadcrumbCT(string pageTitle = null)
        {
            ViewBag.BreadcrumbPageTitle = pageTitle;
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult contactform()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult findCT()
        {
            return PartialView();
        }

        [ChildActionOnly]
        public ActionResult productsShop(int? page, int? maDM, string keyword)
        {
            int pageNumber = page ?? 1;
            if (pageNumber < 1) pageNumber = 1;

            if (Request != null)
            {
                int p;
                if (!string.IsNullOrEmpty(Request.QueryString["page"]) && int.TryParse(Request.QueryString["page"], out p))
                {
                    pageNumber = p;
                }
                int dm;
                if (!string.IsNullOrEmpty(Request.QueryString["maDM"]) && int.TryParse(Request.QueryString["maDM"], out dm))
                {
                    maDM = dm;
                }
                if (string.IsNullOrEmpty(keyword) && !string.IsNullOrEmpty(Request.QueryString["keyword"]))
                {
                    keyword = Request.QueryString["keyword"];
                }
            }

            int pageSize = 6; // Đúng 6 sản phẩm 1 trang (2 hàng x 3 cột)

            var query = db.SANPHAM.Include("DANHMUC").Where(p => p.TrangThai == 1);
            if (maDM.HasValue && maDM.Value > 0)
            {
                query = query.Where(p => p.MaDM == maDM.Value);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim();
                query = query.Where(p => p.TenSP.Contains(kw) ||
                                         (p.MoTa != null && p.MoTa.Contains(kw)) ||
                                         (p.XuatXu != null && p.XuatXu.Contains(kw)));
                ViewBag.SearchKeyword = kw;
            }

            int totalItems = query.Count();
            int totalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            if (totalPages < 1) totalPages = 1;
            if (pageNumber > totalPages) pageNumber = totalPages;

            var items = query.OrderBy(p => p.MaSP)
                             .Skip((pageNumber - 1) * pageSize)
                             .Take(pageSize)
                             .ToList();

            ViewBag.CurrentPage = pageNumber;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalItems = totalItems;
            ViewBag.SelectedMaDM = maDM;
            ViewBag.DanhSachDM = db.DANHMUC.ToList();

            return PartialView(items);
        }

        [ChildActionOnly]
        public ActionResult productsCTSP(int id = 1)
        {
            var sp = db.SANPHAM.Include("DANHMUC").FirstOrDefault(p => p.MaSP == id)
                     ?? db.SANPHAM.Include("DANHMUC").FirstOrDefault();
            return PartialView(sp);
        }

        [ChildActionOnly]
        public ActionResult moreproductsCTSP(int currentId = 1)
        {
            var related = db.SANPHAM.Include("DANHMUC")
                            .Where(p => p.TrangThai == 1 && p.MaSP != currentId)
                            .OrderBy(p => p.MaSP)
                            .Take(3)
                            .ToList();
            return PartialView(related);
        }

        [ChildActionOnly]
        public ActionResult cart()
        {
            if (Session["MaKH"] != null)
            {
                int maKH = Convert.ToInt32(Session["MaKH"]);
                var kh = db.KHACHHANG.Find(maKH);
                if (kh != null)
                {
                    ViewBag.KhachHangInfo = kh;
                }
            }
            var lstGioHang = LayGioHang();
            return PartialView(lstGioHang);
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