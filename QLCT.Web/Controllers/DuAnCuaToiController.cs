using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Filters;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    [BlockSystemAdmin]
    public class DuAnCuaToiController : Controller
    {
        private readonly ApiService _api;

        public DuAnCuaToiController(ApiService api)
        {
            _api = api;
        }

        // 1. Không gian cá nhân: kiểm tra trạng thái duyệt hồ sơ trước (Màn hình trống 3 trường hợp, không lộ dữ liệu công ty)
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return RedirectToAction("Login", "Account");

            var meRes = await _api.GetAsync<AuthMeResponseDTO>("api/auth/me");
            var emptyState = meRes.DuLieu?.EmptyState;

            ViewBag.CurrentUser = user;
            ViewBag.AuthMe = meRes.DuLieu;
            ViewBag.EmptyState = emptyState;

            // Trường hợp 1 & 2: Hồ sơ đang 'Nháp', 'Chờ duyệt' hoặc 'Từ chối' -> KHÔNG truy vấn hay hiển thị dữ liệu công ty
            if (emptyState != null && emptyState.CanChanDuLieuCongTy)
            {
                return View(new List<DuAnCuaToiDTO>());
            }

            var res = await _api.GetAsync<List<DuAnCuaToiDTO>>("api/CongTrinh/cua-toi");
            if (!res.ThanhCong && emptyState?.Loai == "NONE")
                TempData["Error"] = res.ThongBao;

            return View(res.DuLieu ?? new List<DuAnCuaToiDTO>());
        }

        // 2. Trang Chi tiết Dự án định dạng Poster cuộn dọc
        [HttpGet]
        public async Task<IActionResult> Poster(string id)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(id))
                return RedirectToAction(nameof(Index));

            var res = await _api.GetAsync<List<DuAnCuaToiDTO>>("api/CongTrinh/cua-toi");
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
