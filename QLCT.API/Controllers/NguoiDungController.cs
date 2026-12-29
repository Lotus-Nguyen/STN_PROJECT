using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLCT.API.Helpers;
using QLCT.API.Services;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class NguoiDungController : ControllerBase
    {
        private readonly NguoiDungBUS _bus;
        private readonly NhatKyHeThongBUS _nhatKyBus;
        private readonly IEmailService _emailService;
        private readonly JwtService _jwtService;

        public NguoiDungController(
            NguoiDungBUS bus,
            NhatKyHeThongBUS nhatKyBus,
            IEmailService emailService,
            JwtService jwtService)
        {
            _bus = bus;
            _nhatKyBus = nhatKyBus;
            _emailService = emailService;
            _jwtService = jwtService;
        }

        // POST: api/NguoiDung/login — Public (giữ tương thích ngược, đồng thời phát hành JWT Bearer Token)
        [HttpPost("login")]
        [AllowAnonymous]
        public IActionResult DangNhap([FromBody] LoginRequestDTO req)
        {
            var result = _bus.DangNhap(req);
            if (!result.ThanhCong || result.DuLieu == null)
                return ApiResult.Unauthorized(result.ThongBao, "INVALID_CREDENTIALS");

            var (token, expiresAt) = _jwtService.GenerateToken(result.DuLieu);
            var payload = new LoginResponseDTO
            {
                AccessToken = token,
                TokenType = "Bearer",
                ExpiresAt = expiresAt,
                User = result.DuLieu
            };

            return ApiResult.Ok(payload, result.ThongBao);
        }

        // GET: api/NguoiDung/kiem-tra-phien — Đọc trực tiếp UserId & PhienBanPhien từ JWT Claims
        [HttpGet("kiem-tra-phien")]
        public IActionResult KiemTraPhienHienTai()
        {
            int userId = User.GetUserId();
            int? phienBan = User.GetPhienBanPhien();
            var result = _bus.KiemTraPhien(userId, phienBan);
            if (!result.HopLe)
                return ApiResult.Unauthorized(result.ThongBao, "SESSION_REVOKED", result);

            return ApiResult.Ok(result, result.ThongBao);
        }

        // GET: api/NguoiDung/5/kiem-tra-phien (giữ tương thích ngược, kiểm tra quyền từ JWT Claims)
        [HttpGet("{id:int}/kiem-tra-phien")]
        public IActionResult KiemTraPhien(int id, [FromQuery] int? phienBan = null)
        {
            int callerId = User.GetUserId();
            if (id != callerId)
                return ApiResult.Forbidden("Bạn chỉ có thể kiểm tra phiên đăng nhập của chính mình.");

            int? phienBanCheck = id == callerId ? (User.GetPhienBanPhien() ?? phienBan) : phienBan;
            var result = _bus.KiemTraPhien(id, phienBanCheck);
            if (!result.HopLe)
                return ApiResult.Unauthorized(result.ThongBao, "SESSION_REVOKED", result);

            return ApiResult.Ok(result, result.ThongBao);
        }

        // GET: api/NguoiDung — Áp Data Scope: Giám đốc & Manager(PNS) xem toàn nhánh nghiệp vụ; Manager phòng khác chỉ xem đúng phòng mình
        [HttpGet]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult LayDanhSach()
        {
            var (maPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _bus);
            int? filterPb = DepartmentScopeHelper.CanViewAllCompanyHr(User, maCodePb) ? null : maPb;
            var list = _bus.LayDanhSachNghiepVu(filterPb);
            return ApiResult.Ok(
                list,
                "Lấy danh sách tài khoản nghiệp vụ thành công.",
                meta: new
                {
                    total = list.Count,
                    dataScope = DepartmentScopeHelper.DescribeScope(User, maCodePb),
                    maPhongBanFilter = filterPb
                });
        }

        // GET: api/NguoiDung/truong-phong-thi-cong — Dùng cho Giám đốc & Trưởng phòng Đấu thầu chọn Trưởng phòng Thi công khi đóng gói bàn giao công trình
        [HttpGet("truong-phong-thi-cong")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult LayTruongPhongThiCong()
        {
            var all = _bus.LayDanhSachNghiepVu(null);
            var list = all
                .Where(u => u.TrangThai == "Hoạt động"
                    && string.Equals(u.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(u.MaCodePhongBan, DepartmentScopeHelper.PTC, StringComparison.OrdinalIgnoreCase))
                .ToList();
            return ApiResult.Ok(list, "Lấy danh sách Trưởng phòng Thi công thành công.", meta: new { total = list.Count });
        }

        // POST: api/NguoiDung/giam-doc/tao-truong-phong-tchc (Phần 3 — V3, Bước 1)
        // Giám đốc tạo tài khoản cho Trưởng phòng Tổ chức – Hành chính (phụ trách hành chính) & gửi Email
        [HttpPost("giam-doc/tao-truong-phong-tchc")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public async Task<IActionResult> TaoTruongPhongToChucHanhChinh([FromBody] TaoTruongPhongTchcDTO dto)
        {
            int giamDocId = User.GetUserId();
            var result = _bus.TaoTruongPhongToChucHanhChinh(dto, giamDocId);

            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 403)
                    return ApiResult.Forbidden(result.ThongBao, result.ErrorCode ?? "FORBIDDEN");
                if (result.HttpStatus == 409)
                    return ApiResult.Conflict(result.ThongBao, result.ErrorCode ?? "CONFLICT");

                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR", result.FieldErrors);
            }

            bool emailThanhCong = false;
            string thongBaoEmail = "Không gửi email theo cấu hình yêu cầu.";

            if (dto.GuiEmailThongBao && result.DuLieu != null && result.MatKhauTam != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
            {
                var mailRes = await _emailService.GuiEmailCapTaiKhoanAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen,
                    emailNhan: result.DuLieu.Email,
                    tenDangNhap: result.DuLieu.TenDangNhap,
                    matKhau: result.MatKhauTam,
                    tenVaiTro: "Trưởng phòng",
                    tenPhongBan: result.DuLieu.TenPhongBan ?? "Phòng Tổ chức – Hành chính",
                    chucDanh: result.DuLieu.ChucDanh ?? "Trưởng phòng Tổ chức – Hành chính",
                    dungHopThuGiaLap: dto.DungHopThuGiaLap);

                emailThanhCong = mailRes.ThanhCong;
                thongBaoEmail = mailRes.ThongBao;
            }

            return ApiResult.Ok(
                result.DuLieu,
                result.ThongBao,
                meta: new
                {
                    phongBan = "PTCHC",
                    vaiTroHienThi = "Trưởng phòng",
                    trangThaiHoSo = "Chính thức",
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail
                });
        }

        // POST: api/NguoiDung/tao-tai-khoan-tinh-gon (Mục 2.2)
        //   - Giám đốc: tạo tài khoản tinh gọn cho Manager / NhanVien (chọn phòng ban qua Combobox + gửi Email)
        //   - Manager: chỉ được tạo NhanVien thuộc ĐÚNG phòng ban của mình (chặn tạo Manager / phòng khác)
        [HttpPost("tao-tai-khoan-tinh-gon")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public async Task<IActionResult> TaoTaiKhoanTinhGon([FromBody] TaoTaiKhoanTinhGonDTO dto)
        {
            int callerId = User.GetUserId();
            string callerRole = User.GetRole();
            var (callerMaPb, _) = DepartmentScopeHelper.ResolveDepartment(User, _bus);

            var result = _bus.TaoTaiKhoanTinhGon(dto, callerId, callerRole, callerMaPb);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 403)
                    return ApiResult.Forbidden(result.ThongBao, result.ErrorCode ?? "FORBIDDEN");
                if (result.HttpStatus == 409)
                    return ApiResult.Conflict(result.ThongBao, result.ErrorCode ?? "CONFLICT");

                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR", result.FieldErrors);
            }

            bool emailThanhCong = false;
            string thongBaoEmail = "Không gửi email theo cấu hình yêu cầu.";

            if (dto.GuiEmailThongBao && result.DuLieu != null && result.MatKhauTam != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
            {
                var mailRes = await _emailService.GuiEmailCapTaiKhoanAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen,
                    emailNhan: result.DuLieu.Email,
                    tenDangNhap: result.DuLieu.TenDangNhap,
                    matKhau: result.MatKhauTam,
                    tenVaiTro: result.DuLieu.TenVaiTro,
                    tenPhongBan: result.DuLieu.TenPhongBan,
                    chucDanh: result.DuLieu.ChucDanh,
                    dungHopThuGiaLap: dto.DungHopThuGiaLap);

                emailThanhCong = mailRes.ThanhCong;
                thongBaoEmail = mailRes.ThongBao;
            }

            return ApiResult.Ok(
                result.DuLieu,
                result.ThongBao,
                meta: new
                {
                    trangThaiHoSo = "Nháp",
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail
                });
        }

        // POST: api/NguoiDung
        [HttpPost]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public IActionResult ThemNguoiDung([FromBody] TaoNguoiDungDTO dto)
        {
            var result = _bus.ThemNguoiDung(dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // DELETE: api/NguoiDung/5
        [HttpDelete("{id:int}")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public IActionResult XoaNguoiDung(int id)
        {
            if (id == User.GetUserId())
                return ApiResult.BadRequest("Không thể tự xóa tài khoản đang đăng nhập.", "SELF_ACTION_FORBIDDEN");

            var result = _bus.XoaNguoiDung(id);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.OkMessage(result.ThongBao);
        }

        // ============================================================
        // LUỒNG QUẢN TRỊ: CẤP TÀI KHOẢN TỪ HỒ SƠ (FR-02), QUẢN TRỊ MANAGER & NHẬT KÝ
        // ============================================================

        // POST: api/NguoiDung/admin/cap-tai-khoan
        [HttpPost("admin/cap-tai-khoan")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public async Task<IActionResult> CapTaiKhoanTuHoSo([FromBody] CapTaiKhoanTuHoSoDTO dto)
        {
            // Đọc trực tiếp UserId từ JWT Claims (bỏ qua mọi nguoiThucHienId do client gửi lên)
            dto.NguoiThucHienId = User.GetUserId();

            var result = _bus.CapTaiKhoanTuHoSo(dto);
            if (!result.ThanhCong)
            {
                if (result.YeuCauDoiChieuEmail)
                {
                    return ApiResult.Conflict(
                        result.ThongBao,
                        "EMAIL_RECONCILIATION_REQUIRED",
                        data: result.TaiKhoanTrungEmail,
                        meta: new { yeuCauDoiChieuEmail = true });
                }
                return ApiResult.BadRequest(result.ThongBao);
            }

            bool emailThanhCong = false;
            string thongBaoEmail = result.MatKhauTam == null
                ? "Không gửi email mật khẩu mới vì đã đối chiếu cấp quyền trên tài khoản hiện có."
                : "Không gửi email theo cấu hình yêu cầu.";

            if (dto.GuiEmailThongBao && result.MatKhauTam != null && result.DuLieu != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
            {
                var mailRes = await _emailService.GuiEmailCapTaiKhoanAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen,
                    emailNhan: result.DuLieu.Email,
                    tenDangNhap: result.DuLieu.TenDangNhap,
                    matKhau: result.MatKhauTam,
                    tenVaiTro: result.DuLieu.TenVaiTro,
                    tenPhongBan: result.DuLieu.TenPhongBan,
                    chucDanh: result.DuLieu.ChucDanh);

                emailThanhCong = mailRes.ThanhCong;
                thongBaoEmail = mailRes.ThongBao;
            }

            return ApiResult.Ok(
                result.DuLieu,
                result.ThongBao,
                meta: new
                {
                    doiChieuEmailThanhCong = result.MatKhauTam == null,
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail
                });
        }

        // POST: api/NguoiDung/admin/tao-manager
        [HttpPost("admin/tao-manager")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public async Task<IActionResult> TaoTaiKhoanManager([FromBody] TaoTaiKhoanManagerDTO dto)
        {
            dto.NguoiThucHienId = User.GetUserId();

            var result = _bus.TaoTaiKhoanManager(dto);
            if (!result.ThanhCong)
            {
                if (result.YeuCauDoiChieuEmail)
                {
                    return ApiResult.Conflict(
                        result.ThongBao,
                        "EMAIL_RECONCILIATION_REQUIRED",
                        data: result.TaiKhoanTrungEmail,
                        meta: new { yeuCauDoiChieuEmail = true });
                }
                return ApiResult.BadRequest(result.ThongBao);
            }

            bool emailThanhCong = false;
            string thongBaoEmail = result.MatKhauTam == null
                ? "Không gửi email mật khẩu mới vì đã đối chiếu cấp quyền Manager trên tài khoản hiện có."
                : "Không gửi email theo cấu hình yêu cầu.";

            if (dto.GuiEmailThongBao && result.MatKhauTam != null && result.DuLieu != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
            {
                var mailRes = await _emailService.GuiEmailCapTaiKhoanAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen,
                    emailNhan: result.DuLieu.Email,
                    tenDangNhap: result.DuLieu.TenDangNhap,
                    matKhau: result.MatKhauTam,
                    tenVaiTro: result.DuLieu.TenVaiTro,
                    tenPhongBan: result.DuLieu.TenPhongBan,
                    chucDanh: result.DuLieu.ChucDanh);

                emailThanhCong = mailRes.ThanhCong;
                thongBaoEmail = mailRes.ThongBao;
            }

            return ApiResult.Ok(
                result.DuLieu,
                result.ThongBao,
                meta: new
                {
                    doiChieuEmailThanhCong = result.MatKhauTam == null,
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail
                });
        }

        // PUT: api/NguoiDung/admin/3/cap-quyen-manager
        [HttpPut("admin/{id:int}/cap-quyen-manager")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public IActionResult CapQuyenManager(int id, [FromBody] CapThuHoiQuyenManagerDTO? dto = null)
        {
            int callerId = User.GetUserId();
            var result = _bus.CapQuyenManager(id, callerId, dto?.LyDo);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // PUT: api/NguoiDung/admin/3/thu-hoi-manager
        [HttpPut("admin/{id:int}/thu-hoi-manager")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public IActionResult ThuHoiQuyenManager(int id, [FromBody] CapThuHoiQuyenManagerDTO? dto = null)
        {
            int callerId = User.GetUserId();
            var result = _bus.ThuHoiQuyenManager(id, dto?.MaVaiTroThayThe, callerId, dto?.LyDo);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // PUT: api/NguoiDung/admin/3/trang-thai
        [HttpPut("admin/{id:int}/trang-thai")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public IActionResult CapNhatTrangThaiTaiKhoan(int id, [FromBody] CapNhatTrangThaiTaiKhoanDTO dto)
        {
            dto.MaNd = id;
            dto.NguoiThucHienId = User.GetUserId();

            var result = _bus.CapNhatTrangThaiTaiKhoan(id, dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // GET: api/NguoiDung/admin/nhat-ky-he-thong
        [HttpGet("admin/nhat-ky-he-thong")]
        [Authorize(Policy = AuthPolicies.AdminOrGiamDoc)]
        public IActionResult LayNhatKyHeThong(
            [FromQuery] string? hanhDong = null,
            [FromQuery] int? nguoiThucHienId = null,
            [FromQuery] int soLuong = 100)
        {
            var list = _nhatKyBus.LayDanhSachNhatKy(hanhDong, nguoiThucHienId, soLuong);
            return ApiResult.Ok(list, "Lấy nhật ký hệ thống thành công.", meta: new { total = list.Count });
        }

        // GET: api/NguoiDung/admin/lich-su-email — Chỉ Nhánh Nghiệp vụ (Giám đốc / Trưởng phòng), chặn SystemAdmin
        [HttpGet("admin/lich-su-email")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult LayLichSuEmail(
            [FromQuery] int? nguoiNhanId = null,
            [FromQuery] string? loaiEmail = null,
            [FromQuery] int soLuong = 100)
        {
            var list = _nhatKyBus.LayLichSuEmail(nguoiNhanId, loaiEmail, soLuong);
            return ApiResult.Ok(list, "Lấy lịch sử gửi email thành công.", meta: new { total = list.Count });
        }

        // POST: api/NguoiDung/admin/lich-su-email/12/gui-lai (B2 / AC-08) — Chỉ Nhánh Nghiệp vụ, chặn SystemAdmin
        [HttpPost("admin/lich-su-email/{maEmail:int}/gui-lai")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public async Task<IActionResult> GuiLaiEmail(int maEmail, [FromBody] GuiLaiEmailRequestDTO? dto = null)
        {
            int callerId = User.GetUserId();
            var result = await _emailService.GuiLaiEmailAsync(
                maEmail: maEmail,
                nguoiThucHienId: callerId,
                dungHopThuGiaLap: dto?.DungHopThuGiaLap ?? false);

            if (result.DuLieu == null)
                return ApiResult.NotFound(result.ThongBao);

            return ApiResult.Ok(
                result.DuLieu,
                result.ThongBao,
                meta: new { thanhCong = result.ThanhCong });
        }
    }
}
