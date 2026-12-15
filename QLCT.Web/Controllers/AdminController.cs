using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Models;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApiService _api;

        public AdminController(ApiService api)
        {
            _api = api;
        }

        private (NguoiDungResponseDTO? User, IActionResult? Redirect) KiemTraQuyenAdmin()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return (null, RedirectToAction("Login", "Account"));

            if (!SessionHelper.IsAdmin(user))
            {
                TempData["Error"] = "Khu vực này chỉ dành riêng cho Quản trị hệ thống (Admin).";
                return (null, RedirectToAction("Index", "Home"));
            }

            return (user, null);
        }

        // 1. Dashboard Quản trị
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var (_, redirect) = KiemTraQuyenAdmin();
            if (redirect != null) return redirect;

            var usersTask = _api.GetAsync<List<NguoiDungResponseDTO>>("api/NguoiDung");
            var choCapTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu/chua-co-tai-khoan");
            var logsTask = _api.GetAsync<List<NhatKyHeThongDTO>>("api/NguoiDung/admin/nhat-ky-he-thong?soLuong=100");
            var emailsTask = _api.GetAsync<List<LichSuEmailDTO>>("api/NguoiDung/admin/lich-su-email?soLuong=100");

            await Task.WhenAll(usersTask, choCapTask, logsTask, emailsTask);

            var users = usersTask.Result.DuLieu ?? new List<NguoiDungResponseDTO>();
            var choCap = choCapTask.Result.DuLieu ?? new List<HoSoNhanSuDTO>();
            var logs = logsTask.Result.DuLieu ?? new List<NhatKyHeThongDTO>();
            var emails = emailsTask.Result.DuLieu ?? new List<LichSuEmailDTO>();

            var vm = new AdminDashboardViewModel
            {
                TongTaiKhoan = users.Count,
                SoManagerHoatDong = users.Count(u =>
                    string.Equals(u.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase)
                    && u.TrangThai == "Hoạt động"),
                SoTaiKhoanBiKhoaHoacThuHoi = users.Count(u => u.TrangThai != "Hoạt động"),
                SoHoSoChoCapTaiKhoan = choCap.Count,
                TongNhatKyHeThong = logs.Count,
                TongEmailDaGui = emails.Count,
                SoEmailThanhCong = emails.Count(e => e.TrangThaiGui == "Thành công"),
                NhatKyGanDay = logs.Take(8).ToList(),
                EmailGanDay = emails.Take(6).ToList()
            };

            return View(vm);
        }

        // 2. Quản lý Tài khoản & Quyền Manager
        [HttpGet]
        public async Task<IActionResult> QuanLyTaiKhoan()
        {
            var (_, redirect) = KiemTraQuyenAdmin();
            if (redirect != null) return redirect;

            var usersTask = _api.GetAsync<List<NguoiDungResponseDTO>>("api/NguoiDung");
            var choCapTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu/chua-co-tai-khoan");
            var pbTask = _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            await Task.WhenAll(usersTask, choCapTask, pbTask);

            if (!usersTask.Result.ThanhCong)
                TempData["Error"] = usersTask.Result.ThongBao;

            var vm = new AdminQuanLyTaiKhoanViewModel
            {
                DanhSachTaiKhoan = usersTask.Result.DuLieu ?? new List<NguoiDungResponseDTO>(),
                DanhSachHoSoChuaCoTaiKhoan = choCapTask.Result.DuLieu ?? new List<HoSoNhanSuDTO>(),
                DanhSachPhongBan = pbTask.Result.DuLieu ?? new List<PhongBanDTO>(),
                FormTaoManager = new TaoTaiKhoanManagerDTO
                {
                    CapBac = "Trưởng phòng",
                    ChucDanh = "Trưởng phòng Nhân sự",
                    GuiEmailThongBao = true
                }
            };

            return View(vm);
        }

        // 2a-0. FR-02: Admin cấp tài khoản đăng nhập cho Hồ sơ nhân sự đã được Manager lập
        [HttpPost]
        public async Task<IActionResult> CapTaiKhoanTuHoSo(CapTaiKhoanTuHoSoDTO dto)
        {
            var (admin, redirect) = KiemTraQuyenAdmin();
            if (redirect != null || admin == null) return redirect!;

            dto.NguoiThucHienId = admin.MaNd;
            var res = await _api.PostWithEmailStatusAsync("api/NguoiDung/admin/cap-tai-khoan", dto);

            if (!res.ThanhCong)
            {
                TempData["Error"] = res.ThongBao;
            }
            else
            {
                TempData["Success"] = res.ThongBao;
                if (!string.IsNullOrWhiteSpace(res.ThongBaoEmail))
                    TempData["Info"] = $"Trạng thái Email: {res.ThongBaoEmail}";
            }

            return RedirectToAction(nameof(QuanLyTaiKhoan));
        }

        // 2a. Tạo tài khoản Manager mới
        [HttpPost]
        public async Task<IActionResult> TaoManager(TaoTaiKhoanManagerDTO dto)
        {
            var (admin, redirect) = KiemTraQuyenAdmin();
            if (redirect != null || admin == null) return redirect!;

            dto.NguoiThucHienId = admin.MaNd;
            var res = await _api.PostWithEmailStatusAsync("api/NguoiDung/admin/tao-manager", dto);

            if (!res.ThanhCong)
            {
                TempData["Error"] = res.ThongBao;
            }
            else
            {
                TempData["Success"] = res.ThongBao;
                if (!string.IsNullOrWhiteSpace(res.ThongBaoEmail))
                    TempData["Info"] = $"Trạng thái Email: {res.ThongBaoEmail}";
            }

            return RedirectToAction(nameof(QuanLyTaiKhoan));
        }

        // 2b. Cấp quyền Manager cho tài khoản có sẵn
        [HttpPost]
        public async Task<IActionResult> CapQuyenManager(int id, string? lyDo)
        {
            var (admin, redirect) = KiemTraQuyenAdmin();
            if (redirect != null || admin == null) return redirect!;

            var dto = new CapThuHoiQuyenManagerDTO
            {
                MaNd = id,
                CapQuyenManager = true,
                NguoiThucHienId = admin.MaNd,
                LyDo = lyDo
            };

            var res = await _api.PutAsync($"api/NguoiDung/admin/{id}/cap-quyen-manager", dto);
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(QuanLyTaiKhoan));
        }

        // 2c. Thu hồi quyền Manager
        [HttpPost]
        public async Task<IActionResult> ThuHoiManager(int id, int? maVaiTroThayThe, string? lyDo)
        {
            var (admin, redirect) = KiemTraQuyenAdmin();
            if (redirect != null || admin == null) return redirect!;

            var dto = new CapThuHoiQuyenManagerDTO
            {
                MaNd = id,
                CapQuyenManager = false,
                MaVaiTroThayThe = maVaiTroThayThe,
                NguoiThucHienId = admin.MaNd,
                LyDo = lyDo
            };

            var res = await _api.PutAsync($"api/NguoiDung/admin/{id}/thu-hoi-manager", dto);
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(QuanLyTaiKhoan));
        }

        // 2d. Khóa / Mở khóa / Thu hồi trạng thái tài khoản
        [HttpPost]
        public async Task<IActionResult> CapNhatTrangThai(int id, string trangThai, string? lyDo)
        {
            var (admin, redirect) = KiemTraQuyenAdmin();
            if (redirect != null || admin == null) return redirect!;

            var dto = new CapNhatTrangThaiTaiKhoanDTO
            {
                MaNd = id,
                TrangThai = trangThai,
                NguoiThucHienId = admin.MaNd,
                LyDo = lyDo
            };

            var res = await _api.PutAsync($"api/NguoiDung/admin/{id}/trang-thai", dto);
            TempData[res.ThanhCong ? "Success" : "Error"] = res.ThongBao;
            return RedirectToAction(nameof(QuanLyTaiKhoan));
        }

        // 3. Nhật ký Hệ thống
        [HttpGet]
        public async Task<IActionResult> NhatKyHeThong(string? hanhDong = null, int soLuong = 100)
        {
            var (_, redirect) = KiemTraQuyenAdmin();
            if (redirect != null) return redirect;

            var qs = new List<string> { $"soLuong={soLuong}" };
            if (!string.IsNullOrWhiteSpace(hanhDong))
                qs.Add($"hanhDong={Uri.EscapeDataString(hanhDong.Trim())}");

            var res = await _api.GetAsync<List<NhatKyHeThongDTO>>($"api/NguoiDung/admin/nhat-ky-he-thong?{string.Join("&", qs)}");
            if (!res.ThanhCong)
                TempData["Error"] = res.ThongBao;

            ViewBag.HanhDong = hanhDong;
            ViewBag.SoLuong = soLuong;
            return View(res.DuLieu ?? new List<NhatKyHeThongDTO>());
        }

        // 4. Lịch sử Email SMTP
        [HttpGet]
        public async Task<IActionResult> LichSuEmail(string? loaiEmail = null, int soLuong = 100)
        {
            var (_, redirect) = KiemTraQuyenAdmin();
            if (redirect != null) return redirect;

            var qs = new List<string> { $"soLuong={soLuong}" };
            if (!string.IsNullOrWhiteSpace(loaiEmail))
                qs.Add($"loaiEmail={Uri.EscapeDataString(loaiEmail.Trim())}");

            var res = await _api.GetAsync<List<LichSuEmailDTO>>($"api/NguoiDung/admin/lich-su-email?{string.Join("&", qs)}");
            if (!res.ThanhCong)
                TempData["Error"] = res.ThongBao;

            ViewBag.LoaiEmail = loaiEmail;
            ViewBag.SoLuong = soLuong;
            return View(res.DuLieu ?? new List<LichSuEmailDTO>());
        }

        // 4b. B2 (AC-08): Gửi lại Email lỗi trên cùng bản ghi nghiệp vụ
        [HttpPost]
        public async Task<IActionResult> GuiLaiEmail(int maEmail, bool dungHopThuGiaLap = false)
        {
            var (admin, redirect) = KiemTraQuyenAdmin();
            if (redirect != null || admin == null) return redirect!;

            var res = await _api.PostDataAsync<LichSuEmailDTO>(
                $"api/NguoiDung/admin/lich-su-email/{maEmail}/gui-lai",
                new GuiLaiEmailRequestDTO
                {
                    NguoiThucHienId = admin.MaNd,
                    DungHopThuGiaLap = dungHopThuGiaLap
                });

            if (!res.ThanhCong)
            {
                TempData["Error"] = res.ThongBao;
            }
            else if (res.DuLieu?.TrangThaiGui == "Thành công")
            {
                TempData["Success"] = res.ThongBao;
            }
            else
            {
                TempData["Info"] = res.ThongBao;
            }

            return RedirectToAction(nameof(LichSuEmail));
        }
    }
}
