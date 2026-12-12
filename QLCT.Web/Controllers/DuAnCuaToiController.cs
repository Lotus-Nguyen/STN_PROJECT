using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    public class DuAnCuaToiController : Controller
    {
        private readonly ApiService _api;

        public DuAnCuaToiController(ApiService api)
        {
            _api = api;
        }

        // 1. Danh sách Dự án đang được phân công của User hiện tại
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var res = await _api.GetAsync<List<DuAnCuaToiDTO>>($"api/CongTrinh/cua-toi/{user.MaNd}");
            if (!res.ThanhCong)
                TempData["Error"] = res.ThongBao;

            ViewBag.CurrentUser = user;
            return View(res.DuLieu ?? new List<DuAnCuaToiDTO>());
        }

        // 2. Trang Chi tiết Dự án định dạng Poster cuộn dọc
        // Kiểm tra chặt: CHỈ cho xem nếu maCt nằm trong danh sách 'Đang tham gia' của chính User
        [HttpGet]
        public async Task<IActionResult> Poster(string id)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(id))
                return RedirectToAction(nameof(Index));

            var res = await _api.GetAsync<List<DuAnCuaToiDTO>>($"api/CongTrinh/cua-toi/{user.MaNd}");
            if (!res.ThanhCong)
            {
                TempData["Error"] = res.ThongBao;
                return RedirectToAction(nameof(Index));
            }

            var duAn = res.DuLieu?.FirstOrDefault(x =>
                string.Equals(x.MaCt, id.Trim(), StringComparison.OrdinalIgnoreCase));

            if (duAn == null)
            {
                TempData["Error"] = $"Bạn không có quyền truy cập dự án '{id}' hoặc quyền phân công của bạn đã bị thu hồi.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.CurrentUser = user;
            return View(duAn);
        }
    }
}
