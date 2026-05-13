using OfficeOpenXml;
using OfficeOpenXml.Style;
using QuanLyPhongMay.Models;
using QuanLyPhongMay.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace QuanLyPhongMay.Controllers
{
    public class PhieuDangKyController : Controller
    {
        // GET: PhieuDangKy
        QuanLyPhongMayEntities db = new QuanLyPhongMayEntities();
        public ActionResult Index()
        {
            return View();
        }
        public ActionResult DanhSachDangKy(string maGiangVien, string trangThai)
        {
            bool laAdmin = Session["QuyenTruyCap"]?.ToString() == "1";

            if (!laAdmin && string.IsNullOrEmpty(maGiangVien) && Session["MaGiangVien"] != null)
            {
                maGiangVien = Session["MaGiangVien"].ToString();
            }

            // 1. NẠP DANH SÁCH GỐC (Dùng AsNoTracking để tránh cache lỗi)
            var tatCaPhong = db.Phongs.AsNoTracking().ToList();
            ViewBag.DanhSachPhong = tatCaPhong; // Phục vụ Dropdown trong Modal

            ViewBag.DsLop = new SelectList(db.Lops.AsNoTracking().OrderBy(l => l.TenLop), "TenLop", "TenLop");

            var tatCaMonHoc = db.MonHocs.AsNoTracking().ToList();
            ViewBag.DanhSachMonHoc = new SelectList(tatCaMonHoc.OrderBy(m => m.TenMonHoc), "MaMonHoc", "TenMonHoc");
            ViewBag.MaMonHoc = ViewBag.DanhSachMonHoc;

            // 2. TRUY VẤN ĐĂNG KÝ (Bỏ .Include vì nó đang bị lỗi do khoảng trắng DB)
            var query = db.DangKiMuons.AsQueryable();

            if (!(laAdmin && string.IsNullOrEmpty(maGiangVien)))
            {
                query = query.Where(dk => dk.MaGiangVien == maGiangVien);
            }

            if (!string.IsNullOrEmpty(trangThai))
            {
                query = query.Where(dk => dk.TrangThai == trangThai);
            }

            var rawData = query.ToList();

            // 3. LOGIC HIỂN THỊ THÔNG MINH (Tự động khớp phòng bằng Trim)
            var dsDangKy = rawData.Select(x => {
                // TÌM PHÒNG: Dùng Trim() để ép khớp mã phòng
                string maPhongDK = (x.MaPhong ?? "").Trim();
                var phongThucTe = tatCaPhong.FirstOrDefault(p => p.MaPhong.Trim().Equals(maPhongDK, StringComparison.OrdinalIgnoreCase));

                // TÌM MÔN HỌC
                string maMH_Clean = (x.MaMonHoc ?? "").Trim();
                var monHoc = tatCaMonHoc.FirstOrDefault(m => m.MaMonHoc.Trim().Equals(maMH_Clean, StringComparison.OrdinalIgnoreCase));

                // TÁCH MỤC ĐÍCH
                string noiDungGoc = x.MucDich ?? "";
                string tenLopTach = "Lớp tự do";
                string mucDichTach = noiDungGoc;
                if (noiDungGoc.Contains(" - "))
                {
                    int index = noiDungGoc.IndexOf(" - ");
                    tenLopTach = noiDungGoc.Substring(0, index).Trim();
                    mucDichTach = noiDungGoc.Substring(index + 3).Trim();
                }

                return new DangKyViewModel
                {
                    MaMuon = x.MaMuon,
                    NgayMuon = x.NgayMuon,
                    MaPhong = maPhongDK,
                    TietHoc = x.TietHoc,
                    TrangThai = x.TrangThai,
                    // NẾU phongThucTe khác null thì lấy tên, không thì hiện mã phòng đã trim
                    TenPhong = phongThucTe != null ? phongThucTe.TenPhong : (string.IsNullOrEmpty(maPhongDK) ? "N/A" : "Mã: " + maPhongDK),
                    HoTenGiangVien = db.GiangViens.FirstOrDefault(g => g.MaGiangVien == x.MaGiangVien)?.HoTen,
                    TenMonHoc = monHoc != null ? monHoc.TenMonHoc : "Môn tự do",
                    TenLop = tenLopTach,
                    MucDich = mucDichTach
                };
            }).OrderByDescending(x => x.NgayMuon).ToList();

            ViewBag.MaGiangVien = maGiangVien;
            ViewBag.TenGiangVien = laAdmin && string.IsNullOrEmpty(maGiangVien) ? "Quản trị viên" : (db.GiangViens.Find(maGiangVien)?.HoTen);

            return View(dsDangKy);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DangKyMuonPhong(string PhongMayId, DateTime NgayMuon, string MaMonHoc, string TenLopChon, string MucDichSuDung, List<int> TietHoc, int SoTuan = 0)
        {
            if (Session["MaGiangVien"] == null) return Json(new { success = false, message = "Phiên đăng nhập hết hạn." });
            string maGV = Session["MaGiangVien"].ToString();

            try
            {
                // SỬA LỖI 1: Đảm bảo TietHoc không null trước khi Join
                TietHoc = TietHoc ?? new List<int>();
                string tietStr = string.Join(",", TietHoc.OrderBy(t => t));
                var tietCanKiemTra = TietHoc.Select(t => t.ToString()).ToList();

                var danhSachNgay = new List<DateTime> { NgayMuon };
                for (int i = 1; i <= SoTuan; i++) danhSachNgay.Add(NgayMuon.AddDays(7 * i));

                var lichTrung = new List<string>();
                foreach (var ngay in danhSachNgay)
                {
                    var dangKyTonTai = db.DangKiMuons
    .Where(d => d.MaPhong.Trim() == PhongMayId.Trim() && d.NgayMuon == ngay && (d.TrangThai == "Chờ duyệt" || d.TrangThai == "Đã duyệt"))
    .ToList();

                    foreach (var dk in dangKyTonTai)
                    {
                        // SỬA LỖI 2: Dùng ?.Split và ?? để tránh null ở TietHoc trong DB
                        var tietDaDK = (dk.TietHoc ?? "").Split(',').Select(t => t.Trim()).ToList();
                        var tietTrung = tietCanKiemTra.Intersect(tietDaDK).ToList();
                        if (tietTrung.Any())
                            lichTrung.Add($"Ngày {ngay:dd/MM/yyyy} trùng tiết: {string.Join(", ", tietTrung)}");
                    }
                }

                if (lichTrung.Any())
                {
                    var phongDangBanIds = db.DangKiMuons
                        .Where(d => danhSachNgay.Contains(d.NgayMuon.Value) && (d.TrangThai == "Chờ duyệt" || d.TrangThai == "Đã duyệt"))
                        .AsEnumerable()
                        .Where(d => (d.TietHoc ?? "").Split(',').Select(t => t.Trim()).Intersect(tietCanKiemTra).Any()) // Sửa null tại đây
                        .Select(d => d.MaPhong).Distinct().ToList();

                    var phongGoiY = db.Phongs
                        .Where(p => !phongDangBanIds.Contains(p.MaPhong) && p.TinhTrang == "Trống")
                        .Select(p => new { p.MaPhong, p.TenPhong }).Take(3).ToList();

                    var tietDaBan = db.DangKiMuons
                        .Where(d => d.MaPhong == PhongMayId && d.NgayMuon == NgayMuon && (d.TrangThai == "Chờ duyệt" || d.TrangThai == "Đã duyệt"))
                        .Select(d => d.TietHoc).ToList()
                        .SelectMany(s => (s ?? "").Split(',')).Select(t => int.TryParse(t.Trim(), out int val) ? val : 0).Distinct().ToList(); // Sửa parse lỗi tại đây

                    var tatCaTiet = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 };
                    var tietTrong = tatCaTiet.Except(tietDaBan).OrderBy(t => t).ToList();

                    string msg = $"<div class='text-danger'><strong>Không thể đăng ký do trùng lịch:</strong><br>{string.Join("<br>", lichTrung)}</div>";
                    if (tietTrong.Any()) msg += $"<br>💡 <b>Gợi ý:</b> Phòng này còn trống các tiết: {string.Join(", ", tietTrong)}";
                    if (phongGoiY.Any()) msg += "<br><br>🏢 <b>Phòng khác đang trống khung giờ này:</b><ul>" + string.Join("", phongGoiY.Select(p => $"<li>{p.TenPhong} ({p.MaPhong})</li>")) + "</ul>";

                    return Json(new { success = false, message = msg });
                }

                bool duocDuyetTuDong = (NgayMuon - DateTime.Now).TotalHours >= 24;
                string trangThaiMoi = duocDuyetTuDong ? "Đã duyệt" : "Chờ duyệt";

                // SỬA LỖI 3: Kiểm tra null cho TenLopChon và MucDichSuDung trước khi Replace/Trim
                string lopChon = TenLopChon ?? "Lớp tự do";
                string noiDungSach = (MucDichSuDung ?? "").Replace(lopChon + " - ", "").Trim();
                string thongTinLuu = lopChon + " - " + noiDungSach;

                foreach (var ngay in danhSachNgay)
                {
                    string maMuonMoi = SinhMaMuonTuDong();
                    var phieuMoi = new DangKiMuon
                    {
                        MaGiangVien = maGV,
                        MaPhong = PhongMayId.Trim(),
                        MaMuon = maMuonMoi,
                        NgayMuon = ngay,
                        TietHoc = tietStr,
                        MaMonHoc = MaMonHoc?.ToString().Trim(),
                        MucDich = thongTinLuu,
                        TrangThai = trangThaiMoi
                    };
                    db.DangKiMuons.Add(phieuMoi);

                    // --- THÊM ĐOẠN CODE THÔNG BÁO VÀO ĐÂY ---
                    // Chỉ thông báo cho Admin nếu phiếu ở trạng thái "Chờ duyệt"
                    if (trangThaiMoi == "Chờ duyệt")
                    {
                        db.ThongBaos.Add(new ThongBao
                        {
                            MaGiangVien = "Admin", // Admin là người nhận
                            NoiDung = $"Giảng viên {Session["TenGiangVien"]} vừa đăng ký mượn phòng {PhongMayId.Trim()} ngày {ngay:dd/MM}.",
                            NgayTao = DateTime.Now,
                            DaXem = false,
                            LoaiThongBao = "MuonPhong",
                            LinkLienKet = maMuonMoi // Mã phiếu để Admin click vào xem chi tiết
                        });
                    }
                   
                }

                db.SaveChanges(); 

                string thongBaoThanhCong = duocDuyetTuDong
                    ? "Đăng ký thành công! Yêu cầu của bạn đã được HỆ THỐNG TỰ ĐỘNG PHÊ DUYỆT."
                    : "Đăng ký thành công! Vui lòng chờ quản trị viên phê duyệt.";

                return Json(new { success = true, message = thongBaoThanhCong });
            }
            catch (Exception ex)
            {
                // Lấy lỗi sâu nhất (thường là lỗi từ SQL Server báo về)
                var dbEx = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;
                return Json(new { success = false, message = "Lỗi Database: " + dbEx });
            }
        }
        public ActionResult DuyetDangKy()
        {
            if (Session["QuyenTruyCap"]?.ToString() != "1")
            {
                return RedirectToAction("Login", "TaiKhoan");
            }

            using (var db = new QuanLyPhongMayEntities())
            {
                //Lấy danh sách TOÀN BỘ phiếu có trạng thái "Chờ duyệt"
                var dsChoDuyet = (from dk in db.DangKiMuons
                                  where dk.TrangThai == "Chờ duyệt"
                                  orderby dk.NgayMuon
                                  select new DangKyViewModel
                                  {
                                      MaMuon = dk.MaMuon,
                                      NgayMuon = dk.NgayMuon,
                                      TietHoc = dk.TietHoc,
                                      TrangThai = dk.TrangThai,
                                      TenPhong = dk.Phong.TenPhong,
                                      HoTenGiangVien = dk.GiangVien.HoTen,
                                      MucDich = dk.MucDich
                                  }).ToList();

                return View(dsChoDuyet);
            }
        }

        // POST: Xử lý nút Duyệt / Từ chối
        [HttpPost]
        public ActionResult XuLyDuyet(string maMuon, string hanhDong)
        {
            if (Session["QuyenTruyCap"]?.ToString() != "1") return RedirectToAction("Login", "TaiKhoan");

            using (var db = new QuanLyPhongMayEntities())
            {
                var phieu = db.DangKiMuons.FirstOrDefault(x => x.MaMuon == maMuon);
                if (phieu != null)
                {
                    string trangThaiTruocKhiSua = phieu.TrangThai; // Lưu lại để kiểm tra

                    if (hanhDong == "Duyet")
                    {
                        // Check trùng lịch lần cuối trước khi chốt
                        bool biTrung = db.DangKiMuons.Any(d => d.MaMuon != maMuon
                                                            && d.MaPhong == phieu.MaPhong
                                                            && d.NgayMuon == phieu.NgayMuon
                                                            && d.TrangThai == "Đã duyệt"
                                                            && d.TietHoc == phieu.TietHoc);

                        if (!biTrung)
                        {
                            phieu.TrangThai = "Đã duyệt";

                            // --- THÊM THÔNG BÁO CHO GIẢNG VIÊN ---
                            var tb = new ThongBao();
                            tb.MaGiangVien = phieu.MaGiangVien; // Người nhận là giảng viên mượn phòng
                            tb.NoiDung = "Yêu cầu mượn phòng " + phieu.MaPhong + " ngày " + phieu.NgayMuon.Value.ToString("dd/MM") + " đã được DUYỆT.";
                            tb.NgayTao = DateTime.Now;
                            tb.DaXem = false;
                            tb.LoaiThongBao = "MuonPhong";
                            tb.LinkLienKet = phieu.MaMuon; // Nhấn vào chuông sẽ nhảy tới phiếu này
                            db.ThongBaos.Add(tb);
                        }
                        else
                        {
                            TempData["Error"] = "Đã có người khác đăng ký trùng giờ này rồi!";
                            return RedirectToAction("DuyetDangKy");
                        }
                    }
                    else if (hanhDong == "TuChoi")
                    {
                        phieu.TrangThai = "Bị Từ chối";

                        // --- THÊM THÔNG BÁO TỪ CHỐI ---
                        var tb = new ThongBao();
                        tb.MaGiangVien = phieu.MaGiangVien;
                        tb.NoiDung = "Yêu cầu mượn phòng " + phieu.MaPhong + " ngày " + phieu.NgayMuon.Value.ToString("dd/MM") + " đã bị TỪ CHỐI.";
                        tb.NgayTao = DateTime.Now;
                        tb.DaXem = false;
                        tb.LoaiThongBao = "MuonPhong";
                        tb.LinkLienKet = phieu.MaMuon;
                        db.ThongBaos.Add(tb);
                    }

                    db.SaveChanges();
                }
            }
            return RedirectToAction("DuyetDangKy");
        }

        public JsonResult GetSaoChep(string maMuon)
        {
            var cu = db.DangKiMuons.FirstOrDefault(x => x.MaMuon == maMuon);
            if (cu == null) return Json(new { success = false }, JsonRequestBehavior.AllowGet);

            // Tách chuỗi mục đích
            string noiDungGoc = cu.MucDich ?? "";
            string tenLopCu = "";
            string mucDichCu = noiDungGoc;
            if (noiDungGoc.Contains(" - "))
            {
                int index = noiDungGoc.IndexOf(" - ");
                tenLopCu = noiDungGoc.Substring(0, index).Trim();
                mucDichCu = noiDungGoc.Substring(index + 3).Trim();
            }

            // Chuyển "1,2,3" thành mảng số [1, 2, 3] và dùng .Trim() cho MaPhong
            return Json(new
            {
                success = true,
                MaPhong = cu.MaPhong?.Trim(), // Quan trọng: Xóa khoảng trắng để khớp dropdown
                MaMonHoc = cu.MaMonHoc?.Trim(),
                TenLopCu = tenLopCu,
                MucDichSuDung = mucDichCu,
                NgayHienTai = DateTime.Now.ToString("yyyy-MM-dd"),
                TietHoc = string.IsNullOrEmpty(cu.TietHoc)
                          ? new List<int>()
                          : cu.TietHoc.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                      .Select(t => int.Parse(t.Trim()))
                                      .ToList()
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public ActionResult HuyDangKy(string maMuon)
        {
            try
            {
                var phieu = db.DangKiMuons.FirstOrDefault(x => x.MaMuon == maMuon);
                if (phieu == null) return Json(new { success = false, message = "Không tìm thấy phiếu." });

                // Chỉ cho phép hủy khi đang ở trạng thái Chờ duyệt
                if (phieu.TrangThai.Trim() == "Chờ duyệt")
                {
                    // Thay vì xóa (Remove), ta cập nhật trạng thái
                    phieu.TrangThai = "Đã hủy";
                    db.SaveChanges();

                    return Json(new { success = true, message = "Yêu cầu đã được chuyển sang trạng thái Đã hủy." });
                }
                return Json(new { success = false, message = "Lịch đã được duyệt hoặc từ chối, không thể hủy." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // --- PHẦN NÂNG CẤP: CHỈNH SỬA VÀ ĐỔI LỊCH ---

        // 1. Hàm lấy dữ liệu để đổ vào Modal chỉnh sửa (JSON)
        public JsonResult GetThongTinSua(string maMuon)
        {
            var phieu = db.DangKiMuons.FirstOrDefault(x => x.MaMuon == maMuon);
            if (phieu == null) return Json(new { success = false }, JsonRequestBehavior.AllowGet);

            // Tách chuỗi mục đích để lấy tên lớp và nội dung riêng (giống hàm GetSaoChep)
            string noiDungGoc = phieu.MucDich ?? "";
            string tenLopCu = "";
            string mucDichCu = noiDungGoc;
            if (noiDungGoc.Contains(" - "))
            {
                int index = noiDungGoc.IndexOf(" - ");
                tenLopCu = noiDungGoc.Substring(0, index).Trim();
                mucDichCu = noiDungGoc.Substring(index + 3).Trim();
            }

            return Json(new
            {
                success = true,
                MaMuon = phieu.MaMuon,
                MaPhong = phieu.MaPhong?.Trim(),
                MaMonHoc = phieu.MaMonHoc?.Trim(),
                TenLop = tenLopCu,
                MucDich = mucDichCu,
                NgayMuon = phieu.NgayMuon.Value.ToString("yyyy-MM-dd"),
                TietHoc = phieu.TietHoc.Split(',').Select(t => int.Parse(t.Trim())).ToList()
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        // SỬA: Đổi MaPhong thành PhongMayId cho khớp với giao diện của bạn
        public ActionResult CapNhatDangKy(string MaMuon, string PhongMayId, DateTime? NgayMuon, string MaMonHoc, string TenLopChon, string MucDichSuDung, List<int> TietHoc)
        {
            try
            {
                // 1. Kiểm tra đầu vào cơ bản
                if (string.IsNullOrEmpty(MaMuon)) return Json(new { success = false, message = "Thiếu mã phiếu!" });
                if (!NgayMuon.HasValue) return Json(new { success = false, message = "Vui lòng chọn ngày mượn!" });
                if (TietHoc == null || !TietHoc.Any()) return Json(new { success = false, message = "Vui lòng chọn tiết học!" });

                // SỬA: Kiểm tra biến PhongMayId
                if (string.IsNullOrEmpty(PhongMayId)) return Json(new { success = false, message = "Vui lòng chọn phòng máy!" });

                var phieu = db.DangKiMuons.FirstOrDefault(x => x.MaMuon == MaMuon);
                if (phieu == null) return Json(new { success = false, message = "Không tìm thấy phiếu yêu cầu!" });

                // 2. Làm sạch dữ liệu (Sử dụng PhongMayId)
                string maPSach = PhongMayId.Trim();
                string maMHSach = (MaMonHoc ?? "").Trim();
                string tietStr = string.Join(",", TietHoc.OrderBy(t => t));

                // 3. Chống lỗi Foreign Key: Kiểm tra phòng tồn tại
                var phongTonTai = db.Phongs.Any(p => p.MaPhong.Trim() == maPSach);
                if (!phongTonTai)
                    return Json(new { success = false, message = "Mã phòng '" + maPSach + "' không hợp lệ!" });

                // 4. Kiểm tra trùng lịch (Loại trừ chính nó)
                var tietMoiStrings = TietHoc.Select(t => t.ToString()).ToList();
                var lichTrung = db.DangKiMuons
                    .Where(d => d.MaMuon != MaMuon
                             && d.MaPhong.Trim() == maPSach
                             && d.NgayMuon == NgayMuon
                             && (d.TrangThai == "Chờ duyệt" || d.TrangThai == "Đã duyệt"))
                    .ToList()
                    .Any(dk => (dk.TietHoc ?? "").Split(',').Select(t => t.Trim()).Intersect(tietMoiStrings).Any());

                if (lichTrung)
                    return Json(new { success = false, message = "Khung giờ này tại phòng này đã có người đăng ký!" });

                // 5. Cập nhật thông tin
                phieu.MaPhong = maPSach;
                phieu.NgayMuon = NgayMuon;
                phieu.MaMonHoc = maMHSach;
                phieu.TietHoc = tietStr;

                // Xử lý duyệt tự động
                bool duocDuyetTuDong = (NgayMuon.Value - DateTime.Now).TotalHours >= 24;
                phieu.TrangThai = duocDuyetTuDong ? "Đã duyệt" : "Chờ duyệt";

                // Xử lý chuỗi mục đích
                string lop = TenLopChon ?? "Lớp tự do";
                string noiDungSach = (MucDichSuDung ?? "").Replace(lop + " - ", "").Trim();
                phieu.MucDich = lop + " - " + noiDungSach;

                db.Entry(phieu).State = EntityState.Modified;
                db.SaveChanges();

                return Json(new { success = true, message = "Đã cập nhật thay đổi và đổi lịch thành công!" });
            }
            catch (Exception ex)
            {
                var innerEx = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;
                return Json(new { success = false, message = "Lỗi hệ thống: " + innerEx });
            }
        }

        public ActionResult ChiTietThongKe(string maPhong, string tuNgay, string denNgay)
        {
            // 1. Kiểm tra xem maPhong có nhận được giá trị không (để debug)
            if (string.IsNullOrEmpty(maPhong))
            {
                return Content("Lỗi: Không nhận được Mã phòng từ trang Thống kê!");
            }

            // 2. Lấy dữ liệu: Bỏ qua bộ lọc ngày tháng để test trước
            // Chúng ta Trim() mã phòng để tránh lỗi thừa dấu cách trắng
            var chiTiet = db.DangKiMuons
                .Where(dk => dk.MaPhong.Trim() == maPhong.Trim() && dk.TrangThai.Contains("Đã duyệt"))
                .ToList() // Đưa về List để C# xử lý lấy Tên GV và Tên Phòng dễ hơn
                .Select(dk => new QuanLyPhongMay.ViewModels.DangKyViewModel
                {
                    MaMuon = dk.MaMuon,
                    TenPhong = dk.Phong?.TenPhong ?? "N/A",
                    NgayMuon = dk.NgayMuon,
                    TietHoc = dk.TietHoc,
                    HoTenGiangVien = dk.GiangVien?.HoTen ?? "N/A",
                    MucDich = dk.MucDich
                }).ToList();

            // 3. Gán tên phòng vào ViewBag
            var p = db.Phongs.FirstOrDefault(x => x.MaPhong.Trim() == maPhong.Trim());
            ViewBag.TenPhong = p != null ? p.TenPhong : ("Mã lỗi: " + maPhong);

            return View(chiTiet);
        }

        [HttpGet]
        public ActionResult ExportExcel(DateTime? tuNgay, DateTime? denNgay)
        {
            // 1. ĐỒNG BỘ NGÀY THÁNG: Mặc định lấy từ đầu tháng hiện tại giống hệt logic Web
            DateTime start = tuNgay ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            DateTime end = denNgay ?? DateTime.Now;

            // 2. Truy vấn dữ liệu chi tiết (Giữ nguyên các bảng cần thiết)
            var lichDaDuyet = (from dk in db.DangKiMuons
                               join gv in db.GiangViens on dk.MaGiangVien equals gv.MaGiangVien
                               join p in db.Phongs on dk.MaPhong equals p.MaPhong
                               where dk.TrangThai.Contains("Đã duyệt")
                                     && dk.NgayMuon >= start
                                     && dk.NgayMuon <= end // Lọc đúng khoảng thời gian đang xem trên Web
                               select new
                               {
                                   dk.NgayMuon,
                                   dk.TietHoc,
                                   dk.MaMonHoc,
                                   dk.MucDich,
                                   TenPhong = p.TenPhong,
                                   GiangVien = gv.HoTen
                               }).ToList();

            var tatCaMonHoc = db.MonHocs.ToList();

            // 3. Xử lý dữ liệu (Giữ nguyên các cột yêu cầu)
            var dataExport = lichDaDuyet.Select(x => {
                string tenLop = "Lớp tự do";
                if (x.MucDich != null && x.MucDich.Contains(" - "))
                {
                    tenLop = x.MucDich.Split(new string[] { " - " }, StringSplitOptions.None)[0];
                }

                var monHoc = tatCaMonHoc.FirstOrDefault(m => m.MaMonHoc.Trim().Equals(x.MaMonHoc?.Trim(), StringComparison.OrdinalIgnoreCase));
                int soTietDay = string.IsNullOrEmpty(x.TietHoc) ? 0 : x.TietHoc.Split(',').Length;

                return new
                {
                    Ngay = x.NgayMuon?.ToString("dd/MM/yyyy"),
                    Phong = x.TenPhong,
                    GV = x.GiangVien,
                    Mon = monHoc != null ? monHoc.TenMonHoc : "Môn tự do",
                    KhoaLop = tenLop,
                    SoBuoi = 1,
                    SoTiet = soTietDay
                };
            }).OrderBy(x => x.Ngay).ToList();

            // 4. Khởi tạo EPPlus
            ExcelPackage.License.SetNonCommercialPersonal("QuanLyPhongMay");
            using (var package = new OfficeOpenXml.ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Thong Ke Chi Tiet");

                // --- TIÊU ĐỀ ---
                worksheet.Cells["A1:H1"].Merge = true;
                worksheet.Cells["A1"].Value = "BÁO CÁO CHI TIẾT SỬ DỤNG PHÒNG MÁY";
                worksheet.Cells["A1"].Style.Font.Bold = true;
                worksheet.Cells["A1"].Style.Font.Size = 15;
                worksheet.Cells["A1"].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;

                // --- HEADER BẢNG (Giữ nguyên các cột yêu cầu) ---
                int row = 3;
                string[] headers = { "STT", "Ngày mượn", "Phòng máy", "Giảng viên", "Môn học", "Khoa / Lớp", "Số buổi", "Số tiết" };
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[row, i + 1].Value = headers[i];
                }

                using (var range = worksheet.Cells[row, 1, row, 8])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Font.Color.SetColor(System.Drawing.Color.White);
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(0, 123, 255));
                    range.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                }

                // --- ĐỔ DỮ LIỆU ---
                int stt = 1;
                row++;
                foreach (var item in dataExport)
                {
                    worksheet.Cells[row, 1].Value = stt++;
                    worksheet.Cells[row, 2].Value = item.Ngay;
                    worksheet.Cells[row, 3].Value = item.Phong;
                    worksheet.Cells[row, 4].Value = item.GV;
                    worksheet.Cells[row, 5].Value = item.Mon;
                    worksheet.Cells[row, 6].Value = item.KhoaLop;
                    worksheet.Cells[row, 7].Value = item.SoBuoi;
                    worksheet.Cells[row, 8].Value = item.SoTiet;

                    worksheet.Cells[row, 1].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                    worksheet.Cells[row, 7].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                    worksheet.Cells[row, 8].Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                    worksheet.Cells[row, 1, row, 8].Style.Border.Bottom.Style = OfficeOpenXml.Style.ExcelBorderStyle.Thin;
                    row++;
                }

                // --- DÒNG TỔNG CỘNG ---
                worksheet.Cells[row, 6].Value = "TỔNG CỘNG:";
                worksheet.Cells[row, 6].Style.Font.Bold = true;
                worksheet.Cells[row, 7].Formula = $"SUM(G4:G{row - 1})";
                worksheet.Cells[row, 8].Formula = $"SUM(H4:H{row - 1})";
                worksheet.Cells[row, 7, row, 8].Style.Font.Bold = true;

                worksheet.Cells.AutoFitColumns();

                var stream = new MemoryStream();
                package.SaveAs(stream);
                string fileName = $"BaoCao_ChiTiet_SuDung_{DateTime.Now:yyyyMMdd}.xlsx";
                return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
            }
        }
        public ActionResult BaoCaoHieuSuat(DateTime? tuNgay, DateTime? denNgay)
        {
            // 1. Lấy khoảng ngày lọc
            var start = tuNgay ?? new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var end = denNgay ?? DateTime.Now;

            // 2. Tính số ngày chênh lệch (Ví dụ: lọc 1 tuần thì soNgay = 7)
            double soNgay = (end - start).TotalDays + 1;
            if (soNgay <= 0) soNgay = 1;

            // 3. TÍNH LẠI ĐỊNH MỨC (QUAN TRỌNG)
            // Tại NTU, giả sử mỗi ngày phòng máy hoạt động 12 tiết
            // tongTietKhaNang = Số ngày lọc x 12 tiết
            double tongTietKhaNang = soNgay * 12;

            // 4. Lấy danh sách phiếu đã duyệt
            var lichDaDuyet = db.DangKiMuons
                .Where(x => x.TrangThai.Contains("Đã duyệt") && x.NgayMuon >= start && x.NgayMuon <= end)
                .ToList();

            var data = db.Phongs.ToList().Select(p => {
                var lichCuaPhong = lichDaDuyet.Where(l => l.MaPhong.Trim() == p.MaPhong.Trim()).ToList();

                int soBuoi = lichCuaPhong.Count;

                // Tính tổng số tiết thực tế đã sử dụng
                int tongTietDung = 0;
                foreach (var l in lichCuaPhong)
                {
                    if (!string.IsNullOrEmpty(l.TietHoc))
                    {
                        tongTietDung += l.TietHoc.Split(',').Length;
                    }
                }

                // Tỷ lệ lấp đầy = (Số tiết đã dùng / Tổng tiết định mức) * 100
                double tyLe = Math.Round((tongTietDung / tongTietKhaNang) * 100, 1);
                if (tyLe > 100) tyLe = 100; // Tránh vượt quá 100% nếu dạy tăng cường

                return new ThongKeSuDungViewModel
                {
                    TenPhong = p.TenPhong,
                    SoBuoiSuDung = soBuoi,
                    TyLeLapDay = tyLe,
                    SoTietTrong = (int)tongTietKhaNang - tongTietDung < 0 ? 0 : (int)tongTietKhaNang - tongTietDung
                };
            }).OrderByDescending(x => x.TyLeLapDay).ToList();

            ViewBag.TuNgay = start.ToString("yyyy-MM-dd");
            ViewBag.DenNgay = end.ToString("yyyy-MM-dd");
            ViewBag.DataJson = Newtonsoft.Json.JsonConvert.SerializeObject(data);

            return View(data);
        }

        private string SinhMaMuonTuDong()
        {
            // Tìm mã mượn lớn nhất bắt đầu bằng chữ 'M'
            var lastMa = db.DangKiMuons
                           .AsNoTracking()
                           .Where(m => m.MaMuon.StartsWith("M"))
                           .OrderByDescending(m => m.MaMuon)
                           .Select(m => m.MaMuon)
                           .FirstOrDefault();

            if (string.IsNullOrEmpty(lastMa))
            {
                return "M001"; // Nếu chưa có mã nào, bắt đầu từ M001
            }

            try
            {
                // Tách phần số sau chữ 'M' (Ví dụ: 'M010' -> '010')
                string numericPart = lastMa.Substring(1);
                if (int.TryParse(numericPart, out int number))
                {
                    // Tăng số lên 1 và định dạng lại thành chuỗi 3 chữ số (001, 002...)
                    return "M" + (number + 1).ToString("D3");
                }
            }
            catch
            {
                // Dự phòng trường hợp mã không đúng định dạng
            }

            return "M" + DateTime.Now.ToString("ssfff");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }

}