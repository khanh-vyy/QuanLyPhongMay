using PagedList;
using QuanLyPhongMay.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace QuanLyPhongMay.Controllers
{
    public class BaoCaoSuCoController : Controller
    {
        private QuanLyPhongMayEntities db = new QuanLyPhongMayEntities();

        // GET: BaoCaoSuCo
        public ActionResult Index(int? page, string status)
        {
            // 1. Xác định quyền và lấy dữ liệu ban đầu
            var quyen = Session["QuyenTruyCap"]?.ToString();
            var maGV = Session["MaGiangVien"]?.ToString();

            IQueryable<BaoCaoSuCo> baoCaoSuCoes = db.BaoCaoSuCoes.Include(b => b.GiangVien).Include(b => b.Phong);

            // 2. Phân quyền: Giảng viên chỉ thấy phiếu của mình, Admin thấy hết
            if (quyen != "1")
            {
                baoCaoSuCoes = baoCaoSuCoes.Where(b => b.MaGiangVien == maGV);
            }

            // 3. CODE QUAN TRỌNG: Lọc theo trạng thái từ Dropdown gửi lên
            if (!string.IsNullOrEmpty(status))
            {
                baoCaoSuCoes = baoCaoSuCoes.Where(b => b.TrangThai == status);
            }

            // 4. Sắp xếp dữ liệu mới nhất lên đầu
            baoCaoSuCoes = baoCaoSuCoes.OrderByDescending(x => x.NgayBao);

            // 5. Thiết lập phân trang
            int pageSize = 10;
            int pageNumber = (page ?? 1);

            return View(baoCaoSuCoes.ToPagedList(pageNumber, pageSize));
        }

        public ActionResult Details(int? id)
        {
            if (id == null) return RedirectToAction("Index");

            var quyen = Session["QuyenTruyCap"]?.ToString();
            var maGV = Session["MaGiangVien"]?.ToString();

            // 1. Lấy thông tin sự cố
            var baoCaoSuCo = db.BaoCaoSuCoes
                               .Include(b => b.Phong)
                               .Include(b => b.GiangVien)
                               .FirstOrDefault(b => b.MaSuCo == id);

            if (baoCaoSuCo == null) return HttpNotFound();


            if (quyen != "1" && baoCaoSuCo.MaGiangVien != maGV)
            {
                // Trả về trang lỗi hoặc quay lại danh sách
                return Content("Bạn không có quyền xem chi tiết sự cố này!");
            }

            return View(baoCaoSuCo);
        }
        // GET: BaoCaoSuCo/Create
        // GET: BaoCaoSuCo/Create
        public ActionResult Create()
        {
            // Tạo danh sách loại sự cố cố định
            var loaiSuCoList = new List<string> { "Lỗi thiết bị", "Lỗi phần mềm", "Lỗi mạng", "Khác" };
            ViewBag.LoaiSuCoList = new SelectList(loaiSuCoList);

            ViewBag.MaGiangVien = new SelectList(db.GiangViens, "MaGiangVien", "HoTen");
            ViewBag.MaPhong = new SelectList(db.Phongs, "MaPhong", "TenPhong");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "MaPhong,LoaiSuCo,MoTaChiTiet,MucDo")] BaoCaoSuCo baoCaoSuCo)
        {
            if (ModelState.IsValid)
            {
                baoCaoSuCo.MaGiangVien = Session["MaGiangVien"]?.ToString();
                baoCaoSuCo.NgayBao = DateTime.Now;
                baoCaoSuCo.TrangThai = "Chờ xử lý";

                db.BaoCaoSuCoes.Add(baoCaoSuCo);
                db.SaveChanges();

                // --- THÊM THÔNG BÁO CHO ADMIN ---
                var tb = new ThongBao();
                tb.MaGiangVien = "Admin"; // Admin sẽ nhận thông báo này
                tb.NoiDung = "Có báo cáo sự cố mới tại phòng " + baoCaoSuCo.MaPhong + " (" + baoCaoSuCo.LoaiSuCo + ")";
                tb.NgayTao = DateTime.Now;
                tb.DaXem = false;
                tb.LoaiThongBao = "SuCo";
                tb.LinkLienKet = baoCaoSuCo.MaSuCo.ToString(); // Lưu ID để click vào nhảy tới Details

                db.ThongBaos.Add(tb);
                db.SaveChanges();

                return RedirectToAction("Index");
            }

            ViewBag.MaPhong = new SelectList(db.Phongs, "MaPhong", "TenPhong", baoCaoSuCo.MaPhong);
            return View(baoCaoSuCo);
        }
        // GET: BaoCaoSuCo/Edit/5
        // GET: BaoCaoSuCo/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            BaoCaoSuCo baoCaoSuCo = db.BaoCaoSuCoes.Find(id);
            if (baoCaoSuCo == null)
            {
                return HttpNotFound();
            }


            var loaiSuCoList = new List<string> { "Lỗi thiết bị", "Lỗi phần mềm", "Lỗi mạng", "Khác" };
            ViewBag.LoaiSuCoList = new SelectList(loaiSuCoList, baoCaoSuCo.LoaiSuCo);

            var trangThaiList = new List<string> { "Chờ xử lý", "Đang sửa", "Đã khắc phục" };
            ViewBag.TrangThaiList = new SelectList(trangThaiList, baoCaoSuCo.TrangThai);


            ViewBag.MaGiangVien = new SelectList(db.GiangViens, "MaGiangVien", "HoTen", baoCaoSuCo.MaGiangVien);
            ViewBag.MaPhong = new SelectList(db.Phongs, "MaPhong", "TenPhong", baoCaoSuCo.MaPhong);

            return View(baoCaoSuCo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "MaSuCo,MaPhong,MaGiangVien,LoaiSuCo,MoTaChiTiet,MucDo,NgayBao,TrangThai,GhiChuAdmin")] BaoCaoSuCo baoCaoSuCo)
        {
            if (ModelState.IsValid)
            {
                db.Entry(baoCaoSuCo).State = EntityState.Modified;
                db.SaveChanges();

                // --- THÊM THÔNG BÁO CHO GIẢNG VIÊN ---
                // Chỉ gửi thông báo nếu Admin đổi trạng thái sang "Đã khắc phục"
                if (baoCaoSuCo.TrangThai == "Đã khắc phục")
                {
                    var tb = new ThongBao();
                    tb.MaGiangVien = baoCaoSuCo.MaGiangVien; // Gửi cho giảng viên đã báo cáo
                    tb.NoiDung = "Sự cố tại phòng " + baoCaoSuCo.MaPhong + " bạn báo cáo đã được KHẮC PHỤC.";
                    tb.NgayTao = DateTime.Now;
                    tb.DaXem = false;
                    tb.LoaiThongBao = "SuCo";
                    tb.LinkLienKet = baoCaoSuCo.MaSuCo.ToString();

                    db.ThongBaos.Add(tb);
                    db.SaveChanges();
                }

                return RedirectToAction("Index");
            }

            // Các dòng nạp lại Dropdown giữ nguyên như code cũ của Vy...
            var loaiSuCoList = new List<string> { "Lỗi thiết bị", "Lỗi phần mềm", "Lỗi mạng", "Khác" };
            ViewBag.LoaiSuCoList = new SelectList(loaiSuCoList, baoCaoSuCo.LoaiSuCo);
            var trangThaiList = new List<string> { "Chờ xử lý", "Đang sửa", "Đã khắc phục" };
            ViewBag.TrangThaiList = new SelectList(trangThaiList, baoCaoSuCo.TrangThai);
            ViewBag.MaPhong = new SelectList(db.Phongs, "MaPhong", "TenPhong", baoCaoSuCo.MaPhong);
            return View(baoCaoSuCo);
        }

        // GET: BaoCaoSuCo/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            BaoCaoSuCo baoCaoSuCo = db.BaoCaoSuCoes.Find(id);
            if (baoCaoSuCo == null)
            {
                return HttpNotFound();
            }
            return View(baoCaoSuCo);
        }

        // POST: BaoCaoSuCo/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            BaoCaoSuCo baoCaoSuCo = db.BaoCaoSuCoes.Find(id);

            if (baoCaoSuCo != null)
            {
                if (baoCaoSuCo.TrangThai == "Chờ xử lý")
                {

                    baoCaoSuCo.TrangThai = "Đã hủy";


                    db.Entry(baoCaoSuCo).State = EntityState.Modified;
                    db.SaveChanges();
                }
                else
                {
                    TempData["ErrorMessage"] = "Không thể hủy phiếu này vì Admin đang xử lý hoặc đã hoàn thành.";
                }
            }

            return RedirectToAction("Index");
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
