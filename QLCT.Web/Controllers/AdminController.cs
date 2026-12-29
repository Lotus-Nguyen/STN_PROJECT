using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Models;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    /// <summary>
    /// Controller Nhánh Kỹ thuật dành riêng cho System Admin (Phần 2 — V3):
    /// Tối giản tuyệt đối: chỉ giữ Tổng quan, Khởi tạo Giám đốc (Manager) và Giám sát Log (Error Log, Activity Log, Tệp .log).
    /// Chặn hoàn toàn mọi chức năng nghiệp vụ và danh sách tài khoản nhân viên.
    /// </summary>
    public class AdminController : Controller
    {
        private readonly ApiService _api;

        public AdminController(ApiService api)
        {
            _api = api;
        }

        private (NguoiDungResponseDTO? User, IActionResult? Redirect) KiemTraQuyenSystemAdmin()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return (null, RedirectToAction("Login", "Account"));

            if (!SessionHelper.IsAdmin(user))
            {
                TempData["Error"] = "Khu vực này chỉ dành riêng cho Quản trị kỹ thuật hệ thống (SystemAdmin).";
                return (null, RedirectToAction("Index", "Home"));
            }

            return (user, null);
        }

        // 1. Tổng quan Nhánh Kỹ thuật
        [HttpGet]
        public async Task<IActionResult> Index(string? blocked = null)
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            if (string.Equals(blocked, "business", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "System Admin thuộc nhánh Kỹ thuật, tuyệt đối không có quyền truy cập dữ liệu hay màn hình nghiệp vụ công ty.";
            }
            else if (string.Equals(blocked, "scope", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Chức năng này không nằm trong phạm vi của System Admin. Admin chỉ giữ Tổng quan, Khởi tạo Giám đốc và Giám sát Log.";
            }

            var gdTask = _api.GetAsync<TrangThaiGiamDocDTO>("api/system-admin/giam-doc");
            var errTask = _api.GetAsync<List<SystemErrorLogDTO>>("api/system-admin/error-logs?soLuong=50");
            var logsTask = _api.GetAsync<List<NhatKyHeThongDTO>>("api/system-admin/nhat-ky-he-thong?soLuong=100");
            var filesTask = _api.GetAsync<List<LogFileInfoDTO>>("api/system-admin/log-files");

            await Task.WhenAll(gdTask, errTask, logsTask, filesTask);

            var gdStatus = gdTask.Result.DuLieu;
            var errors = errTask.Result.DuLieu ?? new List<SystemErrorLogDTO>();
            var logs = logsTask.Result.DuLieu ?? new List<NhatKyHeThongDTO>();
            var logFiles = filesTask.Result.DuLieu ?? new List<LogFileInfoDTO>();

            var vm = new AdminDashboardViewModel
            {
                DaKhoiTaoGiamDoc = gdStatus?.DaKhoiTao ?? false,
                TaiKhoanGiamDoc = gdStatus?.TaiKhoanGiamDoc,
                TongErrorLog = errors.Count,
                TongNhatKyHeThong = logs.Count,
                TongFileLog = logFiles.Count,
                ErrorLogGanDay = errors.Take(6).ToList(),
                NhatKyGanDay = logs.Take(8).ToList()
            };

            return View(vm);
        }

        // 2. Mục 1 — Khởi tạo tài khoản Giám đốc cố định ban đầu
        [HttpGet]
        public async Task<IActionResult> KhoiTaoGiamDoc()
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            var res = await _api.GetAsync<TrangThaiGiamDocDTO>("api/system-admin/giam-doc");
            if (!res.ThanhCong)
                TempData["Error"] = res.ThongBao;

            var vm = new AdminKhoiTaoGiamDocViewModel
            {
                DaKhoiTao = res.DuLieu?.DaKhoiTao ?? false,
                TaiKhoanGiamDoc = res.DuLieu?.TaiKhoanGiamDoc,
                Form = new KhoiTaoGiamDocDTO { GuiEmailThongBao = true }
            };

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> KhoiTaoGiamDoc(AdminKhoiTaoGiamDocViewModel model)
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            var res = await _api.PostWithEmailStatusAsync("api/system-admin/khoi-tao-giam-doc", model.Form);
            if (!res.ThanhCong)
            {
                TempData["Error"] = res.ThongBao;
                var statusRes = await _api.GetAsync<TrangThaiGiamDocDTO>("api/system-admin/giam-doc");
                model.DaKhoiTao = statusRes.DuLieu?.DaKhoiTao ?? false;
                model.TaiKhoanGiamDoc = statusRes.DuLieu?.TaiKhoanGiamDoc;
                return View(model);
            }

            TempData["Success"] = res.ThongBao;
            if (!string.IsNullOrWhiteSpace(res.ThongBaoEmail))
                TempData["Info"] = $"Trạng thái Email: {res.ThongBaoEmail}";

            return RedirectToAction(nameof(KhoiTaoGiamDoc));
        }

        // Phần 2 (V3): Gỡ bỏ màn hình Tài khoản kỹ thuật & Quản lý tài khoản khỏi phạm vi System Admin
        [HttpGet]
        public IActionResult TaiKhoanKyThuat()
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            return RedirectToAction(nameof(Index), new { blocked = "scope" });
        }

        [HttpGet]
        public IActionResult QuanLyTaiKhoan()
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            return RedirectToAction(nameof(Index), new { blocked = "scope" });
        }

        // 4a. Mục 3 — Giám sát Nhật ký lỗi hệ thống (Error Log chỉ đọc, lọc mức độ/từ khóa/khoảng ngày)
        [HttpGet]
        public async Task<IActionResult> ErrorLogs(string? mucDo = null, string? tuKhoa = null, string? tuNgay = null, string? denNgay = null)
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            var qs = new List<string> { "soLuong=200" };
            if (!string.IsNullOrWhiteSpace(mucDo))
                qs.Add($"mucDo={Uri.EscapeDataString(mucDo.Trim())}");
            if (!string.IsNullOrWhiteSpace(tuKhoa))
                qs.Add($"tuKhoa={Uri.EscapeDataString(tuKhoa.Trim())}");
            if (!string.IsNullOrWhiteSpace(tuNgay))
                qs.Add($"tuNgay={Uri.EscapeDataString(tuNgay.Trim())}");
            if (!string.IsNullOrWhiteSpace(denNgay))
                qs.Add($"denNgay={Uri.EscapeDataString(denNgay.Trim())}");

            var res = await _api.GetAsync<List<SystemErrorLogDTO>>($"api/system-admin/error-logs?{string.Join("&", qs)}");
            if (!res.ThanhCong)
                TempData["Error"] = res.ThongBao;

            ViewBag.MucDo = mucDo;
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.TuNgay = tuNgay;
            ViewBag.DenNgay = denNgay;
            return View(res.DuLieu ?? new List<SystemErrorLogDTO>());
        }

        // 4a-test. Mô phỏng 1 ngoại lệ để kiểm chứng trực tiếp GlobalExceptionMiddleware (ghi DB + file .log)
        [HttpPost]
        public async Task<IActionResult> MoPhongLoi()
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            var res = await _api.PostAsync("api/system-admin/error-logs/mo-phong?moTa=Mo+phong+ngoai+le+kiem+thu+tu+giao+dien+SystemAdmin", new { });
            TempData["Info"] = $"GlobalExceptionMiddleware đã tự động bắt lỗi (HTTP 500), ghi vào bảng system_error_log và tệp error-{DateTime.Now:yyyy-MM-dd}.log. Phản hồi chuẩn hóa: {res.ThongBao}";
            return RedirectToAction(nameof(ErrorLogs));
        }

        // 4b. Mục 3 — Nhật ký Hoạt động người dùng (User Activity Log — lọc hành động, từ khóa, khoảng ngày)
        [HttpGet]
        public async Task<IActionResult> NhatKyHeThong(
            string? hanhDong = null,
            string? tuKhoa = null,
            string? tuNgay = null,
            string? denNgay = null,
            int soLuong = 200)
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            if (soLuong <= 0 || soLuong > 500) soLuong = 200;
            var qs = new List<string> { $"soLuong={soLuong}" };
            if (!string.IsNullOrWhiteSpace(hanhDong))
                qs.Add($"hanhDong={Uri.EscapeDataString(hanhDong.Trim())}");
            if (!string.IsNullOrWhiteSpace(tuKhoa))
                qs.Add($"tuKhoa={Uri.EscapeDataString(tuKhoa.Trim())}");
            if (!string.IsNullOrWhiteSpace(tuNgay))
                qs.Add($"tuNgay={Uri.EscapeDataString(tuNgay.Trim())}");
            if (!string.IsNullOrWhiteSpace(denNgay))
                qs.Add($"denNgay={Uri.EscapeDataString(denNgay.Trim())}");

            var res = await _api.GetAsync<List<NhatKyHeThongDTO>>($"api/system-admin/nhat-ky-he-thong?{string.Join("&", qs)}");
            if (!res.ThanhCong)
                TempData["Error"] = res.ThongBao;

            ViewBag.HanhDong = hanhDong;
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.TuNgay = tuNgay;
            ViewBag.DenNgay = denNgay;
            ViewBag.SoLuong = soLuong;
            return View(res.DuLieu ?? new List<NhatKyHeThongDTO>());
        }

        // 4d. Phần 4 — Duyệt, xem trước & tải về tệp .log rolling theo ngày trên server
        [HttpGet]
        public async Task<IActionResult> LogFiles(string? loaiLog = null, string? previewFile = null)
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            string endpoint = string.IsNullOrWhiteSpace(loaiLog)
                ? "api/system-admin/log-files"
                : $"api/system-admin/log-files?loaiLog={Uri.EscapeDataString(loaiLog.Trim())}";

            var listRes = await _api.GetAsync<List<LogFileInfoDTO>>(endpoint);
            if (!listRes.ThanhCong)
                TempData["Error"] = listRes.ThongBao;

            var files = listRes.DuLieu ?? new List<LogFileInfoDTO>();
            LogFilePreviewDTO? preview = null;

            string? targetPreview = !string.IsNullOrWhiteSpace(previewFile)
                ? previewFile.Trim()
                : files.FirstOrDefault()?.TenFile;

            if (!string.IsNullOrWhiteSpace(targetPreview))
            {
                var prevRes = await _api.GetAsync<LogFilePreviewDTO>(
                    $"api/system-admin/log-files/{Uri.EscapeDataString(targetPreview)}/preview?soDongCuoi=200");
                if (prevRes.ThanhCong)
                    preview = prevRes.DuLieu;
                else if (!string.IsNullOrWhiteSpace(previewFile))
                    TempData["Error"] = prevRes.ThongBao;
            }

            ViewBag.LoaiLog = loaiLog;
            ViewBag.Preview = preview;
            return View(files);
        }

        [HttpGet]
        public async Task<IActionResult> TaiLogFile(string fileName)
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            if (string.IsNullOrWhiteSpace(fileName))
            {
                TempData["Error"] = "Thiếu tên tệp .log cần tải về.";
                return RedirectToAction(nameof(LogFiles));
            }

            var res = await _api.GetFileAsync($"api/system-admin/log-files/{Uri.EscapeDataString(fileName.Trim())}/download");
            if (!res.ThanhCong || res.Bytes == null)
            {
                TempData["Error"] = res.ThongBao;
                return RedirectToAction(nameof(LogFiles));
            }

            return File(res.Bytes, res.ContentType, res.FileName);
        }

        // Phần 2 (V3): Lịch sử gửi Email thuộc nghiệp vụ phân công/cấp tài khoản -> chặn khỏi phạm vi System Admin
        [HttpGet]
        public IActionResult LichSuEmail(string? loaiEmail = null)
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            return RedirectToAction(nameof(Index), new { blocked = "scope" });
        }

        [HttpPost]
        public IActionResult GuiLaiEmail(int maEmail, bool dungHopThuGiaLap = false, string? loaiEmail = null)
        {
            var (_, redirect) = KiemTraQuyenSystemAdmin();
            if (redirect != null) return redirect;

            return RedirectToAction(nameof(Index), new { blocked = "scope" });
        }
    }
}
