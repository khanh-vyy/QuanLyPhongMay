using QuanLyPhongMay.Models;
using QuanLyPhongMay.ViewModels;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Mvc;

namespace QuanLyPhongMay.Controllers
{
    public class TrangChuController : Controller
    {
        public ActionResult Index()
        {
            return View();
        }

        public ActionResult LichTuan(int? nam, int? tuan)
        {
            int currentYear = DateTime.Now.Year;
            int currentWeek = GetIso8601WeekOfYear(DateTime.Now);

            int selectedNam = nam ?? currentYear;
            int selectedTuan = tuan ?? currentWeek;

            if (selectedTuan < 1) selectedTuan = 1;
            if (selectedTuan > 53) selectedTuan = 53;

            DateTime ngayBatDau = GetMondayOfWeek(selectedNam, selectedTuan);
            DateTime ngayKetThuc = ngayBatDau.AddDays(6);

            using (var db = new QuanLyPhongMayEntities())
            {
                // ===== Load  =====
                var dsPhong = db.Phongs.OrderBy(p => p.TenPhong).ToList();

                var dsDangKy = db.DangKiMuons
                    .Include(d => d.GiangVien)
                    .Where(d => d.NgayMuon >= ngayBatDau && d.NgayMuon <= ngayKetThuc)
                    .ToList();

                var dsGiangDay = db.GiangDays
                    .Include(g => g.MonHoc)
                    .Include(g => g.Lop)
                    .Where(g => g.NamHoc == "2024-2025") 
                    .ToList();

                var ketQua = new List<LichTuanPhongViewModel>();

                foreach (var phong in dsPhong)
                {
                    var vm = new LichTuanPhongViewModel
                    {
                        MaPhong = phong.MaPhong,
                        TenPhong = phong.TenPhong,
                        NgayBatDauTuan = ngayBatDau,
                        NgayKetThucTuan = ngayKetThuc,
                        Lich = new LichTietViewModel[13][]
                    };


                    for (int i = 0; i < 13; i++)
                    {
                        vm.Lich[i] = new LichTietViewModel[7];
                        for (int j = 0; j < 7; j++)
                        {
                            vm.Lich[i][j] = new LichTietViewModel
                            {
                                IsTrong = true,
                                TrangThai = "trong"
                            };
                        }
                    }

       
                    var dangKyPhong = dsDangKy
                        .Where(d => d.MaPhong == phong.MaPhong)
                        .ToList();

                    foreach (var dk in dangKyPhong)
                    {
                        if (!dk.NgayMuon.HasValue) continue;

                        int dayIndex = (int)dk.NgayMuon.Value.DayOfWeek - 1;
                        if (dayIndex < 0) dayIndex = 6; 

                        var cacTiet = ParseTietHoc(dk.TietHoc);

                        // Tim Mon
                        var gd = dsGiangDay.FirstOrDefault(g =>
                            g.MaGiangVien == dk.MaGiangVien
                        );

                        foreach (int tiet in cacTiet)
                        {
                            if (tiet < 1 || tiet > 13) continue;

                            var cell = vm.Lich[tiet - 1][dayIndex];

                            cell.IsTrong = false;
                            cell.MaGiangVien = dk.MaGiangVien;
                            cell.HoTenGiangVien = dk.GiangVien?.HoTen ?? "";
                            cell.MonHoc = gd?.MonHoc?.TenMonHoc ?? "";
                            cell.Lop = gd?.Lop?.TenLop ?? "";
                            cell.GhiChu = dk.TietHoc ?? "";

                            string tt = (dk.TrangThai ?? "").Trim();
                            cell.TrangThai = tt == "Đã duyệt" ? "DaDuyet" : "ChuaDuyet";
                        }
                    }

                    ketQua.Add(vm);
                }

                ViewBag.Tuan = selectedTuan;
                ViewBag.Nam = selectedNam;

                return View(ketQua);
            }
        }
        public ActionResult LichPhong(string maPhong, int? tuan, int? nam)
        {
            int year = nam ?? DateTime.Now.Year;
            int week = tuan ?? GetIso8601WeekOfYear(DateTime.Now);

            DateTime monday = GetMondayOfWeek(year, week);
            DateTime sunday = monday.AddDays(6);

            // ===== LOAD DANH SÁCH PHÒNG =====
            List<SelectListItem> phongList;
            using (var db = new QuanLyPhongMayEntities())
            {
                phongList = db.Phongs
                              .OrderBy(p => p.TenPhong)
                              .Select(p => new SelectListItem
                              {
                                  Value = p.MaPhong,
                                  Text = p.TenPhong
                              })
                              .ToList();
            }

            ViewBag.PhongList = phongList;
            ViewBag.Tuan = week;
            ViewBag.Nam = year;
            ViewBag.MaPhong = maPhong ?? "";

            if (string.IsNullOrEmpty(maPhong))
            {
                ViewBag.Error = "Vui lòng chọn phòng máy để xem lịch.";
                return View();
            }

            // ===== LOAD LỊCH =====
            LichTuanPhongViewModel vm;
            using (var db = new QuanLyPhongMayEntities())
            {
                var phong = db.Phongs
                              .Where(p => p.MaPhong == maPhong)
                              .Select(p => new { p.MaPhong, p.TenPhong })
                              .FirstOrDefault();

                if (phong == null)
                {
                    ViewBag.Error = "Phòng không tồn tại.";
                    return View();
                }


                var dangKy = db.DangKiMuons
                    .Include(d => d.GiangVien)
                    .Where(d => d.MaPhong == maPhong &&
                                d.NgayMuon >= monday &&
                                d.NgayMuon <= sunday)
                    .ToList();


                var dsGiangDay = db.GiangDays
                    .Include(g => g.MonHoc)
                    .Include(g => g.Lop)
                    .ToList();

                vm = new LichTuanPhongViewModel
                {
                    MaPhong = phong.MaPhong,
                    TenPhong = phong.TenPhong,
                    NgayBatDauTuan = monday,
                    NgayKetThucTuan = sunday,
                    Lich = new LichTietViewModel[13][]
                };


                for (int i = 0; i < 13; i++)
                {
                    vm.Lich[i] = new LichTietViewModel[7];
                    for (int j = 0; j < 7; j++)
                    {
                        vm.Lich[i][j] = new LichTietViewModel { IsTrong = true, TrangThai = "trong" };
                    }
                }

 
                foreach (var dk in dangKy)
                {
                    if (!dk.NgayMuon.HasValue) continue;

                    int dayIndex = (int)dk.NgayMuon.Value.DayOfWeek - 1;
                    if (dayIndex < 0) dayIndex = 6;

                    var tietList = ParseTietHoc(dk.TietHoc);


                    var gd = dsGiangDay.FirstOrDefault(g => g.MaGiangVien == dk.MaGiangVien);

                    foreach (int t in tietList)
                    {
                        if (t < 1 || t > 13) continue;

                        vm.Lich[t - 1][dayIndex] = new LichTietViewModel
                        {
                            IsTrong = false,
                            HoTenGiangVien = dk.GiangVien?.HoTen ?? "",
                            MaGiangVien = dk.MaGiangVien,
                            TietHoc = dk.TietHoc,
                            MonHoc = gd?.MonHoc?.TenMonHoc ?? "",
                            Lop = gd?.Lop?.TenLop ?? "",
                            GhiChu = dk.TietHoc ?? "",
                            TrangThai = (dk.TrangThai ?? "").Trim() == "Đã duyệt" ? "DaDuyet" : "ChuaDuyet"
                        };
                    }
                }
            }

            ViewBag.NgayBatDau = monday;
            ViewBag.NgayKetThuc = sunday;

            return View(vm);
        }



        // ================= FUNC =================

        private static int GetIso8601WeekOfYear(DateTime time)
        {
            var day = (int)time.DayOfWeek;
            var thursday = time.AddDays(3 - (day == 0 ? 7 : day));
            var firstThursday = new DateTime(thursday.Year, 1, 4);
            while (firstThursday.DayOfWeek != DayOfWeek.Thursday)
                firstThursday = firstThursday.AddDays(1);

            return ((thursday - firstThursday).Days / 7) + 1;
        }

        private DateTime GetMondayOfWeek(int year, int weekNumber)
        {
            DateTime jan1 = new DateTime(year, 1, 1);
            int daysOffset = (int)DayOfWeek.Thursday - (int)jan1.DayOfWeek;
            DateTime firstThursday = jan1.AddDays(daysOffset);
            if (firstThursday.Year != year) firstThursday = firstThursday.AddDays(7);

            DateTime firstMonday = firstThursday.AddDays(-3);
            return firstMonday.AddDays((weekNumber - 1) * 7);
        }

        private List<int> ParseTietHoc(string tietHoc)
        {
            var result = new List<int>();
            if (string.IsNullOrWhiteSpace(tietHoc)) return result;

            var numbers = Regex.Matches(tietHoc, @"\d+")
                               .Cast<Match>()
                               .Select(m => int.Parse(m.Value))
                               .ToList();

            if (numbers.Count >= 2)
            {
                for (int i = numbers[0]; i <= numbers[1]; i++)
                    result.Add(i);
            }
            else if (numbers.Count == 1)
            {
                result.Add(numbers[0]);
            }

            return result;
        }
    }
}
