using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace QuanLyPhongMay.Services
{
    public class HuggingFaceService
    {
        public async Task<string> AskAsync(string question, string context = "")
        {
            using (var client = new HttpClient())
            {
               

                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                string prompt = string.IsNullOrEmpty(context)
                    ? $"<|system|>\nBạn là trợ lý ảo quản lý phòng máy trường đại học. Trả lời ngắn gọn, lịch sự bằng tiếng Việt.\n<|user|>\n{question}\n<|assistant|>"
                    : $"<|system|>\nBạn là trợ lý ảo quản lý phòng máy. Hãy trả lời dựa trên thông tin sau:\n{context}\n<|user|>\n{question}\n<|assistant|>";

                var requestBody = new
                {
                    inputs = prompt,
                    parameters = new
                    {
                        max_new_tokens = 500, 
                        temperature = 0.1,    
                        return_full_text = false
                    }
                };

                var content = new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json");
                string modelId = "HuggingFaceH4/zephyr-7b-beta";
                string url = $"https://router.huggingface.co/hf-inference/models/{modelId}";

                var response = await client.PostAsync(url, content);
                var resultStr = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    
                    if (response.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
                    {
                        return "Model đang khởi động (Loading)... Vui lòng đợi 30 giây và hỏi lại!";
                    }
                    return $"Lỗi kết nối AI ({response.StatusCode}): {resultStr}";
                }

                try
                {
                    dynamic resultJson = JsonConvert.DeserializeObject(resultStr);
                    string generated = resultJson[0]?.generated_text?.ToString();

                    generated = generated.Replace("<|assistant|>", "").Trim();

                    return string.IsNullOrWhiteSpace(generated) ? "AI không phản hồi." : generated;
                }
                catch
                {
                    return $"Lỗi đọc dữ liệu: {resultStr}";
                }
            }
        }
    }
}