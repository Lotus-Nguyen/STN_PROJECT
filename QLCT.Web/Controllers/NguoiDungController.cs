using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    public class NguoiDungController : Controller
    {
        private readonly ApiService _api;

        public NguoiDungController(ApiService api)
        {
            _api = api;
        }

        private IActionResult? KiemTraQuyenAdmin()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return RedirectToAction("Login", "Account");

            if (user.MaVaiTro != 1)
            {
                TempData["Error"] = "Bạn không có quyền truy cập chức năng Quản lý Tài khoản (chỉ dành cho Admin).";
                return RedirectToAction("Index", "Home");
            }
            return null;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var check = KiemTraQuyenAdmin();
            if (check != null) return check;

            var result = await _api.GetAsync<List<NguoiDungResponseDTO>>("api/NguoiDung");
            if (!result.ThanhCong)
                TempData["Error"] = result.ThongBao;

            return View(result.DuLieu ?? new List<NguoiDungResponseDTO>());
        }

        [HttpGet]
        public IActionResult Create()
        {
            var check = KiemTraQuyenAdmin();
            if (check != null) return check;

            return View(new TaoNguoiDungDTO { MaVaiTro = 2 });
        }

        [HttpPost]
        public async Task<IActionResult> Create(TaoNguoiDungDTO dto)
        {
            var check = KiemTraQuyenAdmin();
            if (check != null) return check;

            var result = await _api.PostAsync("api/NguoiDung", dto);
            if (!result.ThanhCong)
            {
                ViewBag.Error = result.ThongBao;
                return View(dto);
            }

            TempData["Success"] = result.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var check = KiemTraQuyenAdmin();
            if (check != null) return check;

            var currentUser = SessionHelper.GetUser(HttpContext.Session);
            if (currentUser != null && currentUser.MaNd == id)
            {
                TempData["Error"] = "Không thể tự xóa tài khoản đang đăng nhập.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _api.DeleteAsync($"api/NguoiDung/{id}");
            TempData[result.ThanhCong ? "Success" : "Error"] = result.ThongBao;

            return RedirectToAction(nameof(Index));
        }
    }
}