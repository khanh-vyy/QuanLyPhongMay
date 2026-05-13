using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using QuanLyPhongMay.Models;

namespace QuanLyPhongMay.Controllers
{
    public class CauHinhPhongController : Controller
    {
        private QuanLyPhongMayEntities db = new QuanLyPhongMayEntities();

        public ActionResult Index()
        {
            return View(db.Phongs.ToList());
        }

        public ActionResult Details(string id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            Phong phong = db.Phongs.Find(id);
            if (phong == null) return HttpNotFound();
            return View(phong);
        }

        public ActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "MaPhong,TenPhong,TinhTrang,SoMay")] Phong phong)
        {
            if (ModelState.IsValid)
            {

                if (db.Phongs.Any(x => x.MaPhong == phong.MaPhong))
                {
                    ModelState.AddModelError("MaPhong", "Mã phòng này đã tồn tại! Vui lòng chọn mã khác.");
                    return View(phong);
                }

                db.Phongs.Add(phong);
                db.SaveChanges();

                TempData["Success"] = "Thêm phòng mới thành công!";
                return RedirectToAction("Index");
            }

            return View(phong);
        }

        public ActionResult Edit(string id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            Phong phong = db.Phongs.Find(id);
            if (phong == null) return HttpNotFound();
            return View(phong);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "MaPhong,TenPhong,TinhTrang,SoMay")] Phong phong)
        {
            if (ModelState.IsValid)
            {
                db.Entry(phong).State = EntityState.Modified;
                db.SaveChanges();

                // Thông báo thành công
                TempData["Success"] = "Cập nhật thông tin phòng thành công!";
                return RedirectToAction("Index");
            }
            return View(phong);
        }

        public ActionResult Delete(string id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            Phong phong = db.Phongs.Find(id);
            if (phong == null) return HttpNotFound();
            return View(phong);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(string id)
        {
            Phong phong = db.Phongs.Find(id);

            try
            {
                db.Phongs.Remove(phong);
                db.SaveChanges();
                TempData["Success"] = "Đã xóa phòng thành công!";
            }
            catch (Exception)
            {

                TempData["Error"] = "Không thể xóa phòng này vì đang có dữ liệu đăng ký mượn!";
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