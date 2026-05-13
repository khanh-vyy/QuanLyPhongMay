using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace QuanLyPhongMay.ViewModels
{
    public class DangKyViewModel
    {
        public string MaMuon { get; set; }
        public DateTime? NgayMuon { get; set; }
        public string TietHoc { get; set; }
        public string TrangThai { get; set; }     
        public string TenPhong { get; set; }
        public string TenLop { get; set; }
        public string TenMonHoc { get; set; }
        public string HoTenGiangVien { get; set; }
        public string MucDich { get; set; }

        public string MaPhong { get; set; }
    }
}