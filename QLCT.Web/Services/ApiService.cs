using System.Net;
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
                var currentUser = SessionHelper.GetUser(session);
                if (currentUser != null && currentUser.MaNd > 0)
                {
                    _http.DefaultRequestHeaders.Remove("X-User-Id");
                    _http.DefaultRequestHeaders.Remove("X-Session-Version");
                    _http.DefaultRequestHeaders.Add("X-User-Id", currentUser.MaNd.ToString());
                    _http.DefaultRequestHeaders.Add("X-Session-Version", currentUser.PhienBanPhien.ToString());
                }
            }
        }

        // B1 (AC-07): Kiểm tra phiên đăng nhập đang mở trực tiếp với API
        public async Task<(bool DaKiemTra, bool HopLe, string? LyDo)> KiemTraPhienAsync(int maNd, int phienBan)
        {
            try
            {
                var response = await _http.GetAsync($"api/NguoiDung/{maNd}/kiem-tra-phien?phienBan={phienBan}");
                string content = await response.Content.ReadAsStringAsync();

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return (true, false, LayThongBao(content, "Phiên đăng nhập đã bị thu hồi."));
                }

                if (response.IsSuccessStatusCode)
                {
                    var dto = JsonSerializer.Deserialize<KiemTraPhienResponseDTO>(content, _jsonOptions);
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

        // Trích xuất thông báo tiếng Việt từ JSON do QLCT.API trả về (kèm chi tiết validation errors nếu có)
        private static string LayThongBao(string json, string macDinh)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.TryGetProperty("message", out var msgElem))
                {
                    string? msg = msgElem.GetString();
                    if (!string.IsNullOrWhiteSpace(msg))
                        return msg;
                }

                // Trích xuất chi tiết lỗi từng trường từ ASP.NET Core ValidationProblemDetails
                if (root.TryGetProperty("errors", out var errorsElem) && errorsElem.ValueKind == JsonValueKind.Object)
                {
                    var chiTiet = new List<string>();
                    foreach (var prop in errorsElem.EnumerateObject())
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
                        return "Dữ liệu không hợp lệ — " + string.Join(" | ", chiTiet);
                }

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
                bool? emailOk = null;
                string? emailMsg = null;
                if (doc.RootElement.TryGetProperty("emailGuiThanhCong", out var okElem) &&
                    (okElem.ValueKind == JsonValueKind.True || okElem.ValueKind == JsonValueKind.False))
                {
                    emailOk = okElem.GetBoolean();
                }
                if (doc.RootElement.TryGetProperty("thongBaoEmail", out var msgElem))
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

        // 1. Gọi GET lấy danh sách hoặc 1 đối tượng
        public async Task<(bool ThanhCong, string ThongBao, T? DuLieu)> GetAsync<T>(string endpoint)
        {
            try
            {
                var response = await _http.GetAsync(endpoint);
                string content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    return (false, LayThongBao(content, $"Lỗi HTTP {(int)response.StatusCode}"), default);

                var data = JsonSerializer.Deserialize<T>(content, _jsonOptions);
                return (true, "Thành công", data);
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

                using var doc = JsonDocument.Parse(content);
                T? data = default;
                if (doc.RootElement.TryGetProperty("data", out var dataElem))
                    data = JsonSerializer.Deserialize<T>(dataElem.GetRawText(), _jsonOptions);

                return (true, message, data);
            }
            catch (HttpRequestException)
            {
                return (false, "Không kết nối được tới QLCT.API. Hãy đảm bảo API đang chạy.", default);
            }
        }

        // 2b. Gọi POST trả về thông báo + trạng thái gửi Email (dùng cho Tạo Manager, Tạo Nhân sự, Phân công)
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
    }
}
