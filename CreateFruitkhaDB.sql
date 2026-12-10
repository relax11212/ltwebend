USE FruitkhaDB;

-- 1. Xóa bảng cũ nếu tồn tại theo thứ tự ràng buộc
IF OBJECT_ID('dbo.CTDONHANG', 'U') IS NOT NULL DROP TABLE dbo.CTDONHANG;
IF OBJECT_ID('dbo.DONDATHANG', 'U') IS NOT NULL DROP TABLE dbo.DONDATHANG;
IF OBJECT_ID('dbo.SANPHAM', 'U') IS NOT NULL DROP TABLE dbo.SANPHAM;
IF OBJECT_ID('dbo.DANHMUC', 'U') IS NOT NULL DROP TABLE dbo.DANHMUC;
IF OBJECT_ID('dbo.KHACHHANG', 'U') IS NOT NULL DROP TABLE dbo.KHACHHANG;
IF OBJECT_ID('dbo.PhanQuyenTaiKhoan', 'U') IS NOT NULL DROP TABLE dbo.PhanQuyenTaiKhoan;
IF OBJECT_ID('dbo.ChucNangQuyen', 'U') IS NOT NULL DROP TABLE dbo.ChucNangQuyen;
IF OBJECT_ID('dbo.ACCOUNT', 'U') IS NOT NULL DROP TABLE dbo.ACCOUNT;
IF OBJECT_ID('dbo.LienHe', 'U') IS NOT NULL DROP TABLE dbo.LienHe;

-- 2. Bảng DANHMUC
CREATE TABLE dbo.DANHMUC (
    MaDM INT IDENTITY(1,1) NOT NULL,
    TenDanhMuc NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_DANHMUC PRIMARY KEY CLUSTERED (MaDM ASC)
);

-- 3. Bảng SANPHAM
CREATE TABLE dbo.SANPHAM (
    MaSP INT IDENTITY(1,1) NOT NULL,
    TenSP NVARCHAR(150) NOT NULL,
    GiaBan DECIMAL(18, 0) NULL,
    DonViTinh NVARCHAR(50) DEFAULT N'Kg',
    MoTa NVARCHAR(MAX) NULL,
    MoTaChiTiet NVARCHAR(MAX) NULL,
    AnhBia VARCHAR(100) NULL,
    NgayCapNhat DATETIME DEFAULT GETDATE(),
    SoLuongTon INT DEFAULT 100,
    MaDM INT NULL,
    NoiBat INT DEFAULT 0,
    XuatXu NVARCHAR(100) NULL,
    TieuChuan NVARCHAR(100) NULL,
    BaoQuan NVARCHAR(100) NULL,
    DanhGia FLOAT DEFAULT 5.0,
    SoLuotDanhGia INT DEFAULT 1,
    TrangThai INT DEFAULT 1,
    CONSTRAINT PK_SANPHAM PRIMARY KEY CLUSTERED (MaSP ASC),
    CONSTRAINT FK_SANPHAM_DANHMUC FOREIGN KEY (MaDM) REFERENCES dbo.DANHMUC(MaDM) ON DELETE SET NULL
);

-- 4. Bảng KHACHHANG
CREATE TABLE dbo.KHACHHANG (
    MaKH INT IDENTITY(1,1) NOT NULL,
    HoTen NVARCHAR(100) NOT NULL,
    TaiKhoan VARCHAR(50) NULL,
    MatKhau VARCHAR(50) NOT NULL,
    Email VARCHAR(100) NULL,
    DiaChiKH NVARCHAR(250) NULL,
    DienThoaiKH VARCHAR(50) NULL,
    NgaySinh DATETIME NULL,
    CONSTRAINT PK_KHACHHANG PRIMARY KEY CLUSTERED (MaKH ASC)
);

-- 5. Bảng DONDATHANG
CREATE TABLE dbo.DONDATHANG (
    SoDH INT IDENTITY(1,1) NOT NULL,
    DaThanhToan BIT DEFAULT 0,
    TinhTrangGiaoHang BIT DEFAULT 0,
    NgayDat DATETIME DEFAULT GETDATE(),
    NgayGiao DATETIME NULL,
    MaKH INT NULL,
    TongTien DECIMAL(18, 0) DEFAULT 0,
    GhiChu NVARCHAR(500) NULL,
    CONSTRAINT PK_DONDATHANG PRIMARY KEY CLUSTERED (SoDH ASC),
    CONSTRAINT FK_DONDATHANG_KHACHHANG FOREIGN KEY (MaKH) REFERENCES dbo.KHACHHANG(MaKH) ON DELETE SET NULL
);

-- 6. Bảng CTDONHANG
CREATE TABLE dbo.CTDONHANG (
    SoDH INT NOT NULL,
    MaSP INT NOT NULL,
    SoLuong INT DEFAULT 1,
    DonGia DECIMAL(18, 0) NULL,
    CONSTRAINT PK_CTDONHANG PRIMARY KEY CLUSTERED (SoDH ASC, MaSP ASC),
    CONSTRAINT FK_CTDONHANG_DONDATHANG FOREIGN KEY (SoDH) REFERENCES dbo.DONDATHANG(SoDH) ON DELETE CASCADE,
    CONSTRAINT FK_CTDONHANG_SANPHAM FOREIGN KEY (MaSP) REFERENCES dbo.SANPHAM(MaSP)
);

-- 7. Bảng ACCOUNT
CREATE TABLE dbo.ACCOUNT (
    ID INT IDENTITY(1,1) NOT NULL,
    TaiKhoan NVARCHAR(50) NOT NULL,
    MatKhau NVARCHAR(200) NOT NULL,
    HoTen NVARCHAR(250) NULL,
    TrangThai TINYINT NOT NULL DEFAULT 1,
    CONSTRAINT PK_ACCOUNT PRIMARY KEY CLUSTERED (ID ASC)
);

-- 8. Bảng ChucNangQuyen
CREATE TABLE dbo.ChucNangQuyen (
    ID INT IDENTITY(1,1) NOT NULL,
    MaChucNang NVARCHAR(50) NOT NULL,
    TenChucNang NVARCHAR(250) NOT NULL,
    MoTa NVARCHAR(500) NULL,
    TrangThai TINYINT NOT NULL DEFAULT 1,
    CONSTRAINT PK_ChucNangQuyen PRIMARY KEY CLUSTERED (ID ASC)
);

-- 9. Bảng PhanQuyenTaiKhoan
CREATE TABLE dbo.PhanQuyenTaiKhoan (
    ID INT IDENTITY(1,1) NOT NULL,
    AccID INT NOT NULL,
    ChucNangQuyenID INT NOT NULL,
    DuocCap TINYINT NOT NULL DEFAULT 1,
    NgayCap DATETIME DEFAULT GETDATE(),
    CONSTRAINT PK_PhanQuyenTaiKhoan PRIMARY KEY CLUSTERED (ID ASC),
    CONSTRAINT FK_PhanQuyen_Account FOREIGN KEY (AccID) REFERENCES dbo.ACCOUNT(ID) ON DELETE CASCADE,
    CONSTRAINT FK_PhanQuyen_ChucNang FOREIGN KEY (ChucNangQuyenID) REFERENCES dbo.ChucNangQuyen(ID) ON DELETE CASCADE
);

-- 10. Bảng LienHe
CREATE TABLE dbo.LienHe (
    ID INT IDENTITY(1,1) NOT NULL,
    HoTen NVARCHAR(100) NULL,
    Email NVARCHAR(100) NULL,
    DienThoai VARCHAR(20) NULL,
    TieuDe NVARCHAR(200) NULL,
    NoiDung NVARCHAR(MAX) NULL,
    NgayGui DATETIME DEFAULT GETDATE(),
    CONSTRAINT PK_LienHe PRIMARY KEY CLUSTERED (ID ASC)
);

-- 11. Dữ liệu ChucNangQuyen
INSERT INTO dbo.ChucNangQuyen (MaChucNang, TenChucNang, MoTa, TrangThai) VALUES
(N'QL_SANPHAM', N'Quản lý sản phẩm', N'Thêm, sửa, xóa, xem sản phẩm', 1),
(N'QL_DANHMUC', N'Quản lý danh mục', N'Thêm, sửa, xóa danh mục trái cây', 1),
(N'QL_DONHANG', N'Quản lý đơn hàng', N'Xem và cập nhật trạng thái đơn đặt hàng', 1),
(N'QL_KHACHHANG', N'Quản lý khách hàng', N'Xem và cập nhật thông tin khách hàng', 1),
(N'QL_LIENHE', N'Quản lý liên hệ', N'Xem và phản hồi ý kiến khách hàng', 1),
(N'QL_TAIKHOAN', N'Quản lý tài khoản', N'Tạo và cập nhật tài khoản quản trị', 1),
(N'PHANQUYEN', N'Phân quyền tài khoản', N'Gán quyền chức năng cho tài khoản', 1),
(N'THONGKE', N'Báo cáo & Thống kê', N'Xem thống kê doanh thu, số lượng', 1);

-- 12. Dữ liệu ACCOUNT
INSERT INTO dbo.ACCOUNT (TaiKhoan, MatKhau, HoTen, TrangThai) VALUES
(N'admin', N'123456', N'Trần Nhật Huy (Administrator)', 1),
(N'nhanvien', N'123456', N'Nhân Viên Bán Hàng', 1);

DECLARE @NhanVienID INT = (SELECT ID FROM dbo.ACCOUNT WHERE TaiKhoan = N'nhanvien');
INSERT INTO dbo.PhanQuyenTaiKhoan (AccID, ChucNangQuyenID, DuocCap)
SELECT @NhanVienID, ID, 1 FROM dbo.ChucNangQuyen WHERE MaChucNang IN (N'QL_SANPHAM', N'QL_DANHMUC', N'QL_DONHANG', N'QL_LIENHE');

-- 13. Dữ liệu DANHMUC
INSERT INTO dbo.DANHMUC (TenDanhMuc) VALUES
(N'Dâu & Quả mọng'),
(N'Nho tươi'),
(N'Cam, Quýt & Chanh'),
(N'Kiwi & Quả nhập khẩu'),
(N'Táo & Lê');

-- 14. Dữ liệu SANPHAM
INSERT INTO dbo.SANPHAM (TenSP, GiaBan, DonViTinh, MoTa, MoTaChiTiet, AnhBia, SoLuongTon, MaDM, NoiBat, XuatXu, TieuChuan, BaoQuan, DanhGia, SoLuotDanhGia) VALUES
(N'Dâu Tây Đà Lạt', 85000, N'Kg', N'Dâu tây tươi ngon ngọt mọng, được thu hoạch vào sáng sớm tại vườn Đà Lạt.', N'Dâu tây Đà Lạt được hái từ sáng sớm, đóng hộp cẩn thận, vị chua ngọt thanh mát tự nhiên, chứa nhiều vitamin C và chất chống oxy hóa tốt cho da và sức khỏe.', 'product-img-1.jpg', 50, 1, 1, N'Đà Lạt, Lâm Đồng', N'VietGAP', N'Ngăn mát tủ lạnh 3-5°C', 5.0, 12),
(N'Nho Đen Không Hạt Mỹ', 70000, N'Kg', N'Nho đen giòn ngọt, vỏ mỏng không hạt, giàu dinh dưỡng và chất chống oxy hóa.', N'Nho đen không hạt nhập khẩu từ Mỹ, trái căng tròn, ngọt đậm đà, không gắt, thích hợp ăn tráng miệng và làm sinh tố.', 'product-img-2.jpg', 40, 2, 1, N'California, Mỹ', N'USDA Organic', N'Nhiệt độ 0-4°C', 4.8, 8),
(N'Chanh Vàng Nhập Khẩu', 35000, N'Kg', N'Chanh vàng thơm ngát, mọng nước, thích hợp pha chế thức uống và làm bánh.', N'Chanh vàng Nam Phi vỏ mỏng vàng óng, nhiều nước, hương thơm thanh khiết đặc trưng, không bị đắng khi ngâm uống cùng mật ong.', 'product-img-3.jpg', 100, 3, 1, N'Nam Phi', N'GlobalGAP', N'Nơi khô ráo hoặc ngăn mát', 4.7, 5),
(N'Kiwi Xanh New Zealand', 50000, N'Kg', N'Kiwi ruột xanh thơm ngát, vị chua ngọt hài hòa, cực kỳ giàu vitamin C và chất xơ.', N'Kiwi xanh Zespri New Zealand giàu vitamin C gấp đôi quả cam, hỗ trợ tiêu hóa tuyệt vời, vị thanh chua nhẹ thơm ngon.', 'product-img-4.jpg', 60, 4, 1, N'New Zealand', N'Zespri Certified', N'Nhiệt độ phòng hoặc ngăn mát', 4.9, 15),
(N'Táo Xanh Granny Smith', 45000, N'Kg', N'Táo xanh giòn tan, vị chua thanh sảng khoái, lựa chọn số 1 cho nước ép và ăn kiêng.', N'Táo xanh Granny Smith nhập khẩu từ Úc, vỏ xanh bóng đẹp mắt, thịt giòn đanh, vị chua ngọt đậm đà, rất được ưa chuộng trong chế độ giảm cân.', 'product-img-5.jpg', 80, 5, 1, N'Úc', N'HACCP / ISO', N'Ngăn mát 1-5°C', 4.9, 20),
(N'Dâu Mộc Châu Thượng Hạng', 80000, N'Kg', N'Dâu tây trồng tại cao nguyên Mộc Châu mát lành, trái to đều mọng đỏ tự nhiên.', N'Dâu tây Mộc Châu giống Nhật Bản được trồng nhà kính theo tiêu chuẩn an toàn sinh học, vị ngọt đậm và hương thơm nồng nàn.', 'product-img-6.jpg', 30, 1, 1, N'Mộc Châu, Sơn La', N'Hữu cơ sinh học', N'Ngăn mát tủ lạnh 2-5°C', 4.9, 9);

-- 15. Dữ liệu KHACHHANG
INSERT INTO dbo.KHACHHANG (HoTen, TaiKhoan, MatKhau, Email, DiaChiKH, DienThoaiKH, NgaySinh) VALUES
(N'Trần Nhật Huy', 'nhathuy', '123456', 'nhathuy@gmail.com', N'TP. Hồ Chí Minh', '0901234567', '2004-01-01'),
(N'Nguyễn Văn An', 'annguyen', '123456', 'annguyen@gmail.com', N'Hà Nội', '0912345678', '2002-05-15');