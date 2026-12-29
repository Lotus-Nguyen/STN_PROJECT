using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLCT.API.Helpers;
using QLCT.API.Middleware;
using QLCT.API.Services;
using QLCT.BUS;
using QLCT.DAO.Logging;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    /// <summary>
    /// Controller Nhánh Kỹ thuật dành RIÊNG cho System Admin (Phần 2 — V3):
    /// Tối giản tuyệt đối:
    /// 1. Khởi tạo tài khoản Giám đốc (Manager) ban đầu (tồn tại cố định, không thể sửa/khóa/thu hồi)
    /// 2. Giám sát Log hệ thống (Error Log chỉ đọc, Nhật ký hoạt động, Tệp .log trên server)
    /// Mọi endpoint quản lý tài khoản nhân viên hoặc dữ liệu nghiệp vụ đều bị chặn 403 Forbidden.
    /// </summary>
    [Route("api/system-admin")]
    [ApiController]
    [Authorize(Policy = AuthPolicies.SystemAdminOnly)]
    public class SystemAdminController : ControllerBase
    {
        private readonly SystemAdminBUS _bus;
        private readonly NhatKyHeThongBUS _nhatKyBus;
        private readonly IEmailService _emailService;
        private readonly ILogger<SystemAdminController> _logger;

        public SystemAdminController(
            SystemAdminBUS bus,
            NhatKyHeThongBUS nhatKyBus,
            IEmailService emailService,
            ILogger<SystemAdminController> logger)
        {
            _bus = bus;
            _nhatKyBus = nhatKyBus;
            _emailService = emailService;
            _logger = logger;
        }

        // 1a. GET: api/system-admin/giam-doc — Kiểm tra trạng thái khởi tạo Giám đốc cố định
        [HttpGet("giam-doc")]
        public IActionResult LayTrangThaiGiamDoc()
        {
            var status = _bus.LayTrangThaiGiamDoc();
            return ApiResult.Ok(
                status,
                status.DaKhoiTao
                    ? "Tài khoản Giám đốc cố định đã được khởi tạo."
                    : "Hệ thống chưa khởi tạo tài khoản Giám đốc cố định.");
        }

        // 1b. POST: api/system-admin/khoi-tao-giam-doc — Khởi tạo duy nhất 1 tài khoản Giám đốc cố định
        [HttpPost("khoi-tao-giam-doc")]
        public async Task<IActionResult> KhoiTaoGiamDoc([FromBody] KhoiTaoGiamDocDTO dto)
        {
            int systemAdminId = User.GetUserId();
            var result = _bus.KhoiTaoGiamDocCoDinh(dto, systemAdminId);

            if (!result.ThanhCong)
            {
                if (result.ErrorCode == "DIRECTOR_ALREADY_INITIALIZED")
                    return ApiResult.Conflict(result.ThongBao, result.ErrorCode, result.DuLieu);

                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR", result.FieldErrors);
            }

            bool emailThanhCong = false;
            string thongBaoEmail = "Không gửi email theo cấu hình yêu cầu.";

            if (dto.GuiEmailThongBao && result.DuLieu != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email) && result.MatKhauTam != null)
            {
                var mailRes = await _emailService.GuiEmailCapTaiKhoanAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen,
                    emailNhan: result.DuLieu.Email,
                    tenDangNhap: result.DuLieu.TenDangNhap,
                    matKhau: result.MatKhauTam,
                    tenVaiTro: "GiamDoc",
                    tenPhongBan: "Ban Giám đốc (Toàn công ty)",
                    chucDanh: "Giám đốc công ty");

                emailThanhCong = mailRes.ThanhCong;
                thongBaoEmail = mailRes.ThongBao;
            }

            // Tuyệt đối không trả mật khẩu dạng rõ trong JSON response
            return ApiResult.Ok(
                result.DuLieu,
                result.ThongBao,
                meta: new
                {
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail,
                    luuY = "Tài khoản Giám đốc tồn tại cố định. Mật khẩu đã được băm PBKDF2 một chiều và không hiển thị lại."
                });
        }

        // 2. GET: api/system-admin/tai-khoan — Phần 2 (V3): Đã gỡ khỏi phạm vi System Admin (chặn cứng 403)
        [HttpGet("tai-khoan")]
        public IActionResult LayDanhSachTaiKhoanKyThuat()
        {
            return ApiResult.Forbidden(
                "System Admin không có quyền xem hoặc quản lý danh sách tài khoản nhân viên. Phạm vi Admin chỉ gồm Khởi tạo Giám đốc và Giám sát Log.",
                "SYSTEM_ADMIN_SCOPE_RESTRICTED");
        }

        // 3a. GET: api/system-admin/error-logs — Nhật ký lỗi Backend/API (chỉ đọc, lọc mức độ, từ khóa, khoảng ngày)
        [HttpGet("error-logs")]
        public IActionResult LayErrorLogs(
            [FromQuery] string? mucDo = null,
            [FromQuery] string? tuKhoa = null,
            [FromQuery] DateTime? tuNgay = null,
            [FromQuery] DateTime? denNgay = null,
            [FromQuery] int soLuong = 100)
        {
            var list = _bus.LayDanhSachErrorLog(mucDo, tuKhoa, soLuong, tuNgay, denNgay);
            return ApiResult.Ok(list, "Lấy nhật ký lỗi hệ thống thành công.", meta: new { total = list.Count });
        }

        // 3a-test. POST: api/system-admin/error-logs/mo-phong — Chỉ SystemAdmin: mô phỏng 1 ngoại lệ để kiểm chứng GlobalExceptionMiddleware
        [HttpPost("error-logs/mo-phong")]
        public async Task<IActionResult> MoPhongNgoaiLe([FromQuery] string? moTa = null)
        {
            string detail = string.IsNullOrWhiteSpace(moTa)
                ? "Ngoại lệ mô phỏng kiểm thử GlobalExceptionMiddleware (Phần 4)."
                : moTa.Trim();

            if (Debugger.IsAttached)
            {
                // Khi chạy bằng F5 (Start Debugging) trong Visual Studio, tránh bị VS dừng breakpoint vô hạn gây treo trình duyệt:
                // vẫn đi qua đúng luồng xử lý tập trung của GlobalExceptionMiddleware để ghi DB + file .log và trả HTTP 500 JSON.
                var simulatedEx = new InvalidOperationException(detail)
                {
                    Source = "QLCT.API.Controllers.SystemAdminController.MoPhongNgoaiLe"
                };
                await GlobalExceptionMiddleware.HandleUnhandledExceptionAsync(HttpContext, simulatedEx, _logger);
                return new EmptyResult();
            }

            throw new InvalidOperationException(detail);
        }

        // 3b. GET: api/system-admin/nhat-ky-he-thong — Nhật ký hoạt động người dùng (lọc hành động, người dùng, từ khóa, khoảng ngày)
        [HttpGet("nhat-ky-he-thong")]
        public IActionResult LayNhatKyHeThong(
            [FromQuery] string? hanhDong = null,
            [FromQuery] int? nguoiThucHienId = null,
            [FromQuery] string? tuKhoa = null,
            [FromQuery] DateTime? tuNgay = null,
            [FromQuery] DateTime? denNgay = null,
            [FromQuery] int soLuong = 100)
        {
            var list = _nhatKyBus.LayDanhSachNhatKy(hanhDong, nguoiThucHienId, soLuong, tuKhoa, tuNgay, denNgay);
            return ApiResult.Ok(list, "Lấy nhật ký hoạt động hệ thống thành công.", meta: new { total = list.Count });
        }

        // 3e. GET: api/system-admin/log-files — Phần 4: Liệt kê các tệp .log rolling theo ngày trên server
        [HttpGet("log-files")]
        public IActionResult LayDanhSachFileLog([FromQuery] string? loaiLog = null)
        {
            var files = RollingFileLogService.ListLogFiles(loaiLog);
            return ApiResult.Ok(
                files,
                "Lấy danh sách tệp .log trên máy chủ thành công.",
                meta: new
                {
                    total = files.Count,
                    soFileActivity = files.Count(f => f.LoaiLog == "Activity"),
                    soFileError = files.Count(f => f.LoaiLog == "Error"),
                    thuMucLog = "Logs/"
                });
        }

        // 3f. GET: api/system-admin/log-files/{fileName}/preview — Xem nhanh nội dung các dòng cuối của tệp .log
        [HttpGet("log-files/{fileName}/preview")]
        public IActionResult XemNoiDungFileLog(string fileName, [FromQuery] int soDongCuoi = 200)
        {
            var preview = RollingFileLogService.ReadTail(fileName, soDongCuoi);
            if (preview == null)
                return ApiResult.NotFound($"Không tìm thấy tệp log hợp lệ '{fileName}'.", "LOG_FILE_NOT_FOUND");

            return ApiResult.Ok(preview, $"Đọc {preview.SoDongHienThi}/{preview.TongSoDong} dòng cuối của tệp '{preview.TenFile}' thành công.");
        }

        // 3g. GET: api/system-admin/log-files/{fileName}/download — Tải về tệp .log nguyên bản từ server (chống Path Traversal)
        [HttpGet("log-files/{fileName}/download")]
        public IActionResult TaiFileLog(string fileName)
        {
            string? fullPath = RollingFileLogService.ResolveSafeLogPath(fileName);
            if (fullPath == null)
                return ApiResult.NotFound($"Không tìm thấy tệp log hợp lệ '{fileName}'.", "LOG_FILE_NOT_FOUND");

            byte[]? bytes = RollingFileLogService.ReadAllBytesSafe(fileName);
            if (bytes == null)
                return ApiResult.NotFound($"Không thể đọc tệp log '{fileName}'.", "LOG_FILE_NOT_FOUND");

            int callerId = User.GetUserId();
            string cleanName = Path.GetFileName(fullPath);
            _nhatKyBus.GhiNhatKy(
                callerId,
                "TAI_FILE_LOG",
                "log_file",
                cleanName,
                $"SystemAdmin tải về tệp nhật ký máy chủ '{cleanName}' ({bytes.Length} bytes).");

            return File(bytes, "text/plain; charset=utf-8", cleanName);
        }

        // 3c. GET: api/system-admin/lich-su-email — Phần 2 (V3): Đã gỡ khỏi phạm vi System Admin (chặn cứng 403)
        [HttpGet("lich-su-email")]
        public IActionResult LayLichSuEmail(
            [FromQuery] int? nguoiNhanId = null,
            [FromQuery] string? loaiEmail = null,
            [FromQuery] int soLuong = 100)
        {
            return ApiResult.Forbidden(
                "Lịch sử gửi email nghiệp vụ không thuộc phạm vi của System Admin. Phạm vi Admin chỉ gồm Khởi tạo Giám đốc và Giám sát Log.",
                "SYSTEM_ADMIN_SCOPE_RESTRICTED");
        }

        // 3d. POST: api/system-admin/lich-su-email/12/gui-lai — Phần 2 (V3): Chặn cứng khỏi phạm vi System Admin
        [HttpPost("lich-su-email/{maEmail:int}/gui-lai")]
        public IActionResult GuiLaiEmail(int maEmail, [FromBody] GuiLaiEmailRequestDTO? dto = null)
        {
            return ApiResult.Forbidden(
                "Thao tác gửi lại email nghiệp vụ không thuộc phạm vi của System Admin.",
                "SYSTEM_ADMIN_SCOPE_RESTRICTED");
        }
    }
}
