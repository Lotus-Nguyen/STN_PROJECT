using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using QLCT.DTO;

namespace QLCT.Web.Services
{
    public class ApiService
    {
        private readonly HttpClient _http;

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiService(HttpClient http, IHttpContextAccessor httpContextAccessor)
        {
            _http = http;
            var session = httpContextAccessor.HttpContext?.Session;
            if (session != null)
            {
                var token = SessionHelper.GetToken(session);
                if (!string.IsNullOrWhiteSpace(token))
                {
                    _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }
            }
        }

        // B1 (AC-07) + Mục 1.2: Kiểm tra phiên đăng nhập trực tiếp từ JWT Bearer Token
        public async Task<(bool DaKiemTra, bool HopLe, string? LyDo)> KiemTraPhienAsync(int maNd, int phienBan)
        {
            try
            {
                var response = await _http.GetAsync("api/NguoiDung/kiem-tra-phien");
                string content = await response.Content.ReadAsStringAsync();

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return (true, false, LayThongBao(content, "Phiên đăng nhập đã hết hạn hoặc bị thu hồi."));
                }

                if (response.IsSuccessStatusCode)
                {
                    var dto = GiaiMaDuLieu<KiemTraPhienResponseDTO>(content);
                    if (dto != null && !dto.HopLe)
                        return (true, false, dto.ThongBao);
                    return (true, true, null);
                }

                return (false, true, null);
            }
            catch
            {
                return (false, true, null);
            }
        }

        // Giải mã payload theo chuẩn thống nhất { data, meta, errorCode, message, fieldErrors } (kèm fallback đọc thẳng JSON gốc)
        private static T? GiaiMaDuLieu<T>(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return default;

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("data", out var dataElem))
            {
                if (dataElem.ValueKind == JsonValueKind.Null || dataElem.ValueKind == JsonValueKind.Undefined)
                    return default;
                return JsonSerializer.Deserialize<T>(dataElem.GetRawText(), _jsonOptions);
            }

            return JsonSerializer.Deserialize<T>(json, _jsonOptions);
        }

        // Trích xuất thông báo tiếng Việt từ JSON chuẩn { message, fieldErrors, errorCode }
        private static string LayThongBao(string json, string macDinh)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                string? baseMessage = null;
                if (root.TryGetProperty("message", out var msgElem))
                    baseMessage = msgElem.GetString();

                // Đọc fieldErrors (chuẩn Mục 1.2) hoặc errors (ASP.NET ValidationProblemDetails)
                JsonElement errObj = default;
                bool hasErrObj = (root.TryGetProperty("fieldErrors", out errObj) && errObj.ValueKind == JsonValueKind.Object)
                    || (root.TryGetProperty("errors", out errObj) && errObj.ValueKind == JsonValueKind.Object);

                if (hasErrObj)
                {
                    var chiTiet = new List<string>();
                    foreach (var prop in errObj.EnumerateObject())
                    {
                        if (prop.Value.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in prop.Value.EnumerateArray())
                            {
                                string? err = item.GetString();
                                if (!string.IsNullOrWhiteSpace(err))
                                    chiTiet.Add($"{prop.Name}: {err}");
                            }
                        }
                    }

                    if (chiTiet.Count > 0)
                    {
                        string prefix = string.IsNullOrWhiteSpace(baseMessage) ? "Dữ liệu không hợp lệ" : baseMessage;
                        return $"{prefix} — {string.Join(" | ", chiTiet)}";
                    }
                }

                if (!string.IsNullOrWhiteSpace(baseMessage))
                    return baseMessage;

                if (root.TryGetProperty("title", out var titleElem))
                {
                    string? title = titleElem.GetString();
                    if (!string.IsNullOrWhiteSpace(title))
                        return title;
                }
            }
            catch { }
            return macDinh;
        }

        private static (bool? EmailOk, string? EmailMsg) LayThongTinEmail(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                var target = root.TryGetProperty("meta", out var metaElem) && metaElem.ValueKind == JsonValueKind.Object
                    ? metaElem
                    : root;

                bool? emailOk = null;
                string? emailMsg = null;
                if (target.TryGetProperty("emailGuiThanhCong", out var okElem) &&
                    (okElem.ValueKind == JsonValueKind.True || okElem.ValueKind == JsonValueKind.False))
                {
                    emailOk = okElem.GetBoolean();
                }
                if (target.TryGetProperty("thongBaoEmail", out var msgElem))
                {
                    emailMsg = msgElem.GetString();
                }
                return (emailOk, emailMsg);
            }
            catch
            {
                return (null, null);
            }
        }

        // 1. Gọi GET lấy danh sách hoặc 1 đối tượng (tự giải nén thuộc tính "data" của chuẩn Response mới)
        public async Task<(bool ThanhCong, string ThongBao, T? DuLieu)> GetAsync<T>(string endpoint)
        {
            try
            {
                var response = await _http.GetAsync(endpoint);
                string content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    return (false, LayThongBao(content, $"Lỗi HTTP {(int)response.StatusCode}"), default);

                var data = GiaiMaDuLieu<T>(content);
                return (true, LayThongBao(content, "Thành công"), data);
            }
            catch (HttpRequestException)
            {
                return (false, "Không kết nối được tới QLCT.API. Hãy đảm bảo API đang chạy.", default);
            }
        }

        // 2. Gọi POST có trả về đối tượng nằm trong thuộc tính "data" (Login, Tạo tài khoản)
        public async Task<(bool ThanhCong, string ThongBao, T? DuLieu)> PostDataAsync<T>(string endpoint, object body)
        {
            try
            {
                var response = await _http.PostAsJsonAsync(endpoint, body);
                string content = await response.Content.ReadAsStringAsync();
                string message = LayThongBao(content, response.IsSuccessStatusCode ? "Thành công." : $"Lỗi HTTP {(int)response.StatusCode}");

                if (!response.IsSuccessStatusCode)
                    return (false, message, default);

                var data = GiaiMaDuLieu<T>(content);
                return (true, message, data);
            }
            catch (HttpRequestException)
            {
                return (false, "Không kết nối được tới QLCT.API. Hãy đảm bảo API đang chạy.", default);
            }
        }

        // 2b. Gọi POST trả về thông báo + trạng thái gửi Email (từ meta)
        public async Task<(bool ThanhCong, string ThongBao, bool? EmailGuiThanhCong, string? ThongBaoEmail)> PostWithEmailStatusAsync(string endpoint, object body)
        {
            try
            {
                var response = await _http.PostAsJsonAsync(endpoint, body);
                string content = await response.Content.ReadAsStringAsync();
                string message = LayThongBao(content, response.IsSuccessStatusCode ? "Thao tác thành công." : $"Lỗi HTTP {(int)response.StatusCode}");

                if (!response.IsSuccessStatusCode)
                    return (false, message, null, null);

                var (emailOk, emailMsg) = LayThongTinEmail(content);
                return (true, message, emailOk, emailMsg);
            }
            catch (HttpRequestException)
            {
                return (false, "Không kết nối được tới QLCT.API. Hãy đảm bảo API đang chạy.", null, null);
            }
        }

        // 3. Gọi POST chỉ cần nhận kết quả thành công/thất bại và thông báo
        public async Task<(bool ThanhCong, string ThongBao)> PostAsync(string endpoint, object body)
        {
            try
            {
                var response = await _http.PostAsJsonAsync(endpoint, body);
                string content = await response.Content.ReadAsStringAsync();
                string message = LayThongBao(content, response.IsSuccessStatusCode ? "Thao tác thành công." : $"Lỗi HTTP {(int)response.StatusCode}");
                return (response.IsSuccessStatusCode, message);
            }
            catch (HttpRequestException)
            {
                return (false, "Không kết nối được tới QLCT.API. Hãy đảm bảo API đang chạy.");
            }
        }

        // 4. Gọi PUT cập nhật dữ liệu / duyệt phiếu / phân quyền
        public async Task<(bool ThanhCong, string ThongBao)> PutAsync(string endpoint, object? body = null)
        {
            try
            {
                var response = await _http.PutAsJsonAsync(endpoint, body ?? new { });
                string content = await response.Content.ReadAsStringAsync();
                string message = LayThongBao(content, response.IsSuccessStatusCode ? "Cập nhật thành công." : $"Lỗi HTTP {(int)response.StatusCode}");
                return (response.IsSuccessStatusCode, message);
            }
            catch (HttpRequestException)
            {
                return (false, "Không kết nối được tới QLCT.API. Hãy đảm bảo API đang chạy.");
            }
        }

        // 5. Gọi DELETE xóa dữ liệu
        public async Task<(bool ThanhCong, string ThongBao)> DeleteAsync(string endpoint)
        {
            try
            {
                var response = await _http.DeleteAsync(endpoint);
                string content = await response.Content.ReadAsStringAsync();
                string message = LayThongBao(content, response.IsSuccessStatusCode ? "Xóa thành công." : $"Lỗi HTTP {(int)response.StatusCode}");
                return (response.IsSuccessStatusCode, message);
            }
            catch (HttpRequestException)
            {
                return (false, "Không kết nối được tới QLCT.API. Hãy đảm bảo API đang chạy.");
            }
        }

        // 6. Phần 3: Upload tệp multipart/form-data (CV PDF/DOCX) kèm JWT Bearer Token
        public async Task<(bool ThanhCong, string ThongBao)> PostFileAsync(string endpoint, IFormFile file, string fieldName = "file")
        {
            try
            {
                using var form = new MultipartFormDataContent();
                using var stream = file.OpenReadStream();
                using var fileContent = new StreamContent(stream);
                if (!string.IsNullOrWhiteSpace(file.ContentType))
                    fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);

                form.Add(fileContent, fieldName, file.FileName);

                var response = await _http.PostAsync(endpoint, form);
                string content = await response.Content.ReadAsStringAsync();
                string message = LayThongBao(content, response.IsSuccessStatusCode ? "Tải lên tệp thành công." : $"Lỗi HTTP {(int)response.StatusCode}");
                return (response.IsSuccessStatusCode, message);
            }
            catch (HttpRequestException)
            {
                return (false, "Không kết nối được tới QLCT.API. Hãy đảm bảo API đang chạy.");
            }
        }

        // 7. Phần 3: Tải tệp binary (xem / tải CV) kèm JWT Bearer Token
        public async Task<(bool ThanhCong, string ThongBao, byte[]? Bytes, string ContentType, string FileName)> GetFileAsync(string endpoint)
        {
            try
            {
                var response = await _http.GetAsync(endpoint);
                if (!response.IsSuccessStatusCode)
                {
                    string err = await response.Content.ReadAsStringAsync();
                    return (false, LayThongBao(err, $"Không tải được tệp (HTTP {(int)response.StatusCode})."), null, "application/octet-stream", "cv");
                }

                byte[] bytes = await response.Content.ReadAsByteArrayAsync();
                string contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
                string fileName = response.Content.Headers.ContentDisposition?.FileNameStar
                    ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                    ?? (contentType == "application/pdf" ? "CV.pdf" : "CV.docx");

                return (true, "Thành công", bytes, contentType, fileName);
            }
            catch (HttpRequestException)
            {
                return (false, "Không kết nối được tới QLCT.API. Hãy đảm bảo API đang chạy.", null, "application/octet-stream", "cv");
            }
        }
    }
}
