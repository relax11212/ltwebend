using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using ltwebend.Models;

namespace ltwebend.Controllers
{
    public class AdminController : Controller
    {
        private FruitkhaDBEntities db = new FruitkhaDBEntities();

        // 1. RÀO BẢO MẬT & PHÂN QUYỀN TRÊN TẤT CẢ CÁC ACTION
        protected override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            // Chống lưu bộ nhớ đệm (Browser Cache)
            // Ngăn chặn trường hợp sau khi Đăng xuất bấm nút Back của trình duyệt vẫn xem được trang quản trị
            filterContext.HttpContext.Response.Cache.SetExpires(DateTime.UtcNow.AddDays(-1));
            filterContext.HttpContext.Response.Cache.SetValidUntilExpires(false);
            filterContext.HttpContext.Response.Cache.SetRevalidation(HttpCacheRevalidation.AllCaches);
            filterContext.HttpContext.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            filterContext.HttpContext.Response.Cache.SetNoStore();

            string tenAction = filterContext.ActionDescriptor.ActionName;

            // RÀO BẢO MẬT: Bất kỳ link nào thuộc Admin nếu chưa có Session["Admin"] thì BẮT BUỘC đẩy về DangNhap
            if (!string.Equals(tenAction, "DangNhap", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(tenAction, "VeTrangWeb", StringComparison.OrdinalIgnoreCase))
            {
                if (Session["Admin"] == null)
                {
                    TempData["Loi"] = "Bạn chưa đăng nhập! Vui lòng đăng nhập tài khoản quản trị để truy cập.";
                    string returnUrl = filterContext.HttpContext.Request.RawUrl;
                    filterContext.Result = RedirectToAction("DangNhap", "Admin", new { returnUrl = returnUrl });
                    return;
                }
            }

            // Nếu đã đăng nhập: Phân quyền theo chức năng
            bool laAdmin = false;
            if (Session["Admin"] != null &&
                !string.Equals(tenAction, "DangNhap", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(tenAction, "VeTrangWeb", StringComparison.OrdinalIgnoreCase))
            {
                string tenDn = Session["Admin"].ToString();
                laAdmin = tenDn.Equals("admin", StringComparison.OrdinalIgnoreCase);

                ACCOUNT accDn = db.ACCOUNT.FirstOrDefault(a => a.TaiKhoan == tenDn);
                List<string> dsQuyen = new List<string>();
                if (accDn != null)
                {
                    if (laAdmin)
                    {
                        dsQuyen = db.ChucNangQuyen.Select(c => c.MaChucNang).ToList();
                    }
                    else
                    {
                        List<PhanQuyenTaiKhoan> dsPq = db.PhanQuyenTaiKhoan.Where(p => p.AccID == accDn.ID && p.DuocCap == 1).ToList();
                        foreach (PhanQuyenTaiKhoan pq in dsPq)
                        {
                            ChucNangQuyen cn = db.ChucNangQuyen.Find(pq.ChucNangQuyenID);
                            if (cn != null)
                            {
                                dsQuyen.Add(cn.MaChucNang);
                            }
                        }
                    }
                    Session["AccID"] = accDn.ID;
                }
                Session["Quyen"] = dsQuyen;
            }

            List<string> quyen = Session["Quyen"] as List<string>;
            bool duoc = false;
            bool canKiemTra = true;

            if (tenAction == "DanhSachSanPham" || tenAction == "ThemSanPham" || tenAction == "SuaSanPham" || tenAction == "XoaSanPham")
            {
                duoc = quyen != null && quyen.Contains("QL_SANPHAM");
            }
            else if (tenAction == "DanhSachDanhMuc" || tenAction == "ThemDanhMuc" || tenAction == "SuaDanhMuc" || tenAction == "XoaDanhMuc")
            {
                duoc = quyen != null && quyen.Contains("QL_DANHMUC");
            }
            else if (tenAction == "DanhSachDonHang" || tenAction == "ChiTietDonHang" || tenAction == "CapNhatTrangThai")
            {
                duoc = quyen != null && quyen.Contains("QL_DONHANG");
            }
            else if (tenAction == "DanhSachKhachHang" || tenAction == "XemKhachHang" || tenAction == "SuaKhachHang" || tenAction == "XoaKhachHang")
            {
                duoc = quyen != null && quyen.Contains("QL_KHACHHANG");
            }
            else if (tenAction == "DanhSachLienHe" || tenAction == "XoaLienHe")
            {
                duoc = quyen != null && quyen.Contains("QL_LIENHE");
            }
            else if (tenAction == "TaoTaiKhoan")
            {
                duoc = quyen != null && quyen.Contains("QL_TAIKHOAN");
            }
            else if (tenAction == "PhanQuyen")
            {
                duoc = quyen != null && quyen.Contains("PHANQUYEN");
            }
            else if (tenAction == "DanhSachTaiKhoan")
            {
                duoc = quyen != null && (quyen.Contains("QL_TAIKHOAN") || quyen.Contains("PHANQUYEN"));
            }
            else
            {
                canKiemTra = false;
            }

            if (laAdmin)
            {
                duoc = true;
            }

            if (canKiemTra && !duoc)
            {
                TempData["Loi"] = "Tài khoản của bạn không có quyền thực hiện chức năng này!";
                filterContext.Result = RedirectToAction("Index");
                return;
            }

            base.OnActionExecuting(filterContext);
        }

        // 2. Đăng nhập Admin (Hỗ trợ ReturnUrl)
        public ActionResult DangNhap(string returnUrl)
        {
            // Nếu đã đăng nhập rồi thì vào thẳng Index hoặc link trước đó
            if (Session["Admin"] != null)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("Index");
            }
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangNhap(string TaiKhoan, string MatKhau, string returnUrl)
        {
            TaiKhoan = (TaiKhoan ?? "").Trim();
            MatKhau = MatKhau ?? "";
            ViewBag.ReturnUrl = returnUrl;

            ACCOUNT acc = db.ACCOUNT.FirstOrDefault(a => a.TaiKhoan == TaiKhoan && a.MatKhau == MatKhau && a.TrangThai == 1);
            if (acc == null)
            {
                ViewBag.Loi = "Tài khoản hoặc mật khẩu không chính xác.";
                return View();
            }

            Session["Admin"] = acc.TaiKhoan;
            Session["HoTen"] = acc.HoTen ?? acc.TaiKhoan;
            Session["AccID"] = acc.ID;

            TempData["ThongBao"] = "Đăng nhập thành công! Chào mừng " + (acc.HoTen ?? acc.TaiKhoan);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index");
        }

        // 3. Đăng xuất an toàn (Chỉ xóa phiên Admin, không làm mất phiên Khách hàng hoặc Giỏ hàng)
        public ActionResult DangXuat()
        {
            Session.Remove("Admin");
            Session.Remove("HoTen");
            Session.Remove("AccID");
            Session.Remove("Quyen");

            TempData["ThongBao"] = "Bạn đã đăng xuất an toàn khỏi hệ thống quản trị.";
            return RedirectToAction("DangNhap");
        }

        // Quay về trang web người dùng và hủy phiên đăng nhập Admin
        public ActionResult VeTrangWeb()
        {
            Session.Remove("Admin");
            Session.Remove("HoTen");
            Session.Remove("AccID");
            Session.Remove("Quyen");
            return RedirectToAction("Index", "Default");
        }

        // 4. Trang chủ Dashboard
        public ActionResult Index()
        {
            ViewBag.SoSanPham = db.SANPHAM.Count();
            ViewBag.SoDanhMuc = db.DANHMUC.Count();
            ViewBag.SoKhachHang = db.KHACHHANG.Count();
            ViewBag.SoDonHang = db.DONDATHANG.Count();
            ViewBag.SoLienHe = db.LienHe.Count();
            ViewBag.SoTaiKhoan = db.ACCOUNT.Count();
            return View();
        }

        // 5. QUẢN LÝ SẢN PHẨM
        public ActionResult DanhSachSanPham()
        {
            var ds = db.SANPHAM.Include("DANHMUC").OrderByDescending(p => p.MaSP).ToList();
            return View(ds);
        }

        private List<string> GetAvailableProductImages()
        {
            var list = new List<string>();
            try
            {
                string dir = Server.MapPath("~/Content/assets/img/products");
                if (Directory.Exists(dir))
                {
                    var exts = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
                    list = Directory.GetFiles(dir)
                        .Where(f => exts.Contains(Path.GetExtension(f).ToLowerInvariant()))
                        .Select(Path.GetFileName)
                        .OrderBy(n => n)
                        .ToList();
                }
            }
            catch { }
            return list;
        }

        private string SaveUploadedImage(HttpPostedFileBase fileAnh)
        {
            string dir = Server.MapPath("~/Content/assets/img/products");
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string fileName = Path.GetFileName(fileAnh.FileName).Trim();
            string path = Path.Combine(dir, fileName);

            using (var ms = new MemoryStream())
            {
                fileAnh.InputStream.CopyTo(ms);
                byte[] bytes = ms.ToArray();
                System.IO.File.WriteAllBytes(path, bytes);
            }

            return fileName;
        }

        public ActionResult ThemSanPham()
        {
            ViewBag.MaDM = new SelectList(db.DANHMUC.ToList(), "MaDM", "TenDanhMuc");
            ViewBag.AvailableImages = GetAvailableProductImages();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult ThemSanPham(SANPHAM sp, HttpPostedFileBase fileAnh)
        {
            ViewBag.MaDM = new SelectList(db.DANHMUC.ToList(), "MaDM", "TenDanhMuc", sp.MaDM);
            ViewBag.AvailableImages = GetAvailableProductImages();

            if (string.IsNullOrWhiteSpace(sp.TenSP))
            {
                ModelState.AddModelError("TenSP", "Vui lòng nhập tên sản phẩm");
                return View(sp);
            }

            if (fileAnh != null && fileAnh.ContentLength > 0)
            {
                sp.AnhBia = SaveUploadedImage(fileAnh);
            }
            else if (string.IsNullOrWhiteSpace(sp.AnhBia))
            {
                sp.AnhBia = "product-img-1.jpg";
            }
            else
            {
                sp.AnhBia = sp.AnhBia.Trim();
            }

            sp.NgayCapNhat = DateTime.Now;
            if (sp.DanhGia == null) sp.DanhGia = 5.0;
            if (sp.SoLuotDanhGia == null) sp.SoLuotDanhGia = 1;
            if (sp.TrangThai == null) sp.TrangThai = 1;
            if (sp.NoiBat == null) sp.NoiBat = 0;

            db.SANPHAM.Add(sp);
            db.SaveChanges();

            TempData["ThongBao"] = "Thêm sản phẩm mới thành công!";
            return RedirectToAction("DanhSachSanPham");
        }

        public ActionResult SuaSanPham(int id)
        {
            var sp = db.SANPHAM.Find(id);
            if (sp == null) return HttpNotFound();

            ViewBag.MaDM = new SelectList(db.DANHMUC.ToList(), "MaDM", "TenDanhMuc", sp.MaDM);
            ViewBag.AvailableImages = GetAvailableProductImages();
            return View(sp);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateInput(false)]
        public ActionResult SuaSanPham(SANPHAM sp, HttpPostedFileBase fileAnh)
        {
            ViewBag.MaDM = new SelectList(db.DANHMUC.ToList(), "MaDM", "TenDanhMuc", sp.MaDM);
            ViewBag.AvailableImages = GetAvailableProductImages();

            var spCu = db.SANPHAM.Find(sp.MaSP);
            if (spCu == null) return HttpNotFound();

            spCu.TenSP = sp.TenSP;
            spCu.GiaBan = sp.GiaBan;
            spCu.DonViTinh = sp.DonViTinh;
            spCu.MoTa = sp.MoTa;
            spCu.MoTaChiTiet = sp.MoTaChiTiet;
            spCu.SoLuongTon = sp.SoLuongTon;
            spCu.MaDM = sp.MaDM;
            spCu.NoiBat = sp.NoiBat ?? 0;
            spCu.XuatXu = sp.XuatXu;
            spCu.TieuChuan = sp.TieuChuan;
            spCu.BaoQuan = sp.BaoQuan;
            spCu.TrangThai = sp.TrangThai ?? 1;
            spCu.NgayCapNhat = DateTime.Now;

            if (fileAnh != null && fileAnh.ContentLength > 0)
            {
                spCu.AnhBia = SaveUploadedImage(fileAnh);
            }
            else if (!string.IsNullOrWhiteSpace(sp.AnhBia))
            {
                spCu.AnhBia = sp.AnhBia.Trim();
            }

            db.SaveChanges();
            TempData["ThongBao"] = "Cập nhật sản phẩm thành công!";
            return RedirectToAction("DanhSachSanPham");
        }

        public ActionResult XoaSanPham(int id)
        {
            var sp = db.SANPHAM.Find(id);
            if (sp != null)
            {
                var coCT = db.CTDONHANG.Any(c => c.MaSP == id);
                if (coCT)
                {
                    TempData["Loi"] = "Không thể xóa sản phẩm đã có trong đơn hàng!";
                }
                else
                {
                    db.SANPHAM.Remove(sp);
                    db.SaveChanges();
                    TempData["ThongBao"] = "Xóa sản phẩm thành công!";
                }
            }
            return RedirectToAction("DanhSachSanPham");
        }

        // 6. QUẢN LÝ DANH MỤC
        public ActionResult DanhSachDanhMuc()
        {
            var ds = db.DANHMUC.Include("SANPHAM").ToList();
            return View(ds);
        }

        public ActionResult ThemDanhMuc()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ThemDanhMuc(DANHMUC dm)
        {
            if (string.IsNullOrWhiteSpace(dm.TenDanhMuc))
            {
                ModelState.AddModelError("TenDanhMuc", "Vui lòng nhập tên danh mục");
                return View(dm);
            }
            db.DANHMUC.Add(dm);
            db.SaveChanges();
            TempData["ThongBao"] = "Thêm danh mục thành công!";
            return RedirectToAction("DanhSachDanhMuc");
        }

        public ActionResult SuaDanhMuc(int id)
        {
            var dm = db.DANHMUC.Find(id);
            if (dm == null) return HttpNotFound();
            return View(dm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaDanhMuc(DANHMUC dm)
        {
            var dmCu = db.DANHMUC.Find(dm.MaDM);
            if (dmCu == null) return HttpNotFound();

            dmCu.TenDanhMuc = dm.TenDanhMuc;
            db.SaveChanges();
            TempData["ThongBao"] = "Cập nhật danh mục thành công!";
            return RedirectToAction("DanhSachDanhMuc");
        }

        public ActionResult XoaDanhMuc(int id)
        {
            var dm = db.DANHMUC.Find(id);
            if (dm != null)
            {
                if (db.SANPHAM.Any(p => p.MaDM == id))
                {
                    TempData["Loi"] = "Không thể xóa danh mục đang chứa sản phẩm!";
                }
                else
                {
                    db.DANHMUC.Remove(dm);
                    db.SaveChanges();
                    TempData["ThongBao"] = "Xóa danh mục thành công!";
                }
            }
            return RedirectToAction("DanhSachDanhMuc");
        }

        // 7. QUẢN LÝ ĐƠN HÀNG
        public ActionResult DanhSachDonHang()
        {
            var ds = db.DONDATHANG.Include("KHACHHANG").OrderByDescending(d => d.SoDH).ToList();
            return View(ds);
        }

        public ActionResult ChiTietDonHang(int id)
        {
            var dh = db.DONDATHANG.Include("KHACHHANG").FirstOrDefault(d => d.SoDH == id);
            if (dh == null) return HttpNotFound();

            ViewBag.ChiTiet = db.CTDONHANG.Include("SANPHAM").Where(c => c.SoDH == id).ToList();
            return View(dh);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CapNhatTrangThai(int id, bool daThanhToan, bool tinhTrangGiaoHang)
        {
            var dh = db.DONDATHANG.Find(id);
            if (dh != null)
            {
                dh.DaThanhToan = daThanhToan;
                dh.TinhTrangGiaoHang = tinhTrangGiaoHang;
                db.SaveChanges();
                TempData["ThongBao"] = "Cập nhật trạng thái đơn hàng thành công!";
            }
            return RedirectToAction("ChiTietDonHang", new { id = id });
        }

        // 8. QUẢN LÝ KHÁCH HÀNG
        public ActionResult DanhSachKhachHang()
        {
            var ds = db.KHACHHANG.OrderByDescending(k => k.MaKH).ToList();
            return View(ds);
        }

        public ActionResult XemKhachHang(int id)
        {
            var kh = db.KHACHHANG.Find(id);
            if (kh == null) return HttpNotFound();
            ViewBag.DonHang = db.DONDATHANG.Where(d => d.MaKH == id).ToList();
            return View(kh);
        }

        public ActionResult SuaKhachHang(int id)
        {
            var kh = db.KHACHHANG.Find(id);
            if (kh == null) return HttpNotFound();
            return View(kh);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SuaKhachHang(KHACHHANG kh)
        {
            var khCu = db.KHACHHANG.Find(kh.MaKH);
            if (khCu == null) return HttpNotFound();

            khCu.HoTen = kh.HoTen;
            khCu.Email = kh.Email;
            khCu.DiaChiKH = kh.DiaChiKH;
            khCu.DienThoaiKH = kh.DienThoaiKH;
            khCu.NgaySinh = kh.NgaySinh;
            if (!string.IsNullOrWhiteSpace(kh.MatKhau))
            {
                khCu.MatKhau = kh.MatKhau;
            }

            db.SaveChanges();
            TempData["ThongBao"] = "Cập nhật thông tin khách hàng thành công!";
            return RedirectToAction("DanhSachKhachHang");
        }

        public ActionResult XoaKhachHang(int id)
        {
            var kh = db.KHACHHANG.Find(id);
            if (kh != null)
            {
                if (db.DONDATHANG.Any(d => d.MaKH == id))
                {
                    TempData["Loi"] = "Không thể xóa khách hàng đã có đơn đặt hàng!";
                }
                else
                {
                    db.KHACHHANG.Remove(kh);
                    db.SaveChanges();
                    TempData["ThongBao"] = "Xóa khách hàng thành công!";
                }
            }
            return RedirectToAction("DanhSachKhachHang");
        }

        // 9. QUẢN LÝ LIÊN HỆ
        public ActionResult DanhSachLienHe()
        {
            var ds = db.LienHe.OrderByDescending(l => l.NgayGui).ToList();
            return View(ds);
        }

        public ActionResult XoaLienHe(int id)
        {
            var lh = db.LienHe.Find(id);
            if (lh != null)
            {
                db.LienHe.Remove(lh);
                db.SaveChanges();
                TempData["ThongBao"] = "Đã xóa thư liên hệ!";
            }
            return RedirectToAction("DanhSachLienHe");
        }

        // 10. QUẢN LÝ TÀI KHOẢN & PHÂN QUYỀN
        public ActionResult DanhSachTaiKhoan()
        {
            var ds = db.ACCOUNT.ToList();
            return View(ds);
        }

        public ActionResult TaoTaiKhoan()
        {
            ViewBag.ChucNang = db.ChucNangQuyen.Where(c => c.TrangThai == 1).OrderBy(c => c.ID).ToList();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult TaoTaiKhoan(string TaiKhoan, string MatKhau, string HoTen, string[] chon)
        {
            ViewBag.ChucNang = db.ChucNangQuyen.Where(c => c.TrangThai == 1).OrderBy(c => c.ID).ToList();

            TaiKhoan = (TaiKhoan ?? "").Trim();
            MatKhau = MatKhau ?? "";
            HoTen = (HoTen ?? "").Trim();

            if (TaiKhoan == "" || MatKhau == "")
            {
                ViewBag.Loi = "Vui lòng nhập tài khoản và mật khẩu.";
                return View();
            }

            if (db.ACCOUNT.Any(a => a.TaiKhoan == TaiKhoan))
            {
                ViewBag.Loi = "Tài khoản đã tồn tại.";
                return View();
            }

            ACCOUNT acc = new ACCOUNT
            {
                TaiKhoan = TaiKhoan,
                MatKhau = MatKhau,
                HoTen = HoTen,
                TrangThai = 1
            };
            db.ACCOUNT.Add(acc);
            db.SaveChanges();

            if (chon != null && chon.Length > 0)
            {
                foreach (string maCn in chon)
                {
                    ChucNangQuyen cn = db.ChucNangQuyen.FirstOrDefault(c => c.MaChucNang == maCn);
                    if (cn != null)
                    {
                        PhanQuyenTaiKhoan pq = new PhanQuyenTaiKhoan
                        {
                            AccID = acc.ID,
                            ChucNangQuyenID = cn.ID,
                            DuocCap = 1,
                            NgayCap = DateTime.Now
                        };
                        db.PhanQuyenTaiKhoan.Add(pq);
                    }
                }
                db.SaveChanges();
            }

            TempData["ThongBao"] = "Tạo tài khoản quản trị mới thành công!";
            return RedirectToAction("DanhSachTaiKhoan");
        }

        public ActionResult PhanQuyen(int id)
        {
            var acc = db.ACCOUNT.Find(id);
            if (acc == null) return HttpNotFound();

            ViewBag.ChucNang = db.ChucNangQuyen.Where(c => c.TrangThai == 1).OrderBy(c => c.ID).ToList();
            ViewBag.QuyenDaCo = db.PhanQuyenTaiKhoan
                .Where(p => p.AccID == id && p.DuocCap == 1)
                .Select(p => p.ChucNangQuyen.MaChucNang)
                .ToList();

            return View(acc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult PhanQuyen(int id, string[] chon)
        {
            var acc = db.ACCOUNT.Find(id);
            if (acc == null) return HttpNotFound();

            var dsCu = db.PhanQuyenTaiKhoan.Where(p => p.AccID == id).ToList();
            db.PhanQuyenTaiKhoan.RemoveRange(dsCu);

            if (chon != null)
            {
                foreach (string maCn in chon)
                {
                    ChucNangQuyen cn = db.ChucNangQuyen.FirstOrDefault(c => c.MaChucNang == maCn);
                    if (cn != null)
                    {
                        PhanQuyenTaiKhoan pq = new PhanQuyenTaiKhoan
                        {
                            AccID = acc.ID,
                            ChucNangQuyenID = cn.ID,
                            DuocCap = 1,
                            NgayCap = DateTime.Now
                        };
                        db.PhanQuyenTaiKhoan.Add(pq);
                    }
                }
            }

            db.SaveChanges();
            TempData["ThongBao"] = "Cập nhật phân quyền cho tài khoản thành công!";
            return RedirectToAction("DanhSachTaiKhoan");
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