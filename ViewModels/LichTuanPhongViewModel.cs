using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QuanLyPhongMay.ViewModels
{
    public class LichTuanPhongViewModel
    {
        public string MaPhong { get; set; }
        public string TenPhong { get; set; }
        public DateTime NgayBatDauTuan { get; set; } 
        public DateTime NgayKetThucTuan { get; set; } 

        public LichTietViewModel[][] Lich { get; set; } 
    }
    public class LichTietViewModel
    {
        public string MaGiangVien { get; set; }
        public string HoTenGiangVien { get; set; }
        public string MonHoc { get; set; }
        public string Lop { get; set; }
        public string GhiChu { get; set; } 
        public string TrangThai { get; set; }
        public string TietHoc { get; set; }
        public bool IsTrong { get; set; } = true;
    }
}