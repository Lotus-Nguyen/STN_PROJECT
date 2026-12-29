using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Filters;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    /// <summary>
    /// Phần 3: Màn hình tự khai thông tin cá nhân, upload CV (PDF/DOCX) và gửi yêu cầu phê duyệt
    /// ('Nháp' -> 'Chờ duyệt' -> 'Chính thức' / 'Từ chối').
    /// </summary>
    [BlockSystemAdmin]
    public class HoSoCuaToiController : Controller
    {
        private readonly ApiService _api;

        public HoSoCuaToiController(ApiService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");
            if (SessionHelper.IsAdmin(user)) return RedirectToAction("Index", "Admin");

            var hsTask = _api.GetAsync<HoSoNhanSuDTO>("api/NhanSu/ho-so-cua-toi");
            var meTask = _api.GetAsync<AuthMeResponseDTO>("api/auth/me");
            await Task.WhenAll(hsTask, meTask);

            ViewBag.CurrentUser = user;
            ViewBag.AuthMe = meTask.Result.DuLieu;
            if (!hsTask.Result.ThanhCong && !SessionHelper.IsGiamDoc(user))
                ViewBag.Warning = hsTask.Result.ThongBao;

            return View(hsTask.Result.DuLieu);
        }

        [HttpPost]
        public async Task<IActionResult> CapNhat(TuKhaiHoSoDTO dto)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            var res = await _api.PutAsync("api/NhanSu/tu-khai", dto);
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> UploadCv(IFormFile? cvFile)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            if (cvFile == null || cvFile.Length == 0)
            {
                TempData["Error"] = "Vui lòng chọn tệp CV định dạng PDF (.pdf) hoặc Word (.docx).";
                return RedirectToAction(nameof(Index));
            }

            var res = await _api.PostFileAsync("api/NhanSu/tu-khai/upload-cv", cvFile, "file");
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> GuiDuyet()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            var res = await _api.PostAsync("api/NhanSu/tu-khai/gui-duyet", new { });
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> TaiCv(int id)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null) return RedirectToAction("Login", "Account");

            var res = await _api.GetFileAsync($"api/NhanSu/{id}/cv");
            if (!res.ThanhCong || res.Bytes == null)
            {
                TempData["Error"] = res.ThongBao;
                return RedirectToAction(nameof(Index));
            }

            return File(res.Bytes, res.ContentType, res.FileName);
        }
    }
}
