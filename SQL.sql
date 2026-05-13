
CREATE DATABASE QuanLyPhongMay;
GO

USE QuanLyPhongMay;
GO

CREATE TABLE Phong (
    MaPhong varchar(10) PRIMARY KEY,
    TenPhong nvarchar(50),
    TinhTrang nvarchar(20),
    SoMay int
);


CREATE TABLE GiangVien (
    MaGiangVien varchar(10) PRIMARY KEY,
    HoTen nvarchar(50),
    SDT varchar(15),
    GioiTinh nvarchar(10),
    Email varchar(50)
);


CREATE TABLE TaiKhoan (
    TenDangNhap varchar(20) PRIMARY KEY,
    MaGiangVien varchar(10),
    MatKhau varchar(50),
    QuyenTruyCap int,
    FOREIGN KEY (MaGiangVien) REFERENCES GiangVien(MaGiangVien)
);


CREATE TABLE Lop (
    MaLop varchar(10) PRIMARY KEY,
    TenLop nvarchar(50)
);


CREATE TABLE MonHoc (
    MaMonHoc varchar(10) PRIMARY KEY,
    TenMonHoc nvarchar(50),
    SoTC int
);


CREATE TABLE GiangDay (
    MaGiangVien varchar(10),
    MaLop varchar(10),
    MaMonHoc varchar(10),
    NamHoc varchar(15),
    HocKy int,
    PRIMARY KEY(MaGiangVien, MaLop, MaMonHoc),
    FOREIGN KEY (MaGiangVien) REFERENCES GiangVien(MaGiangVien),
    FOREIGN KEY (MaLop) REFERENCES Lop(MaLop),
    FOREIGN KEY (MaMonHoc) REFERENCES MonHoc(MaMonHoc)
);


CREATE TABLE DangKiMuon (
    MaGiangVien varchar(10),
    MaPhong varchar(10),
    MaMuon varchar(50) NOT NULL,
    NgayMuon datetime,
    TietHoc nvarchar(20),
    TrangThai nvarchar(50),
    MucDich nvarchar(300),
    PRIMARY KEY(MaMuon),
    FOREIGN KEY (MaGiangVien) REFERENCES GiangVien(MaGiangVien),
    FOREIGN KEY (MaPhong) REFERENCES Phong(MaPhong)
);

INSERT INTO Phong VALUES
('PM01', N'Phòng máy 1',  N'Trống', 40),
('PM02', N'Phòng máy 2',  N'Đang sử dụng', 35),
('PM03', N'Phòng máy 3',  N'Trống', 30),
('PM04', N'Phòng máy 4',  N'Trống', 45),
('PM05', N'Phòng máy 5',  N'Bảo trì', 25),
('PM06', N'Phòng máy 6',  N'Trống', 50),
('PM07', N'Phòng máy 7',  N'Đang sử dụng', 40),
('PM08', N'Phòng máy 8',  N'Trống', 35),
('PM09', N'Phòng máy 9',  N'Trống', 30),
('PM10', N'Phòng máy 10', N'Bảo trì', 20);


INSERT INTO GiangVien VALUES
('GV01', N'Nguyễn Văn An', '0901111111', N'Nam', 'a@ntu.edu.vn'),
('GV02', N'Trần Thị Bình',   '0902222222', N'Nữ',  'b@ntu.edu.vn'),
('GV03', N'Lê Văn Cường',     '0903333333', N'Nam', 'c@ntu.edu.vn'),
('GV04', N'Phạm Thị Dung',   '0904444444', N'Nữ',  'd@ntu.edu.vn'),
('GV05', N'Hoàng Văn Quyết',  '0905555555', N'Nam', 'e@ntu.edu.vn'),
('GV06', N'Võ Thị Hạnh',     '0906666666', N'Nữ',  'f@ntu.edu.vn'),
('GV07', N'Đặng Văn Giang',   '0907777777', N'Nam', 'g@ntu.edu.vn'),
('GV08', N'Bùi Thị Hà',    '0908888888', N'Nữ',  'h@ntu.edu.vn'),
('GV09', N'Ngô Văn Trung',    '0909999999', N'Nam', 'i@ntu.edu.vn'),
('GV10', N'Phan Thị Tuyết',   '0910000000', N'Nữ',  'k@ntu.edu.vn');


INSERT INTO TaiKhoan VALUES
('admin', NULL, '123456', 1),
('gv01', 'GV01', '123456', 0),
('gv02', 'GV02', '123456', 0),
('gv03', 'GV03', '123456', 0),
('gv04', 'GV04', '123456', 0),
('gv05', 'GV05', '123456', 0),
('gv06', 'GV06', '123456', 0),
('gv07', 'GV07', '123456', 0),
('gv08', 'GV08', '123456', 0),
('gv09', 'GV09', '123456', 0);


INSERT INTO Lop VALUES
('CNTT1', N'Công nghệ thông tin 1'),
('CNTT2', N'Công nghệ thông tin 2'),
('CNTT3', N'Công nghệ thông tin 3'),
('KTPM1', N'Kỹ thuật phần mềm 1'),
('KTPM2', N'Kỹ thuật phần mềm 2'),
('HTTT1', N'Hệ thống thông tin 1'),
('HTTT2', N'Hệ thống thông tin 2'),
('KHMT1', N'Khoa học máy tính 1'),
('KHMT2', N'Khoa học máy tính 2'),
('ATTT1', N'An toàn thông tin 1');


INSERT INTO MonHoc VALUES
('MH01', N'Lập trình C', 3),
('MH02', N'Lập trình C++', 3),
('MH03', N'Cơ sở dữ liệu', 3),
('MH04', N'Lập trình Web', 4),
('MH05', N'Mạng máy tính', 3),
('MH06', N'Hệ điều hành', 3),
('MH07', N'Cấu trúc dữ liệu', 4),
('MH08', N'Phân tích thiết kế HTTT', 3),
('MH09', N'An toàn thông tin', 3),
('MH10', N'Trí tuệ nhân tạo', 3);
INSERT INTO GiangDay VALUES
('GV01', 'CNTT1', 'MH01', '2024-2025', 1),
('GV02', 'CNTT2', 'MH02', '2024-2025', 1),
('GV03', 'CNTT3', 'MH03', '2024-2025', 1),
('GV04', 'KTPM1', 'MH04', '2024-2025', 2),
('GV05', 'KTPM2', 'MH05', '2024-2025', 2),
('GV06', 'HTTT1', 'MH06', '2024-2025', 1),
('GV07', 'HTTT2', 'MH07', '2024-2025', 2),
('GV08', 'KHMT1', 'MH08', '2024-2025', 1),
('GV09', 'KHMT2', 'MH09', '2024-2025', 2),
('GV10','ATTT1', 'MH10','2024-2025', 1);

INSERT INTO DangKiMuon VALUES
('GV01','PM01','M001','2025-01-05',N'1,2,3',N'Chờ duyệt', N'Thực hành môn Lập trình C'),
('GV02','PM02','M002','2025-01-06',N'4,5,6',N'Đã duyệt',  N'Thực hành môn C++'),
('GV03','PM03','M003','2025-01-07',N'7,8,9',N'Từ chối',   N'Học bù cơ sở dữ liệu'),
('GV04','PM04','M004','2025-01-08',N'1,2,3',N'Chờ duyệt', N'Thực hành lập trình Web'),
('GV05','PM05','M005','2025-01-09',N'4,5,6',N'Đã duyệt',  N'Học mạng máy tính'),
('GV06','PM06','M006','2025-01-10',N'7,8,9',N'Chờ duyệt', N'Học hệ điều hành'),
('GV07','PM07','M007','2025-01-11',N'1,2,3',N'Đã duyệt',  N'Thực hành CTDL'),
('GV08','PM08','M008','2025-01-12',N'4,5,6',N'Từ chối',   N'Phân tích hệ thống'),
('GV09','PM09','M009','2025-01-13',N'7,8,9',N'Chờ duyệt', N'An toàn thông tin'),
('GV10','PM10','M010','2025-01-14',N'1,2,3',N'Đã duyệt',  N'Trí tuệ nhân tạo');


