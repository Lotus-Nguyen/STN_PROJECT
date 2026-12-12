using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    public class NhanSuController : Controller
    {
        private readonly ApiService _api;

        public NhanSuController(ApiService api)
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
                TempData["Error"] = "Chỉ Manager hoặc Admin mới có quyền quản lý Hồ sơ Nhân sự.";
                return (null, RedirectToAction("Index", "Home"));
            }

            return (user, null);
        }

        // 1. Danh sách hồ sơ nhân sự kèm bộ lọc
        [HttpGet]
        public async Task<IActionResult> Index(int? maPhongBan = null, string? trangThai = null, string? tuKhoa = null)
        {
            var (_, redirect) = KiemTraQuyenManager();
            if (redirect != null) return redirect;

            var qs = new List<string>();
            if (maPhongBan.HasValue) qs.Add($"maPhongBan={maPhongBan.Value}");
            if (!string.IsNullOrWhiteSpace(trangThai)) qs.Add($"trangThai={Uri.EscapeDataString(trangThai.Trim())}");
            if (!string.IsNullOrWhiteSpace(tuKhoa)) qs.Add($"tuKhoa={Uri.EscapeDataString(tuKhoa.Trim())}");

            string endpoint = qs.Count > 0 ? $"api/NhanSu?{string.Join("&", qs)}" : "api/NhanSu";

            var nsTask = _api.GetAsync<List<HoSoNhanSuDTO>>(endpoint);
            var pbTask = _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            await Task.WhenAll(nsTask, pbTask);

            if (!nsTask.Result.ThanhCong)
                TempData["Error"] = nsTask.Result.ThongBao;

            ViewBag.DanhSachPhongBan = pbTask.Result.DuLieu ?? new List<PhongBanDTO>();
            ViewBag.MaPhongBan = maPhongBan;
            ViewBag.TrangThai = trangThai;
            ViewBag.TuKhoa = tuKhoa;

            return View(nsTask.Result.DuLieu ?? new List<HoSoNhanSuDTO>());
        }

        // 2. Tạo hồ sơ nhân sự & cấp tài khoản (tự động gửi email)
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var (_, redirect) = KiemTraQuyenManager();
            if (redirect != null) return redirect;

            var pbRes = await _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            ViewBag.DanhSachPhongBan = pbRes.DuLieu ?? new List<PhongBanDTO>();

            return View(new TaoHoSoNhanSuDTO
            {
                MaVaiTro = 5, // Mặc định User
                CapBac = "Nhân viên",
                ChucDanh = "Kỹ sư hiện trường",
                NgayVaoLam = DateOnly.FromDateTime(DateTime.Today),
                GuiEmailThongBao = true
            });
        }

        [HttpPost]
        public async Task<IActionResult> Create(TaoHoSoNhanSuDTO dto)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            dto.NguoiTaoId = user.MaNd;
            var res = await _api.PostWithEmailStatusAsync("api/NhanSu", dto);

            if (!res.ThanhCong)
            {
                ViewBag.Error = res.ThongBao;
                var pbRes = await _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
                ViewBag.DanhSachPhongBan = pbRes.DuLieu ?? new List<PhongBanDTO>();
                return View(dto);
            }

            TempData["Success"] = res.ThongBao;
            if (!string.IsNullOrWhiteSpace(res.ThongBaoEmail))
                TempData["Info"] = $"Trạng thái gửi Email: {res.ThongBaoEmail}";

            return RedirectToAction(nameof(Index));
        }

        // 3. Chi tiết & chỉnh sửa hồ sơ nhân sự
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var (_, redirect) = KiemTraQuyenManager();
            if (redirect != null) return redirect;

            var hsTask = _api.GetAsync<HoSoNhanSuDTO>($"api/NhanSu/{id}");
            var pbTask = _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            await Task.WhenAll(hsTask, pbTask);

            if (!hsTask.Result.ThanhCong || hsTask.Result.DuLieu == null)
            {
                TempData["Error"] = hsTask.Result.ThongBao;
                return RedirectToAction(nameof(Index));
            }

            ViewBag.DanhSachPhongBan = pbTask.Result.DuLieu ?? new List<PhongBanDTO>();
            return View(hsTask.Result.DuLieu);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, CapNhatHoSoNhanSuDTO dto)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            dto.NguoiThucHienId = user.MaNd;
            var res = await _api.PutAsync($"api/NhanSu/{id}", dto);
            if (!res.ThanhCong)
            {
                TempData["Error"] = res.ThongBao;
                return RedirectToAction(nameof(Edit), new { id });
            }

            TempData["Success"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        // 4. Thu hồi tài khoản nhân sự
        [HttpPost]
        public async Task<IActionResult> ThuHoiTaiKhoan(int id, string? lyDo)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var res = await _api.PutAsync($"api/NhanSu/{id}/thu-hoi-tai-khoan", new CapNhatTrangThaiTaiKhoanDTO
            {
                NguoiThucHienId = user.MaNd,
                LyDo = lyDo
            });

            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        // 5. Kích hoạt lại tài khoản nhân sự
        [HttpPost]
        public async Task<IActionResult> KichHoatTaiKhoan(int id, string? lyDo)
        {
            var (user, redirect) = KiemTraQuyenManager();
            if (redirect != null || user == null) return redirect!;

            var res = await _api.PutAsync($"api/NhanSu/{id}/kich-hoat-tai-khoan", new CapNhatTrangThaiTaiKhoanDTO
            {
                NguoiThucHienId = user.MaNd,
                LyDo = lyDo ?? "Kích hoạt lại tài khoản làm việc"
            });

            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(Index));
        }
    }
}
