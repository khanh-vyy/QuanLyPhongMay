using QuanLyPhongMay.Models;
using System;
using System.Threading.Tasks;
using System.Web.Mvc;
using System.Linq;
using QuanLyPhongMay.Services;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System.Net.Http;
using System.Text;

namespace QuanLyPhongMay.Controllers.Api
{
    public class PhongAIController : Controller
    {
        private readonly QuanLyPhongMayEntities db = new QuanLyPhongMayEntities();
        public class HuggingFaceService
        {
            // Thay bằng Token của bạn lấy từ https://huggingface.co/settings/tokens
            private readonly string _apiKey = "hf_xxxxxxxxxxxxxxxxxxxxxxxxxxxx";

            // Sử dụng mô hình hỗ trợ tiếng Việt hoặc mô hình to như Google Gemma / Llama 3
            private readonly string _modelEndpoint = "https://api-inference.huggingface.co/models/google/gemma-7b-it";

            public async Task<string> AskAsync(string question, string context)
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");

                    // Prompt Engineering: Gộp ngữ cảnh và câu hỏi để AI hiểu
                    // Lưu ý: Context không được quá dài (giới hạn token)
                    var prompt = $"Dựa vào dữ liệu lịch phòng máy sau đây: {context}. \n\nHãy trả lời câu hỏi: {question}";

                    var requestBody = new
                    {
                        inputs = prompt,
                        parameters = new
                        {
                            max_new_tokens = 200, // Độ dài câu trả lời
                            return_full_text = false,
                            temperature = 0.5 // Độ sáng tạo (0.1: chính xác, 1.0: ngẫu nhiên)
                        }
                    };

                    var content = new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json");

                    try
                    {
                        var response = await client.PostAsync(_modelEndpoint, content);
                        var responseString = await response.Content.ReadAsStringAsync();

                        if (!response.IsSuccessStatusCode)
                        {
                            return "AI đang bận hoặc lỗi kết nối. Vui lòng thử lại sau.";
                        }

                        // Parse JSON trả về từ Hugging Face (Thường là mảng objects)
                        var jsonArray = JArray.Parse(responseString);
                        string generatedText = jsonArray[0]["generated_text"]?.ToString();

                        return generatedText ?? "Không tìm thấy câu trả lời.";
                    }
                    catch (Exception ex)
                    {
                        return "Lỗi hệ thống AI: " + ex.Message;
                    }
                }
            }
        }
        [HttpGet]
        public async Task<JsonResult> TraLoi(string cauHoi)
        {
            if (string.IsNullOrWhiteSpace(cauHoi))
                return Json(new { answer = "Bạn chưa nhập câu hỏi!" }, JsonRequestBehavior.AllowGet);

            try
            {
                // 1. LẤY DỮ LIỆU THÔNG MINH (JOIN CÁC BẢNG)
                var query = from dk in db.DangKiMuons
                            join gv in db.GiangViens on dk.MaGiangVien equals gv.MaGiangVien
                            join p in db.Phongs on dk.MaPhong equals p.MaPhong

                            where dk.NgayMuon >= DateTime.Today
                               && (dk.TrangThai == "Chờ duyệt" || dk.TrangThai == "Đã duyệt")
                            select new
                            {
                                TenGV = gv.HoTen,
                                MaPhong = dk.MaPhong,
                                TenPhong = p.TenPhong,
                                Ngay = dk.NgayMuon,
                                Tiet = dk.TietHoc,
                                TrangThai = dk.TrangThai,
                                MucDich = dk.MucDich
                            };

                var dataList = query.Take(20).ToList();

                List<string> sentences = new List<string>();

                if (dataList.Count == 0)
                {
                    sentences.Add("Hiện tại không có lịch đăng ký nào sắp tới.");
                }
                else
                {
                    foreach (var item in dataList)
                    {
                        string ngayStr = item.Ngay.HasValue ? item.Ngay.Value.ToString("dd/MM/yyyy") : "N/A";
                        string sentence = $"- Ngày {ngayStr}: Giảng viên {item.TenGV} đăng ký {item.TenPhong} ({item.MaPhong}) cho tiết {item.Tiet}. Mục đích: {item.MucDich}. Trạng thái: {item.TrangThai}.";
                        sentences.Add(sentence);
                    }
                }

                var phongBaoTri = db.Phongs.Where(p => p.TinhTrang == "Bảo trì").Select(p => p.TenPhong).ToList();
                if (phongBaoTri.Count > 0)
                {
                    sentences.Add($"Lưu ý: Các phòng đang bảo trì gồm: {string.Join(", ", phongBaoTri)}.");
                }

                string context = string.Join("\n", sentences);

                // 2. GỌI SERVICE AI
                var hfService = new HuggingFaceService();
                string answer = await hfService.AskAsync(cauHoi, context);

                return Json(new { answer }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { answer = "Hệ thống đang bận, vui lòng thử lại sau. Lỗi: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }
    }
}