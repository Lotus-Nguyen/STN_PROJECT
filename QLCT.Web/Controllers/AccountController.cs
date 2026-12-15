using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApiService _api;

        public AccountController(ApiService api)
        {
            _api = api;
        }

        private IActionResult RedirectByRole(NguoiDungResponseDTO user)
        {
            if (SessionHelper.IsAdmin(user))
                return RedirectToAction("Index", "Admin");

            if (SessionHelper.IsManager(user))
                return RedirectToAction("Index", "NhanSu");

            return RedirectToAction("Index", "DuAnCuaToi");
        }

        [HttpGet]
        public IActionResult Login(string? reason = null)
        {
            if (!string.IsNullOrWhiteSpace(reason))
            {
                SessionHelper.Clear(HttpContext.Session);
                ViewBag.Error = reason;
                return View(new LoginRequestDTO());
            }

            var existing = SessionHelper.GetUser(HttpContext.Session);
            if (existing != null)
                return RedirectByRole(existing);

            return View(new LoginRequestDTO());
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginRequestDTO model)
        {
            var result = await _api.PostDataAsync<NguoiDungResponseDTO>("api/NguoiDung/login", model);

            if (!result.ThanhCong || result.DuLieu == null)
            {
                ViewBag.Error = result.ThongBao;
                return View(model);
            }

            SessionHelper.SetUser(HttpContext.Session, result.DuLieu);
            TempData["Success"] = $"Xin chào {result.DuLieu.HoTen} ({result.DuLieu.TenVaiTro})!";

            return RedirectByRole(result.DuLieu);
        }

        public IActionResult Logout()
        {
            SessionHelper.Clear(HttpContext.Session);
            TempData["Success"] = "Bạn đã đăng xuất khỏi hệ thống.";
            return RedirectToAction("Login");
        }
    }
}
