using QuanLyPhongMay.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace QuanLyPhongMay.Controllers
{
    public class TaiKhoanController : Controller
    {
        QuanLyPhongMayEntities db = new QuanLyPhongMayEntities();

        // GET: Admin/TaiKhoanAdmin/Login
        [HttpGet]
        public ActionResult Login()
        {
            if (Session["TenDangNhap"] != null &&
                (Session["QuyenTruyCap"]?.ToString() == "1" || Session["QuyenTruyCap"]?.ToString() == "2"))
            {
                return RedirectToAction("LichTuan", "TrangChu");
            }

            return View();
        }

        // POST: Admin/TaiKhoanAdmin/Login
        [HttpPost]
        public ActionResult Login(TaiKhoan tk)
        {
            // 1. Kiểm tra đầu vào cơ bản
            if (tk == null || string.IsNullOrEmpty(tk.TenDangNhap) || string.IsNullOrEmpty(tk.MatKhau))
            {
                ViewBag.Error = "Vui lòng nhập tên đăng nhập và mật khẩu.";
                return View(tk);
            }

            // 2. Tìm tài khoản (Xóa khoảng trắng, không phân biệt hoa thường)
            string userIn = tk.TenDangNhap.Trim().ToLower();
            string passIn = tk.MatKhau.Trim();

            var user = db.TaiKhoans.FirstOrDefault(x =>
                x.TenDangNhap.Trim().ToLower() == userIn &&
                x.MatKhau.Trim() == passIn &&
                (x.QuyenTruyCap == 0 || x.QuyenTruyCap == 1)
            );

            if (user != null)
            {
                // 3. Xóa Session cũ trước khi tạo Session mới cho chắc chắn
                Session.Clear();

                // 4. Gán Session mới
                Session["TenDangNhap"] = user.TenDangNhap.Trim();
                Session["QuyenTruyCap"] = user.QuyenTruyCap.ToString();
                Session["MaGiangVien"] = user.MaGiangVien;

                // Tìm tên hiển thị
                var gv = db.GiangViens.FirstOrDefault(x => x.MaGiangVien == user.MaGiangVien);
                if (gv != null)
                {
                    Session["TenGiangVien"] = gv.HoTen;
                }
                else if (user.QuyenTruyCap == 1)
                {
                    Session["TenGiangVien"] = "Quản trị viên";
                }


                return RedirectToAction("LichTuan", "TrangChu");
            }

            // 6. Nếu sai thông tin
            ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không đúng";
            return View(tk);
        }

        // GET: Admin/TaiKhoanAdmin/Logout
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login", "TaiKhoan");
        }

        [HttpGet]
        public ActionResult QuenMatKhau()
        {
            return View();
        }

        // POST: Kiểm tra thông tin trước khi cho đổi mật khẩu
        [HttpPost]
        public ActionResult QuenMatKhau(string TenDangNhap, string Email, string MatKhauMoi, string NhapLaiMatKhau)
        {
            // Kiểm tra tài khoản có khớp với Email không
            var user = db.TaiKhoans.FirstOrDefault(x => x.TenDangNhap == TenDangNhap && x.GiangVien.Email == Email);

            if (user == null)
            {
                ViewBag.Error = "Tên đăng nhập hoặc Email không chính xác.";
                return View();
            }

            // Nếu người dùng đã nhập mật khẩu mới (tức là đang ở bước 2)
            if (!string.IsNullOrEmpty(MatKhauMoi))
            {
                if (MatKhauMoi != NhapLaiMatKhau)
                {
                    ViewBag.Error = "Mật khẩu nhập lại không khớp.";
                    ViewBag.ShowReset = true; // Để View biết là vẫn hiện ô nhập mật khẩu
                    return View();
                }

                // Cập nhật mật khẩu theo ý người dùng
                user.MatKhau = MatKhauMoi;
                db.SaveChanges();

                ViewBag.Success = "Đổi mật khẩu thành công! Vui lòng đăng nhập lại.";
                return View();
            }

            // Nếu thông tin đúng nhưng chưa nhập mật khẩu mới, hiện form nhập mật khẩu
            ViewBag.ShowReset = true;
            ViewBag.TenDangNhap = TenDangNhap;
            ViewBag.Email = Email;
            return View();
        }

        [HttpGet]
        public JsonResult GetProfile()
        {
            string maGV = Session["MaGiangVien"]?.ToString();
            string quyen = Session["QuyenTruyCap"]?.ToString();

            // 1. Lấy thông tin từ bảng giảng viên
            var user = db.GiangViens.FirstOrDefault(x => x.MaGiangVien == maGV);

            // 2. Nếu là Admin và không có trong bảng GiangVien, lấy tạm thông tin từ bảng TaiKhoan
            if (user == null && quyen == "1")
            {
                string tenDN = Session["TenDangNhap"]?.ToString();
                var tkAdmin = db.TaiKhoans.FirstOrDefault(x => x.TenDangNhap == tenDN);
                return Json(new
                {
                    success = true,
                    HoTen = "Quản trị viên",
                    SDT = "N/A",
                    Email = "admin@ntu.edu.vn", // Hoặc lấy từ tkAdmin nếu có
                    Khoa = "Hệ thống"
                }, JsonRequestBehavior.AllowGet);
            }

            if (user == null) return Json(new { success = false }, JsonRequestBehavior.AllowGet);

            // Logic lấy ngành cho Giảng viên giữ nguyên
            string nganh = "Ban Quản lý / Admin";
            if (quyen != "1")
            {
                var lop = (from gd in db.GiangDays
                           join l in db.Lops on gd.MaLop equals l.MaLop
                           where gd.MaGiangVien == maGV
                           select l.TenLop).FirstOrDefault();
                nganh = lop ?? "Chưa phân lớp";
            }

            return Json(new
            {
                success = true,
                HoTen = user.HoTen,
                SDT = user.SDT,
                Email = user.Email,
                Khoa = nganh
            }, JsonRequestBehavior.AllowGet);
        }
        [HttpPost]
        public JsonResult UpdateProfile(string HoTen, string SDT, string Email)
        {
            string maGV = Session["MaGiangVien"]?.ToString();
            string tenDN = Session["TenDangNhap"]?.ToString();

            var gv = db.GiangViens.FirstOrDefault(x => x.MaGiangVien == maGV);
            if (gv != null)
            {
                gv.HoTen = HoTen;
                gv.SDT = SDT;
                gv.Email = Email;
                db.SaveChanges();
                Session["TenGiangVien"] = HoTen;
                return Json(new { success = true, message = "Cập nhật thành công!" });
            }

            if (Session["QuyenTruyCap"]?.ToString() == "1")
            {
                Session["TenGiangVien"] = HoTen; 
                return Json(new { success = true, message = "Cập nhật tên hiển thị Admin thành công!" });
            }

            return Json(new { success = false, message = "Không tìm thấy thông tin tài khoản!" });
        }

        [HttpGet]
        public JsonResult LayThongBaoChuaDoc()
        {
            string quyen = Session["QuyenTruyCap"]?.ToString();
            string maGV = Session["MaGiangVien"]?.ToString()?.Trim();
            string maHienTai = (quyen == "1") ? "Admin" : maGV;

            if (string.IsNullOrEmpty(maHienTai))
                return Json(new { count = 0 }, JsonRequestBehavior.AllowGet);

            // Dùng AsEnumerable() để kéo dữ liệu về bộ nhớ xử lý Trim() cho chính xác
            var list = db.ThongBaos.AsEnumerable()
                         .Where(x => x.MaGiangVien.Trim().Equals(maHienTai, StringComparison.OrdinalIgnoreCase)
                                && x.DaXem == false)
                         .OrderByDescending(x => x.NgayTao)
                         .ToList();

            return Json(new
            {
                count = list.Count,
                items = list.Select(x => new {
                    x.NoiDung,
                    Ngay = x.NgayTao.HasValue ? x.NgayTao.Value.ToString("dd/MM HH:mm") : "",
                    x.LoaiThongBao,
                    x.LinkLienKet // Lấy thêm cột này để biết ID là bao nhiêu
                })
            }, JsonRequestBehavior.AllowGet);
        }

        // 2. Hàm đánh dấu đã xem khi nhấn vào chuông
        [HttpPost]
        public JsonResult DanhDauDaXem()
        {
            string quyen = Session["QuyenTruyCap"]?.ToString();
            string maGV = Session["MaGiangVien"]?.ToString()?.Trim();
            string maHienTai = (quyen == "1") ? "Admin" : maGV;

            if (string.IsNullOrEmpty(maHienTai)) return Json(new { success = false });

            // Dùng Trim() trong câu truy vấn
            var thongBaoChuaXem = db.ThongBaos
                                    .Where(x => x.MaGiangVien.Trim() == maHienTai && x.DaXem == false)
                                    .ToList();

            foreach (var item in thongBaoChuaXem)
            {
                item.DaXem = true;
            }
            db.SaveChanges();

            return Json(new { success = true });
        }

    }
}