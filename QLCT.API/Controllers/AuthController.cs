using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLCT.API.Helpers;
using QLCT.API.Services;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly NguoiDungBUS _nguoiDungBus;
        private readonly NhanSuBUS _nhanSuBus;
        private readonly CongTrinhBUS _congTrinhBus;
        private readonly PasswordResetBUS _passwordResetBus;
        private readonly IEmailService _emailService;
        private readonly JwtService _jwtService;

        public AuthController(
            NguoiDungBUS nguoiDungBus,
            NhanSuBUS nhanSuBus,
            CongTrinhBUS congTrinhBus,
            PasswordResetBUS passwordResetBus,
            IEmailService emailService,
            JwtService jwtService)
        {
            _nguoiDungBus = nguoiDungBus;
            _nhanSuBus = nhanSuBus;
            _congTrinhBus = congTrinhBus;
            _passwordResetBus = passwordResetBus;
            _emailService = emailService;
            _jwtService = jwtService;
        }

        // POST: api/auth/login — Public: xác thực tài khoản và phát hành JWT Bearer Token
        [HttpPost("login")]
        [AllowAnonymous]
        public IActionResult Login([FromBody] LoginRequestDTO req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.TenDangNhap) || string.IsNullOrWhiteSpace(req.MatKhau))
            {
                var fieldErrors = new Dictionary<string, string[]>();
                if (string.IsNullOrWhiteSpace(req?.TenDangNhap))
                    fieldErrors["tenDangNhap"] = new[] { "Tên đăng nhập không được để trống." };
                if (string.IsNullOrWhiteSpace(req?.MatKhau))
                    fieldErrors["matKhau"] = new[] { "Mật khẩu không được để trống." };

                return ApiResult.BadRequest("Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.", "VALIDATION_ERROR", fieldErrors);
            }

            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var result = _nguoiDungBus.DangNhap(req, ip);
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

        // POST: api/auth/logout — Yêu cầu JWT: ghi nhận thời điểm đăng xuất (DB + file .log) & thu hồi ngay JWT hiện tại
        [HttpPost("logout")]
        [Authorize]
        public IActionResult Logout()
        {
            int userId = User.GetUserId();
            string username = User.Identity?.Name ?? $"UserId={userId}";
            string role = User.GetRole();
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            var result = _nguoiDungBus.DangXuat(userId, username, role, ip);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.OkMessage(
                result.ThongBao,
                meta: new
                {
                    userId,
                    tenDangNhap = username,
                    thoiGianDangXuat = DateTime.Now,
                    jwtRevoked = true
                });
        }

        // GET: api/auth/me — Yêu cầu JWT: trả thông tin user, trạng thái duyệt hồ sơ & danh sách quyền/menu cho Frontend
        [HttpGet("me")]
        [Authorize]
        public IActionResult GetMe()
        {
            int userId = User.GetUserId();
            if (userId <= 0)
                return ApiResult.Unauthorized("Token không chứa định danh người dùng hợp lệ.", "UNAUTHORIZED");

            var user = _nguoiDungBus.LayTheoId(userId);
            if (user == null)
                return ApiResult.Unauthorized("Tài khoản không còn tồn tại trong hệ thống.", "ACCOUNT_NOT_FOUND");

            // Nhánh Kỹ thuật (SystemAdmin) đứng ngoài sơ đồ tổ chức — không đọc hay lộ dữ liệu hồ sơ nhân sự công ty
            HoSoTrangThaiMeDTO? hoSoMe = null;
            if (!User.IsSystemAdmin())
            {
                var hoSo = _nhanSuBus.LayTheoMaNd(userId);
                if (hoSo != null)
                {
                    hoSoMe = new HoSoTrangThaiMeDTO
                    {
                        MaHs = hoSo.MaHs,
                        MaNhanVien = hoSo.MaNhanVien,
                        MaPhongBan = hoSo.MaPhongBan,
                        MaCodePhongBan = hoSo.MaCodePhongBan,
                        TenPhongBan = hoSo.TenPhongBan,
                        CapBac = hoSo.CapBac,
                        ChucDanh = hoSo.ChucDanh,
                        TrangThaiLamViec = hoSo.TrangThai,
                        TrangThaiDuyet = hoSo.TrangThaiDuyet,
                        LyDoTuChoi = hoSo.LyDoTuChoi,
                        DuongDanCv = hoSo.DuongDanCv,
                        NguoiDuyetId = hoSo.NguoiDuyetId,
                        TenNguoiDuyet = hoSo.TenNguoiDuyet,
                        NgayDuyet = hoSo.NgayDuyet
                    };
                }
            }
            else
            {
                // Ẩn thông tin phòng ban/chức danh nghiệp vụ khỏi payload của SystemAdmin
                user.MaPhongBan = null;
                user.TenPhongBan = null;
                user.CapBac = null;
                user.ChucDanh = "Quản trị kỹ thuật hệ thống";
            }

            var (permissions, menus) = XayDungQuyenVaMenu(user, hoSoMe);

            int soDuAnDangThamGia = 0;
            bool hoSoChinhThuc = hoSoMe != null
                && (string.Equals(hoSoMe.TrangThaiDuyet, "Chính thức", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(hoSoMe.TrangThaiDuyet, "Đã cấp tài khoản", StringComparison.OrdinalIgnoreCase));
            if (!User.IsSystemAdmin() && !User.IsGiamDoc() && (User.IsManager() || hoSoChinhThuc))
            {
                var daRes = _congTrinhBus.LayDuAnCuaToi(userId);
                if (daRes.ThanhCong && daRes.DuLieu != null)
                    soDuAnDangThamGia = daRes.DuLieu.Count;
            }

            var emptyState = XayDungEmptyState(user, hoSoMe, soDuAnDangThamGia);

            var data = new AuthMeResponseDTO
            {
                User = user,
                HoSo = hoSoMe,
                EmptyState = emptyState,
                SoDuAnDangThamGia = soDuAnDangThamGia,
                Permissions = permissions,
                Menus = menus
            };

            string maCodePb = hoSoMe?.MaCodePhongBan?.ToUpperInvariant() ?? User.GetMaCodePhongBan();
            string roleKey = XacDinhRoleKey(user, maCodePb);
            return ApiResult.Ok(
                data,
                "Lấy thông tin phiên đăng nhập thành công.",
                meta: new
                {
                    roleKey,
                    claimUserId = userId,
                    claimRole = User.GetRole(),
                    claimNhanhQuyen = User.GetNhanhQuyen(),
                    claimMaPhongBan = User.GetMaPhongBan(),
                    claimMaCodePhongBan = maCodePb,
                    claimPhienBanPhien = User.GetPhienBanPhien(),
                    dataScope = DepartmentScopeHelper.DescribeScope(User, maCodePb),
                    laToanCongTy = User.IsGiamDoc()
                });
        }

        // POST: api/auth/forgot-password — Public: sinh token có hạn 15 phút (lưu SHA-256) & gửi email đặt lại mật khẩu
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDTO req)
        {
            string? ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var res = _passwordResetBus.YeuCauQuenMatKhau(req?.Email, ip, expireMinutes: 15);
            if (!res.HopLe)
                return ApiResult.BadRequest(res.ThongBao, "VALIDATION_ERROR", res.FieldErrors);

            bool emailThanhCong = false;
            string thongBaoEmail = "Không phát sinh email vì địa chỉ không khớp tài khoản hoạt động.";
            string? tenFileEml = null;

            if (res.CoTaiKhoan)
            {
                var mailRes = await _emailService.GuiEmailQuenMatKhauAsync(
                    nguoiNhanId: res.MaNd,
                    hoTen: res.HoTen,
                    tenDangNhap: res.TenDangNhap,
                    emailNhan: res.Email,
                    resetToken: res.RawToken,
                    ngayHetHan: res.NgayHetHan,
                    dungHopThuGiaLap: req?.DungHopThuGiaLap ?? false);

                emailThanhCong = mailRes.ThanhCong;
                thongBaoEmail = mailRes.ThongBao;
                if (!string.IsNullOrWhiteSpace(mailRes.DuongDanFileEml))
                    tenFileEml = Path.GetFileName(mailRes.DuongDanFileEml);
            }

            // Tuyệt đối không trả raw token hoặc mật khẩu trong JSON response
            return ApiResult.OkMessage(
                res.ThongBao,
                meta: new
                {
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail,
                    thoiHanPhut = 15,
                    fileHopThuKiemThu = tenFileEml
                });
        }

        // POST: api/auth/reset-password — Public: xác thực token chưa dùng & còn hạn, băm PBKDF2 mật khẩu mới & thu hồi JWT cũ
        [HttpPost("reset-password")]
        [AllowAnonymous]
        public IActionResult ResetPassword([FromBody] ResetPasswordRequestDTO req)
        {
            var res = _passwordResetBus.DatLaiMatKhau(req?.Token, req?.MatKhauMoi);
            if (!res.ThanhCong)
                return ApiResult.BadRequest(res.ThongBao, res.ErrorCode, res.FieldErrors);

            return ApiResult.OkMessage(res.ThongBao);
        }

        private static string XacDinhRoleKey(NguoiDungResponseDTO user, string maCodePb)
        {
            string role = user.TenVaiTro ?? string.Empty;
            string pb = (maCodePb ?? string.Empty).Trim().ToUpperInvariant();
            if (string.Equals(role, "SystemAdmin", StringComparison.OrdinalIgnoreCase)) return "SYSTEM_ADMIN";
            if (string.Equals(role, "GiamDoc", StringComparison.OrdinalIgnoreCase)) return "GIAM_DOC";

            bool laTp = string.Equals(role, "Manager", StringComparison.OrdinalIgnoreCase);
            if (pb == DepartmentScopeHelper.PTCHC)
                return laTp ? "TP_TCHC" : "NV_TCHC";
            if (pb == DepartmentScopeHelper.PNS)
                return laTp ? "TP_NHANSU" : "NV_NHANSU";
            if (pb == DepartmentScopeHelper.PDT)
                return laTp ? "TP_DAUTHAU" : "NV_DAUTHAU";
            if (pb == DepartmentScopeHelper.PTC)
                return laTp ? "TP_THICONG" : "NV_THICONG";
            if (pb == DepartmentScopeHelper.PVT)
                return laTp ? "TP_VATTU" : "NV_VATTU";
            if (pb == DepartmentScopeHelper.PKT)
                return laTp ? "TP_KETOAN" : "NV_KETOAN";

            return laTp ? "TRUONG_PHONG" : "NHAN_VIEN";
        }

        private static (List<string> Permissions, List<MenuItemDTO> Menus) XayDungQuyenVaMenu(
            NguoiDungResponseDTO user,
            HoSoTrangThaiMeDTO? hoSo)
        {
            var permissions = new List<string> { "auth.me" };
            var menus = new List<MenuItemDTO>();

            string maCodePb = hoSo?.MaCodePhongBan?.ToUpperInvariant() ?? (user.MaCodePhongBan ?? string.Empty).ToUpperInvariant();
            string roleKey = XacDinhRoleKey(user, maCodePb);
            bool hoSoChinhThuc = hoSo == null
                || string.Equals(hoSo.TrangThaiDuyet, "Chính thức", StringComparison.OrdinalIgnoreCase)
                || string.Equals(hoSo.TrangThaiDuyet, "Đã cấp tài khoản", StringComparison.OrdinalIgnoreCase);

            // Nhân viên chưa được duyệt hồ sơ tự khai -> chỉ hiển thị Hồ sơ cá nhân
            if (!hoSoChinhThuc && roleKey is not "SYSTEM_ADMIN" and not "GIAM_DOC" && !roleKey.StartsWith("TP_"))
            {
                permissions.AddRange(new[] { "profile.self.view", "profile.self.update" });
                menus.Add(new MenuItemDTO { Code = "my_profile", Label = "Hồ sơ của tôi", Path = "/HoSoCuaToi", Icon = "bi-person-vcard-fill" });
                return (permissions.Distinct().ToList(), menus);
            }

            switch (roleKey)
            {
                case "SYSTEM_ADMIN":
                    permissions.AddRange(new[]
                    {
                        "system.giamdoc.init",
                        "system.error_logs.view",
                        "system.audit_logs.view",
                        "system.log_files.view",
                        "system.log_files.download"
                    });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_admin", Label = "Tổng quan", Path = "/Admin/Index", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "init_director", Label = "Khởi tạo Giám đốc", Path = "/Admin/KhoiTaoGiamDoc", Icon = "bi-person-badge-fill" },
                        new MenuItemDTO { Code = "system_logs", Label = "Giám sát Log", Path = "/Admin/ErrorLogs", Icon = "bi-bug-fill" }
                    });
                    break;

                case "GIAM_DOC":
                    permissions.AddRange(new[]
                    {
                        "director.dashboard",
                        "director.create_tp_tchc",
                        "hr.approve_director",
                        "hr.view_all",
                        "departments.manage"
                    });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_giamdoc", Label = "Tổng quan điều hành", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "create_tp_tchc", Label = "Tạo TP TC–HC", Path = "/NhanSu/TaoTruongPhongTchc", Icon = "bi-person-badge-fill" },
                        new MenuItemDTO { Code = "approve_hr", Label = "Duyệt hồ sơ", Path = "/NhanSu/DuyetHoSo", Icon = "bi-patch-check-fill" },
                        new MenuItemDTO { Code = "departments", Label = "Phòng ban", Path = "/PhongBan", Icon = "bi-diagram-3-fill" },
                        new MenuItemDTO { Code = "monitor_projects", Label = "Công trình", Path = "/PhanHe/GiamSatCongTrinh", Icon = "bi-buildings-fill" }
                    });
                    break;

                case "TP_TCHC":
                    permissions.AddRange(new[]
                    {
                        "tchc.dashboard_manager",
                        "tchc.profile.create_submit",
                        "tchc.profile.track_approval"
                    });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_tp_tchc", Label = "Tổng quan Hành chính", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "tchc_submit_hr", Label = "Lập hồ sơ trình duyệt", Path = "/NhanSu/TrinhDuyetHoSo", Icon = "bi-file-earmark-person-fill" },
                        new MenuItemDTO { Code = "tchc_admin_manage", Label = "Quản lý Hành chính", Path = "/PhanHe/QuanLyHanhChinh", Icon = "bi-folder-check" }
                    });
                    break;

                case "NV_TCHC":
                    permissions.AddRange(new[]
                    {
                        "tchc.dashboard_staff",
                        "tchc.email.company"
                    });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_nv_tchc", Label = "Tổng quan", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "tchc_company_email", Label = "Cấp Email công ty", Path = "/PhanHe/CapEmailHanhChinh", Icon = "bi-envelope-at-fill" }
                    });
                    break;

                case "TP_NHANSU":
                    permissions.AddRange(new[]
                    {
                        "hr.dashboard_manager",
                        "hr.view_all",
                        "hr.account.issue",
                        "hr.account.assign_role"
                    });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_tp_pns", Label = "Tổng quan Nhân sự", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "hr_issue_account_tp", Label = "Cấp TK & Gán vai trò", Path = "/NhanSu/CapTaiKhoanNhanSu", Icon = "bi-key-fill" },
                        new MenuItemDTO { Code = "hr_directory", Label = "Danh sách Nhân sự", Path = "/NhanSu", Icon = "bi-people-fill" }
                    });
                    break;

                case "NV_NHANSU":
                    permissions.AddRange(new[]
                    {
                        "hr.dashboard_staff",
                        "hr.account.issue",
                        "hr.account.assign_role",
                        "hr.monitor_projects"
                    });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_nv_pns", Label = "Tổng quan", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "hr_issue_account_nv", Label = "Cấp TK & Gán vai trò", Path = "/NhanSu/CapTaiKhoanNhanSu?trangThaiDuyet=Đã+duyệt+-+Chờ+cấp+TK", Icon = "bi-key-fill" },
                        new MenuItemDTO { Code = "hr_monitor_projects", Label = "Theo dõi NS Công trình", Path = "/PhanHe/TheoDoiNhanSuCongTrinh", Icon = "bi-person-lines-fill" }
                    });
                    break;

                case "TP_DAUTHAU":
                    permissions.AddRange(new[] { "bidding.dashboard_manager", "bidding.menu_manager" });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_tp_pdt", Label = "Tổng quan Đấu thầu", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "bidding_manage_pack", Label = "Quản lý & Đóng gói thầu", Path = "/PhanHe/QuanLyDongGoiThau", Icon = "bi-briefcase-fill" }
                    });
                    break;

                case "NV_DAUTHAU":
                    permissions.AddRange(new[] { "bidding.dashboard_staff", "bidding.menu_staff" });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_nv_pdt", Label = "Tổng quan công việc", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "bidding_draft", Label = "Soạn thảo gói thầu", Path = "/PhanHe/SoanThaoGoiThau", Icon = "bi-file-earmark-text-fill" }
                    });
                    break;

                case "TP_THICONG":
                    permissions.AddRange(new[] { "construction.dashboard_manager", "construction.menu_manager" });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_tp_ptc", Label = "Tổng quan Thi công", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "ptc_projects", Label = "Công trình trúng thầu", Path = "/PhanHe/CongTrinhTrungThau", Icon = "bi-kanban-fill" },
                        new MenuItemDTO { Code = "ptc_assignments", Label = "Phân công nhân sự", Path = "/PhanHe/PhanCongNhanSu", Icon = "bi-person-check-fill" },
                        new MenuItemDTO { Code = "ptc_monitor", Label = "Giám sát Nhật ký thi công", Path = "/PhanHe/GiamSatThiCong", Icon = "bi-clipboard-data" }
                    });
                    break;

                case "NV_THICONG":
                    permissions.AddRange(new[] { "construction.dashboard_staff", "construction.menu_staff" });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_nv_ptc", Label = "Tổng quan Công việc", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "my_projects", Label = "Công trình của tôi", Path = "/PhanHe/CongTrinhCuaToi", Icon = "bi-easel2-fill" },
                        new MenuItemDTO { Code = "write_logs", Label = "Ghi nhật ký", Path = "/PhanHe/GhiNhatKyThiCong", Icon = "bi-journal-plus" },
                        new MenuItemDTO { Code = "create_materials", Label = "Đề xuất vật tư thi công", Path = "/PhanHe/LapPhieuVatTu", Icon = "bi-box-seam-fill" }
                    });
                    break;

                case "TP_VATTU":
                    permissions.AddRange(new[] { "materials.dashboard_manager", "materials.menu_manager" });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_tp_pvt", Label = "Tổng quan Vật tư", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "pvt_approve_pending", Label = "Duyệt phiếu vật tư", Path = "/PhanHe/DuyetPhieuVatTu", Icon = "bi-check2-square" },
                        new MenuItemDTO { Code = "pvt_summary", Label = "Tổng hợp vật tư", Path = "/PhanHe/TongHopVatTu", Icon = "bi-boxes" }
                    });
                    break;

                case "NV_VATTU":
                    permissions.AddRange(new[] { "materials.dashboard_staff", "materials.menu_staff" });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_nv_pvt", Label = "Tổng quan Tiếp nhận", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "pvt_receive_check", Label = "Tiếp nhận phiếu vật tư", Path = "/PhanHe/TiepNhanPhieuVatTu", Icon = "bi-clipboard-check-fill" }
                    });
                    break;

                case "TP_KETOAN":
                    permissions.AddRange(new[] { "accounting.dashboard_manager", "accounting.menu_manager" });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_tp_pkt", Label = "Tổng quan Kế toán", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "pkt_approve_finance", Label = "Duyệt tài chính", Path = "/PhanHe/DuyetTaiChinh", Icon = "bi-cash-coin" },
                        new MenuItemDTO { Code = "pkt_reconcile_all", Label = "Đối soát tổng hợp", Path = "/PhanHe/DoiSoatTongHop", Icon = "bi-file-earmark-spreadsheet-fill" }
                    });
                    break;

                case "NV_KETOAN":
                    permissions.AddRange(new[] { "accounting.dashboard_staff", "accounting.menu_staff" });
                    menus.AddRange(new[]
                    {
                        new MenuItemDTO { Code = "dashboard_nv_pkt", Label = "Tổng quan Đối soát", Path = "/Home/Dashboard", Icon = "bi-speedometer2" },
                        new MenuItemDTO { Code = "pkt_readonly_projects", Label = "Đối soát Công trình", Path = "/PhanHe/TraCuuCongTrinh", Icon = "bi-folder2-open" },
                        new MenuItemDTO { Code = "pkt_readonly_logs", Label = "Đối soát Nhật ký", Path = "/PhanHe/TraCuuNhatKy", Icon = "bi-journal-text" },
                        new MenuItemDTO { Code = "pkt_readonly_materials", Label = "Đối soát Chứng từ", Path = "/PhanHe/TraCuuPhieuVatTu", Icon = "bi-receipt" }
                    });
                    break;

                default:
                    permissions.AddRange(new[] { "profile.self.view" });
                    menus.Add(new MenuItemDTO { Code = "dashboard_default", Label = "Tổng quan", Path = "/Home/Dashboard", Icon = "bi-speedometer2" });
                    break;
            }

            return (permissions.Distinct().ToList(), menus);
        }

        /// <summary>
        /// Phần 3: Chuẩn hóa bộ chuỗi thông báo hướng dẫn & nút điều hướng cho 3 trường hợp Màn hình trống (Empty State)
        /// </summary>
        private static EmptyStateInfoDTO XayDungEmptyState(
            NguoiDungResponseDTO user,
            HoSoTrangThaiMeDTO? hoSo,
            int soDuAnDangThamGia)
        {
            string role = user.TenVaiTro ?? string.Empty;
            if (string.Equals(role, "SystemAdmin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(role, "GiamDoc", StringComparison.OrdinalIgnoreCase))
            {
                return new EmptyStateInfoDTO { Loai = "NONE", CanChanDuLieuCongTy = false };
            }

            string trangThai = hoSo?.TrangThaiDuyet ?? "Nháp";

            // Trường hợp 1: Chưa hoàn tất tự khai hồ sơ / chưa tải lên CV ('Nháp')
            if (hoSo == null || string.Equals(trangThai, "Nháp", StringComparison.OrdinalIgnoreCase))
            {
                bool thieuCv = string.IsNullOrWhiteSpace(hoSo?.DuongDanCv);
                return new EmptyStateInfoDTO
                {
                    Loai = "CHUA_HOAN_TAT_HO_SO",
                    TrangThaiHienTai = "Nháp",
                    TieuDe = "Hồ sơ cá nhân của bạn chưa hoàn tất",
                    ThongBaoHuongDan = thieuCv
                        ? "Tài khoản của bạn mới được khởi tạo ở trạng thái Nháp. Vui lòng cập nhật đầy đủ thông tin cá nhân, tải lên tệp CV (PDF/DOCX) và gửi yêu cầu phê duyệt để được mở khóa dữ liệu công trình."
                        : "Bạn đã tải lên CV nhưng hồ sơ vẫn đang ở trạng thái Nháp. Vui lòng kiểm tra đủ thông tin cá nhân và bấm 'Gửi yêu cầu phê duyệt'.",
                    NhanNutDieuHuong = "Hoàn tất hồ sơ & Tải lên CV",
                    DuongDanDieuHuong = "/HoSoCuaToi",
                    CanChanDuLieuCongTy = string.Equals(role, "NhanVien", StringComparison.OrdinalIgnoreCase)
                };
            }

            // Trường hợp 2a: Đang chờ Giám đốc / Trưởng phòng phê duyệt ('Chờ duyệt')
            if (string.Equals(trangThai, "Chờ duyệt", StringComparison.OrdinalIgnoreCase))
            {
                return new EmptyStateInfoDTO
                {
                    Loai = "CHO_PHE_DUYET",
                    TrangThaiHienTai = "Chờ duyệt",
                    TieuDe = "Hồ sơ của bạn đang chờ phê duyệt",
                    ThongBaoHuongDan = "Hồ sơ tự khai và tệp CV của bạn đã được gửi thành công và đang chờ Giám đốc / Trưởng phòng xem xét. Trong thời gian chờ duyệt, dữ liệu công ty được tạm ẩn để đảm bảo an toàn thông tin.",
                    NhanNutDieuHuong = "Xem lại hồ sơ đã gửi",
                    DuongDanDieuHuong = "/HoSoCuaToi",
                    CanChanDuLieuCongTy = string.Equals(role, "NhanVien", StringComparison.OrdinalIgnoreCase)
                };
            }

            // Trường hợp 2b: Hồ sơ bị từ chối kèm lý do ('Từ chối')
            if (string.Equals(trangThai, "Từ chối", StringComparison.OrdinalIgnoreCase))
            {
                return new EmptyStateInfoDTO
                {
                    Loai = "BI_TU_CHOI",
                    TrangThaiHienTai = "Từ chối",
                    TieuDe = "Hồ sơ của bạn bị từ chối — Cần chỉnh sửa lại",
                    ThongBaoHuongDan = "Người phê duyệt đã yêu cầu bổ sung/điều chỉnh hồ sơ cá nhân hoặc CV của bạn. Vui lòng xem lý do từ chối bên dưới, cập nhật lại và bấm 'Gửi yêu cầu phê duyệt' lần nữa.",
                    LyDoTuChoi = hoSo.LyDoTuChoi,
                    NhanNutDieuHuong = "Chỉnh sửa hồ sơ & Gửi duyệt lại",
                    DuongDanDieuHuong = "/HoSoCuaToi",
                    CanChanDuLieuCongTy = string.Equals(role, "NhanVien", StringComparison.OrdinalIgnoreCase)
                };
            }

            // Trường hợp 3: Hồ sơ đã 'Chính thức' nhưng Nhân viên chưa được phân công công trình nào
            if (string.Equals(role, "NhanVien", StringComparison.OrdinalIgnoreCase) && soDuAnDangThamGia == 0)
            {
                return new EmptyStateInfoDTO
                {
                    Loai = "CHUA_CO_CONG_TRINH",
                    TrangThaiHienTai = "Chính thức",
                    TieuDe = "Bạn chưa được phân công vào công trình nào",
                    ThongBaoHuongDan = "Hồ sơ cá nhân của bạn đã được phê duyệt Chính thức. Hiện tại bạn chưa tham gia công trình nào — khi Giám đốc hoặc Trưởng phòng phân công gói thầu/công trình mới, hệ thống sẽ gửi Email thông báo và hiển thị ngay tại đây.",
                    NhanNutDieuHuong = "Xem hồ sơ cá nhân",
                    DuongDanDieuHuong = "/HoSoCuaToi",
                    CanChanDuLieuCongTy = false
                };
            }

            return new EmptyStateInfoDTO
            {
                Loai = "NONE",
                TrangThaiHienTai = trangThai,
                CanChanDuLieuCongTy = false
            };
        }
    }
}
