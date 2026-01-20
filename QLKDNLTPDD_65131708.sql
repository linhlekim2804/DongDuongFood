CREATE DATABASE QLKDNLTPDD_65131708;
GO
USE QLKDNLTPDD_65131708;
GO

-- ======================================================================================
-- PHẦN 1: TẠO CẤU TRÚC BẢNG 
-- ======================================================================================

-- 1. Bảng Phân Quyền (Roles) - [BẢNG CHA]
CREATE TABLE Roles (
    RoleID INT IDENTITY(1,1) PRIMARY KEY,
    RoleName NVARCHAR(20) NOT NULL UNIQUE, -- Admin, Poster, User
    Description NVARCHAR(255) NULL 
);
GO

-- 2. Bảng Loại Món Ăn - [BẢNG CHA]
CREATE TABLE LoaiMon (
    LoaiMonID INT IDENTITY(1,1) PRIMARY KEY,
    TenLoai NVARCHAR(50) NOT NULL UNIQUE -- Món Á, Món Âu...
);
GO

-- 3. Bảng Mức Độ - [BẢNG CHA]
CREATE TABLE MucDo (
    MucDoID INT IDENTITY(1,1) PRIMARY KEY,
    TenMucDo NVARCHAR(50) NOT NULL UNIQUE -- Dễ, Trung bình...
);
GO

-- 4. Danh Mục Ngân Hàng - [BẢNG CHA]
CREATE TABLE DmNganHang (
    ID INT IDENTITY(1,1) PRIMARY KEY,
    BankName NVARCHAR(100) NOT NULL 
);
GO

-- 5. Danh Mục Chi Nhánh - [BẢNG CHA]
CREATE TABLE DmChiNhanh (
    ID INT IDENTITY(1,1) PRIMARY KEY,
    Branch NVARCHAR(200) NOT NULL 
);
GO

-- 6. Bảng Danh Mục Nguyên Liệu - [BẢNG CHA]
CREATE TABLE DanhMucNguyenLieu (
    DanhMucID BIGINT IDENTITY(1,1) PRIMARY KEY,
    TenDanhMuc NVARCHAR(50) NOT NULL, 
    Icon NVARCHAR(50) NULL,
    ParentID BIGINT NULL, 
    FOREIGN KEY (ParentID) REFERENCES DanhMucNguyenLieu(DanhMucID), 
    IsDeleted BIT NOT NULL DEFAULT 0,
    NgayTao DATETIME NOT NULL DEFAULT GETDATE(),
    UNIQUE (TenDanhMuc, ParentID) 
);
GO

-- 7. Bảng Users (Tham chiếu Roles) - [BẢNG CHÍNH]
CREATE TABLE Users (
    UserID BIGINT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(50) UNIQUE NOT NULL,
    Password NVARCHAR(255) NOT NULL,
    Email NVARCHAR(100),
    RoleID INT DEFAULT 3,                
    NgayTao DATETIME DEFAULT GETDATE(),
    HoTen NVARCHAR(100) NULL,
    NgaySinh DATE NULL,            
    HinhAnh NVARCHAR(255) NULL,
    SDT NVARCHAR(20) NULL,       
    DiaChi NVARCHAR(255) NULL,
    GioiTinh NVARCHAR(10) NULL,
    IsActive BIT DEFAULT 1, 
    FOREIGN KEY (RoleID) REFERENCES Roles(RoleID)
);
GO-- 8. Bảng Nguyên Liệu (Tham chiếu DanhMucNguyenLieu) - [BẢNG CHÍNH]
CREATE TABLE NguyenLieu (
    NguyenLieuID BIGINT IDENTITY(1,1) PRIMARY KEY,
    TenNguyenLieu NVARCHAR(100) NOT NULL,
    MoTa NVARCHAR(MAX) NULL, 
    DonVi NVARCHAR(20),
    Gia DECIMAL(10,2) CHECK (Gia >= 0),    -- Giá gốc hiện tại
    GiaCu DECIMAL(10,2) CHECK (GiaCu >= 0), -- Giá trước khi đổi giá gốc
    DanhMucID BIGINT NOT NULL, 
    HinhAnh NVARCHAR(255) NULL,
    SoLuong INT DEFAULT 0 CHECK (SoLuong >= 0),
    LuotXem INT DEFAULT 0,
    LuotMua INT DEFAULT 0,
    IsDeleted BIT NOT NULL DEFAULT 0,
    NgayTao DATETIME NOT NULL DEFAULT GETDATE(),
    FOREIGN KEY (DanhMucID) REFERENCES DanhMucNguyenLieu(DanhMucID)
);
GO
-- 9. Bảng Khuyến Mãi (Tham chiếu Nguyên Liệu)
CREATE TABLE KhuyenMai (
    KhuyenMaiID BIGINT IDENTITY(1,1) PRIMARY KEY,
    NguyenLieuID BIGINT NOT NULL, -- Liên kết với bảng Nguyên Liệu
    TenChuongTrinh NVARCHAR(100), -- VD: "Flash Sale 12/12", "Xả kho"
    TiLeGiamGia INT DEFAULT 0 CHECK (TiLeGiamGia >= 0 AND TiLeGiamGia <= 100),
    GiaSauGiam DECIMAL(10,2) CHECK (GiaSauGiam >= 0),
    NgayBatDau DATETIME NOT NULL,
    NgayKetThuc DATETIME NOT NULL,
    SoLuongGioiHan INT DEFAULT 0, -- Số lượng tối đa được bán giá Sale (0 = không giới hạn)
    SoLuongDaBan INT DEFAULT 0,   -- Số lượng đã bán được trong đợt Sale này
    
    FOREIGN KEY (NguyenLieuID) REFERENCES NguyenLieu(NguyenLieuID) ON DELETE CASCADE
);
GO

-- 10. Bảng Phân Loại (Tham chiếu Nguyên Liệu)
CREATE TABLE PhanLoai (
    PhanLoaiID BIGINT IDENTITY(1,1) PRIMARY KEY,
    NguyenLieuID BIGINT NOT NULL,
    TenPhanLoai NVARCHAR(100) NOT NULL,
    Gia DECIMAL(10,2) NOT NULL,
    SoLuongTon INT NOT NULL DEFAULT 0 CHECK (SoLuongTon >= 0),
    HinhAnh NVARCHAR(255) NULL,
    CONSTRAINT FK_PhanLoai_NguyenLieu FOREIGN KEY (NguyenLieuID) REFERENCES NguyenLieu(NguyenLieuID) ON DELETE CASCADE
);
GO

-- 11. Bảng MonAn (Tham chiếu Users, LoaiMon, MucDo) - [BẢNG CHÍNH]
CREATE TABLE MonAn (
    MonAnID BIGINT IDENTITY(1,1) PRIMARY KEY,
    TenMon NVARCHAR(100) NOT NULL,
    MoTa NVARCHAR(MAX),
    HinhAnh NVARCHAR(255),
    MucDoID INT,        
    LoaiMonID INT,       
    LuotXem INT DEFAULT 0,
    ThoiGianNau INT CHECK (ThoiGianNau > 0),
    NguoiTaoID BIGINT,
    TrangThai INT NOT NULL DEFAULT 0, -- 0: Chờ, 1: Duyệt, 2: Từ chối
    NgayTao DATETIME NOT NULL DEFAULT GETDATE(),
    FOREIGN KEY (NguoiTaoID) REFERENCES Users(UserID),
    FOREIGN KEY (MucDoID) REFERENCES MucDo(MucDoID),
    FOREIGN KEY (LoaiMonID) REFERENCES LoaiMon(LoaiMonID)
);
GO

-- 12. Bảng Món ăn - Nguyên liệu (Bảng trung gian)
CREATE TABLE MonAn_NguyenLieu (
    MonAnID BIGINT NOT NULL,
    NguyenLieuID BIGINT NOT NULL,
    SoLuong DECIMAL(10,2) CHECK (SoLuong > 0),
    PRIMARY KEY (MonAnID, NguyenLieuID),
    FOREIGN KEY (MonAnID) REFERENCES MonAn(MonAnID),
    FOREIGN KEY (NguyenLieuID) REFERENCES NguyenLieu(NguyenLieuID)
);
GO

-- 13. Bảng Công Thức (Tham chiếu MonAn)
CREATE TABLE CongThuc (
    CongThucID BIGINT IDENTITY(1,1) PRIMARY KEY,
    MonAnID BIGINT NOT NULL,
    BuocSo INT NOT NULL,
    MoTa NVARCHAR(MAX) NOT NULL,
    FOREIGN KEY (MonAnID) REFERENCES MonAn(MonAnID)
);
GO

-- 14. Bảng DonHang (Tham chiếu Users)
CREATE TABLE DonHang (
    DonHangID BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserID BIGINT NOT NULL,                        
    TenNguoiNhan NVARCHAR(100) NULL,                       
    SoDienThoai NVARCHAR(20) NULL,                         
    NgayDatHang DATETIME DEFAULT GETDATE(),                
    TongTien DECIMAL(18,2) NOT NULL CHECK (TongTien >= 0), 
    TrangThai NVARCHAR(50) NOT NULL DEFAULT N'Chờ xác nhận', 
    PhuongThucTT NVARCHAR(50) NULL,                        
    DiaChiGiao NVARCHAR(255) NULL,                         
    PhiShip DECIMAL(18,2) NOT NULL DEFAULT 0.00 CHECK (PhiShip >= 0), 
    DaXoaNguoiDung BIT NULL,                             
    GhiChu NVARCHAR(MAX) NULL,
    MaVanDon NVARCHAR(50) NULL,        
    DonViVanChuyen NVARCHAR(50) NULL, 
    FOREIGN KEY (UserID) REFERENCES Users(UserID)
);
GO

-- 15. Bảng Chi Tiết Đơn Hàng (Tham chiếu DonHang, NguyenLieu, PhanLoai, KhuyenMai)
CREATE TABLE DonHang_ChiTiet (
    ChiTietID BIGINT IDENTITY(1,1) PRIMARY KEY,
    DonHangID BIGINT NOT NULL,
    NguyenLieuID BIGINT NOT NULL,
    PhanLoaiID BIGINT NULL,
    SoLuong DECIMAL(10,2) NOT NULL CHECK (SoLuong > 0), 
    GiaBanLucDatHang DECIMAL(10,2) NOT NULL, -- Đây là giá SAU KHI GIẢM (nếu có)
    GiaGoc DECIMAL(10,2) NULL, -- Giá gốc trước khi giảm (để in hóa đơn so sánh)
    KhuyenMaiID BIGINT NULL,   -- ID chương trình khuyến mãi đã áp dụng (để báo cáo doanh thu)
    DaDanhGia BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_DonHangChiTiet_DonHang FOREIGN KEY (DonHangID) REFERENCES DonHang(DonHangID) ON DELETE CASCADE,
    CONSTRAINT FK_DonHangChiTiet_NguyenLieu FOREIGN KEY (NguyenLieuID) REFERENCES NguyenLieu(NguyenLieuID),
    CONSTRAINT FK_DonHangChiTiet_PhanLoai FOREIGN KEY (PhanLoaiID) REFERENCES PhanLoai(PhanLoaiID),
    CONSTRAINT FK_DonHangChiTiet_KhuyenMai FOREIGN KEY (KhuyenMaiID) REFERENCES KhuyenMai(KhuyenMaiID) -- Khóa ngoại mới
);
GO

-- 16. Bảng Giỏ Hàng (Tham chiếu Users)
CREATE TABLE GioHang (
    GioHangID BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserID BIGINT NOT NULL,
    NgayTao DATETIME DEFAULT GETDATE(),
    PhiShip DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    CONSTRAINT FK_GioHang_Users FOREIGN KEY (UserID) REFERENCES Users(UserID),
    CONSTRAINT CK_GioHang_PhiShip CHECK (PhiShip >= 0)
);
GO

-- 17. Bảng Chi Tiết Giỏ Hàng
CREATE TABLE GioHang_ChiTiet (
    ChiTietGioHangID BIGINT IDENTITY(1,1) PRIMARY KEY,
    GioHangID BIGINT NOT NULL,
    NguyenLieuID BIGINT NOT NULL,
    PhanLoaiID BIGINT NULL,
    SoLuong DECIMAL(10,2) CHECK (SoLuong > 0),
    GiaLucThem DECIMAL(10,2) NOT NULL, 
    CONSTRAINT FK_GioHangChiTiet_GioHang FOREIGN KEY (GioHangID) REFERENCES GioHang(GioHangID) ON DELETE CASCADE,
    CONSTRAINT FK_GioHangChiTiet_NguyenLieu FOREIGN KEY (NguyenLieuID) REFERENCES NguyenLieu(NguyenLieuID),
    CONSTRAINT FK_GioHangChiTiet_PhanLoai FOREIGN KEY (PhanLoaiID) REFERENCES PhanLoai(PhanLoaiID),
    CONSTRAINT UQ_GioHang_Item UNIQUE (GioHangID, NguyenLieuID, PhanLoaiID)
);
GO

-- 18. Bảng Thông Báo (Tham chiếu Users, DonHang)
CREATE TABLE ThongBao (
    ThongBaoID BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserID BIGINT,
    DonHangID BIGINT NULL,
    TieuDe NVARCHAR(200) NOT NULL,
    NoiDung NVARCHAR(255),
    LoaiThongBao NVARCHAR(50) NOT NULL,
    DaDoc BIT NOT NULL DEFAULT 0,
    NgayTao DATETIME DEFAULT GETDATE(),
    LienKet NVARCHAR(500) NULL,
    FOREIGN KEY (UserID) REFERENCES Users(UserID),
    CONSTRAINT FK_ThongBao_DonHang FOREIGN KEY (DonHangID) REFERENCES DonHang(DonHangID)
);
GO
CREATE INDEX IX_ThongBao_UserID ON ThongBao(UserID);
CREATE INDEX IX_ThongBao_DaDoc ON ThongBao(DaDoc);
CREATE INDEX IX_ThongBao_NgayTao ON ThongBao(NgayTao DESC);
GO

-- 19. Bảng Ngân Hàng User (Tham chiếu Users)
CREATE TABLE UserBankAccounts (
    ID              INT IDENTITY(1,1) PRIMARY KEY,
    UserID          BIGINT NOT NULL,                
    HoTenThat       NVARCHAR(100) NOT NULL,         
    CCCD            VARCHAR(20) NOT NULL,            
    BankName        NVARCHAR(100) NOT NULL,         
    AccountNumber   VARCHAR(50) NOT NULL,            
    AccountName     NVARCHAR(100) NOT NULL,         
    Branch          NVARCHAR(200) NULL,             
    IsDefault       BIT DEFAULT 0 NOT NULL,         
    CreatedDate     DATETIME DEFAULT GETDATE(),
    CONSTRAINT FK_UserBankAccounts_Users FOREIGN KEY (UserID) 
        REFERENCES Users(UserID) ON DELETE CASCADE
);
GO

-- 20. Bảng Password Reset (Tham chiếu Users)
CREATE TABLE dbo.PasswordResetTokens (
    TokenID INT IDENTITY(1,1) PRIMARY KEY,        
    UserID BIGINT NOT NULL,                        
    Token NVARCHAR(100) NOT NULL,                  
    Expiration DATETIME NOT NULL,                  
    IsUsed BIT NOT NULL DEFAULT 0,                 
    CreatedAt DATETIME NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_PasswordResetTokens_Users FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID)
);
GO
--21. Bảng tin tức
CREATE TABLE TinTuc (
    TinTucID BIGINT IDENTITY(1,1) PRIMARY KEY,
    TieuDe NVARCHAR(255) NOT NULL,
    MoTaNgan NVARCHAR(1000) NULL,      -- Tóm tắt hiển thị
    NoiDung NVARCHAR(MAX) NOT NULL,     -- Nội dung đầy đủ (hỗ trợ HTML)
    HinhAnh NVARCHAR(255) NULL,         -- Ảnh thumbnail
    Slug VARCHAR(255) NOT NULL,         -- Đường dẫn (URL), không dấu
    NguoiDangID BIGINT NULL,            -- Khóa ngoại tới bảng Users
    NgayDang DATETIME NOT NULL DEFAULT GETDATE(),
    NgayCapNhat DATETIME NULL,
    LuotXem INT NOT NULL DEFAULT 0,
    -- Lấy TrangThai giống bảng MonAn: 0=Chờ duyệt, 1=Đã duyệt, 2=Từ chối
    TrangThai INT NOT NULL DEFAULT 0,
    -- Thêm cột 'Nổi Bật' để dễ dàng lấy tin tức cho trang chủ
    IsNoiBat BIT NOT NULL DEFAULT 0,
    -- SEO
    MetaTitle NVARCHAR(255) NULL,
    MetaDescription NVARCHAR(500) NULL,
    -- Ràng buộc khóa ngoại 
    CONSTRAINT FK_TinTuc_NguoiDang FOREIGN KEY (NguoiDangID)
    REFERENCES Users(UserID)
    ON DELETE SET NULL, -- Nếu xóa User, bài viết vẫn còn
    -- Ràng buộc duy nhất cho Slug
    CONSTRAINT UQ_TinTuc_Slug UNIQUE (Slug)
);
GO
-- ======================================================================================
--22. BẢNG TỪ VI PHẠM 
-- ======================================================================================
CREATE TABLE TuViPham (
    ID INT IDENTITY(1,1) PRIMARY KEY,
    TuKhoa NVARCHAR(100) NOT NULL UNIQUE,    -- Từ bị cấm
    LoaiTu NVARCHAR(50) NULL,                -- Phân loại: Tục tĩu, Lừa đảo, Spam...
    MucDo INT DEFAULT 1,                     -- 1: Thay thế (***), 2: Cấm đăng
    ThayTheBang NVARCHAR(100) DEFAULT '***', -- Từ dùng để thay thế
    NgayTao DATETIME DEFAULT GETDATE()
);
GO

-- ======================================================================================
-- 23. Bảng Đánh Giá (Tham chiếu Users, MonAn, NguyenLieu) 
-- ======================================================================================
CREATE TABLE DanhGia (
    DanhGiaID BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserID BIGINT NOT NULL,
    SoSao INT CHECK (SoSao BETWEEN 1 AND 5),
    NoiDung NVARCHAR(MAX),
    NgayDanhGia DATETIME DEFAULT GETDATE(),
    HinhAnhURL NVARCHAR(255) NULL,
    MonAnID BIGINT NULL, 
    NguyenLieuID BIGINT NULL,
    TrangThai INT DEFAULT 1, -- 1: Hiển thị, 0: Ẩn (do vi phạm nặng hoặc chờ duyệt)
    GhiChuKiemDuyet NVARCHAR(255) NULL, -- Ghi chú hệ thống (VD: "Đã che từ cấm: đm")
    PhanHoiTuAdmin NVARCHAR(MAX) NULL, -- Nội dung Shop trả lời
    NgayPhanHoi DATETIME NULL,         -- Thời gian trả lời
    NguoiPhanHoiID BIGINT NULL,        -- Ai là người trả lời (Lấy ID của Admin hoặc Poster)
    FOREIGN KEY (UserID) REFERENCES Users(UserID),
    FOREIGN KEY (MonAnID) REFERENCES MonAn(MonAnID),
    FOREIGN KEY (NguyenLieuID) REFERENCES NguyenLieu(NguyenLieuID),
    CONSTRAINT FK_DanhGia_NguoiPhanHoi FOREIGN KEY (NguoiPhanHoiID) REFERENCES Users(UserID),
    CONSTRAINT CHK_DanhGia_Target CHECK (
        (MonAnID IS NOT NULL AND NguyenLieuID IS NULL) OR 
        (MonAnID IS NULL AND NguyenLieuID IS NOT NULL)
    )
);
GO
-- =============================================
-- DỮ LIỆU MẪU VÀ STORED PROCEDURES
-- =============================================
-- Dữ liệu Roles
INSERT INTO Roles (RoleName, Description) 
VALUES 
(N'Admin', N'Quản trị viên hệ thống'), 
(N'Poster', N'Người đăng bài viết'), 
(N'User', N'Người dùng phổ thông');

--dữ liệu người dùng
INSERT INTO Users (Username, Password, Email, RoleID, HoTen, SDT, DiaChi, HinhAnh, GioiTinh) VALUES

-- 1. ADMIN (RoleID = 1)
(N'admin', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'linh.lk.65cntt@ntu.edu.vn', 1, N'Lê Khánh Linh', '0909123456', N'Số 15B, Ngõ 35 Kim Mã, Q. Ba Đình, Hà Nội', 'admin.jpg', N'Nữ'),

-- 2. NHÓM POSTER (RoleID = 2)
(N'poster01', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'poster01@mail.com', 2, N'Phạm Quang Huy', '0912000001', N'45 Phố Hàng Bài, P. Hàng Bài, Q. Hoàn Kiếm, Hà Nội', 'poster1.jpg', N'Nam'),
(N'poster02', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'poster02@mail.com', 2, N'Nguyễn Thị Thu Thảo', '0912000002', N'12/5 Đường Cộng Hòa, P.13, Q. Tân Bình, TP.HCM', 'poster2.jpg', N'Nữ'),
(N'poster03', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'poster03@mail.com', 2, N'Trần Đức Minh', '0912000003', N'78 Lê Duẩn, P. Thạch Thang, Q. Hải Châu, Đà Nẵng', 'poster3.jpg', N'Nam'),
(N'poster04', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'poster04@mail.com', 2, N'Lê Thị Tuyết', '0912000004', N'30 Đại Lộ Hòa Bình, P. An Cư, Q. Ninh Kiều, Cần Thơ', 'poster4.jpg', N'Nữ'),
(N'poster05', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'poster05@mail.com', 2, N'Hoàng Văn Long', '0912000005', N'05 Đường 2/4, P. Vĩnh Hải, TP. Nha Trang, Khánh Hòa', 'poster5.jpg', N'Nam'),

-- 3. NHÓM USER (RoleID = 3)
(N'user01', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user01@mail.com', 3, N'Nguyễn Văn An', '0988000001', N'Tầng 5, Tòa nhà Indochina, 241 Xuân Thủy, Q. Cầu Giấy, Hà Nội', 'user1.jpg', N'Nam'),
(N'user02', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user02@mail.com', 3, N'Trần Thị Bích', '0988000002', N'18/2A Đường Bạch Đằng, P.2, Q. Tân Bình, TP.HCM', 'user2.jpg', N'Nữ'),
(N'user03', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user03@mail.com', 3, N'Lê Văn Cường', '0988000003', N'Số 10 Nguyễn Văn Linh, P. Nam Dương, Q. Hải Châu, Đà Nẵng', 'user3.jpg', N'Nam'),
(N'user04', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user04@mail.com', 3, N'Phạm Thị Dung', '0988000004', N'55 Đường 30/4, P. Xuân Khánh, Q. Ninh Kiều, Cần Thơ', 'user4.jpg', N'Nữ'),
(N'user05', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user05@mail.com', 3, N'Hoàng Văn Em', '0988000005', N'150 Tô Hiệu, P. Trại Cau, Q. Lê Chân, Hải Phòng', 'user5.jpg', N'Nam'),
(N'user06', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user06@mail.com', 3, N'Vũ Thị Phương', '0988000006', N'22 Đường Phạm Văn Đồng, P. Vĩnh Hải, TP. Nha Trang', 'user6.jpg', N'Nữ'),
(N'user07', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user07@mail.com', 3, N'Đặng Văn Giang', '0988000007', N'12 Hùng Vương, P. Phú Hội, TP. Huế', 'user7.jpg', N'Nam'),
(N'user08', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user08@mail.com', 3, N'Bùi Thị Hằng', '0988000008', N'Số 80 Chùa Láng, P. Láng Thượng, Q. Đống Đa, Hà Nội', 'user8.jpg', N'Nữ'),
(N'user09', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user09@mail.com', 3, N'Đỗ Văn Hùng', '0988000009', N'Căn hộ B12-05, Chung cư Sunrise City, Nguyễn Hữu Thọ, Q.7, TP.HCM', 'user9.jpg', N'Nam'),
(N'user10', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user10@mail.com', 3, N'Ngô Thị Khánh', '0988000010', N'Số 5 Đại Lộ Bình Dương, P. Lái Thiêu, TP. Thuận An, Bình Dương', 'user10.jpg', N'Nữ'),
(N'user11', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user11@mail.com', 3, N'Lý Văn Long', '0988000011', N'45 Đồng Khởi, P. Tam Hiệp, TP. Biên Hòa, Đồng Nai', 'user11.jpg', N'Nam'),
(N'user12', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user12@mail.com', 3, N'Dương Thị Mai', '0988000012', N'Khu 2, Đường Hạ Long, P. Bãi Cháy, TP. Hạ Long, Quảng Ninh', 'user12.jpg', N'Nữ'),
(N'user13', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user13@mail.com', 3, N'Cao Văn Nam', '0988000013', N'Số 10 Đường Lý Thái Tổ, P. Ninh Xá, TP. Bắc Ninh', 'user13.jpg', N'Nam'),
(N'user14', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user14@mail.com', 3, N'Hồ Thị Nga', '0988000014', N'25 Đại Lộ Lê Lợi, P. Lam Sơn, TP. Thanh Hóa', 'user14.jpg', N'Nữ'),
(N'user15', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user15@mail.com', 3, N'Phan Văn Phúc', '0988000015', N'Số 02 Trường Thi, TP. Vinh, Nghệ An', 'user15.jpg', N'Nam'),
(N'user16', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user16@mail.com', 3, N'Đinh Thị Quyên', '0988000016', N'18 Phố Tràng Tiền, Q. Hoàn Kiếm, Hà Nội', 'user16.jpg', N'Nữ'),
(N'user17', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user17@mail.com', 3, N'Lâm Văn Sơn', '0988000017', N'P105 Tập thể Thành Công, Q. Ba Đình, Hà Nội', 'user17.jpg', N'Nam'),
(N'user18', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user18@mail.com', 3, N'Mai Thị Thanh', '0988000018', N'68 Nguyễn Huệ, P. Bến Nghé, Q.1, TP.HCM', 'user18.jpg', N'Nữ'),
(N'user19', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user19@mail.com', 3, N'Trịnh Văn Thắng', '0988000019', N'Toà nhà Bitexco, 02 Hải Triều, Q.1, TP.HCM', 'user19.jpg', N'Nam'),
(N'user20', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user20@mail.com', 3, N'Đoàn Thị Trang', '0988000020', N'Tòa nhà Keangnam, Đường Phạm Hùng, Q. Nam Từ Liêm, Hà Nội', 'user20.jpg', N'Nữ'),
(N'user21', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user21@mail.com', 3, N'Vương Văn Tùng', '0988000021', N'37 Tôn Đức Thắng, P. Bến Nghé, Q.1, TP.HCM', 'user21.jpg', N'Nam'),
(N'user22', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user22@mail.com', 3, N'Tạ Thị Uyên', '0988000022', N'115 Nguyễn Huệ, Tòa nhà Sunwah, Q.1, TP.HCM', 'user22.jpg', N'Nữ'),
(N'user23', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user23@mail.com', 3, N'Lương Văn Vinh', '0988000023', N'190 Hồng Bàng, P.12, Q.5, TP.HCM', 'user23.jpg', N'Nam'),
(N'user24', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user24@mail.com', 3, N'Huỳnh Thị Xuân', '0988000024', N'12 Trần Phú, P. Máy Tơ, Q. Ngô Quyền, Hải Phòng', 'user24.jpg', N'Nữ'),
(N'user25', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user25@mail.com', 3, N'Nguyễn Văn Yên', '0988000025', N'Số 8 Quang Trung, P. Quang Trung, TP. Vinh, Nghệ An', 'user25.jpg', N'Nam'),
(N'user26', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user26@mail.com', 3, N'Trần Thị Ánh', '0988000026', N'200 Nam Kỳ Khởi Nghĩa, P.Võ Thị Sáu, Q.3, TP.HCM', 'user26.jpg', N'Nữ'),
(N'user27', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user27@mail.com', 3, N'Lê Văn Bình', '0988000027', N'102 Thái Hà, P. Trung Liệt, Q. Đống Đa, Hà Nội', 'user27.jpg', N'Nam'),
(N'user28', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user28@mail.com', 3, N'Phạm Thị Châu', '0988000028', N'Số 18 Trần Thái Tông, P. Dịch Vọng Hậu, Q. Cầu Giấy, Hà Nội', 'user28.jpg', N'Nữ'),
(N'user29', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user29@mail.com', 3, N'Hoàng Văn Đạt', '0988000029', N'Khu Phố Thống Nhất 1, P. Dĩ An, TP. Dĩ An, Bình Dương', 'user29.jpg', N'Nam'),
(N'user30', CONVERT(NVARCHAR(64), HASHBYTES('SHA2_256', '12345678'), 2), N'user30@mail.com', 3, N'Vũ Thị Giang', '0988000030', N'Số 20 Nguyễn Trung Trực, P. Vĩnh Bảo, TP. Rạch Giá, Kiên Giang', 'user30.jpg', N'Nữ');
GO

-- =============================================================
-- PHẦN 1: CHUẨN BỊ DỮ LIỆU NỀN (LOẠI MÓN & MỨC ĐỘ)
-- =============================================================

-- 1. Đảm bảo Bảng Loại Món có đủ dữ liệu
IF NOT EXISTS (SELECT 1 FROM LoaiMon WHERE TenLoai = N'Món Á') INSERT INTO LoaiMon(TenLoai) VALUES (N'Món Á');
IF NOT EXISTS (SELECT 1 FROM LoaiMon WHERE TenLoai = N'Món Âu') INSERT INTO LoaiMon(TenLoai) VALUES (N'Món Âu');
IF NOT EXISTS (SELECT 1 FROM LoaiMon WHERE TenLoai = N'Món Chay') INSERT INTO LoaiMon(TenLoai) VALUES (N'Món Chay');
IF NOT EXISTS (SELECT 1 FROM LoaiMon WHERE TenLoai = N'Món Tráng Miệng') INSERT INTO LoaiMon(TenLoai) VALUES (N'Món Tráng Miệng');
IF NOT EXISTS (SELECT 1 FROM LoaiMon WHERE TenLoai = N'Đồ uống') INSERT INTO LoaiMon(TenLoai) VALUES (N'Đồ uống');

-- 2. Đảm bảo Bảng Mức Độ có đủ dữ liệu
IF NOT EXISTS (SELECT 1 FROM MucDo WHERE TenMucDo = N'Dễ') INSERT INTO MucDo(TenMucDo) VALUES (N'Dễ');
IF NOT EXISTS (SELECT 1 FROM MucDo WHERE TenMucDo = N'Trung bình') INSERT INTO MucDo(TenMucDo) VALUES (N'Trung bình');
IF NOT EXISTS (SELECT 1 FROM MucDo WHERE TenMucDo = N'Khó') INSERT INTO MucDo(TenMucDo) VALUES (N'Khó');

-- 3. Lấy ID thực tế để sử dụng (Tránh lỗi nếu ID không phải 1, 2, 3...)
DECLARE @IdMonA INT = (SELECT TOP 1 LoaiMonID FROM LoaiMon WHERE TenLoai = N'Món Á');
DECLARE @IdMonAu INT = (SELECT TOP 1 LoaiMonID FROM LoaiMon WHERE TenLoai = N'Món Âu');
DECLARE @IdMonChay INT = (SELECT TOP 1 LoaiMonID FROM LoaiMon WHERE TenLoai = N'Món Chay');
DECLARE @IdTrangMieng INT = (SELECT TOP 1 LoaiMonID FROM LoaiMon WHERE TenLoai = N'Món Tráng Miệng');
DECLARE @IdDoUong INT = (SELECT TOP 1 LoaiMonID FROM LoaiMon WHERE TenLoai = N'Đồ uống');

DECLARE @IdDe INT = (SELECT TOP 1 MucDoID FROM MucDo WHERE TenMucDo = N'Dễ');
DECLARE @IdTB INT = (SELECT TOP 1 MucDoID FROM MucDo WHERE TenMucDo = N'Trung bình');
DECLARE @IdKho INT = (SELECT TOP 1 MucDoID FROM MucDo WHERE TenMucDo = N'Khó');

-- =============================================================
-- PHẦN 2: CHÈN 30 MÓN ĂN
-- =============================================================

INSERT INTO MonAn (TenMon, MoTa, HinhAnh, MucDoID, LoaiMonID, ThoiGianNau, NguoiTaoID, TrangThai)
SELECT TenMon, MoTa, HinhAnh, MucDoID, LoaiMonID, ThoiGianNau, NguoiTaoID, TrangThai
FROM (VALUES 
    (N'Phở bò', N'Món truyền thống Việt Nam', N'pho.png', @IdTB, @IdMonA, 45, 1, 1),
    (N'Cơm chiên trứng', N'Món nhanh gọn dễ làm', N'comchientrung.jpg', @IdDe, @IdMonA, 15, 2, 1),
    (N'Canh cá nấu chua', N'Món canh dân dã, vị chua thanh mát', N'canhcanauchua.jpg', @IdTB, @IdMonA, 30, 3, 1),
    (N'Bún chả Hà Nội', N'Món bún đặc trưng của miền Bắc', N'buncha.jpg', @IdKho, @IdMonA, 60, 1, 1),
    (N'Gỏi cuốn tôm thịt', N'Món ăn nhẹ, thanh mát và dễ làm', N'goicuon.png', @IdDe, @IdMonA, 20, 2, 1),
    (N'Bánh mì thịt', N'Món ăn sáng phổ biến ở Việt Nam', N'banhmithit.png', @IdDe, @IdMonA, 10, 3, 1),
    (N'Hủ tiếu Nam Vang', N'Món nước ngon nổi tiếng miền Nam', N'hutieu.png', @IdTB, @IdMonA, 40, 2, 1),
    (N'Cơm tấm sườn bì chả', N'Món cơm nổi tiếng Sài Gòn', N'comtam.png', @IdTB, @IdMonA, 35, 1, 1),
    (N'Bánh xèo', N'Món bánh vàng giòn nhân tôm thịt giá đỗ', N'banhxeo.png', @IdTB, @IdMonA, 40, 2, 1),
    (N'Bánh cuốn', N'Món ăn sáng thanh nhẹ với nhân thịt mộc nhĩ', N'banhcuon.jpg', @IdDe, @IdMonA, 25, 3, 1),
    (N'Mì Quảng', N'Món đặc sản Quảng Nam với sợi mì vàng tươi', N'miquang.png', @IdTB, @IdMonA, 40, 2, 1),
    (N'Bún bò Huế', N'Món bún đậm đà hương vị miền Trung', N'bunbohue.png', @IdKho, @IdMonA, 60, 1, 1),
    (N'Cháo gà', N'Món ăn nhẹ, dễ tiêu hóa', N'chaoga.jpg', @IdDe, @IdMonA, 25, 3, 1),
    (N'Cơm gà Hội An', N'Món cơm vàng óng với thịt gà xé và rau thơm', N'comgahoian.png', @IdTB, @IdMonA, 35, 2, 1),
    (N'Bánh canh cua', N'Món nước đặc sệt, vị ngọt thanh của cua', N'banhcanhcua.jpg', @IdTB, @IdMonA, 40, 3, 1),
    (N'Bún riêu cua', N'Món bún dân dã, vị chua cay hấp dẫn', N'bunrieu.jpg', @IdTB, @IdMonA, 35, 2, 1),
    (N'Chả giò rán', N'Món cuốn chiên giòn rụm ăn kèm rau sống', N'chagioran.png', @IdDe, @IdMonA, 25, 1, 1),
    (N'Bánh flan', N'Món tráng miệng ngọt mềm thơm caramel', N'banhflan.png', @IdDe, @IdTrangMieng, 20, 3, 1),
    (N'Chè đậu xanh', N'Món chè thanh mát, dễ nấu', N'chedauxanh.png', @IdDe, @IdTrangMieng, 25, 2, 1),
    (N'Sinh tố bơ', N'Món giải khát bổ dưỡng', N'sinhtobo.png', @IdDe, @IdDoUong, 10, 1, 1),
    (N'Nem lụi', N'Thịt heo nướng lụi sả thơm lừng', N'nem.png', @IdTB, @IdMonA, 35, 1, 1),
    (N'Cá kho tộ', N'Cá kho đậm đà, ăn cùng cơm trắng', N'cakhoto.png', @IdTB, @IdMonA, 45, 2, 1),
    (N'Thịt kho trứng', N'Món ăn quen thuộc trong mâm cơm Việt', N'thitkhotrung.png', @IdTB, @IdMonA, 60, 3, 1),
    (N'Canh chua tôm', N'Canh chua vị tôm thanh ngọt', N'canhchuatom.png', @IdDe, @IdMonA, 25, 1, 1),
    (N'Rau muống xào tỏi', N'Món rau xào đơn giản mà ngon miệng', N'raumuongxaotoi.png', @IdDe, @IdMonA, 10, 2, 1),
    (N'Chả cá Lã Vọng', N'Đặc sản Hà Nội thơm mùi thì là', N'chacalamong.png', @IdKho, @IdMonA, 50, 3, 1),
    (N'Sườn xào chua ngọt', N'Sườn non xào vị chua ngọt hài hòa', N'suonxao.png', @IdTB, @IdMonA, 40, 1, 1),
    (N'Đậu hũ nhồi thịt sốt cà', N'Đậu hũ mềm, nhân thịt đậm đà', N'dauhunhoithit.png', @IdTB, @IdMonA, 35, 2, 1),
    (N'Miến xào lòng gà', N'Miến xào tơi, không bị dính', N'mienxaolong.png', @IdDe, @IdMonA, 25, 3, 1),
    (N'Lẩu Thái Tom Yum', N'Lẩu chua cay đặc trưng của Thái Lan', N'tomyum.png', @IdKho, @IdMonA, 60, 1, 1)
) AS Source (TenMon, MoTa, HinhAnh, MucDoID, LoaiMonID, ThoiGianNau, NguoiTaoID, TrangThai)
WHERE NOT EXISTS (SELECT 1 FROM MonAn WHERE TenMon = Source.TenMon);
GO

UPDATE MonAn
SET LuotXem = FLOOR(RAND(CHECKSUM(NEWID())) * (10000 - 1000 + 1) + 1000);
GO

UPDATE MonAn SET LuotXem = 15420 WHERE TenMon = N'Phở bò';
UPDATE MonAn SET LuotXem = 8500 WHERE TenMon = N'Cơm chiên trứng';
UPDATE MonAn SET LuotXem = 6700 WHERE TenMon = N'Canh cá nấu chua';
UPDATE MonAn SET LuotXem = 12300 WHERE TenMon = N'Bún chả Hà Nội';
UPDATE MonAn SET LuotXem = 9200 WHERE TenMon = N'Gỏi cuốn tôm thịt';
UPDATE MonAn SET LuotXem = 21000 WHERE TenMon = N'Bánh mì thịt'; -- Món quốc dân cho cao hẳn
UPDATE MonAn SET LuotXem = 11500 WHERE TenMon = N'Hủ tiếu Nam Vang';
UPDATE MonAn SET LuotXem = 13400 WHERE TenMon = N'Cơm tấm sườn bì chả';
UPDATE MonAn SET LuotXem = 9800 WHERE TenMon = N'Bánh xèo';
UPDATE MonAn SET LuotXem = 7600 WHERE TenMon = N'Bánh cuốn';
UPDATE MonAn SET LuotXem = 8900 WHERE TenMon = N'Mì Quảng';
UPDATE MonAn SET LuotXem = 14200 WHERE TenMon = N'Bún bò Huế';
UPDATE MonAn SET LuotXem = 5400 WHERE TenMon = N'Cháo gà';
UPDATE MonAn SET LuotXem = 10100 WHERE TenMon = N'Cơm gà Hội An';
UPDATE MonAn SET LuotXem = 9500 WHERE TenMon = N'Bánh canh cua';
UPDATE MonAn SET LuotXem = 8700 WHERE TenMon = N'Bún riêu cua';
UPDATE MonAn SET LuotXem = 7200 WHERE TenMon = N'Chả giò rán';
UPDATE MonAn SET LuotXem = 6500 WHERE TenMon = N'Bánh flan';
UPDATE MonAn SET LuotXem = 4300 WHERE TenMon = N'Chè đậu xanh';
UPDATE MonAn SET LuotXem = 5100 WHERE TenMon = N'Sinh tố bơ';
UPDATE MonAn SET LuotXem = 6800 WHERE TenMon = N'Nem lụi';
UPDATE MonAn SET LuotXem = 7900 WHERE TenMon = N'Cá kho tộ';
UPDATE MonAn SET LuotXem = 8200 WHERE TenMon = N'Thịt kho trứng';
UPDATE MonAn SET LuotXem = 6100 WHERE TenMon = N'Canh chua tôm';
UPDATE MonAn SET LuotXem = 5300 WHERE TenMon = N'Rau muống xào tỏi';
UPDATE MonAn SET LuotXem = 9100 WHERE TenMon = N'Chả cá Lã Vọng';
UPDATE MonAn SET LuotXem = 8400 WHERE TenMon = N'Sườn xào chua ngọt';
UPDATE MonAn SET LuotXem = 7300 WHERE TenMon = N'Đậu hũ nhồi thịt sốt cà';
UPDATE MonAn SET LuotXem = 6200 WHERE TenMon = N'Miến xào lòng gà';
UPDATE MonAn SET LuotXem = 16500 WHERE TenMon = N'Lẩu Thái Tom Yum';
GO
-- =============================================================
-- PHẦN 3: CÔNG THỨC (KHỚP VỚI ID TỪ 1 ĐẾN 30 CỦA MÓN ĂN)
-- =============================================================

-- 1. Phở bò
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Phở bò'), 1, N'Rửa sạch 1.5kg xương bò, luộc sơ 10 phút để loại bỏ bọt bẩn, rửa lại.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Phở bò'), 2, N'Hầm xương với 1 củ gừng nướng, 3 củ hành tím nướng, 2 cái hoa hồi, 1 thanh quế, 1 quả thảo quả, 2 cái đinh hương trong 4-6 tiếng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Phở bò'), 3, N'Luộc riêng 300g thịt bò nạm chín tới, vớt ra ngâm nước lạnh, thái lát mỏng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Phở bò'), 4, N'Chần 500g bánh phở qua nước sôi 5 giây, xếp vào tô cùng thịt bò, 1 bó hành lá, 100g giá đỗ.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Phở bò'), 5, N'Chan nước dùng nóng, thêm 2 muỗng nước mắm, tiêu, chanh, ớt tùy khẩu vị.');

-- 2. Cơm chiên trứng
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm chiên trứng'), 1, N'Chuẩn bị 2 chén cơm nguội (để tủ lạnh qua đêm cho ráo).'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm chiên trứng'), 2, N'Đánh tan 2 quả trứng gà với chút gia vị.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm chiên trứng'), 3, N'Làm nóng chảo với 2 muỗng dầu ăn, cho trứng vào đảo nhanh thành miếng nhỏ.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm chiên trứng'), 4, N'Thêm cơm + 1 củ cà rốt băm nhỏ, chiên lửa vừa đến khi hạt cơm săn vàng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm chiên trứng'), 5, N'Rắc 1 bó hành lá cắt nhỏ, nêm thêm gia vị nếu cần, đảo đều rồi tắt bếp.');

-- 3. Canh cá nấu chua
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Canh cá nấu chua'), 1, N'Làm sạch 1 con cá lóc (~500g), ướp với gia vị 15 phút.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Canh cá nấu chua'), 2, N'Xào 2 quả cà chua + 2 lát dứa cho mềm, thêm 1 lít nước vào đun sôi.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Canh cá nấu chua'), 3, N'Cho cá vào nấu 7-10 phút đến khi chín, nêm gia vị vừa miệng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Canh cá nấu chua'), 4, N'Tắt bếp, rắc 1 bó hành lá + 1 bó rau mùi lên trên.');

-- 4. Bún chả Hà Nội
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún chả Hà Nội'), 1, N'Băm nhỏ 300g thịt heo nạc, ướp với 3 củ hành tím băm, 3 muỗng nước mắm, gia vị.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún chả Hà Nội'), 2, N'Viên chả tròn hoặc dàn mỏng, nướng trên than hoa đến khi vàng thơm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún chả Hà Nội'), 3, N'Pha nước chấm: nước mắm + đường + giấm + tỏi ớt + nước lọc (tỷ lệ 1:1:1:1:5).'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún chả Hà Nội'), 4, N'Trụng 500g bún tươi, xếp ra đĩa với chả nướng, 100g giá đỗ, rau sống, chan nước mắm.');

-- 5. Gỏi cuốn tôm thịt
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Gỏi cuốn tôm thịt'), 1, N'Luộc chín 200g tôm tươi + 150g thịt heo nạc, thái lát mỏng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Gỏi cuốn tôm thịt'), 2, N'Ngâm 10 cái bánh tráng vào nước ấm 3 giây cho mềm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Gỏi cuốn tôm thịt'), 3, N'Xếp: 100g giá đỗ, 200g bún, 1 bó hành lá, thịt, tôm → cuốn chặt từ dưới lên.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Gỏi cuốn tôm thịt'), 4, N'Pha nước chấm: 2 muỗng nước mắm + tỏi ớt + chanh + đường, ăn kèm.');

-- 6. Bánh mì thịt
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh mì thịt'), 1, N'Rán 1 quả trứng gà ốp la với 1 muỗng dầu ăn.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh mì thịt'), 2, N'Cắt đôi 1 ổ bánh mì, xếp 100g thịt heo (nướng hoặc pate), 1 củ cà rốt dưa chua.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh mì thịt'), 3, N'Cho trứng lên trên, rưới 1 muỗng nước mắm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh mì thịt'), 4, N'Gấp lại, ăn nóng với tương ớt hoặc mayonnaise.');

-- 7. Hủ tiếu Nam Vang
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Hủ tiếu Nam Vang'), 1, N'Hầm 1kg xương bò lấy nước dùng ngọt, trong.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Hủ tiếu Nam Vang'), 2, N'Luộc 150g tôm tươi, 100g thịt heo, 2 quả trứng gà.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Hủ tiếu Nam Vang'), 3, N'Trụng hủ tiếu, xếp vào tô với tôm, thịt, trứng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Hủ tiếu Nam Vang'), 4, N'Chan nước dùng nóng, rắc 100g hành phi, 1 bó hành lá, thêm tiêu, chanh.');

-- 8. Cơm tấm sườn bì chả
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm tấm sườn bì chả'), 1, N'Ướp 200g sườn heo với 2 muỗng nước mắm, gia vị, nướng chín vàng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm tấm sườn bì chả'), 2, N'Nấu 1 chén cơm tấm dẻo, chuẩn bị 50g bì heo trộn thính, 1 miếng chả trứng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm tấm sườn bì chả'), 3, N'Xếp: cơm tấm + sườn + bì + chả + 1 củ cà rốt dưa chua.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm tấm sườn bì chả'), 4, N'Chan nước mắm tỏi ớt pha ngọt lên trên.');

-- 9. Bánh xèo
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh xèo'), 1, N'Pha 200g bột gạo + 100ml nước cốt dừa + 1 muỗng bột nghệ + nước + muối, để nghỉ 30 phút.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh xèo'), 2, N'Xào 100g tôm + 100g thịt heo + 200g giá đỗ với gia vị.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh xèo'), 3, N'Đổ bột vào chảo nóng, thêm nhân, gấp đôi, chiên vàng giòn.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh xèo'), 4, N'Ăn kèm rau sống + nước mắm chua ngọt.');

-- 10. Bánh cuốn
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh cuốn'), 1, N'Pha 200g bột gạo + nước, tráng mỏng trên xửng hấp thành vỏ bánh.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh cuốn'), 2, N'Xào 100g thịt heo băm với gia vị làm nhân.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh cuốn'), 3, N'Cuốn nhân vào bánh, xếp ra đĩa, rắc 50g hành phi.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh cuốn'), 4, N'Ăn kèm 50g giá đỗ, 1 bó hành lá, chấm 2 muỗng nước mắm pha.');

-- 11. Mì Quảng
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Mì Quảng'), 1, N'Nấu nước dùng từ 200g thịt heo + 150g tôm + 1 muỗng bột nghệ.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Mì Quảng'), 2, N'Luộc 2 quả trứng gà cút.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Mì Quảng'), 3, N'Trụng mì, xếp vào tô với tôm, thịt, trứng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Mì Quảng'), 4, N'Rắc 50g hành phi, 100g giá đỗ, thêm rau sống, bánh tráng giòn.');

-- 12. Bún bò Huế
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún bò Huế'), 1, N'Hầm 1.5kg xương bò với 3 muỗng nước mắm, gia vị trong 4 tiếng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún bò Huế'), 2, N'Luộc riêng 300g thịt bò nạm, thái lát mỏng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún bò Huế'), 3, N'Trụng 500g bún tươi, xếp vào tô với thịt bò, 1 bó hành lá, 100g giá đỗ.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún bò Huế'), 4, N'Chan nước dùng sôi, thêm tiêu, ớt, chanh.');

-- 13. Cháo gà
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cháo gà'), 1, N'Luộc 300g thịt gà ta với 1 củ gừng, lấy nước làm nước dùng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cháo gà'), 2, N'Nấu 1 chén gạo với nước luộc gà đến khi nở thành cháo mềm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cháo gà'), 3, N'Xé thịt gà, thêm vào cháo, nêm gia vị vừa ăn.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cháo gà'), 4, N'Khi ăn rắc 1 bó hành lá, tiêu.');

-- 14. Cơm gà Hội An
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm gà Hội An'), 1, N'Luộc 300g thịt gà, lấy nước luộc nấu 1 chén cơm dẻo thơm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm gà Hội An'), 2, N'Xé gà nhỏ, trộn với 1 củ hành tây thái mỏng, 1 bó hành lá, 2 muỗng nước mắm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cơm gà Hội An'), 3, N'Dọn cơm nóng + gà xé + nước mắm gừng.');

-- 15. Bánh canh cua
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh canh cua'), 1, N'Pha 200g bột gạo + nước, nhào thành sợi, luộc chín làm bánh canh.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh canh cua'), 2, N'Xào 200g thịt cua với gia vị.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh canh cua'), 3, N'Nấu nước dùng từ xương, thêm thịt cua, nêm gia vị.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh canh cua'), 4, N'Xếp bánh canh + thịt cua + 1 bó hành lá, chan nước dùng nóng.');

-- 16. Bún riêu cua
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún riêu cua'), 1, N'Xào 2 quả cà chua cho mềm. Lọc 300g cua đồng xay lấy nước, đun nhỏ lửa cho riêu cua nổi lên, vớt ra bát riêng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún riêu cua'), 2, N'Đun sôi nước lọc cua, thêm cà chua, nêm 2 muỗng nước mắm, gia vị.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún riêu cua'), 3, N'Trụng 500g bún, xếp vào tô với riêu cua, cà chua, 100g giá đỗ.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bún riêu cua'), 4, N'Chan nước lèo, rắc hành lá.');

-- 17. Chả giò rán
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chả giò rán'), 1, N'Trộn 200g thịt heo băm + 1 củ cà rốt băm + gia vị.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chả giò rán'), 2, N'Cuốn nhân vào 10 cái bánh tráng, dán mép bằng nước.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chả giò rán'), 3, N'Chiên ngập 100ml dầu ăn đến khi vàng giòn.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chả giò rán'), 4, N'Ăn nóng với 1 muỗng nước mắm chua ngọt, rau sống.');

-- 18. Bánh flan
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh flan'), 1, N'Nấu caramel: đun 100g đường với ít nước đến khi vàng nâu, đổ vào khuôn.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh flan'), 2, N'Đánh tan 4 quả trứng gà, thêm 200ml nước cốt dừa.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh flan'), 3, N'Lọc hỗn hợp, đổ vào khuôn có caramel, hấp cách thủy 40 phút.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Bánh flan'), 4, N'Để nguội, cho tủ lạnh 4 tiếng, úp ra đĩa khi ăn.');

-- 19. Chè đậu xanh
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chè đậu xanh'), 1, N'Nấu 200g đậu xanh với nước đến khi mềm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chè đậu xanh'), 2, N'Thêm 100g đường, khuấy đều, nấu sôi lại.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chè đậu xanh'), 3, N'Chan 200ml nước cốt dừa lên trên.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chè đậu xanh'), 4, N'Ăn nóng hoặc lạnh tùy thích.');

-- 20. Sinh tố bơ
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Sinh tố bơ'), 1, N'Cho 200g bơ sáp + 100ml sữa đặc + 5 viên đá vào máy xay.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Sinh tố bơ'), 2, N'Xay nhuyễn 1 phút, rót ra ly.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Sinh tố bơ'), 3, N'Thưởng thức ngay khi còn lạnh.');

-- 21. Nem lụi
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Nem lụi'), 1, N'Trộn 300g thịt heo xay với 2 muỗng sả băm, 1 muỗng tỏi băm, 1 muỗng đường, 1 muỗng nước mắm và tiêu.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Nem lụi'), 2, N'Để thịt ướp trong tủ lạnh 30 phút. Lấy 10 cây sả tươi, rửa sạch, cắt khúc 15cm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Nem lụi'), 3, N'Bọc thịt đã ướp quanh đầu cây sả thành hình trụ. Đảm bảo bọc chặt tay.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Nem lụi'), 4, N'Nướng nem trên than hoa hoặc nồi chiên không dầu ở 180°C trong 15-20 phút, lật đều các mặt cho đến khi vàng thơm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Nem lụi'), 5, N'Ăn kèm bánh tráng, rau sống, bún và pha nước chấm đậu phộng.');

-- 22. Cá kho tộ
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cá kho tộ'), 1, N'Làm sạch 300g cá lóc (hoặc cá basa), cắt khúc vừa ăn. Ướp cá với 2 muỗng nước mắm, 1 muỗng đường, 1 muỗng hành tím băm, ớt và tiêu trong 30 phút.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cá kho tộ'), 2, N'Thắng 2 muỗng đường với 1 muỗng nước trong tộ đất đến khi chuyển màu cánh gián (nước màu).'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cá kho tộ'), 3, N'Cho cá đã ướp vào tộ, đảo nhẹ cho săn. Thêm 100ml nước dừa tươi (hoặc nước lọc) xâm xấp mặt cá.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cá kho tộ'), 4, N'Mở lửa lớn cho sôi, sau đó hạ lửa nhỏ liu riu, kho 30-40 phút đến khi nước sốt sệt lại.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Cá kho tộ'), 5, N'Tắt bếp, rắc hành lá cắt nhỏ và ớt thái lát. Dùng nóng với cơm trắng.');

-- 23. Thịt kho trứng
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Thịt kho trứng'), 1, N'Luộc 5 quả trứng gà (hoặc 10 trứng cút), bóc vỏ. Chiên sơ trứng cho vỏ ngoài hơi vàng (bí quyết giúp trứng dai ngon).'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Thịt kho trứng'), 2, N'Rửa sạch 400g thịt ba chỉ, thái miếng vuông 3-4cm. Ướp thịt với 3 muỗng nước mắm, 1 muỗng đường, 1 muỗng hành tím băm, tiêu trong 30 phút.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Thịt kho trứng'), 3, N'Thắng 2 muỗng đường làm nước màu. Cho thịt vào đảo săn, đến khi thịt xém cạnh.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Thịt kho trứng'), 4, N'Đổ 500ml nước dừa tươi vào, cho trứng đã chiên vào. Hầm lửa nhỏ 60 phút.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Thịt kho trứng'), 5, N'Nêm nếm lại gia vị, kho đến khi thịt mềm rục, nước cạn bớt và có màu đẹp. Món này ăn ngon nhất khi hâm lại 2-3 lần.');

-- 24. Canh chua tôm
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Canh chua tôm'), 1, N'Làm sạch 200g tôm, bóc vỏ (tùy chọn). Chuẩn bị rau: 2 quả cà chua (cắt múi cau), 1/4 quả dứa (thái lát), 100g giá đỗ, 5 quả đậu bắp (cắt xéo).'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Canh chua tôm'), 2, N'Dầm 50g me chín với 1 chén nước sôi, lọc lấy nước cốt.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Canh chua tôm'), 3, N'Phi thơm tỏi băm, cho cà chua và dứa vào xào sơ 2 phút.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Canh chua tôm'), 4, N'Thêm 1 lít nước vào, đun sôi. Cho nước cốt me và tôm vào. Nấu 3 phút cho tôm chín.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Canh chua tôm'), 5, N'Cho đậu bắp, giá đỗ vào. Nêm 2 muỗng nước mắm, 1.5 muỗng đường, 1/2 muỗng bột ngọt. Tắt bếp, rắc hành lá, rau mùi (ngò gai).');

-- 25. Rau muống xào tỏi
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Rau muống xào tỏi'), 1, N'Nhặt 1 bó rau muống, rửa sạch, ngâm nước muối loãng 15 phút, vớt ra để ráo.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Rau muống xào tỏi'), 2, N'Đập dập 1 củ tỏi. (Bí quyết: chia tỏi làm 2 phần).'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Rau muống xào tỏi'), 3, N'Đun 1 nồi nước sôi, cho 1/2 muỗng muối. Cho rau muống vào luộc nhanh 1 phút (lửa lớn), vớt ra ngâm ngay vào thau nước đá 5 phút cho giòn và xanh.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Rau muống xào tỏi'), 4, N'Phi thơm 1/2 lượng tỏi với 2 muỗng dầu ăn (lửa lớn). Cho rau muống đã vớt ráo vào đảo nhanh 1 phút.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Rau muống xào tỏi'), 5, N'Nêm 1 muỗng dầu hào, 1/2 muỗng bột ngọt. Cho 1/2 lượng tỏi còn lại vào, đảo đều, tắt bếp. (Xào lửa lớn và nhanh tay).');

-- 26. Chả cá Lã Vọng
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chả cá Lã Vọng'), 1, N'Sử dụng 400g phi lê cá lăng (hoặc cá lóc). Thái miếng vuông vừa ăn.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chả cá Lã Vọng'), 2, N'Ướp cá với 1 muỗng bột nghệ, 1 củ gừng giã nhỏ, 1 muỗng mẻ, 1/2 muỗng mắm tôm, 1 muỗng nước mắm, 1 muỗng đường. Ướp 30 phút.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chả cá Lã Vọng'), 3, N'Nướng sơ cá trên than hoa hoặc áp chảo 2 mặt cho xém vàng (không cần chín hẳn).'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chả cá Lã Vọng'), 4, N'Cắt khúc 1 bó thì là, 1 bó hành lá (lấy phần củ và lá).'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Chả cá Lã Vọng'), 5, N'Khi ăn, dọn chảo nóng, cho 2 muỗng dầu ăn, cho cá đã nướng vào. Thả hành, thì là vào đảo tái. Ăn kèm bún, lạc rang, mắm tôm pha chanh ớt.');

-- 27. Sườn xào chua ngọt
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Sườn xào chua ngọt'), 1, N'Chặt 400g sườn non thành khúc 3-4cm. Chần sơ sườn qua nước sôi 2 phút, rửa sạch.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Sườn xào chua ngọt'), 2, N'Ướp sườn với 1 muỗng hạt nêm, sau đó tẩm 2 muỗng bột bắp. Chiên sườn ngập dầu cho đến khi vàng đều 2 mặt, vớt ra để ráo dầu.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Sườn xào chua ngọt'), 3, N'Pha sốt: 2 muỗng nước mắm, 3 muỗng đường, 2 muỗng giấm, 1 muỗng tương cà, 1 muỗng tương ớt, 3 muỗng nước lọc. Khuấy tan.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Sườn xào chua ngọt'), 4, N'Phi thơm tỏi băm. Đổ hỗn hợp sốt vào chảo, đun sôi cho sốt hơi kẹo lại.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Sườn xào chua ngọt'), 5, N'Cho sườn đã chiên vào, đảo đều tay (lửa vừa) cho đến khi sốt cạn, bám dính vào sườn. Rắc thêm tiêu hoặc vừng rang.');

-- 28. Đậu hũ nhồi thịt sốt cà
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Đậu hũ nhồi thịt sốt cà'), 1, N'Cắt 4 bìa đậu hũ thành miếng vuông, chiên vàng đều các mặt. Dùng muỗng rạch giữa và moi bớt ruột đậu.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Đậu hũ nhồi thịt sốt cà'), 2, N'Trộn 150g thịt heo băm với ruột đậu hũ, 1 muỗng mộc nhĩ băm, nấm hương băm, hành tím băm, 1 muỗng nước mắm, 1/2 muỗng hạt nêm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Đậu hũ nhồi thịt sốt cà'), 3, N'Nhồi nhân thịt vào các miếng đậu hũ đã chiên.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Đậu hũ nhồi thịt sốt cà'), 4, N'Phi thơm tỏi, cho 3 quả cà chua băm nhuyễn vào xào mềm. Thêm 1 chén nước, nêm 1 muỗng hạt nêm, 1 muỗng đường, 1 muỗng nước mắm.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Đậu hũ nhồi thịt sốt cà'), 5, N'Xếp đậu hũ nhồi thịt vào chảo sốt cà. Rim lửa nhỏ 15-20 phút, trở mặt nhẹ nhàng cho đậu ngấm sốt. Rắc hành lá trước khi tắt bếp.');

-- 29. Miến xào lòng gà
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Miến xào lòng gà'), 1, N'Ngâm 100g miến dong với nước ấm cho mềm, vớt ra, trộn với 1 muỗng dầu ăn (để miến không dính).'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Miến xào lòng gà'), 2, N'Làm sạch 1 bộ lòng gà, thái mỏng, ướp với 1 muỗng nước mắm, gừng, tiêu.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Miến xào lòng gà'), 3, N'Chuẩn bị rau: 1/2 củ cà rốt thái sợi, 50g giá đỗ, 1 bó hành lá cắt khúc.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Miến xào lòng gà'), 4, N'Phi tỏi, xào lòng gà chín tới, múc ra đĩa riêng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Miến xào lòng gà'), 5, N'Dùng chảo đó, xào cà rốt. Cho miến vào đảo, nêm 2 muỗng dầu hào, 1 muỗng xì dầu. Cuối cùng, cho lòng gà, giá đỗ, hành lá vào đảo nhanh 1 phút. Tắt bếp.');

-- 30. Lẩu Thái Tom Yum
INSERT INTO CongThuc (MonAnID, BuocSo, MoTa) VALUES
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Lẩu Thái Tom Yum'), 1, N'Hầm 1kg xương (heo/gà) với 1.5 lít nước trong 60 phút để lấy nước dùng ngọt.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Lẩu Thái Tom Yum'), 2, N'Phi thơm 3 cây sả đập dập, 1 củ riềng thái lát, 5 lá chanh vò nát với 2 muỗng dầu ăn.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Lẩu Thái Tom Yum'), 3, N'Đổ nước dùng vào, thêm 2 muỗng sốt Tom Yum (gói gia vị lẩu thái), 2 muỗng nước cốt chanh, 3 muỗng nước mắm, 1 muỗng đường, ớt (tùy cay).'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Lẩu Thái Tom Yum'), 4, N'Đun sôi 10 phút. Thêm 100ml nước cốt dừa, 100g nấm rơm. Nêm nếm lại vị chua - cay - mặn - ngọt cho cân bằng.'),
((SELECT MonAnID FROM MonAn WHERE TenMon = N'Lẩu Thái Tom Yum'), 5, N'Dọn lẩu ăn kèm: 200g tôm, 200g thịt bò, 200g mực, 1 bó rau muống, nấm kim châm, bún.');

-- ======================================================================================
-- PHẦN 5 (FULL 30 ĐÁNH GIÁ): DỮ LIỆU ĐA DẠNG CHO MÓN ĂN VÀ NGUYÊN LIỆU
-- ======================================================================================

-- 1. Lấy ID Admin và các User mẫu để giả lập người bình luận
DECLARE @uAdmin BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'admin'), 1);
DECLARE @u1  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user01'), 1);
DECLARE @u2  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user02'), 1);
DECLARE @u3  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user03'), 1);
DECLARE @u4  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user04'), 1);
DECLARE @u5  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user05'), 1);
DECLARE @u6  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user06'), 1);
DECLARE @u7  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user07'), 1);
DECLARE @u8  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user08'), 1);
DECLARE @u9  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user09'), 1);
DECLARE @u10 BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user10'), 1);

-- 2. Tạo bảng tạm chứa dữ liệu thô
DECLARE @ReviewData TABLE (
    Loai INT, -- 1: Nguyên liệu, 2: Món ăn
    TenMucTieu NVARCHAR(100), 
    NguoiDG BIGINT,
    Sao INT,
    NoiDung NVARCHAR(MAX),
    AdminTraLoi NVARCHAR(MAX)
);

-- 3. NẠP 30 DÒNG DỮ LIỆU (15 Món ăn + 15 Nguyên liệu)
INSERT INTO @ReviewData (Loai, TenMucTieu, NguoiDG, Sao, NoiDung, AdminTraLoi) VALUES

-- === 15 ĐÁNH GIÁ MÓN ĂN (LOAI = 2) ===
(2, N'Phở bò',              @u1,  5, N'Nước dùng rất ngọt, trong, chuẩn vị phở Hà Nội.', N'Cảm ơn bạn đã khen ngợi!'),
(2, N'Cơm chiên trứng',     @u2,  4, N'Món ăn nhanh gọn, cơm tơi xốp không bị khô.', NULL),
(2, N'Bún chả Hà Nội',      @u3,  5, N'Chả nướng thơm lừng mùi than hoa, nước chấm vừa miệng.', N'Món tủ của quán đó ạ ^^'),
(2, N'Gỏi cuốn tôm thịt',   @u4,  3, N'Nước chấm hơi mặn một chút, cần pha loãng hơn.', N'Dạ shop sẽ ghi nhận để điều chỉnh công thức nước chấm ạ.'),
(2, N'Bánh mì thịt',        @u5,  5, N'Bánh mì giòn rụm, pate béo ngậy, ăn sáng quá hợp.', NULL),
(2, N'Cơm tấm sườn bì chả', @u6,  5, N'Sườn ướp đậm đà, miếng to che hết cả cơm. 10 điểm!', NULL),
(2, N'Bánh xèo',            @u7,  2, N'Bánh hơi nhiều dầu, ăn mau ngán quá shop ơi.', N'Xin lỗi bạn, lần sau shop sẽ chú ý để ráo dầu kỹ hơn.'),
(2, N'Mì Quảng',            @u8,  5, N'Sợi mì dai, nước lèo đậm đà, đúng gốc Quảng lun.', NULL),
(2, N'Bún bò Huế',          @u9,  5, N'Cay nồng, thơm mùi sả và mắm ruốc. Rất thích!', N'Cảm ơn bạn, người thích ăn cay sẽ mê món này lắm ạ.'),
(2, N'Cháo gà',             @u10, 4, N'Cháo nấu nhừ, thịt gà xé nhiều, giải cảm tốt.', NULL),
(2, N'Bánh canh cua',       @u1,  5, N'Nước súp sệt sệt, thịt cua tươi ngọt, không bị tanh.', NULL),
(2, N'Bún riêu cua',        @u2,  1, N'Không thấy riêu đâu cả, toàn đậu hũ. Thất vọng.', N'Dạ riêu bên em làm từ cua đồng xay nên nó tan vào nước cho ngọt, có thể lúc múc bị nát ạ. Shop xin rút kinh nghiệm.'),
(2, N'Bánh flan',           @u3,  5, N'Bánh mềm mịn, caramel không bị đắng.', NULL),
(2, N'Chè đậu xanh',        @u4,  4, N'Hơi ngọt so với khẩu vị của mình, thêm đá thì vừa.', NULL),
(2, N'Sinh tố bơ',          @u5,  5, N'Bơ sáp dẻo quánh, uống béo ngậy đã lắm.', NULL);

-- ======================================================================================
-- PHẦN 5 (FINAL): CHÈN 30 ĐÁNH GIÁ (MÓN ĂN & NGUYÊN LIỆU) - CHẠY 1 LẦN LÀ XONG
-- ======================================================================================
GO
-- 1. LẤY ID CỦA CÁC USER (Dùng ISNULL để tránh lỗi nếu user chưa tồn tại)
DECLARE @uAdmin BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'admin'), 1);
DECLARE @u1  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user01'), 1);
DECLARE @u2  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user02'), 1);
DECLARE @u3  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user03'), 1);
DECLARE @u4  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user04'), 1);
DECLARE @u5  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user05'), 1);
DECLARE @u6  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user06'), 1);
DECLARE @u7  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user07'), 1);
DECLARE @u8  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user08'), 1);
DECLARE @u9  BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user09'), 1);
DECLARE @u10 BIGINT = ISNULL((SELECT TOP 1 UserID FROM Users WHERE Username = 'user10'), 1);

-- 2. TẠO BẢNG TẠM CHỨA 30 REVIEW
DECLARE @ReviewData TABLE (
    Loai INT, -- 1: Nguyên liệu, 2: Món ăn
    TenMucTieu NVARCHAR(100), 
    NguoiDG BIGINT,
    Sao INT,
    NoiDung NVARCHAR(MAX),
    AdminTraLoi NVARCHAR(MAX)
);

-- 3. NẠP DỮ LIỆU VÀO BẢNG TẠM (Tên chuẩn xác)
INSERT INTO @ReviewData (Loai, TenMucTieu, NguoiDG, Sao, NoiDung, AdminTraLoi) VALUES

-- === 15 ĐÁNH GIÁ MÓN ĂN (LOAI = 2) ===
(2, N'Phở bò',              @u1,  5, N'Nước dùng rất ngọt, trong, chuẩn vị phở Hà Nội.', N'Cảm ơn bạn đã khen ngợi!'),
(2, N'Cơm chiên trứng',     @u2,  4, N'Món ăn nhanh gọn, cơm tơi xốp không bị khô.', NULL),
(2, N'Bún chả Hà Nội',      @u3,  5, N'Chả nướng thơm lừng mùi than hoa, nước chấm vừa miệng.', N'Món tủ của quán đó ạ ^^'),
(2, N'Gỏi cuốn tôm thịt',   @u4,  3, N'Nước chấm hơi mặn một chút, cần pha loãng hơn.', N'Dạ shop sẽ ghi nhận để điều chỉnh công thức nước chấm ạ.'),
(2, N'Bánh mì thịt',        @u5,  5, N'Bánh mì giòn rụm, pate béo ngậy, ăn sáng quá hợp.', NULL),
(2, N'Cơm tấm sườn bì chả', @u6,  5, N'Sườn ướp đậm đà, miếng to che hết cả cơm. 10 điểm!', NULL),
(2, N'Bánh xèo',            @u7,  2, N'Bánh hơi nhiều dầu, ăn mau ngán quá shop ơi.', N'Xin lỗi bạn, lần sau shop sẽ chú ý để ráo dầu kỹ hơn.'),
(2, N'Mì Quảng',            @u8,  5, N'Sợi mì dai, nước lèo đậm đà, đúng gốc Quảng lun.', NULL),
(2, N'Bún bò Huế',          @u9,  5, N'Cay nồng, thơm mùi sả và mắm ruốc. Rất thích!', N'Cảm ơn bạn, người thích ăn cay sẽ mê món này lắm ạ.'),
(2, N'Cháo gà',             @u10, 4, N'Cháo nấu nhừ, thịt gà xé nhiều, giải cảm tốt.', NULL),
(2, N'Bánh canh cua',       @u1,  5, N'Nước súp sệt sệt, thịt cua tươi ngọt, không bị tanh.', NULL),
(2, N'Bún riêu cua',        @u2,  1, N'Không thấy riêu đâu cả, toàn đậu hũ. Thất vọng.', N'Dạ riêu bên em làm từ cua đồng xay nên nó tan vào nước cho ngọt, có thể lúc múc bị nát ạ.'),
(2, N'Bánh flan',           @u3,  5, N'Bánh mềm mịn, caramel không bị đắng.', NULL),
(2, N'Chè đậu xanh',        @u4,  4, N'Hơi ngọt so với khẩu vị của mình, thêm đá thì vừa.', NULL),
(2, N'Sinh tố bơ',          @u5,  5, N'Bơ sáp dẻo quánh, uống béo ngậy đã lắm.', NULL),

-- === 15 ĐÁNH GIÁ NGUYÊN LIỆU (LOAI = 1) ===
(1, N'Xương bò',            @u6,  5, N'Xương ống to, nhiều tủy, ninh nước lèo bao ngọt.', N'Xương bò tơ mới mổ trong ngày đó ạ.'),
(1, N'Thịt bò nạm',         @u7,  5, N'Thịt tươi, có gân ăn giòn giòn sật sật.', NULL),
(1, N'Thịt heo nạc',        @u8,  4, N'Thịt sạch, đóng gói hút chân không kỹ càng.', NULL),
(1, N'Thịt gà ta',          @u9,  5, N'Gà da vàng ươm, luộc lên da giòn thịt chắc.', NULL),
(1, N'Cá lóc',              @u10, 5, N'Cá còn sống bơi khỏe, shop làm sạch ruột rất tiện.', N'Cảm ơn bạn đã ủng hộ thực phẩm tươi sống của shop.'),
(1, N'Tôm tươi',            @u1,  5, N'Tôm to đều con, hấp bia là hết sảy.', NULL),
(1, N'Mực ống',             @u2,  3, N'Mực hơi nhỏ so với hình ảnh quảng cáo.', N'Dạ do đợt này biển động nên mực size lớn hơi hiếm ạ, mong bạn thông cảm.'),
(1, N'Cá hồi phi lê',       @u3,  5, N'Vân mỡ đẹp, làm sashimi ăn ngọt lịm tim.', NULL),
(1, N'Nghêu',               @u4,  2, N'Nghêu còn nhiều cát quá, ngâm mãi không sạch.', N'Dạ bạn thử ngâm với ớt cắt lát và nước vo gạo sẽ sạch nhanh hơn ạ.'),
(1, N'Hành tây',            @u5,  5, N'Củ to, chắc nịch, không bị dập nát.', NULL),
(1, N'Hành lá',             @u6,  5, N'Hành tươi xanh, giao hàng nhanh.', NULL),
(1, N'Cà rốt',              @u7,  4, N'Cà rốt Đà Lạt củ nhỏ nhưng rất ngọt.', NULL),
(1, N'Khoai tây',           @u8,  5, N'Khoai bở tơi, nấu canh hay chiên đều ngon.', NULL),
(1, N'Bơ sáp',              @u9,  5, N'Bơ già đúng độ, ủ 1 ngày là chín đều dẻo quẹo.', N'Bơ 034 Đắk Lắk hàng tuyển đó ạ.'),
(1, N'Nấm kim châm',        @u10, 5, N'Nấm trắng tinh, ăn lẩu giòn ngọt.', NULL);

-- 4. THỰC HIỆN CHÈN VÀO BẢNG CHÍNH 

-- 4.1 Chèn cho NGUYÊN LIỆU (Loại 1)
INSERT INTO DanhGia (MonAnID, NguyenLieuID, UserID, SoSao, NoiDung, TrangThai, PhanHoiTuAdmin, NgayPhanHoi, NguoiPhanHoiID)
SELECT 
    NULL, 
    nl.NguyenLieuID, 
    rd.NguoiDG,
    rd.Sao,
    rd.NoiDung,
    1, -- TrangThai: 1 (Hiện)
    rd.AdminTraLoi,
    CASE WHEN rd.AdminTraLoi IS NOT NULL THEN GETDATE() ELSE NULL END,
    CASE WHEN rd.AdminTraLoi IS NOT NULL THEN @uAdmin ELSE NULL END
FROM @ReviewData rd
JOIN NguyenLieu nl ON nl.TenNguyenLieu LIKE N'%' + rd.TenMucTieu + N'%' 
WHERE rd.Loai = 1 
  AND NOT EXISTS (SELECT 1 FROM DanhGia dg WHERE dg.NguyenLieuID = nl.NguyenLieuID AND dg.UserID = rd.NguoiDG);

-- 4.2 Chèn cho MÓN ĂN (Loại 2)
INSERT INTO DanhGia (MonAnID, NguyenLieuID, UserID, SoSao, NoiDung, TrangThai, PhanHoiTuAdmin, NgayPhanHoi, NguoiPhanHoiID)
SELECT 
    ma.MonAnID, 
    NULL, 
    rd.NguoiDG,
    rd.Sao,
    rd.NoiDung,
    1,
    rd.AdminTraLoi,
    CASE WHEN rd.AdminTraLoi IS NOT NULL THEN GETDATE() ELSE NULL END,
    CASE WHEN rd.AdminTraLoi IS NOT NULL THEN @uAdmin ELSE NULL END
FROM @ReviewData rd
JOIN MonAn ma ON ma.TenMon LIKE N'%' + rd.TenMucTieu + N'%' 
WHERE rd.Loai = 2
  AND NOT EXISTS (SELECT 1 FROM DanhGia dg WHERE dg.MonAnID = ma.MonAnID AND dg.UserID = rd.NguoiDG);

GO

-- ======================================================================================
-- BƯỚC 0: TẠO DANH MỤC (CẤU TRÚC CHA - CON)
-- ======================================================================================

-- 1. Tạo các Danh mục CHA trước (ParentID = NULL)
INSERT INTO DanhMucNguyenLieu (TenDanhMuc, Icon, ParentID) VALUES
(N'Thực phẩm tươi sống', 'fresh-food.png', NULL), -- Danh mục cha lớn
(N'Rau củ & Trái cây',   'vegetable.png',  NULL), -- Gom rau quả làm 1 cha (hoặc tách tùy ý)
(N'Thực phẩm đóng gói',  'dry-food.png',   NULL),
(N'Bơ, Sữa & Trứng',     'milk.png',       NULL);

-- 2. Lấy ID của các Danh mục CHA vừa tạo để làm ParentID cho con
DECLARE @ID_Cha_TuoiSong BIGINT = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Thực phẩm tươi sống' AND ParentID IS NULL);
DECLARE @ID_Cha_RauCu    BIGINT = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Rau củ & Trái cây' AND ParentID IS NULL);
DECLARE @ID_Cha_DongGoi  BIGINT = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Thực phẩm đóng gói' AND ParentID IS NULL);
DECLARE @ID_Cha_BoSua    BIGINT = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Bơ, Sữa & Trứng' AND ParentID IS NULL);

-- 3. Tạo các Danh mục CON (Thịt, Hải sản nằm trong Tươi sống)
INSERT INTO DanhMucNguyenLieu (TenDanhMuc, Icon, ParentID) VALUES
-- Con của Thực phẩm tươi sống
(N'Thịt hữu cơ',    'meat.png',     @ID_Cha_TuoiSong),
(N'Hải sản',        'seafood.png',  @ID_Cha_TuoiSong),

-- Con của Rau củ & Trái cây
(N'Rau sạch',       'salad.png',    @ID_Cha_RauCu),
(N'Trái cây',       'fruit.png',    @ID_Cha_RauCu),

-- Con của Đóng gói
(N'Gia vị',         'spice.png',    @ID_Cha_DongGoi),
(N'Đồ khô',         'rice.png',     @ID_Cha_DongGoi),
(N'Đồ hộp',         'canned.png',   @ID_Cha_DongGoi);
GO

-- ======================================================================================
-- BƯỚC 1: KHAI BÁO BIẾN ĐỂ LẤY ID DANH MỤC CON (ĐỂ GẮN SẢN PHẨM)
-- ======================================================================================
DECLARE @ID_Thit      BIGINT;
DECLARE @ID_HaiSan    BIGINT;
DECLARE @ID_Rau       BIGINT;
DECLARE @ID_TraiCay   BIGINT;
DECLARE @ID_GiaVi     BIGINT;
DECLARE @ID_DoKho     BIGINT;
DECLARE @ID_DoHop     BIGINT;
DECLARE @ID_BoSua     BIGINT; -- Dùng luôn ID cha cho nhóm này nếu không chia nhỏ

-- Lấy ID các danh mục CON để insert sản phẩm vào đúng chỗ
SET @ID_Thit    = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Thịt hữu cơ');
SET @ID_HaiSan  = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Hải sản');
SET @ID_Rau     = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Rau sạch');
SET @ID_TraiCay = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Trái cây');
SET @ID_GiaVi   = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Gia vị');
SET @ID_DoKho   = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Đồ khô');
SET @ID_DoHop   = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Đồ hộp');
SET @ID_BoSua   = (SELECT TOP 1 DanhMucID FROM DanhMucNguyenLieu WHERE TenDanhMuc = N'Bơ, Sữa & Trứng'); -- Lấy ID cha

-- Kiểm tra an toàn
IF @ID_Thit IS NULL OR @ID_HaiSan IS NULL
BEGIN
    PRINT N'Lỗi: Không tìm thấy ID danh mục con. Kiểm tra lại tên danh mục.';
    RETURN;
END

-- ======================================================================================
-- BƯỚC 2: INSERT DỮ LIỆU NGUYÊN LIỆU (Đã phân loại chuẩn)
-- ======================================================================================
INSERT INTO NguyenLieu (TenNguyenLieu, DonVi, Gia, GiaCu, DanhMucID, HinhAnh, SoLuong, LuotXem, LuotMua, MoTa, NgayTao) VALUES
-- 1. THỊT HỮU CƠ (Thuộc nhóm Tươi sống)
(N'Xương bò', N'kg', 90000, 110000, @ID_Thit, 'xuongbo.png', 50, 452, 15, N'Xương bò tơ chăn thả tự nhiên, tủy vàng béo ngậy.', '2025-08-15'),
(N'Thịt bò nạm', N'gram', 120000, 145000, @ID_Thit, 'nambo.png', 200, 890, 120, N'Phần nạm pha gân giòn, thịt mềm, bò nuôi cỏ sạch.', '2025-08-10'),
(N'Thịt heo nạc', N'gram', 80000, 95000, @ID_Thit, 'thitheo.png', 500, 765, 85, N'Thịt heo sạch VietGAP, thớ thịt hồng hào.', '2025-08-12'),
(N'Thịt gà ta', N'gram', 70000, 85000, @ID_Thit, 'thitga.png', 300, 654, 96, N'Gà ta thả đồi đất đỏ, da vàng óng, thịt dai ngon.', '2025-08-18'),
(N'Sườn heo', N'gram', 90000, 105000, @ID_Thit, 'suonheo.png', 400, 543, 72, N'Sườn non heo sạch, xương nhỏ thịt dày.', '2025-08-20'),
(N'Bì heo', N'gram', 30000, 35000, @ID_Thit, 'biheo.png', 100, 231, 10, N'Bì heo làm sạch kỹ lưỡng, luộc chín thái sợi.', '2025-08-22'),
(N'Chả trứng', N'cái', 15000, 18000, @ID_Thit, 'chatrung.png', 50, 312, 25, N'Chả trứng hấp cách thủy, vàng ươm thơm ngon.', '2025-08-25'),
(N'Thịt ba chỉ heo', N'gram', 100000, 120000, @ID_Thit, 'thitheo.png', 350, 678, 60, N'Ba chỉ heo rút sườn, tỷ lệ nạc mỡ cân đối.', '2025-08-28'),
(N'Thịt ba chỉ bò Mỹ', N'gram', 150000, 180000, @ID_Thit, 'thitbobachi.png', 200, 920, 145, N'Ba chỉ bò thái lát mỏng cuộn tròn, vân mỡ đẹp.', '2025-09-01'),
(N'Lòng gà', N'bộ', 20000, 25000, @ID_Thit, 'longga.png', 150, 245, 30, N'Bộ lòng gà tươi sạch, gan bùi, mề giòn.', '2025-09-05'),
(N'Đậu hũ non', N'thanh', 10000, 12000, @ID_Thit, 'dauhunon.png', 150, 290, 60, N'Đậu hũ non sản xuất thủ công, mềm mịn.', '2025-09-01'),
(N'Đậu hũ chiên', N'bìa', 3000, 4000, @ID_Thit, 'dauhuchien.png', 200, 310, 80, N'Đậu hũ chiên vàng vỏ, trong mềm xốp.', '2025-09-02'),

-- 2. HẢI SẢN (Thuộc nhóm Tươi sống)
(N'Cá lóc', N'con', 60000, 75000, @ID_HaiSan, 'caloc.png', 100, 560, 48, N'Cá lóc đồng nuôi thả tự nhiên, thịt chắc ngọt.', '2025-08-15'),
(N'Tôm tươi', N'gram', 100000, 130000, @ID_HaiSan, 'tomtuoi.png', 250, 890, 210, N'Tôm nuôi sinh thái, vỏ mỏng, thịt săn chắc.', '2025-08-15'),
(N'Thịt cua', N'gram', 150000, 180000, @ID_HaiSan, 'thit-cua.png', 80, 456, 15, N'Thịt cua biển bóc sẵn, ngọt đậm đà.', '2025-09-10'),
(N'Cua đồng xay', N'gram', 80000, 95000, @ID_HaiSan, 'cuadongxay.jpg', 120, 345, 28, N'Cua đồng làm sạch xay nhuyễn, nhiều riêu.', '2025-09-12'),
(N'Mực ống', N'gram', 180000, 220000, @ID_HaiSan, 'muc.png', 150, 780, 95, N'Mực ống tươi cấp đông, giòn ngọt.', '2025-09-15'),
(N'Mực nang', N'gram', 160000, 190000, @ID_HaiSan, 'muc.png', 100, 430, 40, N'Mực nang size lớn, thịt dày trắng ngần.', '2025-09-18'),
(N'Cá hồi phi lê', N'gram', 250000, 290000, @ID_HaiSan, 'ca-hoi.png', 80, 980, 110, N'Cá hồi tươi, vân mỡ đều, giàu Omega-3.', '2025-09-20'),
(N'Nghêu', N'kg', 40000, 50000, @ID_HaiSan, 'ngheu.png', 300, 320, 65, N'Nghêu sạch ngâm cát kỹ, nước ngọt thanh.', '2025-09-22'),
(N'Sò điệp', N'gram', 200000, 240000, @ID_HaiSan, 'so-diep.png', 60, 560, 20, N'Cồi sò điệp trắng ngà, dai mềm.', '2025-09-25'),

-- 3. ĐỒ KHÔ (Thuộc nhóm Đóng gói)
(N'Bánh phở tươi', N'gram', 20000, 25000, @ID_DoKho, 'banh-pho-tuoi.png', 500, 320, 80, N'Bánh phở tráng thủ công, sợi trắng mềm.', '2025-09-01'),
(N'Cơm nguội', N'chén', 5000, 5000, @ID_DoKho, 'com.png', 0, 150, 5, N'Cơm nấu từ gạo dẻo thơm, để nguội tự nhiên.', '2025-09-02'),
(N'Bánh tráng', N'cái', 2000, 2500, @ID_DoKho, 'banh-trang.png', 5000, 410, 300, N'Bánh tráng phơi sương dẻo dai.', '2025-09-03'),
(N'Bánh mì', N'ổ', 5000, 6000, @ID_DoKho, 'banhmi.png', 200, 560, 150, N'Bánh mì lò gạch truyền thống, vỏ giòn ruột xốp.', '2025-09-04'),
(N'Bột gạo', N'gram', 15000, 18000, @ID_DoKho, 'botgao.png', 300, 210, 45, N'Bột gạo xay nước lọc kỹ, mịn màng.', '2025-09-05'),
(N'Bún tươi', N'gram', 20000, 22000, @ID_DoKho, 'buntuoi.png', 400, 430, 90, N'Bún tươi sợi nhỏ, không chua.', '2025-09-06'),
(N'Hủ tiếu tươi', N'gram', 25000, 28000, @ID_DoKho,'banh-pho-tuoi.png', 300, 380, 70, N'Sợi hủ tiếu dai dai, trong veo.', '2025-09-07'),
(N'Đậu xanh', N'gram', 50000, 55000, @ID_DoKho, 'dau-xanh.png', 500, 290, 60, N'Đậu xanh hạt tiêu, bở tơi.', '2025-09-08'),
(N'Bột bắp', N'gói', 10000, 12000, @ID_DoKho, 'botbap.png', 200, 150, 25, N'Bột bắp trắng mịn, tạo độ sánh.', '2025-09-09'),
(N'Miến dong', N'gói', 25000, 30000, @ID_DoKho, 'mien-dong.png', 300, 320, 55, N'Miến dong vùng cao, dai giòn.', '2025-09-10'),
(N'Nấm hương khô', N'gói', 30000, 35000, @ID_DoKho, 'nam-huong.png', 250, 410, 40, N'Nấm hương rừng phơi khô, mùi thơm gỗ.', '2025-09-11'),
(N'Mộc nhĩ', N'gói', 20000, 25000, @ID_DoKho, 'moc-nhi-kho.png', 250, 380, 45, N'Mộc nhĩ khô cánh to, giòn sần sật.', '2025-09-12'),
(N'Lạc (Đậu phộng)', N'gram', 40000, 45000, @ID_DoKho, 'dauphong.png', 600, 270, 80, N'Đậu phộng sẻ hạt nhỏ, chắc mẩy.', '2025-09-13'),

-- 4. GIA VỊ (Thuộc nhóm Đóng gói)
(N'Gừng', N'củ', 3000, 5000, @ID_GiaVi, 'gung.png', 1000, 230, 300, N'Gừng sẻ cay nồng.', '2025-08-01'),
(N'Hành tím', N'củ', 2000, 4000, @ID_GiaVi, 'hanhtim.png', 1500, 450, 400, N'Hành tím củ chắc, vỏ bóng.', '2025-08-02'),
(N'Hoa hồi', N'cái', 1000, 2000, @ID_GiaVi, 'hoahoi.png', 500, 180, 50, N'Hoa hồi phơi khô tự nhiên.', '2025-08-03'),
(N'Quế', N'thanh', 1000, 2000, @ID_GiaVi, 'que.png', 500, 190, 60, N'Quế thanh cạo vỏ, vị cay ngọt.', '2025-08-04'),
(N'Thảo quả', N'quả', 2000, 3000, @ID_GiaVi, 'thaoqua.png', 400, 150, 40, N'Thảo quả khô nguyên trái.', '2025-08-05'),
(N'Đinh hương', N'cái', 1000, 2000, @ID_GiaVi, 'dinhhuong.png', 300, 140, 30, N'Nụ đinh hương khô thơm mạnh.', '2025-08-06'),
(N'Gia vị tổng hợp', N'gói', 2000, 3000, @ID_GiaVi, 'muoi.png', 2000, 600, 500, N'Combo gia vị cơ bản tiện lợi.', '2025-08-07'),
(N'Nước mắm', N'ml', 2000, 3000, @ID_GiaVi, 'nuoc-mam.png', 1000, 700, 450, N'Nước mắm cốt nhĩ độ đạm cao.', '2025-08-08'),
(N'Dầu ăn', N'ml', 3000, 5000, @ID_GiaVi, 'dauan.png', 800, 550, 320, N'Dầu thực vật tinh luyện.', '2025-08-09'),
(N'Bột nghệ', N'muỗng', 2000, 3000, @ID_GiaVi, 'botnghe.png', 400, 210, 70, N'Tinh bột nghệ tách dầu.', '2025-08-10'),
(N'Hành phi', N'gram', 10000, 12000, @ID_GiaVi, 'hanhphi.png', 300, 280, 90, N'Hành tím phi dầu vàng ruộm.', '2025-08-11'),
(N'Tỏi', N'củ', 2000, 4000, @ID_GiaVi, 'toi.png', 1200, 420, 350, N'Tỏi tía thơm nồng.', '2025-08-12'),
(N'Ớt', N'quả', 1000, 2000, @ID_GiaVi, 'ot.png', 1500, 430, 380, N'Ớt hiểm đỏ tươi cay nồng.', '2025-08-13'),
(N'Sả', N'cây', 2000, 3000, @ID_GiaVi, 'xa.png', 800, 310, 220, N'Sả cây thân to trắng nõn.', '2025-08-14'),
(N'Riềng', N'củ', 4000, 6000, @ID_GiaVi, 'curieng.png', 400, 190, 60, N'Củ riềng già vị cay ấm.', '2025-08-15'),
(N'Lá chanh', N'lá', 500, 1000, @ID_GiaVi, 'lachanh.png', 500, 150, 40, N'Lá chanh bánh tẻ xanh mướt.', '2025-08-16'),
(N'Tiêu', N'gói', 5000, 7000, @ID_GiaVi, 'tieu.png', 600, 360, 120, N'Hạt tiêu đen xay nhuyễn.', '2025-08-17'),
(N'Dầu hào', N'chai', 18000, 22000, @ID_GiaVi, 'dauhao.png', 300, 410, 180, N'Dầu hào chiết xuất từ hàu tươi.', '2025-08-18'),
(N'Xì dầu', N'chai', 15000, 18000, @ID_GiaVi, 'xi-dau.png', 300, 400, 170, N'Nước tương lên men tự nhiên.', '2025-08-19'),
(N'Tương cà', N'chai', 12000, 15000, @ID_GiaVi, 'tuong-ca.png', 250, 350, 130, N'Tương cà chua chín đỏ.', '2025-08-20'),
(N'Tương ớt', N'chai', 12000, 15000, @ID_GiaVi, 'tuong-ot.png', 300, 390, 160, N'Tương ớt xay nhuyễn cay vừa.', '2025-08-21'),
(N'Mắm tôm', N'hũ', 20000, 25000, @ID_GiaVi, 'mam-tom.jpg', 200, 280, 90, N'Mắm tôm Bắc chuẩn vị.', '2025-08-22'),
(N'Mẻ', N'hũ', 10000, 12000, @ID_GiaVi, 'me.png', 150, 220, 50, N'Cơm mẻ nuôi thủ công vị chua thanh.', '2025-08-23'),

-- 5. RAU CỦ (Thuộc nhóm Rau & Trái cây)
(N'Hành tây', N'củ', 5000, 7000, @ID_Rau, 'hanh-tay.png', 500, 230, 150, N'Hành tây Đà Lạt ngọt thanh.', '2025-08-01'),
(N'Hành lá', N'bó', 3000, 5000, @ID_Rau, 'hanh-la.png', 6000, 410, 5005, N'Hành lá thủy canh sạch đất.', '2025-08-02'),
(N'Rau mùi', N'bó', 3000, 5000, @ID_Rau, 'ngo.png', 6000, 390, 5005, N'Rau mùi ta thơm dễ chịu.', '2025-08-03'),
(N'Giá đỗ', N'gram', 5000, 7000, @ID_Rau, 'gia-do.png', 200, 250, 80, N'Giá đỗ ủ tự nhiên giòn ngọt.', '2025-08-05'),
(N'Cà rốt', N'củ', 4000, 6000, @ID_Rau, 'ca-rot.png', 400, 340, 120, N'Cà rốt Đà Lạt giòn tan giàu vitamin.', '2025-08-08'),
(N'Cà chua', N'quả', 4000, 6000, @ID_Rau, 'ca_chua.png', 3000, 560, 2505, N'Cà chua chín cây nhiều bột.', '2025-08-10'),
(N'Khoai tây', N'kg', 25000, 30000, @ID_Rau, 'khoai-tay.png', 300, 420, 95, N'Khoai tây hồng Đà Lạt bở tơi.', '2025-09-01'),
(N'Rau muống', N'bó', 10000, 12000, @ID_Rau, 'raumuong.png', 200, 510, 150, N'Rau muống xanh mướt giòn.', '2025-09-05'),
(N'Cải thìa', N'bó', 8000, 10000, @ID_Rau, 'cai-thia.png', 150, 280, 60, N'Cải thìa bẹ dày ngọt mát.', '2025-09-08'),
(N'Bắp cải', N'cái', 15000, 20000, @ID_Rau, 'bap-cai.png', 100, 350, 70, N'Bắp cải trái tim cuốn chặt.', '2025-09-10'),
(N'Nấm kim châm', N'gói', 12000, 15000, @ID_Rau, 'nam-kim-cham.png', 500, 670, 210, N'Nấm kim châm trắng muốt.', '2025-09-12'),
(N'Nấm đùi gà', N'gói', 20000, 25000, @ID_Rau, 'nam-dui-ga.png', 200, 450, 80, N'Nấm đùi gà thịt dày giòn ngọt.', '2025-09-15'),
(N'Nấm rơm', N'gram', 60000, 70000, @ID_Rau, 'nam-rom.png', 100, 590, 45, N'Nấm rơm búp tròn trịa ngọt đậm.', '2025-09-18'),
(N'Đậu bắp', N'gram', 20000, 25000, @ID_Rau, 'daubap.png', 150, 310, 60, N'Đậu bắp non xanh mướt.', '2025-09-20'),

-- 6. BƠ TRỨNG & SỮA (Nhóm Bơ Sữa)
(N'Trứng gà', N'quả', 4000, 5000, @ID_BoSua, 'trung-ga.png', 5000, 1205, 5757, N'Trứng gà ta lòng đỏ lớn.', '2025-09-01'),
(N'Sữa đặc', N'lon', 25000, 28000, @ID_BoSua, 'sua-dac.png', 200, 450, 80, N'Sữa đặc có đường sánh quyện.', '2025-09-02'),
(N'Sữa tươi', N'lít', 30000, 35000, @ID_BoSua, 'sua-tuoi.png', 150, 390, 60, N'Sữa tươi thanh trùng Dalat Milk.', '2025-09-03'),
(N'Phô mai', N'hộp', 25000, 30000, @ID_BoSua, 'pho-mai.png', 100, 340, 45, N'Phô mai mềm mịn béo ngậy.', '2025-09-04'),

-- 7. TRÁI CÂY (Thuộc nhóm Rau & Trái cây)
(N'Dứa', N'lát', 3000, 4000, @ID_TraiCay, 'dua.png', 300, 410, 120, N'Dứa mật vàng ươm thơm lừng.', '2025-09-01'),
(N'Bơ sáp', N'kg', 70000, 90000, @ID_TraiCay, 'bo.png', 150, 890, 60, N'Bơ sáp 034 cơm vàng dẻo quánh.', '2025-09-05'),
(N'Chanh', N'quả', 2000, 3000, @ID_TraiCay, 'chanh.png', 500, 280, 150, N'Chanh giấy vỏ mỏng mọng nước.', '2025-09-08'),
(N'Xoài', N'kg', 30000, 40000, @ID_TraiCay, 'xoai.png', 200, 460, 75, N'Xoài cát trái căng mọng ngọt lịm.', '2025-09-10'),

-- 8. KHÁC (Đồ hộp)
(N'Nước cốt dừa', N'ml', 5000, 7000, @ID_DoHop, 'nuoccotdua.png', 200, 350, 90, N'Nước cốt dừa tươi ép béo ngậy.', '2025-09-01');
GO
-- ======================================================================================
-- BƯỚC 3: CẬP NHẬT LƯỢT MUA CHÍNH XÁC TỪ ĐƠN HÀNG (NẾU CÓ)
-- ======================================================================================
UPDATE nl
SET nl.LuotMua = ISNULL(T.TongMua, 0) + nl.LuotMua 
FROM NguyenLieu nl
LEFT JOIN (
    SELECT NguyenLieuID, SUM(SoLuong) AS TongMua
    FROM DonHang_ChiTiet
    GROUP BY NguyenLieuID
) T ON nl.NguyenLieuID = T.NguyenLieuID
WHERE T.TongMua IS NOT NULL;
GO

-- ======================================================================================
-- ĐỒNG BỘ HÓA MÓN ĂN - NGUYÊN LIỆU 
-- ======================================================================================
DECLARE @DishID BIGINT;
-----------------------------------------------------------
-- 1. Phở bò
-- (Xương bò, Gừng, Hành tím, Hoa hồi, Quế, Thảo quả, Đinh hương, Thịt bò nạm, Bánh phở tươi, Hành lá, Giá đỗ, Nước mắm)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Phở bò';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Xương bò', 1.5), (N'Gừng', 1), (N'Hành tím', 3), (N'Hoa hồi', 2), 
        (N'Quế', 1), (N'Thảo quả', 1), (N'Đinh hương', 2), (N'Thịt bò nạm', 0.3), 
        (N'Bánh phở tươi', 0.5), (N'Hành lá', 1), (N'Giá đỗ', 0.1), (N'Nước mắm', 0.02)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 2. Cơm chiên trứng
-- (Cơm nguội, Trứng gà, Dầu ăn, Cà rốt, Hành lá)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Cơm chiên trứng';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Cơm nguội', 2), (N'Trứng gà', 2), (N'Dầu ăn', 0.02), (N'Cà rốt', 1), (N'Hành lá', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 3. Canh cá nấu chua
-- (Cá lóc, Cà chua, Dứa, Hành lá, Rau mùi)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Canh cá nấu chua';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Cá lóc', 1), (N'Cà chua', 2), (N'Dứa', 2), (N'Hành lá', 1), (N'Rau mùi (ngò)', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 4. Bún chả Hà Nội
-- (Thịt heo nạc, Hành tím, Nước mắm, Bún tươi, Giá đỗ)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Bún chả Hà Nội';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Thịt heo nạc', 0.3), (N'Hành tím', 3), (N'Nước mắm', 0.05), 
        (N'Bún tươi', 0.5), (N'Giá đỗ', 0.1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 5. Gỏi cuốn tôm thịt
-- (Tôm tươi, Thịt heo nạc, Bánh tráng, Giá đỗ, Bún tươi, Hành lá)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Gỏi cuốn tôm thịt';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Tôm tươi', 0.2), (N'Thịt heo nạc', 0.15), (N'Bánh tráng', 10), 
        (N'Giá đỗ', 0.1), (N'Bún tươi', 0.2), (N'Hành lá', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 6. Bánh mì thịt (Sửa lại tên món cho khớp với insert ở trên là Bánh mì thịt)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Bánh mì thịt';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Trứng gà', 1), (N'Dầu ăn', 0.01), (N'Bánh mì', 1), 
        (N'Thịt heo nạc', 0.1), (N'Cà rốt', 0.1), (N'Nước mắm', 0.01)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 7. Hủ tiếu Nam Vang
-- (Xương bò, Tôm tươi, Thịt heo nạc, Trứng gà, Hủ tiếu tươi, Hành phi, Hành lá)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Hủ tiếu Nam Vang';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Xương bò', 1), (N'Tôm tươi', 0.15), (N'Thịt heo nạc', 0.1), 
        (N'Trứng gà', 2), (N'Hủ tiếu tươi', 0.5), (N'Hành phi', 0.1), (N'Hành lá', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 8. Cơm tấm sườn bì chả
-- (Sườn heo, Nước mắm, Cơm nguội, Bì heo, Chả trứng, Cà rốt)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Cơm tấm sườn bì chả';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Sườn heo', 0.2), (N'Nước mắm', 0.02), (N'Cơm nguội', 1), 
        (N'Bì heo', 0.05), (N'Chả trứng', 1), (N'Cà rốt', 0.1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 9. Bánh xèo
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Bánh xèo';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Bột gạo', 0.2), (N'Nước cốt dừa', 0.1), (N'Bột nghệ', 1), 
        (N'Tôm tươi', 0.1), (N'Thịt heo nạc', 0.1), (N'Giá đỗ', 0.2)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 10. Bánh cuốn
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Bánh cuốn';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Bột gạo', 0.2), (N'Thịt heo nạc', 0.1), (N'Hành phi', 0.05), 
        (N'Giá đỗ', 0.05), (N'Hành lá', 1), (N'Nước mắm', 0.02)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 11. Mì Quảng
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Mì Quảng';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Thịt heo nạc', 0.2), (N'Tôm tươi', 0.15), (N'Bột nghệ', 1), 
        (N'Trứng gà', 2), (N'Hành phi', 0.05), (N'Giá đỗ', 0.1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 12. Bún bò Huế
-- (Xương bò, Nước mắm, Thịt bò nạm, Bún tươi, Hành lá, Giá đỗ)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Bún bò Huế';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Xương bò', 1.5), (N'Nước mắm', 0.03), (N'Thịt bò nạm', 0.3), 
        (N'Bún tươi', 0.5), (N'Hành lá', 1), (N'Giá đỗ', 0.1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 13. Cháo gà
-- (Thịt gà ta, Gừng, Cơm nguội, Hành lá, Tiêu)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Cháo gà';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Thịt gà ta', 0.3), (N'Gừng', 1), (N'Cơm nguội', 1), 
        (N'Hành lá', 1), (N'Tiêu', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 14. Cơm gà Hội An
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Cơm gà Hội An';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Thịt gà ta', 0.3), (N'Hành tây', 1), (N'Hành lá', 1), (N'Nước mắm', 0.02)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 15. Bánh canh cua
-- (Bột gạo, Thịt cua, Xương bò, Hành lá)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Bánh canh cua';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Bột gạo', 0.2), (N'Thịt cua', 0.2), (N'Xương bò', 0.5), (N'Hành lá', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 16. Bún riêu cua
-- (Cà chua, Cua đồng xay, Nước mắm, Bún tươi, Giá đỗ, Hành lá)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Bún riêu cua';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Cà chua', 2), (N'Cua đồng xay', 0.3), (N'Nước mắm', 0.02), 
        (N'Bún tươi', 0.5), (N'Giá đỗ', 0.1), (N'Hành lá', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 17. Chả giò rán
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Chả giò rán';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Thịt heo nạc', 0.2), (N'Cà rốt', 1), (N'Bánh tráng', 10), (N'Dầu ăn', 0.1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 18. Bánh flan
-- (Trứng gà, Nước cốt dừa, Sữa đặc)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Bánh flan';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Trứng gà', 4), (N'Nước cốt dừa', 0.2), (N'Sữa đặc', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 19. Chè đậu xanh
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Chè đậu xanh';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Đậu xanh', 0.2), (N'Nước cốt dừa', 0.2)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 20. Sinh tố bơ
-- (Bơ sáp, Sữa đặc)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Sinh tố bơ';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Bơ sáp', 0.2), (N'Sữa đặc', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 21. Nem lụi
-- (Thịt heo nạc, Sả cây, Tỏi, Nước mắm) -- Sửa Sả -> Sả cây
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Nem lụi';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Thịt heo nạc', 0.3), (N'Sả cây', 15), (N'Tỏi', 1), (N'Nước mắm', 0.01)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 22. Cá kho tộ
-- (Cá lóc, Nước mắm, Hành tím, Tiêu)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Cá kho tộ';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Cá lóc', 0.3), (N'Nước mắm', 0.02), (N'Hành tím', 1), (N'Tiêu', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 23. Thịt kho trứng
-- (Trứng gà, Thịt ba chỉ heo, Nước mắm, Hành tím)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Thịt kho trứng';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Trứng gà', 5), (N'Thịt ba chỉ heo', 0.4), (N'Nước mắm', 0.03), (N'Hành tím', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 24. Canh chua tôm
-- (Tôm tươi, Cà chua, Dứa, Giá đỗ, Đậu bắp, Nước mắm, Hành lá)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Canh chua tôm';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Tôm tươi', 0.2), (N'Cà chua', 2), (N'Dứa', 0.25), (N'Giá đỗ', 0.1), 
        (N'Đậu bắp', 0.1), (N'Nước mắm', 0.02), (N'Hành lá', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 25. Rau muống xào tỏi
-- (Rau muống, Tỏi, Dầu ăn, Dầu hào)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Rau muống xào tỏi';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Rau muống', 1), (N'Tỏi', 1), (N'Dầu ăn', 0.02), (N'Dầu hào', 0.01)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 26. Chả cá Lã Vọng
-- (Cá hồi phi lê, Bột nghệ, Gừng, Mẻ, Mắm tôm, Nước mắm, Hành lá) -- Sửa Mẻ -> Mẻ (cơm mẻ)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Chả cá Lã Vọng';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Cá hồi phi lê', 0.4), (N'Bột nghệ', 1), (N'Gừng', 1), (N'Mẻ (cơm mẻ)', 1), 
        (N'Mắm tôm', 1), (N'Nước mắm', 0.01), (N'Hành lá', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 27. Sườn xào chua ngọt
-- (Sườn heo, Bột bắp, Nước mắm, Tương cà, Tương ớt, Tỏi)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Sườn xào chua ngọt';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Sườn heo', 0.4), (N'Bột bắp', 1), (N'Nước mắm', 0.02), 
        (N'Tương cà', 1), (N'Tương ớt', 1), (N'Tỏi', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 28. Đậu hũ nhồi thịt sốt cà
-- (Đậu hũ chiên, Thịt heo nạc, Mộc nhĩ, Hành tím, Nước mắm, Cà chua, Hành lá) -- Mộc nhĩ -> Mộc nhĩ (Nấm mèo)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Đậu hũ nhồi thịt sốt cà';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Đậu hũ chiên', 4), (N'Thịt heo nạc', 0.15), (N'Mộc nhĩ (Nấm mèo)', 1), 
        (N'Hành tím', 1), (N'Nước mắm', 0.01), (N'Cà chua', 3), (N'Hành lá', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 29. Miến xào lòng gà
-- (Miến dong, Lòng gà, Nước mắm, Gừng, Cà rốt, Giá đỗ, Hành lá, Dầu hào, Xì dầu)
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Miến xào lòng gà';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Miến dong', 1), (N'Lòng gà', 1), (N'Nước mắm', 0.01), (N'Gừng', 1), 
        (N'Cà rốt', 0.5), (N'Giá đỗ', 0.05), (N'Hành lá', 1), (N'Dầu hào', 1), (N'Xì dầu (Nước tương)', 1)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END

-----------------------------------------------------------
-- 30. Lẩu Thái Tom Yum
-- (Sườn heo, Sả cây, Riềng, Lá chanh, Chanh, Nước mắm, Ớt, Nước cốt dừa, Nấm rơm, Tôm tươi, Thịt bò nạm, Mực ống, Rau muống, Nấm kim châm, Bún tươi)
-- Sửa Sả -> Sả cây
-----------------------------------------------------------
SELECT @DishID = MonAnID FROM MonAn WHERE TenMon = N'Lẩu Thái Tom Yum';
IF @DishID IS NOT NULL
BEGIN
    DELETE FROM MonAn_NguyenLieu WHERE MonAnID = @DishID;
    INSERT INTO MonAn_NguyenLieu (MonAnID, NguyenLieuID, SoLuong)
    SELECT @DishID, nl.NguyenLieuID, t.SoLuong
    FROM NguyenLieu nl
    INNER JOIN (VALUES 
        (N'Sườn heo', 1), (N'Sả cây', 3), (N'Riềng', 1), (N'Lá chanh', 5), (N'Chanh', 2), 
        (N'Nước mắm', 0.03), (N'Ớt', 1), (N'Nước cốt dừa', 0.1), (N'Nấm rơm', 0.1), 
        (N'Tôm tươi', 0.2), (N'Thịt bò nạm', 0.2), (N'Mực ống', 0.2), (N'Rau muống', 1), 
        (N'Nấm kim châm', 1), (N'Bún tươi', 0.2)
    ) AS t(Ten, SoLuong) ON nl.TenNguyenLieu = t.Ten;
END
GO

-- =============================================
-- THÊM 30 TÀI KHOẢN USER 
-- =============================================
INSERT INTO UserBankAccounts (UserID, HoTenThat, CCCD, BankName, AccountNumber, AccountName, Branch, IsDefault)
VALUES 
-- 1. User01
((SELECT UserID FROM Users WHERE Username='user01'), N'Nguyễn Văn An', '001090000001', N'Vietcombank', '0011004567890', N'NGUYEN VAN AN', N'Sở Giao Dịch - Hà Nội', 1),
-- 2. User02
((SELECT UserID FROM Users WHERE Username='user02'), N'Trần Thị Bích', '079192000002', N'Techcombank', '19032224445555', N'TRAN THI BICH', N'CN Tân Bình - TP.HCM', 1),
-- 3. User03
((SELECT UserID FROM Users WHERE Username='user03'), N'Lê Văn Cường', '034093000003', N'MB Bank', '0988776655', N'LE VAN CUONG', N'CN Hải Châu - Đà Nẵng', 1),
-- 4. User04
((SELECT UserID FROM Users WHERE Username='user04'), N'Phạm Thị Dung', '092194000004', N'ACB', '123456789', N'PHAM THI DUNG', N'CN Ninh Kiều - Cần Thơ', 1),
-- 5. User05
((SELECT UserID FROM Users WHERE Username='user05'), N'Hoàng Văn Em', '031095000005', N'BIDV', '12210000567891', N'HOANG VAN EM', N'CN Lê Chân - Hải Phòng', 1),
-- 6. User06
((SELECT UserID FROM Users WHERE Username='user06'), N'Vũ Thị Phương', '001196000006', N'VietinBank', '101020203030', N'VU THI PHUONG', N'CN Nha Trang', 1),
-- 7. User07
((SELECT UserID FROM Users WHERE Username='user07'), N'Đặng Văn Giang', '044097000007', N'TPBank', '01234567890', N'DANG VAN GIANG', N'CN Phú Hội - Huế', 1),
-- 8. User08
((SELECT UserID FROM Users WHERE Username='user08'), N'Bùi Thị Hằng', '001198000008', N'VPBank', '1555666777', N'BUI THI HANG', N'CN Đống Đa - Hà Nội', 1),
-- 9. User09
((SELECT UserID FROM Users WHERE Username='user09'), N'Đỗ Văn Hùng', '079099000009', N'Sacombank', '060012345678', N'DO VAN HUNG', N'CN Quận 7 - TP.HCM', 1),
-- 10. User10
((SELECT UserID FROM Users WHERE Username='user10'), N'Ngô Thị Khánh', '077180000010', N'VIB', '601002003004', N'NGO THI KHANH', N'CN Thuận An - Bình Dương', 1),
-- 11. User11
((SELECT UserID FROM Users WHERE Username='user11'), N'Lý Văn Long', '038081000011', N'Agribank', '5900205123456', N'LY VAN LONG', N'CN Biên Hòa - Đồng Nai', 1),
-- 12. User12
((SELECT UserID FROM Users WHERE Username='user12'), N'Dương Thị Mai', '022182000012', N'MSB', '0300101010199', N'DUONG THI MAI', N'CN Hạ Long - Quảng Ninh', 1),
-- 13. User13
((SELECT UserID FROM Users WHERE Username='user13'), N'Cao Văn Nam', '027083000013', N'OCB', '008810002000', N'CAO VAN NAM', N'CN Kinh Bắc - Bắc Ninh', 1),
-- 14. User14
((SELECT UserID FROM Users WHERE Username='user14'), N'Hồ Thị Nga', '038184000014', N'SeABank', '000012349876', N'HO THI NGA', N'CN Lam Sơn - Thanh Hóa', 1),
-- 15. User15
((SELECT UserID FROM Users WHERE Username='user15'), N'Phan Văn Phúc', '040085000015', N'HDBank', '068686868686', N'PHAN VAN PHUC', N'CN Vinh - Nghệ An', 1),
-- 16. User16
((SELECT UserID FROM Users WHERE Username='user16'), N'Đinh Thị Quyên', '001186000016', N'Shinhan Bank', '700012345678', N'DINH THI QUYEN', N'CN Hoàn Kiếm', 1),
-- 17. User17
((SELECT UserID FROM Users WHERE Username='user17'), N'Lâm Văn Sơn', '001087000017', N'Vietcombank', '0451000222333', N'LAM VAN SON', N'CN Thành Công - Hà Nội', 1),
-- 18. User18
((SELECT UserID FROM Users WHERE Username='user18'), N'Mai Thị Thanh', '079188000018', N'Techcombank', '190399999999', N'MAI THI THANH', N'CN Sài Gòn', 1),
-- 19. User19
((SELECT UserID FROM Users WHERE Username='user19'), N'Trịnh Văn Thắng', '075089000019', N'Nam A Bank', '505060607070', N'TRINH VAN THANG', N'CN Hàm Nghi', 1),
-- 20. User20
((SELECT UserID FROM Users WHERE Username='user20'), N'Đoàn Thị Trang', '001190000020', N'Woori Bank', '100200300400', N'DOAN THI TRANG', N'CN Keangnam', 1),
-- 21. User21
((SELECT UserID FROM Users WHERE Username='user21'), N'Vương Văn Tùng', '079091000021', N'Standard Chartered', '888800001111', N'VUONG VAN TUNG', N'CN Lê Duẩn', 1),
-- 22. User22
((SELECT UserID FROM Users WHERE Username='user22'), N'Tạ Thị Uyên', '079192000022', N'UOB', '777111222', N'TA THI UYEN', N'CN Sunwah', 1),
-- 23. User23
((SELECT UserID FROM Users WHERE Username='user23'), N'Lương Văn Vinh', '001093000023', N'VietBank', '222333444555', N'LUONG VAN VINH', N'CN Chợ Lớn', 1),
-- 24. User24
((SELECT UserID FROM Users WHERE Username='user24'), N'Huỳnh Thị Xuân', '031194000024', N'PVcomBank', '101010999999', N'HUYNH THI XUAN', N'CN Ngô Quyền', 1),
-- 25. User25
((SELECT UserID FROM Users WHERE Username='user25'), N'Nguyễn Văn Yên', '040095000025', N'Bac A Bank', '555566667777', N'NGUYEN VAN YEN', N'CN Cửa Nam', 1),
-- 26. User26
((SELECT UserID FROM Users WHERE Username='user26'), N'Trần Thị Ánh', '079196000026', N'VietCapital Bank', '800090001234', N'TRAN THI ANH', N'CN Bản Việt', 1),
-- 27. User27
((SELECT UserID FROM Users WHERE Username='user27'), N'Lê Văn Bình', '001097000027', N'Indovina Bank', '300040005000', N'LE VAN BINH', N'CN Đống Đa', 1),
-- 28. User28
((SELECT UserID FROM Users WHERE Username='user28'), N'Phạm Thị Châu', '001198000028', N'Public Bank', '202030304040', N'PHAM THI CHAU', N'CN Cầu Giấy', 1),
-- 29. User29
((SELECT UserID FROM Users WHERE Username='user29'), N'Hoàng Văn Đạt', '074099000029', N'Hong Leong Bank', '666677778888', N'HOANG VAN DAT', N'CN Bình Dương', 1),
-- 30. User30
((SELECT UserID FROM Users WHERE Username='user30'), N'Vũ Thị Giang', '091100000030', N'KienlongBank', '999900001234', N'VU THI GIANG', N'CN Rạch Giá', 1);
GO


-- =============================================
-- 3. THÊM TÀI KHOẢN CHO 5 POSTER
-- =============================================
INSERT INTO UserBankAccounts (UserID, HoTenThat, CCCD, BankName, AccountNumber, AccountName, Branch, IsDefault)
VALUES 
-- Poster 1
((SELECT UserID FROM Users WHERE Username='poster01'), N'Phạm Quang Huy', '001201000001', N'Techcombank', '1903111222333', N'PHAM QUANG HUY', N'CN Hoàn Kiếm', 1),
-- Poster 2
((SELECT UserID FROM Users WHERE Username='poster02'), N'Nguyễn Thị Thu Thảo', '079302000002', N'TPBank', '000099998888', N'NGUYEN THI THU THAO', N'CN Tân Bình', 1),
-- Poster 3
((SELECT UserID FROM Users WHERE Username='poster03'), N'Trần Đức Minh', '048003000003', N'VIB', '601099887766', N'TRAN DUC MINH', N'CN Đà Nẵng', 1),
-- Poster 4
((SELECT UserID FROM Users WHERE Username='poster04'), N'Lê Thị Tuyết', '092104000004', N'VPBank', '1666777888', N'LE THI TUYET', N'CN Cần Thơ', 1),
-- Poster 5
((SELECT UserID FROM Users WHERE Username='poster05'), N'Hoàng Văn Long', '037005000005', N'MSB', '030088889999', N'HOANG VAN LONG', N'CN Khánh Hòa', 1);
GO

-- =============================================
-- THÊM TÀI KHOẢN CHO ADMIN (LÊ KHÁNH LINH)
-- =============================================
INSERT INTO UserBankAccounts (UserID, HoTenThat, CCCD, BankName, AccountNumber, AccountName, Branch, IsDefault)
VALUES 
-- TK Chính
((SELECT UserID FROM Users WHERE Username='admin'), N'Lê Khánh Linh', '001202000099', N'Vietcombank', '999988886868', N'LE KHANH LINH', N'Hội Sở Chính - Hà Nội', 1),
-- TK Phụ
((SELECT UserID FROM Users WHERE Username='admin'), N'Lê Khánh Linh', '001202000099', N'MB Bank', '88886666', N'LE KHANH LINH', N'CN Ba Đình', 0);
GO


--24.tìm kiếm Món Ăn và Nguyên Liệu
CREATE PROCEDURE [dbo].[TimKiemMonAnNguyenLieu]
    @TuKhoa NVARCHAR(100)
AS
BEGIN
    -- Thêm ký tự '%' để tìm kiếm LIKE (ví dụ: "canh" -> "%canh%")
    SET @TuKhoa = '%' + @TuKhoa + '%';

    SELECT
        ma.MonAnID
    FROM
        MonAn AS ma
    WHERE
  ma.TenMon LIKE @TuKhoa 
    UNION 
    SELECT
        manl.MonAnID
    FROM
        MonAn_NguyenLieu AS manl
    JOIN
        NguyenLieu AS nl ON manl.NguyenLieuID = nl.NguyenLieuID
    WHERE
        nl.TenNguyenLieu LIKE @TuKhoa;

END
GO
--25.THỐNG KÊ 
CREATE OR ALTER PROCEDURE [dbo].[ThongKe_DoanhThuLoiNhuan]
    @ReportType NVARCHAR(10),
    @NgayBatDau DATE = NULL,
    @NgayKetThuc DATE = NULL,
    @Nam INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    -- Tỷ lệ lợi nhuận tạm tính (VÍ DỤ: 30%)
    -- BẠN CÓ THỂ THAY ĐỔI CON SỐ NÀY
    DECLARE @TyLeLoiNhuan DECIMAL(5,2) = 0.30; 

    DECLARE @ResultTable TABLE (
        KyThongKe NVARCHAR(100) NOT NULL,
        TongDoanhThu DECIMAL(18,2) NOT NULL,
        TongLoiNhuan DECIMAL(18,2) NOT NULL
    );

    IF @ReportType = 'Ngay'
    BEGIN
        ;WITH ThongKeDoanhThuNgay AS (
            SELECT
                CAST(DH.NgayDatHang AS DATE) AS Ngay,
                SUM(DH.TongTien) AS DoanhThu 
            FROM dbo.DonHang DH
            WHERE CAST(DH.NgayDatHang AS DATE) BETWEEN @NgayBatDau AND @NgayKetThuc
              AND DH.TrangThai = N'Hoàn thành'
            GROUP BY CAST(DH.NgayDatHang AS DATE)
        ),
        DateSeries AS (
            SELECT @NgayBatDau AS Ngay
            UNION ALL
            SELECT DATEADD(day, 1, Ngay) FROM DateSeries WHERE Ngay < @NgayKetThuc
        )
        INSERT INTO @ResultTable (KyThongKe, TongDoanhThu, TongLoiNhuan)
        SELECT
            FORMAT(DS.Ngay, 'yyyy-MM-dd') AS KyThongKe,
            ISNULL(T.DoanhThu, 0) AS TongDoanhThu,
            -- Lợi nhuận = Doanh Thu * Tỷ lệ (ví dụ 30%)
            ISNULL(T.DoanhThu, 0) * @TyLeLoiNhuan AS TongLoiNhuan 
        FROM DateSeries DS
        LEFT JOIN ThongKeDoanhThuNgay T ON DS.Ngay = T.Ngay
        OPTION (MAXRECURSION 32767);
    END

    ELSE IF @ReportType = 'Thang'
    BEGIN
        IF @Nam IS NULL SET @Nam = YEAR(GETDATE());
        ;WITH ThongKeDoanhThuThang AS (
            SELECT
                MONTH(DH.NgayDatHang) AS Thang,
                SUM(DH.TongTien) AS DoanhThu 
            FROM dbo.DonHang DH
            WHERE YEAR(DH.NgayDatHang) = @Nam
              AND DH.TrangThai = N'Hoàn thành'
            GROUP BY MONTH(DH.NgayDatHang)
        ),
        ThangSeries AS (
            SELECT 1 AS Thang
            UNION ALL
            SELECT Thang + 1 FROM ThangSeries WHERE Thang < 12
        )
        INSERT INTO @ResultTable (KyThongKe, TongDoanhThu, TongLoiNhuan)
        SELECT
            N'Tháng ' + CAST(TS.Thang AS NVARCHAR(2)) + N'/' + CAST(@Nam AS NVARCHAR(4)) AS KyThongKe,
            ISNULL(T.DoanhThu, 0) AS TongDoanhThu,
            ISNULL(T.DoanhThu, 0) * @TyLeLoiNhuan AS TongLoiNhuan
        FROM ThangSeries TS
        LEFT JOIN ThongKeDoanhThuThang T ON TS.Thang = T.Thang
        OPTION (MAXRECURSION 12);
    END

 ELSE IF @ReportType = 'Nam'
    BEGIN
        -- Cố định năm bắt đầu là 2021
        DECLARE @MinYear INT = 2021; 
        DECLARE @MaxYear INT = YEAR(GETDATE()); -- Lấy năm hiện tại

        -- Bảng tạm chứa doanh thu THỰC TẾ theo năm
        ;WITH ThongKeDoanhThuNam AS (
            SELECT
                YEAR(DH.NgayDatHang) AS Nam,
                SUM(DH.TongTien) AS DoanhThu
            FROM dbo.DonHang DH
            WHERE DH.TrangThai = N'Hoàn thành'
              AND YEAR(DH.NgayDatHang) >= @MinYear -- Chỉ lấy từ 2021 trở đi
            GROUP BY YEAR(DH.NgayDatHang)
        )
        -- Bảng tạm chứa CHUỖI NĂM từ 2021 -> nay
        ,YearSeries AS (
            SELECT @MinYear AS Nam -- Bắt đầu từ 2021
            UNION ALL
            SELECT Nam + 1 FROM YearSeries WHERE Nam < @MaxYear -- Chạy đến năm hiện tại
        )
        -- Chèn kết quả
        INSERT INTO @ResultTable (KyThongKe, TongDoanhThu, TongLoiNhuan)
        SELECT
            N'Năm ' + CAST(YS.Nam AS NVARCHAR(4)) AS KyThongKe,
            ISNULL(T.DoanhThu, 0) AS TongDoanhThu,
            ISNULL(T.DoanhThu, 0) * @TyLeLoiNhuan AS TongLoiNhuan
        FROM YearSeries YS
        LEFT JOIN ThongKeDoanhThuNam T ON YS.Nam = T.Nam
        ORDER BY YS.Nam ASC
        -- Tăng giới hạn đệ quy nếu khoảng cách năm quá lớn
        OPTION (MAXRECURSION 100); 
    END
    -- . Trả về kết quả
    SELECT 
        KyThongKe, 
        TongDoanhThu, 
        TongLoiNhuan 
    FROM @ResultTable;

END
GO

-- ======================================================================================
-- BƯỚC 1: TẠO DỮ LIỆU MẪU CHO FLASH SALE (ĐỂ CÓ ID GẮN VÀO ĐƠN)
-- ======================================================================================
DECLARE @KM_ID BIGINT;

-- Tạo chương trình Sale tháng 10 nếu chưa có
IF NOT EXISTS (SELECT 1 FROM KhuyenMai WHERE TenChuongTrinh = N'Siêu Sale 10/10')
BEGIN
    INSERT INTO KhuyenMai (NguyenLieuID, TenChuongTrinh, TiLeGiamGia, GiaSauGiam, NgayBatDau, NgayKetThuc, SoLuongGioiHan, SoLuongDaBan)
    VALUES (2, N'Siêu Sale 10/10', 20, 96000, '2025-10-10 00:00:00', '2025-10-12 23:59:59', 100, 0);
    SET @KM_ID = SCOPE_IDENTITY();
END
ELSE
BEGIN
    SELECT TOP 1 @KM_ID = KhuyenMaiID FROM KhuyenMai WHERE TenChuongTrinh = N'Siêu Sale 10/10';
END

-- ======================================================================================
-- BƯỚC 2: TẠO ĐƠN HÀNG LẺ (USERS 01 - 05) - TÊN CHUẨN
-- ======================================================================================

DECLARE @UserID_User01 BIGINT = (SELECT UserID FROM Users WHERE Username='user01'); -- Nguyễn Văn An
DECLARE @UserID_User02 BIGINT = (SELECT UserID FROM Users WHERE Username='user02'); -- Trần Thị Bích
DECLARE @UserID_User03 BIGINT = (SELECT UserID FROM Users WHERE Username='user03'); -- Lê Văn Cường
DECLARE @UserID_User04 BIGINT = (SELECT UserID FROM Users WHERE Username='user04'); -- Phạm Thị Dung
DECLARE @UserID_User05 BIGINT = (SELECT UserID FROM Users WHERE Username='user05'); -- Hoàng Văn Em
DECLARE @TempOrderID BIGINT;

-- Nguyên liệu ID (Giữ nguyên mapping)
DECLARE @NL_ThitBo BIGINT=2;  -- Thịt bò nạm
DECLARE @NL_TrungGa BIGINT=17; -- Trứng gà
DECLARE @NL_RauMui BIGINT=14; -- Rau mùi
DECLARE @NL_HanhLa BIGINT=13; -- Hành lá
DECLARE @NL_CaChua BIGINT=21; -- Cà chua
DECLARE @NL_TomTuoi BIGINT=25; -- Tôm tươi
DECLARE @NL_CaLoc BIGINT=20;  -- Cá lóc
DECLARE @NL_MucOng BIGINT=43; -- Mực ống
DECLARE @NL_SuonHeo BIGINT=28; -- Sườn heo
DECLARE @NL_Gung BIGINT = (SELECT TOP 1 NguyenLieuID FROM NguyenLieu WHERE TenNguyenLieu LIKE N'%Gừng%');
DECLARE @NL_Toi BIGINT = (SELECT TOP 1 NguyenLieuID FROM NguyenLieu WHERE TenNguyenLieu LIKE N'%Tỏi%');

BEGIN TRY
    -- =============================================
    -- 1. THÁNG 9/2025
    -- =============================================
    -- Đơn 1: User01 - Mua Thịt bò (Giá thực tế: 230k + Ship 30k = 260k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-09-05 10:00:00',260000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025090501', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,1,230000, 230000, NULL);
    
    -- Đơn 2: User02 - Mua Trứng gà (Giá thực: 4k/quả * 10 quả = 40k + Ship 30k = 70k)
    -- Giả sử SoLuong = 10 quả
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-09-15 14:00:00',70000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025091501', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TrungGa,NULL,10,4000, 4000, NULL);
    
    -- Đơn 3: User03 - Rau mùi (Giá thực: 5k/bó * 4 bó = 20k + Ship 15k = 35k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-09-28 09:00:00',35000,N'Hoàn thành',N'Đà Lạt',N'COD',0,N'Khách quen',15000, N'VTP2025092801', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_RauMui,NULL,4,5000, 5000, NULL);

    -- =============================================
    -- 2. THÁNG 10/2025
    -- =============================================
    -- User01 - Thịt bò + Cà chua (230k + 25k/kg + Ship 30k = 285k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-10-01 08:00:00',285000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025100101', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,1,230000, 230000, NULL),
          (@TempOrderID,@NL_CaChua,NULL,1,25000, 25000, NULL);
    
    -- User04 - Mực ống (350k/kg + Ship 30k = 380k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-10-03 11:00:00',380000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025100301', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_MucOng,NULL,1,350000, 350000, NULL);
    
    -- User05 - Trứng gà (4k * 20 quả = 80k + Ship 30k = 110k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-10-05 15:00:00',110000,N'Hoàn thành',N'Đà Nẵng',N'COD',0,NULL,30000, N'VTP2025100501', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TrungGa,NULL,20,4000, 4000, NULL);
    
    -- User01 - Thịt bò x2 (230k * 2 = 460k + Ship 30k = 490k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-10-08 09:00:00',490000,N'Hoàn thành',N'Hà Nội',N'Bank',0,N'Đơn lớn',30000, N'VTP2025100801', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,2,230000, 230000, NULL);
    
    -- User02 - Tôm tươi (220k/kg + Ship 30k = 250k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-10-09 10:00:00',250000,N'Hoàn thành',N'TPHCM',N'COD',0,NULL,30000, N'VTP2025100901', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,1,220000, 220000, NULL);
    
    -- User03 - Cá lóc x2 (90k * 2 = 180k + Ship 30k = 210k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-10-10 12:00:00',210000,N'Hoàn thành',N'Đà Nẵng',N'Bank',0,NULL,30000, N'VTP2025101001', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_CaLoc,NULL,2,90000, 90000, NULL);
    
    -- [Đơn Khuyến mãi - User04 Phạm Thị Dung]
    -- Món Thịt Bò (230k giảm còn 184k) x 2 = 368k + Hành lá 5k x 2 = 10k + Ship 30k = 408k
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-10-11 14:00:00',408000,N'Hoàn thành',N'Hà Nội',N'COD',0,N'Săn Sale',30000, N'VTP2025101101', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,2,184000, 230000, @KM_ID), 
          (@TempOrderID,@NL_HanhLa,NULL,2,5000, 5000, NULL);
    
    -- User05 - Tôm tươi x2 (220k * 2 = 440k + Ship 30k = 470k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-10-12 16:00:00',470000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025101201', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,2,220000, 220000, NULL);
    
    -- User01 - Sườn heo (160k + Ship 30k = 190k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-10-15 10:00:00',190000,N'Hoàn thành',N'Cần Thơ',N'COD',0,NULL,30000, N'VTP2025101501', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_SuonHeo,NULL,1,160000, 160000, NULL);
    
    -- User02 - Trứng gà (4k * 10 quả = 40k + Ship 30k = 70k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-10-17 11:00:00',70000,N'Hoàn thành',N'Hà Nội',N'Bank',0,NULL,30000, N'VTP2025101701', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TrungGa,NULL,10,4000, 4000, NULL);
    
    -- User03 - Thịt bò (230k + Ship 30k = 260k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-10-18 13:00:00',260000,N'Hoàn thành',N'TPHCM',N'COD',0,NULL,30000, N'VTP2025101801', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,1,230000, 230000, NULL);

    -- User04 - Mực ống (350k + Ship 30k = 380k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-10-20 15:00:00',380000,N'Hoàn thành',N'Đà Nẵng',N'Bank',0,NULL,30000, N'VTP2025102001', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_MucOng,NULL,1,350000, 350000, NULL);
    
    -- User05 - Hành lá (5k * 5 bó = 25k + Ship 30k = 55k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-10-25 09:00:00',55000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025102501', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_HanhLa,NULL,5,5000, 5000, NULL);
    
    -- User01 - Trứng gà (4k * 5 quả = 20k + Ship 30k = 50k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-10-28 14:00:00',50000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025102801', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TrungGa,NULL,5,4000, 4000, NULL);
    
    -- User02 - Rau mùi (5k * 3 bó = 15k + Ship 15k = 30k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-10-30 16:00:00',30000,N'Hoàn thành',N'Đà Lạt',N'COD',0,NULL,15000, N'VTP2025103001', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_RauMui,NULL,3,5000, 5000, NULL);

    -- =============================================
    -- 3. THÁNG 11/2025
    -- =============================================
    -- User03 - Gừng (5k/củ * 2 = 10k + Ship 30k = 40k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-11-03 10:00:00',40000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025110301', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_Gung,NULL,2,5000, 5000, NULL);
    
    -- User04 - Tỏi (5k * 3 củ = 15k + Ship 30k = 45k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-11-07 11:00:00',45000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025110701', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_Toi,NULL,3,5000, 5000, NULL);
    
    -- User01 - Trứng gà (4k * 10 = 40k + Ship 30k = 70k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-11-10 09:00:00',70000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025111001', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TrungGa,NULL,10,4000, 4000, NULL);
    
    -- User02 - Cá lóc (90k * 2 = 180k + Ship 30k = 210k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-11-11 08:00:00',210000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025111101', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_CaLoc,NULL,2,90000, 90000, NULL);
    
    -- User03 - Tôm tươi (220k + Ship 30k = 250k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-11-11 10:30:00',250000,N'Hoàn thành',N'Đà Nẵng',N'COD',0,NULL,30000, N'VTP2025111102', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,1,220000, 220000, NULL);
    
    -- User04 - Sườn heo (160k + Ship 30k = 190k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-11-12 14:00:00',190000,N'Hoàn thành',N'Hà Nội',N'Bank',0,NULL,30000, N'VTP2025111201', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_SuonHeo,NULL,1,160000, 160000, NULL);
    
    -- User05 - Trứng gà (4k * 20 = 80k + Ship 30k = 110k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-11-12 16:00:00',110000,N'Hoàn thành',N'Cần Thơ',N'COD',0,NULL,30000, N'VTP2025111202', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TrungGa,NULL,20,4000, 4000, NULL);

    -- User01 - Mực ống (350k + Ship 30k = 380k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-11-13 09:00:00',380000,N'Hoàn thành',N'Hải Phòng',N'Bank',0,NULL,30000, N'VTP2025111301', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_MucOng,NULL,1,350000, 350000, NULL);
    
    -- User02 - Cà chua (25k * 3 = 75k + Ship 30k = 105k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-11-13 11:00:00',105000,N'Hoàn thành',N'TPHCM',N'COD',0,NULL,30000, N'VTP2025111302', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_CaChua,NULL,3,25000, 25000, NULL);
    
    -- User03 - Thịt bò (230k + Ship 30k = 260k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-11-13 15:00:00',260000,N'Hoàn thành',N'Hà Nội',N'Bank',0,NULL,30000, N'VTP2025111303', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,1,230000, 230000, NULL);
    
    -- User04 - Hành lá (5k * 5 = 25k + Ship 30k = 55k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-11-15 10:00:00',55000,N'Hoàn thành',N'Cần Thơ',N'COD',0,NULL,30000, N'VTP2025111501', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_HanhLa,NULL,5,5000, 5000, NULL);

    -- User05 - Thịt bò (230k * 2 = 460k + Ship 30k = 490k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-11-15 13:00:00',490000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025111502', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,2,230000, 230000, NULL);
    
    -- User01 - Trứng gà (4k * 5 = 20k + Ship 30k = 50k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-11-18 11:00:00',50000,N'Hoàn thành',N'TPHCM',N'COD',0,NULL,30000, N'VTP2025111801', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TrungGa,NULL,5,4000, 4000, NULL);
    
    -- User02 - Tôm tươi (220k + Ship 30k = 250k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-11-18 12:00:00',250000,N'Hoàn thành',N'Đà Nẵng',N'Bank',0,NULL,30000, N'VTP2025111802', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,1,220000, 220000, NULL);
    
    -- User03 - Cá lóc x2 (90k * 2 = 180k + Ship 30k = 210k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-11-20 08:30:00',210000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025112001', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_CaLoc,NULL,2,90000, 90000, NULL);
    
    -- User01 - Sườn heo (160k * 2 = 320k + Ship 30k = 350k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-11-20 17:00:00',350000,N'Hoàn thành',N'Cần Thơ',N'Bank',0,NULL,30000, N'VTP2025112002', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_SuonHeo,NULL,2,160000, 160000, NULL);
    
    -- User04 - Thịt bò (230k + Ship 30k = 260k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-11-22 10:00:00',260000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025112201', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,1,230000, 230000, NULL);
    
    -- User05 - Mực ống (350k + Ship 30k = 380k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-11-22 11:00:00',380000,N'Hoàn thành',N'Hà Nội',N'Bank',0,NULL,30000, N'VTP2025112202', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_MucOng,NULL,1,350000, 350000, NULL);
    
    -- User01 - Rau mùi (5k * 2 = 10k + Ship 30k = 40k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-11-25 14:00:00',40000,N'Hoàn thành',N'Huế',N'COD',0,NULL,30000, N'VTP2025112501', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_RauMui,NULL,2,5000, 5000, NULL);
    
    -- User02 - Tôm tươi x2 (220k * 2 = 440k + Ship 30k = 470k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-11-25 15:00:00',470000,N'Hoàn thành',N'Hà Nội',N'Bank',0,NULL,30000, N'VTP2025112502', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,2,220000, 220000, NULL);
    
    -- User03 - Trứng gà (4k * 10 = 40k + Ship 30k = 70k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-11-28 09:00:00',70000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025112801', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TrungGa,NULL,10,4000, 4000, NULL);
    
    -- User04 - Hành lá (5k * 5 = 25k + Ship 30k = 55k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-11-28 10:00:00',55000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025112802', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_HanhLa,NULL,5,5000, 5000, NULL);
    
    -- User05 - Thịt bò (230k + Ship 25k = 255k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-11-29 12:00:00',255000,N'Hoàn thành',N'Lâm Đồng',N'COD',0,NULL,25000, N'VTP2025112901', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,1,230000, 230000, NULL);
    
    -- User01 - Tôm tươi (220k + Ship 30k = 250k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-11-29 15:00:00',250000,N'Hoàn thành',N'Hà Nội',N'Bank',0,NULL,30000, N'VTP2025112902', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,1,220000, 220000, NULL);
    
    -- User02 - Sườn heo (160k + Ship 30k = 190k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-11-30 16:00:00',190000,N'Hoàn thành',N'Cần Thơ',N'COD',0,NULL,30000, N'VTP2025113001', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_SuonHeo,NULL,1,160000, 160000, NULL);

    -- =============================================
    -- 4. THÁNG 12/2025: BÙNG NỔ
    -- =============================================
    -- User01 - Mực ống (350k + Ship 30k = 380k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-12-01 09:00:00',380000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025120101', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_MucOng,NULL,1,350000, 350000, NULL);
    
    -- User02 - Thịt bò x2 (230k * 2 = 460k + Ship 30k = 490k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-12-02 11:00:00',490000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025120201', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,2,230000, 230000, NULL);
    
    -- User03 - Tôm tươi (220k + Ship 30k = 250k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-12-03 14:00:00',250000,N'Hoàn thành',N'Đà Nẵng',N'COD',0,NULL,30000, N'VTP2025120301', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,1,220000, 220000, NULL);
    
    -- User04 - Sườn heo (160k + Ship 30k = 190k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-12-04 10:00:00',190000,N'Hoàn thành',N'Cần Thơ',N'Bank',0,NULL,30000, N'VTP2025120401', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_SuonHeo,NULL,1,160000, 160000, NULL);
    
    -- User05 - Trứng gà (4k * 20 = 80k + Ship 30k = 110k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-12-05 16:00:00',110000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025120501', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TrungGa,NULL,20,4000, 4000, NULL);
    
    -- User01 - Cá lóc (90k * 2 = 180k + Ship 30k = 210k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-12-07 12:00:00',210000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025120701', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_CaLoc,NULL,2,90000, 90000, NULL);
    
    -- [Đơn Khuyến mãi - User02 Trần Thị Bích]
    -- Thịt bò (230k giảm -> 184k) x 2 = 368k + Hành lá 5k x 2 = 10k + Ship 30k = 408k
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-12-08 15:00:00',408000,N'Hoàn thành',N'Hà Nội',N'COD',0,N'Khuyến mãi',30000, N'VTP2025120801', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,2,184000, 230000, @KM_ID),
          (@TempOrderID,@NL_HanhLa,NULL,2,5000, 5000, NULL);
    
    -- User03 - Tôm tươi x2 (220k * 2 = 440k + Ship 30k = 470k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-12-10 11:00:00',470000,N'Hoàn thành',N'Đà Nẵng',N'Bank',0,NULL,30000, N'VTP2025121001', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,2,220000, 220000, NULL);
    
    -- User04 - Thịt bò x3 (230k * 3 = 690k, Freeship)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-12-12 09:00:00',690000,N'Hoàn thành',N'Hà Nội',N'Bank',0,N'Đơn > 300k Freeship',0, N'VTP2025121201', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,3,230000, 230000, NULL);
    
    -- User05 - Mực ống + Sườn heo (350k + 160k = 510k, Freeship)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-12-13 13:00:00',510000,N'Hoàn thành',N'TPHCM',N'COD',0,N'Đỉnh cao',0, N'VTP2025121301', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_MucOng,NULL,1,350000, 350000, NULL),
          (@TempOrderID,@NL_SuonHeo,NULL,1,160000, 160000, NULL);
    
    -- User01 - Tôm + Cá lóc (220k + 90k + Ship 30k = 340k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-12-15 10:00:00',340000,N'Hoàn thành',N'Cần Thơ',N'Bank',0,NULL,30000, N'VTP2025121501', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,1,220000, 220000, NULL),
          (@TempOrderID,@NL_CaLoc,NULL,1,90000, 90000, NULL);
    
    -- User02 - Thịt bò x2 (460k + Ship 30k = 490k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-12-16 14:00:00',490000,N'Hoàn thành',N'Hà Nội',N'COD',0,NULL,30000, N'VTP2025121601', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,2,230000, 230000, NULL);
    
    -- User03 - Tôm tươi x2 (440k + Ship 30k = 470k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-12-17 11:00:00',470000,N'Hoàn thành',N'TPHCM',N'Bank',0,NULL,30000, N'VTP2025121701', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,2,220000, 220000, NULL);

    -- User04 - Thịt bò + Mực ống (230k + 350k + Ship 30k = 610k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-12-18 16:00:00',610000,N'Hoàn thành',N'Đà Nẵng',N'COD',0,NULL,30000, N'VTP2025121801', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,1,230000, 230000, NULL),
          (@TempOrderID,@NL_MucOng,NULL,1,350000, 350000, NULL);
    
    -- User05 - Cá lóc x2 (180k + Ship 30k = 210k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-12-19 12:00:00',210000,N'Hoàn thành',N'Hà Nội',N'Bank',0,NULL,30000, N'VTP2025121901', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_CaLoc,NULL,2,90000, 90000, NULL);
    
    -- User01 - Thịt bò x3 (690k, Freeship)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User01,N'Nguyễn Văn An','0988000001','2025-12-20 15:00:00',690000,N'Hoàn thành',N'TPHCM',N'COD',0,N'Cuối năm bùng nổ',0, N'VTP2025122001', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,3,230000, 230000, NULL);
    
    -- User02 - Mực ống (350k + Ship 30k = 380k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User02,N'Trần Thị Bích','0988000002','2025-12-22 10:00:00',380000,N'Hoàn thành',N'Hà Nội',N'Bank',0,NULL,30000, N'VTP2025122201', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_MucOng,NULL,1,350000, 350000, NULL);
    
    -- User03 - Tôm tươi x2 (440k + Ship 30k = 470k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User03,N'Lê Văn Cường','0988000003','2025-12-25 14:00:00',470000,N'Hoàn thành',N'TPHCM',N'COD',0,N'Giáng sinh',30000, N'VTP2025122501', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_TomTuoi,NULL,2,220000, 220000, NULL);
    
    -- User04 - Thịt bò x2 (460k + Ship 30k = 490k)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User04,N'Phạm Thị Dung','0988000004','2025-12-28 11:00:00',490000,N'Hoàn thành',N'Đà Nẵng',N'Bank',0,N'Cuối năm',30000, N'VTP2025122801', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_ThitBo,NULL,2,230000, 230000, NULL);
    
    -- User05 - Sườn heo x2 + Mực (160k*2 + 350k = 670k, Freeship)
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,DaXoaNguoiDung,GhiChu,PhiShip, MaVanDon, DonViVanChuyen) 
    VALUES(@UserID_User05,N'Hoàng Văn Em','0988000005','2025-12-30 16:00:00',670000,N'Hoàn thành',N'Hà Nội',N'COD',0,N'Chào năm mới',0, N'VTP2025123001', N'ViettelPost');
    SET @TempOrderID=SCOPE_IDENTITY(); 
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID,@NL_SuonHeo,NULL,2,160000, 160000, NULL),
          (@TempOrderID,@NL_MucOng,NULL,1,350000, 350000, NULL);
    

END TRY
BEGIN CATCH
    PRINT N'LỖI: ' + ERROR_MESSAGE();
END CATCH
GO

-- ======================================================================================
-- BƯỚC 3: TẠO ĐƠN HÀNG SỈ (USERS 06 - 10) - TÊN CHUẨN
-- ======================================================================================

DECLARE @TempOrderID_Si BIGINT;

-- 1. KHAI BÁO BIẾN USER VỚI TÊN THẬT
DECLARE @UserID_User06 BIGINT = (SELECT UserID FROM Users WHERE Username='user06'); -- Vũ Thị Phương
DECLARE @UserID_User07 BIGINT = (SELECT UserID FROM Users WHERE Username='user07'); -- Đặng Văn Giang
DECLARE @UserID_User08 BIGINT = (SELECT UserID FROM Users WHERE Username='user08'); -- Bùi Thị Hằng
DECLARE @UserID_User09 BIGINT = (SELECT UserID FROM Users WHERE Username='user09'); -- Đỗ Văn Hùng
DECLARE @UserID_User10 BIGINT = (SELECT UserID FROM Users WHERE Username='user10'); -- Ngô Thị Khánh

-- 2. KHAI BÁO BIẾN NGUYÊN LIỆU
DECLARE @NL_ThitBo_S BIGINT=2;  -- 230k lẻ -> 200k sỉ
DECLARE @NL_TrungGa_S BIGINT=17; -- 4k lẻ -> 3.5k sỉ
DECLARE @NL_RauMui_S BIGINT=14; -- 5k lẻ -> 4k sỉ
DECLARE @NL_HanhLa_S BIGINT=13; -- 5k lẻ -> 4k sỉ
DECLARE @NL_CaChua_S BIGINT=21; -- 25k lẻ -> 20k sỉ
DECLARE @NL_TomTuoi_S BIGINT=25; -- 220k lẻ -> 190k sỉ
DECLARE @NL_CaLoc_S BIGINT=20;  -- 90k lẻ -> 75k sỉ
DECLARE @NL_MucOng_S BIGINT=43; -- 350k lẻ -> 300k sỉ
DECLARE @NL_SuonHeo_S BIGINT=28; -- 160k lẻ -> 140k sỉ
DECLARE @NL_ThitGa_S BIGINT=24;  -- 140k lẻ -> 120k sỉ
DECLARE @NL_Gung_S BIGINT = (SELECT TOP 1 NguyenLieuID FROM NguyenLieu WHERE TenNguyenLieu LIKE N'%Gừng%'); -- 5k -> 4k

BEGIN TRY
    -- --------------------------------------------------------------------------------------
    -- 1. THÁNG 6/2025
    -- --------------------------------------------------------------------------------------
    -- User06 - Vũ Thị Phương (Nhà hàng)
    -- Thịt bò 500 * 200k = 100,000,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User06,N'Vũ Thị Phương','0988000006','2025-06-05 08:30:00',100000000,N'Hoàn thành',N'Hà Nội',N'Bank',N'Chuỗi BBQ Phố Cổ - Hợp đồng T6',0, N'VTP2025060501', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_ThitBo_S,NULL,500,200000, 230000, NULL); 

    -- User08 - Bùi Thị Hằng (Bếp ăn)
    -- Sườn 300 * 140k = 42,000,000 + Trứng 5750 * 3.5k = 20,125,000 => Tổng 62,125,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User08,N'Bùi Thị Hằng','0988000008','2025-06-15 09:00:00',62125000,N'Hoàn thành',N'Hà Nội',N'Bank',N'KCN Thăng Long - Suất ăn công nhân',0, N'VTP2025061501', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_SuonHeo_S,NULL,300,140000, 160000, NULL), 
          (@TempOrderID_Si,@NL_TrungGa_S,NULL,5750,3500, 4000, NULL);

    -- --------------------------------------------------------------------------------------
    -- 2. THÁNG 7/2025
    -- --------------------------------------------------------------------------------------
    -- User07 - Đặng Văn Giang (Resort)
    -- Mực 250 * 300k = 75tr + Tôm 350 * 190k = 66.5tr => Tổng 141,500,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User07,N'Đặng Văn Giang','0988000007','2025-07-02 10:00:00',141500000,N'Hoàn thành',N'Đà Nẵng',N'Bank',N'Resort Biển Ngọc - Khách VIP',0, N'VTP2025070201', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_MucOng_S,NULL,250,300000, 350000, NULL), 
          (@TempOrderID_Si,@NL_TomTuoi_S,NULL,350,190000, 220000, NULL);

    -- User09 - Đỗ Văn Hùng (Siêu thị)
    -- Cà chua 2500*20k=50tr + Hành 5000*4k=20tr + Mùi 5000*4k=20tr + Gừng 3333*4k=13.332tr => Tổng 103,332,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User09,N'Đỗ Văn Hùng','0988000009','2025-07-20 07:00:00',103332000,N'Hoàn thành',N'TPHCM',N'Bank',N'Green Mart - Nhập kho đợt 1',0, N'VTP2025072001', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_CaChua_S,NULL,2500,20000, 25000, NULL), 
          (@TempOrderID_Si,@NL_HanhLa_S,NULL,5000,4000, 5000, NULL), 
          (@TempOrderID_Si,@NL_RauMui_S,NULL,5000,4000, 5000, NULL), 
          (@TempOrderID_Si,@NL_Gung_S,NULL,3333,4000, 5000, NULL);

    -- --------------------------------------------------------------------------------------
    -- 3. THÁNG 8/2025
    -- --------------------------------------------------------------------------------------
    -- User06 - Vũ Thị Phương
    -- Gà 500 * 120k = 60,000,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User06,N'Vũ Thị Phương','0988000006','2025-08-10 08:00:00',60000000,N'Hoàn thành',N'Hà Nội',N'Bank',N'Nhà Hàng Sen Việt - Thực đơn gà',0, N'VTP2025081001', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_ThitGa_S,NULL,500,120000, 140000, NULL);

    -- User10 - Ngô Thị Khánh (Tiệc cưới)
    -- Cá lóc 1000 * 75k = 75,000,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User10,N'Ngô Thị Khánh','0988000010','2025-08-25 14:00:00',75000000,N'Hoàn thành',N'Cần Thơ',N'Bank',N'Tiệc Cưới Happy - Cuối tháng',0, N'VTP2025082501', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_CaLoc_S,NULL,1000,75000, 90000, NULL);

    -- --------------------------------------------------------------------------------------
    -- 4. THÁNG 9/2025
    -- --------------------------------------------------------------------------------------
    -- User08 - Bùi Thị Hằng
    -- Bò 400*200k = 80tr + Gà 457*120k = 54.84tr => Tổng 134,840,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User08,N'Bùi Thị Hằng','0988000008','2025-09-04 06:00:00',134840000,N'Hoàn thành',N'Hà Nội',N'Bank',N'Vinschool - Khai giảng',0, N'VTP2025090401', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_ThitBo_S,NULL,400,200000, 230000, NULL), 
          (@TempOrderID_Si,@NL_ThitGa_S,NULL,457,120000, 140000, NULL);

    -- User07 - Đặng Văn Giang
    -- Mực 200*300k = 60tr + Tôm 240*190k = 45.6tr => Tổng 105,600,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User07,N'Đặng Văn Giang','0988000007','2025-09-01 09:00:00',105600000,N'Hoàn thành',N'TPHCM',N'Bank',N'Rex Hotel - Buffet Lễ 2/9',0, N'VTP2025090101', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_MucOng_S,NULL,200,300000, 350000, NULL), 
          (@TempOrderID_Si,@NL_TomTuoi_S,NULL,240,190000, 220000, NULL);

    -- --------------------------------------------------------------------------------------
    -- 5. THÁNG 10/2025
    -- --------------------------------------------------------------------------------------
    -- User06 - Vũ Thị Phương
    -- Bò 800*200k = 160tr + Tôm 240*190k = 45.6tr => Tổng 205,600,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User06,N'Vũ Thị Phương','0988000006','2025-10-18 09:00:00',205600000,N'Hoàn thành',N'Hà Nội',N'Bank',N'Lẩu Phan - Sự kiện 20/10',0, N'VTP2025101801', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_ThitBo_S,NULL,800,200000, 230000, NULL), 
          (@TempOrderID_Si,@NL_TomTuoi_S,NULL,240,190000, 220000, NULL);

    -- --------------------------------------------------------------------------------------
    -- 6. THÁNG 11/2025
    -- --------------------------------------------------------------------------------------
    -- User10 - Ngô Thị Khánh
    -- Bò 500*200k = 100tr
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User10,N'Ngô Thị Khánh','0988000010','2025-11-19 11:00:00',100000000,N'Hoàn thành',N'TPHCM',N'Bank',N'White Palace - Tiệc tri ân',0, N'VTP2025111901', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_ThitBo_S,NULL,500,200000, 230000, NULL);

    -- User09 - Đỗ Văn Hùng
    -- Mực 200*300k=60tr + Tôm 140*190k=26.6tr => Tổng 86,600,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User09,N'Đỗ Văn Hùng','0988000009','2025-11-25 17:00:00',86600000,N'Hoàn thành',N'Đà Nẵng',N'Bank',N'WinMart+ - Hàng tươi sống',0, N'VTP2025112501', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_MucOng_S,NULL,200,300000, 350000, NULL), 
          (@TempOrderID_Si,@NL_TomTuoi_S,NULL,140,190000, 220000, NULL);

    -- --------------------------------------------------------------------------------------
    -- 7. THÁNG 12/2025
    -- --------------------------------------------------------------------------------------
    -- User09 - Đỗ Văn Hùng
    -- Mực 300*300k=90tr + Bò 383*200k=76.6tr => Tổng 166,600,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User09,N'Đỗ Văn Hùng','0988000009','2025-12-10 08:00:00',166600000,N'Hoàn thành',N'TPHCM',N'Bank',N'Quà Tết Hamper - Giỏ quà Tết',0, N'VTP2025121001', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_MucOng_S,NULL,300,300000, 350000, NULL), 
          (@TempOrderID_Si,@NL_ThitBo_S,NULL,383,200000, 230000, NULL);

    -- User08 - Bùi Thị Hằng
    -- Sườn 500*140k=70tr + Gà 500*120k=60tr => Tổng 130,000,000
    INSERT INTO DonHang(UserID,TenNguoiNhan,SoDienThoai,NgayDatHang,TongTien,TrangThai,DiaChiGiao,PhuongThucTT,GhiChu,PhiShip, MaVanDon, DonViVanChuyen)
    VALUES(@UserID_User08,N'Bùi Thị Hằng','0988000008','2025-12-20 10:00:00',130000000,N'Hoàn thành',N'Hải Phòng',N'Bank',N'Kho Đông Lạnh - Trữ hàng Tết',0, N'VTP2025122001', N'ViettelPost');
    SET @TempOrderID_Si=SCOPE_IDENTITY();
    INSERT INTO DonHang_ChiTiet (DonHangID, NguyenLieuID, PhanLoaiID, SoLuong, GiaBanLucDatHang, GiaGoc, KhuyenMaiID) 
    VALUES(@TempOrderID_Si,@NL_SuonHeo_S,NULL,500,140000, 160000, NULL), 
          (@TempOrderID_Si,@NL_ThitGa_S,NULL,500,120000, 140000, NULL);

    -- =============================================
    -- CẬP NHẬT SỐ LƯỢNG ĐÃ BÁN
    -- =============================================
    UPDATE nl SET nl.LuotMua = ISNULL(T.TongSoLuongDaBan, 0)
    FROM NguyenLieu nl
    LEFT JOIN (
        SELECT 
            dhc.NguyenLieuID, 
            SUM(dhc.SoLuong) AS TongSoLuongDaBan
        FROM DonHang_ChiTiet dhc
        JOIN DonHang dh ON dhc.DonHangID = dh.DonHangID
        WHERE dh.TrangThai = N'Hoàn thành'
        GROUP BY dhc.NguyenLieuID
    ) T ON nl.NguyenLieuID = T.NguyenLieuID;

END TRY
BEGIN CATCH
    PRINT N'LỖI: ' + ERROR_MESSAGE();
END CATCH
GO
--Ngân hàng
INSERT INTO DmNganHang (BankName) VALUES 
(N'Vietcombank'), (N'Techcombank'), (N'MB Bank'), (N'BIDV'), (N'VietinBank'),
(N'Agribank'), (N'ACB'), (N'Sacombank'), (N'VPBank'), (N'TPBank'),
(N'VIB'), (N'HDBank'), (N'OCB'), (N'SHB'), (N'SeABank'),
(N'MSB (Hàng Hải)'), (N'Eximbank'), (N'LienVietPostBank'), (N'Nam A Bank'), (N'Bac A Bank'),
(N'VietCapital Bank'), (N'SCB'), (N'NCB'), (N'Shinhan Bank'), (N'Standard Chartered'),
(N'HSBC'), (N'Hong Leong Bank'), (N'Woori Bank'), (N'UOB'), (N'Public Bank'), (N'CIMB Bank');

-- Chi nhánh 
INSERT INTO DmChiNhanh (Branch) VALUES 
(N'Hà Nội'), (N'TP. Hồ Chí Minh'), (N'Đà Nẵng'), (N'Hải Phòng'), (N'Cần Thơ'),
(N'An Giang'), (N'Bà Rịa - Vũng Tàu'), (N'Bắc Giang'), (N'Bắc Kạn'), (N'Bạc Liêu'),
(N'Bắc Ninh'), (N'Bến Tre'), (N'Bình Định'), (N'Bình Dương'), (N'Bình Phước'),
(N'Bình Thuận'), (N'Cà Mau'), (N'Cao Bằng'), (N'Đắk Lắk'), (N'Đắk Nông'),
(N'Điện Biên'), (N'Đồng Nai'), (N'Đồng Tháp'), (N'Gia Lai'), (N'Hà Giang'),
(N'Hà Nam'), (N'Hà Tĩnh'), (N'Hải Dương'), (N'Hậu Giang'), (N'Hòa Bình'),
(N'Hưng Yên'), (N'Khánh Hòa'), (N'Kiên Giang'), (N'Kon Tum'), (N'Lai Châu'),
(N'Lâm Đồng'), (N'Lạng Sơn'), (N'Lào Cai'), (N'Long An'), (N'Nam Định'),
(N'Nghệ An'), (N'Ninh Bình'), (N'Ninh Thuận'), (N'Phú Thọ'), (N'Phú Yên'),
(N'Quảng Bình'), (N'Quảng Nam'), (N'Quảng Ngãi'), (N'Quảng Ninh'), (N'Quảng Trị'),
(N'Sóc Trăng'), (N'Sơn La'), (N'Tây Ninh'), (N'Thái Bình'), (N'Thái Nguyên'),
(N'Thanh Hóa'), (N'Thừa Thiên Huế'), (N'Tiền Giang'), (N'Trà Vinh'), (N'Tuyên Quang'),
(N'Vĩnh Long'), (N'Vĩnh Phúc'), (N'Yên Bái');
GO

INSERT INTO TuViPham (TuKhoa, LoaiTu, MucDo, ThayTheBang, NgayTao)
SELECT Source.TuKhoa, Source.LoaiTu, Source.MucDo, Source.ThayTheBang, Source.NgayTao
FROM (VALUES
    (N'cc', N'Chửi thề', 3, N'***', GETDATE()),
	(N'đm', N'Chửi thề', 3, N'***', GETDATE()),
    (N'vcl', N'Chửi thề', 3, N'***', GETDATE()),
    (N'vl', N'Chửi thề', 3, N'***', GETDATE()),
    (N'wtf', N'Chửi thề', 2, N'***', GETDATE()),
    (N'shit', N'Chửi thề', 2, N'***', GETDATE()),
    (N'fuck', N'Chửi thề', 3, N'***', GETDATE()),
    (N'đụ', N'Chửi thề', 3, N'***', GETDATE()),  
    (N'lồn', N'Chửi thề', 3, N'***', GETDATE()),  
    (N'cặc', N'Chửi thề', 3, N'***', GETDATE()), 
    (N'ngu', N'Xúc phạm', 2, N'không thông minh', GETDATE()),
    (N'ngốc', N'Xúc phạm', 2, N'***', GETDATE()),
    (N'đần', N'Xúc phạm', 2, N'***', GETDATE()),
    (N'ngu vãi', N'Xúc phạm', 3, N'***', GETDATE()),
    (N'ba phải', N'Xúc phạm', 3, N'***', GETDATE()),
    (N'óc chó', N'Xúc phạm', 3, N'***', GETDATE()),
    (N'rác', N'Xúc phạm', 2, N'không tốt', GETDATE()),
    (N'tệ', N'Xúc phạm', 1, N'chưa tốt', GETDATE()),
    (N'dở', N'Xúc phạm', 1, N'chưa tốt', GETDATE()),
    (N'kém', N'Xúc phạm', 1, N'chưa tốt', GETDATE()),
    (N'tởm', N'Tiêu cực', 2, N'không thích', GETDATE()),
    (N'ghét', N'Tiêu cực', 1, N'không ưa', GETDATE()),
    (N'phế', N'Tiêu cực', 2, N'không tốt', GETDATE())
) AS Source (TuKhoa, LoaiTu, MucDo, ThayTheBang, NgayTao)
WHERE NOT EXISTS (
    SELECT 1 
    FROM TuViPham Target 
    WHERE Target.TuKhoa = Source.TuKhoa
);
GO

CREATE OR ALTER TRIGGER trg_TuDongLocTuCam
ON DanhGia
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @DanhGiaID BIGINT;
    DECLARE @NoiDung NVARCHAR(MAX);
    DECLARE @TuCam NVARCHAR(100);
    DECLARE @ThayThe NVARCHAR(100);

    -- Lấy ID và Nội dung của dòng vừa được thêm/sửa
    -- (Lưu ý: Trigger này demo cho trường hợp insert từng dòng một - phổ biến ở web)
    SELECT TOP 1 @DanhGiaID = DanhGiaID, @NoiDung = NoiDung FROM inserted;

    -- Kiểm tra xem có nội dung không
    IF @NoiDung IS NOT NULL AND LEN(@NoiDung) > 0
    BEGIN
        -- Dùng Cursor để duyệt qua danh sách từ cấm
        DECLARE cur CURSOR FOR SELECT TuKhoa, ThayTheBang FROM TuViPham;
        
        OPEN cur;
        FETCH NEXT FROM cur INTO @TuCam, @ThayThe;

        DECLARE @CoViPham BIT = 0;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            -- Nếu tìm thấy từ cấm trong nội dung (Không phân biệt hoa thường)
            IF CHARINDEX(LOWER(@TuCam), LOWER(@NoiDung)) > 0
            BEGIN
                -- Thay thế từ cấm bằng từ thay thế (ví dụ: ***)
                SET @NoiDung = REPLACE(@NoiDung, @TuCam, @ThayThe);
                SET @NoiDung = REPLACE(@NoiDung, LOWER(@TuCam), @ThayThe); -- Replace cả chữ thường
                SET @NoiDung = REPLACE(@NoiDung, UPPER(@TuCam), @ThayThe); -- Replace cả chữ hoa
                SET @CoViPham = 1;
            END

            FETCH NEXT FROM cur INTO @TuCam, @ThayThe;
        END

        CLOSE cur;
        DEALLOCATE cur;

        -- Nếu có vi phạm, cập nhật lại nội dung đã được che (***) vào bảng
        IF @CoViPham = 1
        BEGIN
            UPDATE DanhGia
            SET NoiDung = @NoiDung,
                GhiChuKiemDuyet = N'Hệ thống tự động lọc từ vi phạm'
            WHERE DanhGiaID = @DanhGiaID;
        END
    END
END;
GO

-- =============================================
-- 2. THÊM DỮ LIỆU MẪU (30 BÀI - 6 USER)
-- =============================================

-- Lấy ID của các User (Admin và 5 Poster)
DECLARE @AdminID    BIGINT = (SELECT TOP 1 UserID FROM Users WHERE Username = 'admin');
DECLARE @Poster01ID BIGINT = (SELECT TOP 1 UserID FROM Users WHERE Username = 'poster01');
DECLARE @Poster02ID BIGINT = (SELECT TOP 1 UserID FROM Users WHERE Username = 'poster02');
DECLARE @Poster03ID BIGINT = (SELECT TOP 1 UserID FROM Users WHERE Username = 'poster03');
DECLARE @Poster04ID BIGINT = (SELECT TOP 1 UserID FROM Users WHERE Username = 'poster04');
DECLARE @Poster05ID BIGINT = (SELECT TOP 1 UserID FROM Users WHERE Username = 'poster05');

-- Xử lý trường hợp chưa tạo đủ User (Gán tạm về Admin để không lỗi)
IF @AdminID IS NULL SET @AdminID = 1; -- Giả định ID 1 luôn tồn tại
IF @Poster01ID IS NULL SET @Poster01ID = @AdminID;
IF @Poster02ID IS NULL SET @Poster02ID = @AdminID;
IF @Poster03ID IS NULL SET @Poster03ID = @AdminID;
IF @Poster04ID IS NULL SET @Poster04ID = @AdminID;
IF @Poster05ID IS NULL SET @Poster05ID = @AdminID;

BEGIN TRY

INSERT INTO TinTuc (TieuDe, MoTaNgan, NoiDung, HinhAnh, Slug, NguoiDangID, TrangThai, IsNoiBat, NgayDang, LuotXem)
VALUES
-- ============================
-- PHẦN 1: KHUYẾN MÃI (Người đăng: ADMIN)
-- ============================
(
    N'Tuần lễ Vàng - Giảm giá 30% tất cả Rau Củ Hữu Cơ!',
    N'Đừng bỏ lỡ cơ hội vàng! Từ hôm nay đến cuối tuần, toàn bộ rau củ hữu cơ tại Đông Dương Shop được giảm giá 30%.',
    N'<p>Tin vui cho các tín đồ "eat clean" và những bà nội trợ thông thái! <strong>Đông Dương Shop</strong> chính thức khởi động tuần lễ vàng với những ưu đãi chưa từng có.</p>
    <h3>1. Chi tiết chương trình khuyến mãi</h3>
    <p>Trong nỗ lực mang đến nguồn thực phẩm sạch với giá cả phải chăng cho mọi gia đình Việt, chúng tôi áp dụng mức giảm giá <strong>30%</strong> cho toàn bộ các mặt hàng rau củ quả hữu cơ (Organic) đang có tại cửa hàng.</p>
    <p>Chương trình áp dụng cho cả hình thức mua trực tiếp tại cửa hàng và đặt hàng Online qua Website/App.</p>
    <h3>2. Các sản phẩm nổi bật</h3>
    <ul>
        <li><strong>Cải Kale (Cải xoăn):</strong> "Nữ hoàng của các loại rau xanh", giàu chất xơ và vitamin K. Giá cũ: 60k/kg -> <strong>Giá mới: 42k/kg</strong>.</li>
        <li><strong>Cà rốt Baby Đà Lạt:</strong> Ngọt, giòn, thích hợp cho bé ăn dặm hoặc làm nước ép.</li>
        <li><strong>Súp lơ xanh:</strong> Tươi xanh, bông chắc, không thuốc trừ sâu.</li>
    </ul>
    <h3>3. Cam kết chất lượng</h3>
    <p>Chúng tôi hiểu rằng an toàn thực phẩm là mối quan tâm hàng đầu. Tất cả sản phẩm đều đạt chuẩn VietGAP hoặc Organic quốc tế, thu hoạch trong ngày.</p>',
    'uu-dai-rau-cu.jpg', 'tuan-le-vang-giam-gia-30-pt-rau-cu', @AdminID, 1, 1, '2025-11-10 08:00:00', 1502
),
(
    N'Sản Phẩm Mới: Cá Hồi Na Uy Tươi Đã Cập Bến!',
    N'Cá hồi Na Uy tươi 100%, nhập khẩu trực tiếp, đã có mặt tại cửa hàng. Thích hợp làm gỏi, steak, hoặc nấu canh chua.',
    N'<p>Hôm nay, Đông Dương Shop vô cùng hào hứng thông báo lô hàng <strong>Cá Hồi Na Uy</strong> thượng hạng đầu tiên của tháng đã chính thức cập bến.</p>
    <h3>Tại sao chọn Cá Hồi Na Uy tại Đông Dương Shop?</h3>
    <p>Cá hồi của chúng tôi được nhập khẩu qua đường hàng không (Air-freight) chỉ trong vòng 24-48h sau khi đánh bắt. Điều này giúp giữ trọn vẹn độ tươi ngon và hàm lượng Omega-3 dồi dào.</p>
    <h3>Gợi ý món ngon</h3>
    <ul>
        <li><strong>Sashimi:</strong> Độ tươi đạt chuẩn ăn sống, béo ngậy tan trong miệng.</li>
        <li><strong>Áp chảo sốt chanh leo:</strong> Món Âu sang trọng cho bữa tối lãng mạn.</li>
        <li><strong>Nấu cháo:</strong> Dinh dưỡng tuyệt vời cho trẻ nhỏ.</li>
    </ul>
    <p><strong>Ưu đãi dùng thử:</strong> Giảm 10% cho khách hàng mua nguyên fillet (từ 1kg trở lên).</p>',
    'ca-hoi-na-uy.jpg', 'san-pham-moi-ca-hoi-na-uy-tuoi', @AdminID, 1, 1, '2025-11-08 09:30:00', 1120
),
(
    N'Miễn Phí Vận Chuyển cho mọi đơn hàng trên 300k',
    N'Duy nhất trong tháng 11, Đông Dương Shop miễn phí vận chuyển nội thành cho tất cả các đơn hàng có giá trị từ 300.000đ.',
    N'<p>Mua sắm thả ga, không lo về giá ship! Nhằm tri ân khách hàng, chúng tôi tung ra gói hỗ trợ vận chuyển siêu hấp dẫn.</p>
    <h3>Chi tiết chính sách Freeship</h3>
    <p>Chỉ cần đơn hàng có tổng giá trị thanh toán từ <strong>300.000 VNĐ</strong> trở lên, hệ thống sẽ tự động trừ phí vận chuyển.</p>
    <h3>Phạm vi áp dụng</h3>
    <ul>
        <li><strong>Khu vực nội thành:</strong> Miễn phí 100% phí ship (tối đa 30k). Giao hàng trong 2h.</li>
        <li><strong>Khu vực ngoại thành:</strong> Hỗ trợ 50% phí ship. Giao hàng trong ngày.</li>
    </ul>
    <p>Lưu ý: Chương trình không áp dụng đồng thời với các mã giảm giá vận chuyển khác, nhưng vẫn áp dụng được mã giảm giá sản phẩm.</p>',
    'mien-phi-van-chuyen.jpg', 'mien-phi-van-chuyen-don-hang-300k', @AdminID, 1, 0, '2025-11-01 10:00:00', 980
),
(
    N'Flash Sale 12.12: Thịt Ba Chỉ Bò Mỹ Chỉ Còn 89k/kg',
    N'Cơ hội duy nhất trong ngày! Thịt ba chỉ bò Mỹ giảm giá cực sốc. Số lượng có hạn, nhanh tay đặt hàng!',
    N'<p>Săn sale 12.12 cùng Đông Dương Shop! Item "quốc dân" cho mọi bữa lẩu nướng - <strong>Thịt Ba Chỉ Bò Mỹ</strong> đang có giá hủy diệt.</p>
    <h3>Thông tin sản phẩm</h3>
    <p>Ba chỉ bò Mỹ (Short Plate) hạng Choice, tỷ lệ nạc mỡ đan xen hoàn hảo. Thịt mềm, béo ngậy, không bị khô khi nhúng lẩu.</p>
    <h3>Quy định Flash Sale</h3>
    <ul>
        <li><strong>Thời gian:</strong> Duy nhất ngày 12/12, các khung giờ vàng: 0H, 12H, 20H.</li>
        <li><strong>Giới hạn:</strong> Mỗi khách hàng được mua tối đa 2kg với giá ưu đãi.</li>
    </ul>
    <p>Thịt đã được bào mỏng sẵn, đóng khay hút chân không 500g tiện lợi. Rã đông là nấu ngay!</p>',
    'giam-gia-thit-bo.jpg', 'flash-sale-12-12-thit-bo-my', @AdminID, 1, 1, '2025-12-11 14:00:00', 3012
),
(
    N'Thông Báo Nghỉ Lễ Quốc Khánh 2/9',
    N'Đông Dương Shop xin trân trọng thông báo lịch nghỉ lễ Quốc Khánh. Cửa hàng sẽ hoạt động trở lại vào ngày 3/9.',
    N'<p>Kính gửi Quý khách hàng và Đối tác,</p>
    <p>Chào mừng ngày Quốc khánh 2/9, <strong>Đông Dương Shop</strong> thông báo lịch nghỉ lễ như sau:</p>
    <h3>Lịch nghỉ chi tiết</h3>
    <ul>
        <li><strong>Bắt đầu nghỉ:</strong> Thứ Hai, ngày 02/09/2025.</li>
        <li><strong>Hoạt động lại:</strong> Thứ Ba, ngày 03/09/2025.</li>
    </ul>
    <p>Các đơn hàng đặt sau 17h ngày 01/09 sẽ được xử lý vào ngày 03/09. Hệ thống đặt hàng Online vẫn nhận đơn xuyên lễ. Kính chúc Quý khách kỳ nghỉ vui vẻ!</p>',
    'nghi-le-2-9.jpg', 'thong-bao-nghi-le-quoc-khanh-2-9', @AdminID, 1, 0, '2025-08-30 16:00:00', 450
),

-- ============================
-- PHẦN 2: MẸO VẶT (Người đăng: POSTER 01)
-- ============================
(
    N'Bí quyết kho cá không bị tanh, thịt cứng và thơm ngon',
    N'Làm thế nào để kho cá mà không bị tanh? Bí quyết nằm ở khâu sơ chế và gia vị.',
    N'<p>Cá kho là món ăn hao cơm, nhưng làm sao để cá cứng thịt, không tanh và lên màu đẹp? Hãy thử ngay bí kíp này.</p>
    <h3>1. Sơ chế khử mùi</h3>
    <p>Dùng muối hạt và chanh chà xát thân cá, hoặc rửa bằng nước vo gạo/rượu trắng để loại bỏ nhớt và mùi tanh.</p>
    <h3>2. Tẩm ướp</h3>
    <p>Ướp cá với nước mắm ngon, hành tím, đầu hành lá giã nhuyễn và <strong>mỡ heo</strong> trong ít nhất 30 phút.</p>
    <h3>3. Kỹ thuật kho "2 lửa"</h3>
    <p>Lần 1: Kho lửa lớn cho cá chín sơ rồi tắt bếp để nguội (giúp thịt đanh lại).<br>Lần 2: Kho lửa liu riu cho đến khi nước sệt lại. Thêm tiêu và ớt vào cuối cùng.</p>',
    'bi-quyet-kho-ca.jpg', 'bi-quyet-kho-ca-khong-tanh', @Poster01ID, 1, 0, '2025-11-05 09:00:00', 890
),
(
    N'5 cách đơn giản để khử mùi hôi của thịt bò',
    N'Thịt bò đôi khi có mùi hôi đặc trưng (mùi gây). Chỉ cần một chút gừng hoặc rượu trắng, bạn có thể loại bỏ hoàn toàn.',
    N'<p>Thịt bò bổ dưỡng nhưng mùi gây có thể làm giảm hương vị món ăn. Dưới đây là 5 cách xử lý:</p>
    <ul>
        <li><strong>Gừng nướng:</strong> Nướng chín củ gừng, cạo vỏ, giã nhuyễn rồi xát lên thịt, sau đó rửa sạch.</li>
        <li><strong>Rượu trắng:</strong> Ngâm thịt bò trong rượu trắng khoảng 15 phút.</li>
        <li><strong>Giấm:</strong> Rửa thịt với nước có pha chút giấm.</li>
        <li><strong>Chanh:</strong> Chà xát chanh lên miếng thịt rồi rửa lại.</li>
        <li><strong>Muối:</strong> Dùng muối hạt chà xát mạnh.</li>
    </ul>
    <p>Áp dụng các cách này, miếng bò của bạn sẽ thơm ngon hơn bội phần!</p>',
    'khu-mui-thit-bo.jpg', '5-cach-khu-mui-hoi-thit-bo', @Poster01ID, 1, 0, '2025-11-02 11:00:00', 677
),
(
    N'Mẹo chọn dứa (thơm) ngọt, nhiều nước và không bị rát lưỡi',
    N'Nhìn vào mắt dứa, màu sắc và độ cứng của vỏ có thể giúp bạn chọn được quả dứa ngon nhất.',
    N'<p>Dứa là trái cây nhiệt đới tuyệt vời. Để chọn dứa ngon, hãy chú ý:</p>
    <h3>Màu sắc</h3>
    <p>Chọn quả vàng đều từ cuống xuống đáy. Nếu còn vài đốm xanh là dứa vừa chín tới, để vài ngày sẽ ngọt lịm.</p>
    <h3>Hình dáng và Mắt dứa</h3>
    <p>Quả ngắn, bầu (hình trụ tròn) thường nhiều thịt hơn quả dài. Mắt dứa càng lớn càng tốt, chứng tỏ dứa già, chín tự nhiên.</p>
    <h3>Mùi thơm</h3>
    <p>Ngửi ở phần cuống, nếu có mùi thơm ngọt ngào là dứa ngon. Nếu mùi quá nồng như lên men là dứa đã quá chín.</p>',
    'meo-chon-dua.jpg', 'meo-chon-dua-ngot', @Poster01ID, 1, 0, '2025-10-30 14:30:00', 510
),
(
    N'Cách làm nước mắm chấm gỏi cuốn chuẩn vị Nam Bộ',
    N'Một bát nước chấm ngon quyết định 80% độ ngon của món gỏi cuốn. Công thức pha nước mắm tỏi ớt chua ngọt, sệt sệt.',
    N'<p>Gỏi cuốn ngon hay không nằm ở chén nước chấm. Ngoài tương đen, mắm nêm, thì nước mắm chua ngọt cũng rất được ưa chuộng.</p>
    <h3>Công thức "Tỷ lệ vàng"</h3>
    <ul>
        <li>1 muỗng nước mắm ngon (40 độ đạm).</li>
        <li>1 muỗng đường cát vàng.</li>
        <li>1 muỗng nước cốt chanh (hoặc giấm gạo).</li>
        <li>5 muỗng nước ấm.</li>
    </ul>
    <h3>Cách làm</h3>
    <p>Khuấy tan đường và nước trước. Thêm nước mắm và chanh nêm nếm lại cho vừa khẩu vị. Cuối cùng, thêm tỏi và ớt băm nhuyễn vào. <br><strong>Mẹo:</strong> Băm tỏi ớt (không đập dập) và cho vào sau cùng sẽ giúp tỏi ớt nổi lên mặt nước rất đẹp.</p>',
    'nuoc-mam-goi-cuon.jpg', 'cach-lam-nuoc-mam-cham-goi-cuon', @Poster01ID, 1, 0, '2025-10-25 10:15:00', 1300
),
(
    N'Tại sao nên dùng dầu hào khi xào rau muống?',
    N'Dầu hào không chỉ giúp rau muống có màu xanh mướt, bóng bẩy mà còn tăng thêm vị đậm đà cho món ăn.',
    N'<p>Bạn thắc mắc tại sao rau muống xào ngoài hàng luôn xanh bóng và giòn ngon? Bí mật nằm ở dầu hào và lửa lớn.</p>
    <h3>Công dụng của dầu hào</h3>
    <p>Dầu hào có vị mặn ngọt hài hòa và độ sánh đặc trưng. Khi xào rau, nó tạo một lớp màng bóng bao quanh cọng rau, giúp rau giữ nước, không bị khô quắt và có màu xanh đẹp mắt.</p>
    <h3>Cách xào chuẩn</h3>
    <p>Phi thơm tỏi, cho rau vào đảo nhanh tay trên lửa cực lớn. Khi rau vừa chín tới, cho 1 thìa dầu hào vào đảo đều 30 giây rồi tắt bếp ngay. Đừng xào quá lâu rau sẽ bị nhũn và đỏ.</p>',
    'rau-muong-xao-dau-hao.jpg', 'tai-sao-dung-dau-hao-xao-rau', @Poster01ID, 1, 0, '2025-10-20 18:00:00', 812
),

-- ============================
-- PHẦN 3: SỨC KHỎE (Người đăng: POSTER 02)
-- ============================
(
    N'Ăn gì để tăng cường hệ miễn dịch mùa lạnh?',
    N'Mùa lạnh đã đến, tăng cường hệ miễn dịch là rất quan trọng. Bổ sung ngay các thực phẩm giàu Vitamin C.',
    N'<p>Thời tiết giao mùa là lúc cơ thể dễ bị tấn công bởi virus cúm. Hãy xây dựng lá chắn bảo vệ sức khỏe bằng dinh dưỡng.</p>
    <h3>Thực phẩm vàng tăng đề kháng</h3>
    <ul>
        <li><strong>Trái cây có múi:</strong> Cam, quýt, bưởi chứa lượng Vitamin C khổng lồ, giúp sản sinh bạch cầu.</li>
        <li><strong>Tỏi, Gừng, Nghệ:</strong> Những kháng sinh tự nhiên chống viêm nhiễm cực tốt.</li>
        <li><strong>Sữa chua:</strong> Cung cấp lợi khuẩn Probiotic giúp đường ruột khỏe mạnh (nơi chứa 70% hệ miễn dịch).</li>
        <li><strong>Bông cải xanh:</strong> "Siêu thực phẩm" chứa vitamin A, C, E.</li>
    </ul>
    <p>Hãy bổ sung chúng vào thực đơn hàng ngày ngay hôm nay!</p>',
    'tang-mien-dich.jpg', 'an-gi-de-tang-mien-dich', @Poster02ID, 1, 0, '2025-11-01 07:00:00', 750
),
(
    N'Lợi ích tuyệt vời của dầu ô liu trong nấu ăn hàng ngày',
    N'Không chỉ tốt cho tim mạch, dầu ô liu còn giúp chống oxy hóa và cải thiện hệ tiêu hóa.',
    N'<p>Dầu ô liu được mệnh danh là "vàng lỏng" của vùng Địa Trung Hải. Dưới đây là những lợi ích và cách sử dụng chuẩn nhất:</p>
    <h3>1. Lợi ích sức khỏe</h3>
    <ul>
        <li><strong>Tốt cho tim mạch:</strong> Chứa nhiều axit béo không bão hòa đơn (Monounsaturated fats), giúp giảm cholesterol xấu.</li>
        <li><strong>Giàu chất chống oxy hóa:</strong> Vitamin E và K giúp bảo vệ tế bào, làm đẹp da.</li>
    </ul>
    <h3>2. Lưu ý khi dùng</h3>
    <p><strong>Extra Virgin (Nguyên chất):</strong> Dùng trộn salad, rưới lên món ăn đã chín. Không nên dùng chiên xào nhiệt độ cao vì dễ mất chất.<br>
    <strong>Pomace/Cooking Oil:</strong> Có thể dùng để chiên xào ở nhiệt độ vừa phải.</p>',
    'loi-ich-dau-oliu.jpg', 'loi-ich-tuyet-voi-cua-dau-oliu', @Poster02ID, 1, 0, '2025-10-22 08:00:00', 620
),
(
    N'Bản nháp: 10 Siêu thực phẩm tốt nhất cho não bộ',
    N'Các loại hạt, cá béo và rau xanh đậm là những thực phẩm hàng đầu giúp cải thiện trí nhớ.',
    N'<p><em>(Nội dung đang được biên tập bởi bộ phận nội dung...)</em></p>
    <h3>Dàn ý bài viết:</h3>
    <ul>
        <li><strong>Cá béo:</strong> Nguồn Omega-3 dồi dào xây dựng tế bào não.</li>
        <li><strong>Việt quất:</strong> Chống oxy hóa, cải thiện trí nhớ.</li>
        <li><strong>Nghệ:</strong> Curcumin giúp tế bào não mới phát triển.</li>
        <li><strong>Hạt bí ngô:</strong> Chứa Kẽm, Magie, Sắt.</li>
    </ul>
    <p>Vui lòng quay lại sau để xem bản đầy đủ.</p>',
    'thuc-pham-cho-nao.jpg', '10-sieu-thuc-pham-tot-nhat-cho-nao-bo', @Poster02ID, 0, 0, '2025-11-12 09:00:00', 0
),
(
    N'Nên ăn bao nhiêu trứng gà mỗi tuần là đủ?',
    N'Trứng là nguồn protein tuyệt vời, nhưng ăn quá nhiều có tốt không? Các chuyên gia dinh dưỡng giải đáp.',
    N'<p>Trứng gà là thực phẩm quen thuộc, giá rẻ nhưng cực kỳ bổ dưỡng (Superfood). Tuy nhiên, nhiều người lo ngại về Cholesterol trong lòng đỏ.</p>
    <h3>Lời khuyên từ chuyên gia</h3>
    <p>Theo Hiệp hội Tim mạch Hoa Kỳ, người trưởng thành khỏe mạnh có thể ăn <strong>1 quả trứng mỗi ngày</strong> (khoảng 7 quả/tuần) mà không ảnh hưởng tiêu cực đến mỡ máu.</p>
    <h3>Lưu ý</h3>
    <ul>
        <li><strong>Người bị tiểu đường/tim mạch:</strong> Nên giới hạn 3-4 lòng đỏ/tuần.</li>
        <li><strong>Lòng trắng:</strong> Có thể ăn thoải mái vì chứa nhiều Protein và không có Cholesterol.</li>
    </ul>
    <p>Cách chế biến tốt nhất là luộc hoặc chần, hạn chế chiên nhiều dầu mỡ.</p>',
    'an-trung-ga.jpg', 'nen-an-bao-nhieu-trung-ga-moi-tuan', @Poster02ID, 1, 1, '2025-10-18 07:30:00', 1430
),
(
    N'Tìm hiểu về chế độ ăn "Eat Clean" và cách bắt đầu',
    N'Eat Clean là gì? Đó là ăn thực phẩm ở dạng nguyên bản nhất, hạn chế chế biến.',
    N'<p>Eat Clean không phải là ăn kiêng kham khổ, mà là ăn sạch, ăn đủ chất. Nguyên tắc cốt lõi là:</p>
    <h3>Nguyên tắc Eat Clean</h3>
    <ul>
        <li><strong>Ưu tiên thực phẩm toàn phần (Whole foods):</strong> Ngũ cốc nguyên hạt, rau củ tươi, thịt nạc, cá, trứng.</li>
        <li><strong>Hạn chế tối đa:</strong> Đường tinh luyện, đồ đóng hộp, thức ăn nhanh, chất bảo quản.</li>
        <li><strong>Chế biến đơn giản:</strong> Luộc, hấp, áp chảo thay vì chiên ngập dầu.</li>
        <li><strong>Uống đủ nước:</strong> 2-3 lít nước mỗi ngày.</li>
    </ul>
    <p>Bắt đầu Eat Clean sẽ giúp bạn cảm thấy nhẹ nhàng, da dẻ sáng mịn và kiểm soát cân nặng hiệu quả.</p>',
    'eat-clean-la-gi.jpg', 'tim-hieu-ve-che-do-an-eat-clean', @Poster02ID, 1, 0, '2025-10-15 10:00:00', 1050
),

-- ============================
-- PHẦN 4: CÔNG THỨC (Người đăng: POSTER 03)
-- ============================
(
    N'Hướng dẫn làm món Sườn Xào Chua Ngọt bất bại',
    N'Công thức sườn xào chua ngọt chuẩn vị nhà hàng, ai ăn cũng mê. Chỉ với các nguyên liệu đơn giản tại Đông Dương Shop.',
    N'<p>Sườn xào chua ngọt là món ăn "quốc dân" đưa cơm vô cùng. Để miếng sườn mềm, thấm vị, hãy làm theo các bước sau:</p>
    <h3>Nguyên liệu</h3>
    <ul>
        <li>500g sườn non (nhiều sụn càng ngon).</li>
        <li>Ớt chuông, hành tây (tùy chọn).</li>
        <li>Sốt: Nước mắm, đường, giấm (hoặc chanh), tương cà, tương ớt.</li>
    </ul>
    <h3>Cách làm</h3>
    <p><strong>Bước 1:</strong> Luộc sơ sườn để sạch bọt. Chiên sườn vàng đều các mặt (đừng chiên khô quá).</p>
    <p><strong>Bước 2: Pha sốt tỷ lệ 4:</strong> 4 thìa nước + 3 thìa giấm + 3 thìa đường + 2 thìa mắm + 1 thìa tương cà.</p>
    <p><strong>Bước 3:</strong> Phi thơm hành tỏi, đổ sườn và sốt vào đảo lửa nhỏ đến khi sốt keo lại, bám đều quanh miếng sườn óng ả.</p>',
    'suon-xao-chua-ngot.jpg', 'huong-dan-lam-suon-xao-chua-ngot', @Poster03ID, 1, 1, '2025-10-28 11:00:00', 2100
),
(
    N'Cách nấu Bún Bò Huế đậm đà, thơm chuẩn vị',
    N'Tự tay nấu một tô bún bò Huế thơm lừng, đậm đà vị mắm ruốc và sả không hề khó như bạn nghĩ.',
    N'<p>Bún bò Huế ngon nằm ở nồi nước lèo thơm nồng mùi sả và mắm ruốc. Đây là công thức nấu nhanh gọn tại nhà:</p>
    <h3>Bí quyết nước dùng</h3>
    <ul>
        <li><strong>Hầm xương:</strong> Dùng xương ống heo và bắp bò hầm lấy nước ngọt.</li>
        <li><strong>Sả:</strong> Đập dập 5-7 cây sả thả vào nồi hầm.</li>
        <li><strong>Mắm ruốc:</strong> Hòa mắm ruốc Huế với nước lạnh, để lắng cặn rồi lấy phần nước trong đổ vào nồi. Đây là bước quan trọng nhất!</li>
        <li><strong>Sa tế:</strong> Xào hạt điều màu với sả băm, ớt băm rồi đổ vào nồi để tạo lớp dầu đỏ đẹp mắt.</li>
    </ul>
    <p>Chan nước dùng nóng hổi vào tô bún có giò heo, nạm bò, chả cua và thưởng thức kèm rau muống bào, bắp chuối.</p>',
    'cach-nau-bun-bo-hue.jpg', 'cach-nau-bun-bo-hue-chuan-vi', @Poster03ID, 1, 0, '2025-10-24 06:00:00', 1800
),
(
    N'Làm Gỏi Cuốn Tôm Thịt tại nhà đơn giản trong 20 phút',
    N'Món gỏi cuốn thanh mát, dễ ăn, là lựa chọn tuyệt vời cho bữa xế hoặc khai vị.',
    N'<p>Gỏi cuốn tôm thịt là món ăn thanh đạm, ít dầu mỡ và đầy đủ dinh dưỡng.</p>
    <h3>Chuẩn bị nguyên liệu</h3>
    <ul>
        <li><strong>Tôm:</strong> Chọn tôm sú tươi, hấp với chút rượu/bia cho đỏ, lột vỏ chẻ đôi.</li>
        <li><strong>Thịt:</strong> Ba chỉ heo luộc chín tới, thái lát mỏng.</li>
        <li><strong>Rau:</strong> Xà lách, hẹ, rau thơm, dưa leo.</li>
        <li><strong>Bún tươi & Bánh tráng.</strong></li>
    </ul>
    <h3>Cách cuốn đẹp</h3>
    <p>Làm ướt bánh tráng, xếp rau sống và bún trước, sau đó đến thịt. Gấp 2 mép bánh. Đặt tôm đỏ và lá hẹ ở phần cuối bánh tráng rồi cuốn lại. Như vậy tôm sẽ lộ ra ngoài lớp bánh tráng trông rất hấp dẫn.</p>',
    'lam-goi-cuon-tom-thit.jpg', 'lam-goi-cuon-tom-thit-20-phut', @Poster03ID, 1, 0, '2025-10-19 15:00:00', 950
),
(
    N'Bản nháp: Công thức Canh Chua Cá Lóc miền Tây',
    N'Vị chua thanh của me, vị ngọt của cá, thơm của rau ngổ... Món ăn giải nhiệt ngày hè.',
    N'<p><em>(Bài viết đang được cập nhật hình ảnh và video hướng dẫn)</em></p>
    <h3>Nguyên liệu cần có:</h3>
    <p>Cá lóc đồng, me chua vắt, dứa (thơm), cà chua, giá đỗ, bạc hà (dọc mùng), đậu bắp, rau ngổ (rau om), ngò gai.</p>
    <p>Canh chua cá lóc ăn kèm nước mắm mặn dầm ớt hiểm là đúng bài miền Tây.</p>',
    'canh-chua-ca-loc.jpg', 'cong-thuc-canh-chua-ca-loc', @Poster03ID, 0, 0, '2025-11-13 10:00:00', 0
),
(
    N'Công thức bí truyền: Thịt kho trứng nước dừa',
    N'Món thịt kho trứng (thịt kho tàu) mềm rục, màu cánh gián đẹp mắt, béo ngậy vị nước dừa.',
    N'<p>Thịt kho hột vịt là món ăn truyền thống không thể thiếu trong ngày Tết miền Nam. Để có nồi thịt ngon "thần thánh":</p>
    <h3>Bí quyết</h3>
    <ul>
        <li><strong>Chọn thịt:</strong> Ba rọi rút sườn hoặc thịt đùi (có nạc có mỡ).</li>
        <li><strong>Ướp thịt:</strong> Ướp với tỏi, ớt, đường, nước mắm. Phơi thịt ngoài nắng 30p giúp mỡ trong hơn khi kho.</li>
        <li><strong>Nước dừa:</strong> Dùng 100% nước dừa tươi để kho. Nước dừa đun lâu sẽ tự chuyển màu đỏ nâu đẹp mắt (không cần nước hàng/nước màu).</li>
        <li><strong>Không đậy nắp:</strong> Trong quá trình kho lửa nhỏ, không đậy nắp để nước kho trong và thịt không bị nát.</li>
    </ul>',
    'thit-kho-trung.jpg', 'cong-thuc-thit-kho-trung', @Poster03ID, 1, 0, '2025-10-10 11:00:00', 1600
),

-- ============================
-- PHẦN 5: SẢN PHẨM (Người đăng: POSTER 04)
-- ============================
(
    N'Rau củ Đà Lạt: Tại sao luôn tươi ngon hơn?',
    N'Khí hậu mát mẻ và thổ nhưỡng đặc biệt của Đà Lạt giúp rau củ ở đây luôn giữ được độ giòn, ngọt và tươi lâu hơn.',
    N'<p>Đà Lạt - Thành phố ngàn hoa, cũng là thủ phủ rau củ của Việt Nam. Tại Đông Dương Shop, chúng tôi tự hào cung cấp nông sản Đà Lạt chính gốc.</p>
    <h3>Điều gì làm nên sự khác biệt?</h3>
    <ul>
        <li><strong>Khí hậu:</strong> Nhiệt độ trung bình 18-21 độ C quanh năm giúp rau củ sinh trưởng tốt, ít sâu bệnh tự nhiên.</li>
        <li><strong>Thổ nhưỡng:</strong> Đất đỏ Bazan màu mỡ, giàu dinh dưỡng.</li>
        <li><strong>Quy trình:</strong> Áp dụng công nghệ cao, nhà kính, tưới nhỏ giọt Israel.</li>
    </ul>
    <p>Rau Đà Lạt tại cửa hàng được vận chuyển bằng xe lạnh ngay sau khi thu hoạch, đảm bảo đến tay khách hàng vẫn còn nguyên phấn.</p>',
    'rau-cu-da-lat.jpg', 'tai-sao-rau-cu-da-lat-tuoi-ngon', @Poster04ID, 1, 0, '2025-09-20 08:30:00', 450
),
(
    N'Phân biệt các loại Gia Vị Âu cơ bản (Rosemary, Thyme, Oregano)',
    N'Bạn hay nhầm lẫn giữa các loại lá gia vị khô? Đông Dương Shop giúp bạn phân biệt công dụng của chúng.',
    N'<p>Gia vị là linh hồn của món Âu. Tuy nhiên, các loại lá khô trông khá giống nhau. Hãy cùng phân biệt nhé:</p>
    <h3>1. Rosemary (Hương thảo)</h3>
    <p>Lá hình kim, mùi nồng, hơi hắc. Thường dùng ướp các loại thịt đỏ (bò, cừu) nướng hoặc làm bò bít tết.</p>
    <h3>2. Thyme (Cỏ xạ hương)</h3>
    <p>Lá nhỏ li ti, mùi thơm nhẹ nhàng, tinh tế hơn. Phù hợp với món hầm, súp bí đỏ, nấm xào hoặc hải sản.</p>
    <h3>3. Oregano (Kinh giới cay)</h3>
    <p>Lá tròn nhỏ, sấy khô có màu xanh đậm. Mùi hương đặc trưng của Pizza và các loại sốt cà chua mỳ Ý (Pasta).</p>',
    'gia-vi-au.jpg', 'phan-biet-gia-vi-au-rosemary-thyme', @Poster04ID, 1, 0, '2025-09-15 14:00:00', 680
),
(
    N'Đồ khô Đông Dương: Nấm hương, mộc nhĩ đã về hàng',
    N'Các loại đồ khô thiết yếu cho căn bếp như nấm hương, mộc nhĩ (nấm mèo) chất lượng cao đã có sẵn trên kệ.',
    N'<p>Đồ khô là "lương thực dự trữ" quan trọng, đặc biệt trong các dịp lễ tết.</p>
    <h3>Sản phẩm mới về</h3>
    <ul>
        <li><strong>Nấm hương rừng Sapa:</strong> Cánh nhỏ, mình dày, màu nâu sáng. Khi ngâm nở tỏa mùi thơm ngào ngạt, ăn giòn sần sật, không bị nát.</li>
        <li><strong>Mộc nhĩ (Nấm mèo):</strong> Cánh to, dày, được phơi nắng tự nhiên. Đã cắt chân sạch sẽ.</li>
    </ul>
    <p>Sản phẩm được đóng gói túi zip, hút chân không giúp bảo quản lâu dài mà không lo ẩm mốc.</p>',
    'do-kho-nam-huong.jpg', 'do-kho-nam-huong-moc-nhi-ve-hang', @Poster04ID, 1, 0, '2025-09-10 09:00:00', 320
),
(
    N'Tìm hiểu về nước mắm Phú Quốc: Đặc sản trứ danh',
    N'Điều gì làm nên tên tuổi của nước mắm Phú Quốc? Quy trình ủ chượp truyền thống tạo nên hương vị đậm đà.',
    N'<p>Nước mắm Phú Quốc không chỉ là gia vị, mà là di sản văn hóa. Tại Đông Dương Shop, chúng tôi phân phối dòng nước mắm cốt nhĩ thượng hạng.</p>
    <h3>Đặc điểm nhận biết</h3>
    <ul>
        <li><strong>Nguyên liệu:</strong> Chỉ sử dụng cá cơm than và muối biển Bà Rịa.</li>
        <li><strong>Màu sắc:</strong> Màu cánh gián đậm (nâu đỏ), trong veo.</li>
        <li><strong>Hương vị:</strong> Mặn đầu lưỡi nhưng ngọt hậu (vị đạm tự nhiên), mùi thơm dịu không bị hôi.</li>
        <li><strong>Độ đạm:</strong> Thường từ 35N đến 43N.</li>
    </ul>',
    'nuoc-mam-phu-quoc.jpg', 'tim-hieu-nuoc-mam-phu-quoc', @Poster04ID, 1, 0, '2025-09-05 10:00:00', 530
),
(
    N'Bơ Sữa và Phô Mai: Lựa chọn nào tốt cho bữa sáng?',
    N'Bơ và phô mai đều cung cấp năng lượng, nhưng loại nào lành mạnh hơn?',
    N'<p>Bữa sáng kiểu Âu thường có bánh mì ăn kèm Bơ (Butter) hoặc Phô mai (Cheese). Vậy chúng khác nhau thế nào?</p>
    <h3>So sánh</h3>
    <ul>
        <li><strong>Bơ:</strong> Thành phần chính là chất béo (80%). Cung cấp năng lượng tức thì, hương vị thơm béo. Thích hợp để phết bánh mì nướng hoặc làm bánh.</li>
        <li><strong>Phô mai:</strong> Được làm từ sữa lên men, giàu Protein và Canxi gấp nhiều lần bơ. Tốt cho xương và phát triển chiều cao.</li>
    </ul>
    <p><strong>Lời khuyên:</strong> Nếu muốn tăng cân, hãy dùng bơ. Nếu muốn bổ sung canxi và chất đạm, hãy chọn phô mai.</p>',
    'bo-sua-pho-mai.jpg', 'bo-sua-va-pho-mai-cho-bua-sang', @Poster04ID, 1, 0, '2025-09-01 07:00:00', 710
),

-- ============================
-- PHẦN 6: TỔNG HỢP (Người đăng: POSTER 05)
-- ============================
(
    N'Câu chuyện thương hiệu: Đông Dương Shop ra đời như thế nào?',
    N'Từ niềm đam mê mang đến những bữa ăn sạch, an toàn cho gia đình, Đông Dương Shop đã ra đời...',
    N'<p><strong>Khởi nguồn đam mê</strong></p>
    <p>Chúng tôi bắt đầu từ một cửa hàng nhỏ chỉ vỏn vẹn 20m2, bán các loại rau trồng tại vườn nhà. Nhận thấy nỗi lo của các bà nội trợ về thực phẩm bẩn, hóa chất tràn lan, chúng tôi quyết tâm xây dựng một hệ sinh thái thực phẩm sạch.</p>
    <h3>Sứ mệnh & Tầm nhìn</h3>
    <p>"Mang tinh hoa nông sản Việt đến từng căn bếp". Chúng tôi cam kết:</p>
    <ul>
        <li>Minh bạch nguồn gốc xuất xứ 100%.</li>
        <li>Nói không với hàng kém chất lượng.</li>
        <li>Hỗ trợ người nông dân Việt tiêu thụ nông sản với giá tốt.</li>
    </ul>
    <p>Cảm ơn quý khách đã đồng hành cùng chúng tôi suốt 5 năm qua!</p>',
    'cau-chuyen-thuong-hieu.jpg', 'cau-chuyen-thuong-hieu-dong-duong-shop', @Poster05ID, 1, 0, '2025-08-01 00:00:00', 2500
),
(
    N'Khám phá ẩm thực 3 miền tại Đông Dương Shop',
    N'Từ Phở bò Hà Nội, Bún bò Huế đến Cá kho tộ miền Nam. Tất cả nguyên liệu đều có tại đây.',
    N'<p>Ẩm thực Việt Nam là bức tranh đa dạng và đầy màu sắc. Dù bạn ở đâu, bạn cũng có thể tìm thấy hương vị quê hương tại Đông Dương Shop.</p>
    <h3>Bắc - Trung - Nam</h3>
    <ul>
        <li><strong>Miền Bắc:</strong> Tinh tế, thanh nhẹ. Chúng tôi có sấu tươi, bánh đa cua, chả cốm.</li>
        <li><strong>Miền Trung:</strong> Đậm đà, cay nồng. Có mắm nêm, hành tỏi Lý Sơn, ớt xanh.</li>
        <li><strong>Miền Nam:</strong> Ngọt ngào, dân dã. Có nước cốt dừa, bông súng, mắm cá linh.</li>
    </ul>
    <p>Hãy đến và khám phá ngay gian hàng "Hồn Việt" của chúng tôi.</p>',
    'am-thuc-3-mien.jpg', 'kham-pha-am-thuc-3-mien', @Poster05ID, 1, 0, '2025-08-10 12:00:00', 1200
),
(
    N'Top 5 loại Gia Vị không thể thiếu trong bếp Việt',
    N'Nước mắm, tỏi, ớt, hành tím, và tiêu. Đây là 5 loại gia vị làm nên linh hồn món Việt.',
    N'<p>Nếu bạn mới bắt đầu học nấu ăn, đừng lo lắng về những công thức phức tạp. Chỉ cần trong bếp có đủ 5 loại gia vị này, bạn có thể "cân" mọi món ăn:</p>
    <ol>
        <li><strong>Nước mắm:</strong> Gia vị độc tôn, dùng để nêm, ướp, chấm.</li>
        <li><strong>Hành tím:</strong> Phi thơm tạo nền tảng hương vị cho món xào, kho.</li>
        <li><strong>Tiêu đen:</strong> Vị cay ấm, khử mùi tanh cực tốt.</li>
        <li><strong>Đường/Mật mía:</strong> Cân bằng vị mặn, tạo màu đẹp.</li>
        <li><strong>Chanh/Giấm:</strong> Vị chua thanh giúp món ăn đỡ ngán.</li>
    </ol>',
    'top-5-gia-vi-viet.jpg', 'top-5-gia-vi-khong-the-thieu', @Poster05ID, 1, 0, '2025-08-15 16:00:00', 990
),
(
    N'Chương trình "Tích điểm đổi quà" chính thức khởi động',
    N'Với mỗi 100.000đ mua hàng, quý khách sẽ được tích 10 điểm. Đủ 1000 điểm đổi ngay voucher 100.000đ!',
    N'<p>Mua càng nhiều, ưu đãi càng lớn! Đông Dương Shop ra mắt chương trình khách hàng thân thiết mới.</p>
    <h3>Cơ chế tích điểm</h3>
    <ul>
        <li>Hạng Bạc: 100k = 10 điểm.</li>
        <li>Hạng Vàng: 100k = 15 điểm.</li>
        <li>Hạng Kim Cương: 100k = 20 điểm.</li>
    </ul>
    <h3>Quyền lợi đổi điểm</h3>
    <p>Điểm thưởng có thể dùng để đổi Voucher giảm giá trực tiếp, đổi quà tặng hiện vật (túi canvas, bình giữ nhiệt) hoặc quyên góp từ thiện ngay trên App.</p>',
    'tich-diem-doi-qua.jpg', 'chuong-trinh-tich-diem-doi-qua', @Poster05ID, 1, 0, '2025-08-20 08:00:00', 600
),
(
    N'Chào tháng 9: Set lẩu tiện lợi đã có mặt!',
    N'Trời se lạnh, còn gì bằng một nồi lẩu nóng hổi? Đông Dương Shop ra mắt các set lẩu Tom Yum, lẩu nấm...',
    N'<p>Cuối tuần bận rộn nhưng vẫn muốn ăn ngon tại nhà? Giải pháp là <strong>Set lẩu tiện lợi (Combo Hotpot)</strong>.</p>
    <h3>Trong set lẩu có gì?</h3>
    <ul>
        <li>Gói nước cốt lẩu cô đặc (chỉ cần pha thêm nước sôi).</li>
        <li>Thịt bò Mỹ ba chỉ, bắp hoa.</li>
        <li>Hải sản: Tôm, mực, ngao, viên thả lẩu.</li>
        <li>Rau nấm tổng hợp đã rửa sạch, cắt khúc.</li>
    </ul>
    <p><strong>Giá mở bán:</strong> Chỉ từ 199k cho set 2-3 người ăn. Tiết kiệm thời gian đi chợ và sơ chế. Mua về là nấu ngay!</p>',
    'set-lau-tien-loi.jpg', 'chao-thang-9-set-lau-tien-loi', @Poster05ID, 1, 0, '2025-08-25 17:00:00', 850
);

END TRY
BEGIN CATCH
    PRINT N'Có lỗi xảy ra khi chèn dữ liệu TinTuc: ' + ERROR_MESSAGE();
END CATCH
GO

--26.chatbox
-- 1. Bảng ChatConversations (Quản lý cuộc hội thoại)
IF OBJECT_ID('dbo.ChatConversations', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatConversations (
        ConversationId BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        UserId BIGINT NOT NULL,
        AssignedPosterId BIGINT NULL,
        HasHumanResponded BIT NOT NULL CONSTRAINT DF_ChatConv_HasHumanResponded DEFAULT(0),
        CreatedAt DATETIME NOT NULL CONSTRAINT DF_ChatConv_CreatedAt DEFAULT(GETDATE()),
        UpdatedAt DATETIME NOT NULL CONSTRAINT DF_ChatConv_UpdatedAt DEFAULT(GETDATE()),
        LastUserMessageAt DATETIME NULL,
        LastHumanMessageAt DATETIME NULL,

        -- Ràng buộc khóa ngoại tới bảng Users
        CONSTRAINT FK_ChatConv_User FOREIGN KEY (UserId) REFERENCES Users(UserID) ON DELETE CASCADE,
        CONSTRAINT FK_ChatConv_Poster FOREIGN KEY (AssignedPosterId) REFERENCES Users(UserID)
    );

    CREATE INDEX IX_ChatConv_UserId ON dbo.ChatConversations(UserId);
    CREATE INDEX IX_ChatConv_UpdatedAt ON dbo.ChatConversations(UpdatedAt);
    
END
GO

-- 2. Bảng ChatMessages (Chi tiết tin nhắn)
IF OBJECT_ID('dbo.ChatMessages', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ChatMessages (
        MessageId BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        ConversationId BIGINT NOT NULL,
        UserId BIGINT NOT NULL, 
        SenderRole NVARCHAR(20) NOT NULL, -- 'User', 'Bot', 'Support'
        PayloadJson NVARCHAR(MAX) NULL,   -- Lưu thêm metadata nếu cần
        CreatedAt DATETIME NOT NULL CONSTRAINT DF_ChatMsg_CreatedAt DEFAULT(GETDATE()),
        
        -- QUAN TRỌNG: Trỏ về bảng ChatConversations (đã chuẩn hóa tên)
        CONSTRAINT FK_ChatMsg_Conversation FOREIGN KEY (ConversationId) REFERENCES ChatConversations(ConversationId) ON DELETE CASCADE,
        CONSTRAINT FK_ChatMsg_User FOREIGN KEY (UserId) REFERENCES Users(UserID)
    );

    CREATE INDEX IX_ChatMsg_ConversationId_MessageId ON dbo.ChatMessages(ConversationId, MessageId);
END
GO


-- 3. Bảng BgHT
-- Bảng này giúp Bot "nhớ" ngữ cảnh của Conversation
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[BgHT]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[BgHT] (
        [MaBgHT] BIGINT IDENTITY(1,1) PRIMARY KEY,
        [ConversationID] BIGINT NOT NULL,              
        [DuLieuBgHT] NVARCHAR(MAX) NOT NULL,           -- JSON context (VD: {"intent": "mua_tiec", "budget": 500k})
        [NgayTao] DATETIME NOT NULL DEFAULT GETDATE(),
        
        CONSTRAINT [FK_BgHT_Conversations] FOREIGN KEY ([ConversationID]) 
            REFERENCES [dbo].[ChatConversations]([ConversationId]) ON DELETE CASCADE
    );
    
    CREATE NONCLUSTERED INDEX [IX_BgHT_ConversationID] ON [dbo].[BgHT]([ConversationID]);
END
GO

-- 4. Bảng SoThich (User Preferences)
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[SoThich]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[SoThich] (
        [MaST] BIGINT IDENTITY(1,1) PRIMARY KEY,
        [UserID] BIGINT NOT NULL, 
        
        -- Dữ liệu hành vi mua sắm
        [SPYeuThich] NVARCHAR(MAX) NULL,          -- JSON array ID sản phẩm: "[1, 5, 23]"
        [DanhMucYeuThich] NVARCHAR(500) NULL,     -- Text: "Thịt bò, Rau củ, Hải sản"
        [GiaTriTB] DECIMAL(18,2) NULL,            -- Giá trị đơn hàng trung bình
        [NgayMuaCuoi] DATETIME NULL,              -- Tính chu kỳ tái tiêu dùng
        
        -- Dữ liệu Sức khỏe & Chế độ ăn
        [TinhTrangSK] NVARCHAR(MAX) NULL,         -- JSON: ["tieu_duong", "cao_huyet_ap"]
        [HanCheChe] NVARCHAR(MAX) NULL,           -- JSON: ["an_chay", "low_carb", "khong_dau_mo"]
        
        -- Hành vi & Tần suất
        [LoaiMonYeuThich] NVARCHAR(500) NULL,     -- Ví dụ: "Món nhanh, cầu kỳ, món nhậu"
        [TanSuatMua] INT DEFAULT 7,               -- Số ngày trung bình quay lại mua
        
        [NgayTao] DATETIME NOT NULL DEFAULT GETDATE(),
        [NgayCapNhat] DATETIME NULL,
        
        -- Ràng buộc khóa ngoại tới bảng Users
        CONSTRAINT [FK_SoThich_Users] FOREIGN KEY ([UserID]) 
            REFERENCES [dbo].[Users]([UserID]) ON DELETE CASCADE
    );
    
    CREATE NONCLUSTERED INDEX [IX_SoThich_UserID] ON [dbo].[SoThich]([UserID]);
    
END
GO

-- ======================================================================================
-- PHẦN 3: DỮ LIỆU MẪU 
-- ======================================================================================
BEGIN TRY
    -- Mẫu 1: User01 (Thích thịt bò, món nhậu)
    IF NOT EXISTS (SELECT 1 FROM SoThich WHERE UserID = (SELECT UserID FROM Users WHERE Username='user01'))
    BEGIN
        INSERT INTO SoThich (UserID, SPYeuThich, DanhMucYeuThich, TinhTrangSK, HanCheChe, LoaiMonYeuThich)
        VALUES (
            (SELECT UserID FROM Users WHERE Username='user01'),
            N'[2, 23]', 
            N'Thịt bò, Gia vị',
            N'[]', 
            N'[]',
            N'Món nhậu, Món kho đậm đà'
        );
    END

    -- Mẫu 2: User04 (Healthy, Dị ứng hải sản)
    IF NOT EXISTS (SELECT 1 FROM SoThich WHERE UserID = (SELECT UserID FROM Users WHERE Username='user04'))
    BEGIN
        INSERT INTO SoThich (UserID, SPYeuThich, DanhMucYeuThich, TinhTrangSK, HanCheChe, LoaiMonYeuThich)
        VALUES (
            (SELECT UserID FROM Users WHERE Username='user04'),
            N'[53, 58]', 
            N'Rau củ, Ức gà',
            N'["di_ung_hai_san"]',
            N'["eat_clean", "low_carb"]',
            N'Món luộc, Salad, Ít dầu mỡ'
        );
    END
    
END TRY
BEGIN CATCH
    PRINT N'Lỗi thêm dữ liệu: ' + ERROR_MESSAGE();
END CATCH
GO
IF NOT EXISTS (SELECT TOP 1 1 FROM Users WHERE Username = 'chatbot')
BEGIN
    INSERT INTO Users (Username, Password, Email, RoleID, HoTen, IsActive, NgayTao)
    VALUES ('chatbot', 'bot_password_hash', 'bot@system.com', 1, N'Trợ Lý Ảo', 1, GETDATE());
END
GO




