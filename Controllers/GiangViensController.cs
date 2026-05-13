using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using QuanLyPhongMay.Models;
using QuanLyPhongMay.ViewModels;

namespace QuanLyPhongMay.Controllers
{
    public class GiangViensController : Controller
    {
        private QuanLyPhongMayEntities db = new QuanLyPhongMayEntities();

        // 1. DANH SÁCH GIẢNG VIÊN
        public ActionResult Index()
        {
            if (Session["QuyenTruyCap"]?.ToString() != "1")
                return RedirectToAction("Login", "TaiKhoan");

            var dsGiangVien = (from gv in db.GiangViens
                               select new GiangVienViewModel
                               {
                                   MaGiangVien = gv.MaGiangVien,
                                   HoTen = gv.HoTen,
                                   Email = gv.Email,
                                   SDT = gv.SDT,
                                   TenLopHienTai = gv.GiangDays.FirstOrDefault() != null
                                                   ? gv.GiangDays.FirstOrDefault().Lop.TenLop
                                                   : "Chưa phân lớp"
                               }).ToList();

            ViewBag.MaLop = new SelectList(db.Lops, "MaLop", "TenLop");
            return View(dsGiangVien);
        }

        // 2. CHI TIẾT GIẢNG VIÊN
        public ActionResult Details(string id)
        {
            if (string.IsNullOrEmpty(id)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            GiangVien gv = db.GiangViens.Find(id);
            if (gv == null) return HttpNotFound();

            return View(gv);
        }

        // 3. THÊM MỚI (GET)
        public ActionResult Create()
        {
            // Tính mã tự tăng (Vy đã có logic này, mình nhắc lại để đảm bảo đúng tên ViewBag)
            var lastGV = db.GiangViens.ToList()
                           .Select(g => new { Id = int.TryParse(g.MaGiangVien?.Replace("GV", ""), out int n) ? n : 0 })
                           .OrderByDescending(x => x.Id).FirstOrDefault();
            int nextId = (lastGV != null) ? lastGV.Id + 1 : 1;
            ViewBag.AutoMaGV = "GV" + nextId.ToString("D2");

            // LẤY DANH SÁCH LỚP ĐỂ HIỆN TRÊN DROPDOWNLIST
            ViewBag.MaLop = new SelectList(db.Lops, "MaLop", "TenLop");

            return View();
        }

        // 4. THÊM MỚI (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        // Bước 1: Thêm "GioiTinh" vào danh sách Bind Include
        public ActionResult Create([Bind(Include = "MaGiangVien,HoTen,Email,SDT,GioiTinh")] GiangVien gv, string MaLop)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    gv.MaGiangVien = gv.MaGiangVien?.Trim();
                    gv.HoTen = gv.HoTen?.Trim();

                    db.GiangViens.Add(gv);

                    db.TaiKhoans.Add(new TaiKhoan
                    {
                        TenDangNhap = gv.MaGiangVien.Trim(),
                        MatKhau = "123456",
                        MaGiangVien = gv.MaGiangVien,
                        QuyenTruyCap = 0
                    });

                    if (!string.IsNullOrEmpty(MaLop))
                    {
                        db.GiangDays.Add(new GiangDay
                        {
                            MaGiangVien = gv.MaGiangVien,
                            MaLop = MaLop,
                            MaMonHoc = db.MonHocs.FirstOrDefault()?.MaMonHoc
                        });
                    }

                    db.SaveChanges();
                    TempData["Success"] = "Thêm giảng viên thành công!";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi hệ thống: " + ex.Message);
                }
            }

            ViewBag.MaLop = new SelectList(db.Lops, "MaLop", "TenLop");
            return View(gv);
        }
        // 5. CẬP NHẬT (GET)
        public ActionResult Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            GiangVien gv = db.GiangViens.Find(id);
            if (gv == null) return HttpNotFound();

            return View(gv);
        }

        // 6. CẬP NHẬT (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "MaGiangVien,HoTen,Email,SDT")] GiangVien gv)
        {
            if (ModelState.IsValid)
            {
                db.Entry(gv).State = EntityState.Modified;
                db.SaveChanges();
                TempData["Success"] = "Cập nhật thông tin thành công!";
                return RedirectToAction("Index");
            }
            return View(gv);
        }

        // 7. XÓA (GET)
        public ActionResult Delete(string id)
        {
            if (string.IsNullOrEmpty(id)) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            GiangVien gv = db.GiangViens.Find(id);
            if (gv == null) return HttpNotFound();

            return View(gv);
        }

        // 8. XÓA (POST)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(string id)
        {
            GiangVien gv = db.GiangViens.Find(id);
            if (gv == null) return HttpNotFound();

            try
            {
                // Xóa lịch dạy
                var lichDay = db.GiangDays.Where(x => x.MaGiangVien == id).ToList();
                db.GiangDays.RemoveRange(lichDay);

                // Xóa tài khoản
                var taiKhoan = db.TaiKhoans.Where(x => x.MaGiangVien == id).ToList();
                db.TaiKhoans.RemoveRange(taiKhoan);

                db.GiangViens.Remove(gv);
                db.SaveChanges();
                TempData["Success"] = "Đã xóa giảng viên thành công!";
            }
            catch (Exception)
            {
                TempData["Error"] = "Không thể xóa giảng viên này!";
            }
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) db.Dispose();
            base.Dispose(disposing);
        }
    }
}