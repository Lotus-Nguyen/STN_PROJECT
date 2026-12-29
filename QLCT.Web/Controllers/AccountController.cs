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

            return RedirectToAction("Index", "Home");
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
            var result = await _api.PostDataAsync<LoginResponseDTO>("api/auth/login", model);

            if (!result.ThanhCong || result.DuLieu == null || result.DuLieu.User == null || string.IsNullOrWhiteSpace(result.DuLieu.AccessToken))
            {
                ViewBag.Error = result.ThongBao;
                return View(model);
            }

            SessionHelper.SetUser(HttpContext.Session, result.DuLieu.User);
            SessionHelper.SetToken(HttpContext.Session, result.DuLieu.AccessToken);
            string roleDisplay = RoleMenuService.GetRoleDisplayLabel(result.DuLieu.User);
            string deptDisplay = RoleMenuService.GetDepartmentDisplay(result.DuLieu.User);
            TempData["Success"] = $"Xin chào {result.DuLieu.User.HoTen} ({roleDisplay} — {deptDisplay})!";

            return RedirectByRole(result.DuLieu.User);
        }

        // Quên mật khẩu qua Email (Mục 2.1 — giữ PBKDF2 một chiều)
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordRequestDTO { DungHopThuGiaLap = true });
        }

        [HttpPost]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequestDTO model)
        {
            var res = await _api.PostWithEmailStatusAsync("api/auth/forgot-password", model);
            if (!res.ThanhCong)
            {
                ViewBag.Error = res.ThongBao;
                return View(model);
            }

            ViewBag.Success = res.ThongBao;
            if (!string.IsNullOrWhiteSpace(res.ThongBaoEmail))
                ViewBag.EmailNote = res.ThongBaoEmail;

            return View(new ForgotPasswordRequestDTO { DungHopThuGiaLap = model.DungHopThuGiaLap });
        }

        [HttpGet]
        public IActionResult ResetPassword(string? token = null)
        {
            return View(new ResetPasswordRequestDTO { Token = token ?? string.Empty });
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequestDTO model, string? xacNhanMatKhau)
        {
            if (!string.Equals(model.MatKhauMoi, xacNhanMatKhau, StringComparison.Ordinal))
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp với mật khẩu mới.";
                return View(model);
            }

            var res = await _api.PostAsync("api/auth/reset-password", model);
            if (!res.ThanhCong)
            {
                ViewBag.Error = res.ThongBao;
                return View(model);
            }

            TempData["Success"] = res.ThongBao;
            return RedirectToAction(nameof(Login));
        }

        public async Task<IActionResult> Logout()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user != null)
            {
                // Phần 4: Gọi API ghi nhận thời điểm đăng xuất (DB + file .log) và thu hồi JWT cũ
                await _api.PostAsync("api/auth/logout", new { });
            }

            SessionHelper.Clear(HttpContext.Session);
            TempData["Success"] = "Bạn đã đăng xuất khỏi hệ thống (đã ghi nhật ký hoạt động & thu hồi phiên JWT).";
            return RedirectToAction("Login");
        }
    }
}
