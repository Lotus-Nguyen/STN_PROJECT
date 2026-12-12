using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    public class PhongBanController : Controller
    {
        private readonly ApiService _api;

        public PhongBanController(ApiService api)
        {
            _api = api;
        }

        private (NguoiDungResponseDTO? User, IActionResult? Redirect) KiemTraQuyenManager()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return (null, RedirectToAction("Login", "Account"));

            if (!SessionHelper.IsAdminOrManager(user))
            {
                TempData["Error"] = "Chỉ Manager hoặc Admin mới có quyền quản lý Phòng ban.";
                return (null, RedirectToAction("Index", "Home"));
            }

            return (user, null);
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var (_, redirect) = KiemTraQuyenManager();
            if (redirect != null) return redirect;

            var res = await _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            if (!res.ThanhCong)
                TempData["Error"] = res.ThongBao;

            return View(res.DuLieu ?? new List<PhongBanDTO>());
        }

        [HttpPost]
        public async Task<IActionResult> Create(PhongBanDTO dto)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var res = await _api.PostAsync($"api/PhongBan?nguoiThucHienId={user.MaNd}", dto);
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, PhongBanDTO dto)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var res = await _api.PutAsync($"api/PhongBan/{id}?nguoiThucHienId={user.MaNd}", dto);
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var res = await _api.DeleteAsync($"api/PhongBan/{id}?nguoiThucHienId={user.MaNd}");
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }
    }
}
