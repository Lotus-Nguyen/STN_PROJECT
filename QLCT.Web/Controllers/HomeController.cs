using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Models;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    /// <summary>
    /// Phần 4 (V3) — Điều hướng Trang chủ & Xây dựng Màn hình Trang chủ (Dashboard) chuyên biệt cho từng Role:
    ///   • System Admin -> /Admin/Index (Khởi tạo Giám đốc & Giám sát Log)
    ///   • Giám đốc, TP TC–HC, NV Hành chính -> Dashboard kết nối dữ liệu thật cho luồng Lập hồ sơ, Duyệt hồ sơ & Cấp tài khoản
    ///   • 8 Role thuộc 4 phòng ban (Đấu thầu, Thi công, Vật tư, Kế toán) -> Khung Dashboard & Menu chuyên biệt theo đúng vai trò (chưa cài đặt chức năng nghiệp vụ chi tiết)
    /// </summary>
    public class HomeController : Controller
    {
        private readonly ApiService _api;

        public HomeController(ApiService api)
        {
            _api = api;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return RedirectToAction("Login", "Account");

            if (SessionHelper.IsAdmin(user))
                return RedirectToAction("Index", "Admin");

            if (SessionHelper.IsUser(user))
            {
                var meRes = await _api.GetAsync<AuthMeResponseDTO>("api/auth/me");
                if (meRes.DuLieu?.EmptyState?.CanChanDuLieuCongTy == true)
                    return RedirectToAction("Index", "DuAnCuaToi");
            }

            return RedirectToAction(nameof(Dashboard));
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            if (user == null)
                return RedirectToAction("Login", "Account");

            if (SessionHelper.IsAdmin(user))
                return RedirectToAction("Index", "Admin");

            if (SessionHelper.IsUser(user))
            {
                var meRes = await _api.GetAsync<AuthMeResponseDTO>("api/auth/me");
                if (meRes.DuLieu?.EmptyState?.CanChanDuLieuCongTy == true)
                    return RedirectToAction("Index", "DuAnCuaToi");
            }

            string roleKey = RoleMenuService.GetRoleKey(user);
            var vm = new RoleDashboardViewModel
            {
                RoleKey = roleKey,
                RoleBadge = RoleMenuService.GetRoleDisplayLabel(user),
                DepartmentName = RoleMenuService.GetDepartmentDisplay(user),
                IsManagerRole = SessionHelper.IsGiamDoc(user) || SessionHelper.IsManager(user),
                CurrentUser = user
            };

            switch (roleKey)
            {
                case "GIAM_DOC":
                    await BuildGiamDocDashboardAsync(vm);
                    break;
                case "TP_TCHC":
                    await BuildTpTchcDashboardAsync(vm);
                    break;
                case "NV_TCHC":
                    BuildNvWelcomeDashboard(
                        vm,
                        "Phòng Tổ chức – Hành chính",
                        "Chào mừng bạn đến với khu vực Nhân viên Hành chính. Vui lòng chọn chức năng 'Cấp Email công ty' trên thanh menu phía trên.");
                    break;
                case "TP_NHANSU":
                    await BuildTpNhanSuDashboardAsync(vm);
                    break;
                case "NV_NHANSU":
                    BuildNvWelcomeDashboard(
                        vm,
                        "Phòng Nhân sự",
                        "Chào mừng bạn đến với khu vực Nhân viên Nhân sự. Vui lòng chọn mục 'Cấp TK & Gán vai trò' trên thanh menu phía trên để xem kết quả Giám đốc duyệt và tạo tài khoản cho nhân sự.");
                    break;
                case "TP_DAUTHAU":
                    BuildTpDauThauDashboard(vm);
                    break;
                case "NV_DAUTHAU":
                    BuildNvWelcomeDashboard(
                        vm,
                        "Phòng Đấu thầu",
                        "Chào mừng bạn đến với không gian làm việc Nhân viên Đấu thầu. Vui lòng chọn chức năng 'Soạn thảo gói thầu' trên thanh menu phía trên.");
                    break;
                case "TP_THICONG":
                    BuildTpThiCongDashboard(vm);
                    break;
                case "NV_THICONG":
                    BuildNvWelcomeDashboard(
                        vm,
                        "Phòng Thi công",
                        "Chào mừng bạn đến với không gian làm việc Nhân viên Thi công. Vui lòng chọn các mục tác nghiệp trên thanh menu phía trên (Công trình của tôi, Ghi nhật ký, Đề xuất vật tư thi công).");
                    break;
                case "TP_VATTU":
                    BuildTpVatTuDashboard(vm);
                    break;
                case "NV_VATTU":
                    BuildNvWelcomeDashboard(
                        vm,
                        "Phòng Vật tư",
                        "Chào mừng bạn đến với không gian làm việc Nhân viên Vật tư. Vui lòng chọn mục 'Tiếp nhận phiếu vật tư' trên thanh menu phía trên.");
                    break;
                case "TP_KETOAN":
                    BuildTpKeToanDashboard(vm);
                    break;
                case "NV_KETOAN":
                    BuildNvWelcomeDashboard(
                        vm,
                        "Phòng Kế toán",
                        "Chào mừng bạn đến với không gian làm việc Nhân viên Kế toán (Chỉ đọc). Vui lòng chọn các mục Đối soát trên thanh menu phía trên.");
                    break;
                default:
                    vm.HeaderTag = "Không gian làm việc cá nhân";
                    vm.PageTitle = $"Xin chào, {user.HoTen}";
                    vm.Subtitle = "Tài khoản của bạn chưa gắn phòng ban chuyên môn cụ thể.";
                    vm.ScopeNotice = "Vui lòng liên hệ Phòng Tổ chức – Hành chính để cập nhật phòng ban công tác.";
                    break;
            }

            return View(vm);
        }

        // ==================== 3 ROLE CÓ CHỨC NĂNG HOÀN CHỈNH Ở GIAI ĐOẠN HIỆN TẠI ====================

        private async Task BuildGiamDocDashboardAsync(RoleDashboardViewModel vm)
        {
            var choDuyetTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu/cho-duyet?trangThaiDuyet=Ch%E1%BB%9D+Gi%C3%A1m+%C4%91%E1%BB%91c+duy%E1%BB%87t");
            var pbTask = _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            var nsTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu");
            await Task.WhenAll(choDuyetTask, pbTask, nsTask);

            var choDuyet = choDuyetTask.Result.DuLieu ?? new();
            var pbs = (pbTask.Result.DuLieu ?? new()).Where(p => p.TrangThai == "Hoạt động").ToList();
            var ns = nsTask.Result.DuLieu ?? new();

            vm.HeaderTag = "Ban Giám đốc — Điều hành Toàn công ty";
            vm.PageTitle = "Trung tâm Điều hành Giám đốc (Manager)";
            vm.Subtitle = "Tạo tài khoản Trưởng phòng Tổ chức – Hành chính, kiểm duyệt (phê duyệt / từ chối) hồ sơ nhân sự trình duyệt và quản trị cơ cấu phòng ban.";
            vm.ScopeNotice = "Giai đoạn hiện tại đã hoàn thiện đầy đủ chức năng Tạo TP TC–HC, Duyệt hồ sơ nhân sự và Quản lý Phòng ban. Mục Giám sát Công trình đang ở dạng khung chờ giai đoạn sau.";

            vm.Kpis = new()
            {
                new() { Label = "Hồ sơ chờ Giám đốc duyệt", Value = choDuyet.Count.ToString(), SubText = "Do Phòng TC–HC lập trình duyệt", Icon = "bi-patch-check-fill", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Phòng ban hoạt động", Value = pbs.Count.ToString(), SubText = "BGD, PTCHC, PDT, PTC, PVT, PKT", Icon = "bi-diagram-3-fill", AccentClass = "accent-green", IconClass = "icon-green" },
                new() { Label = "Tổng hồ sơ nhân sự", Value = ns.Count.ToString(), SubText = "Đang quản lý trên hệ thống", Icon = "bi-people-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Tạo Trưởng phòng TC–HC", Description = "Khởi tạo tài khoản Trưởng phòng Tổ chức – Hành chính phụ trách hành chính và gửi Email thông tin đăng nhập.", ButtonText = "Mở form khởi tạo", Url = "/NhanSu/TaoTruongPhongTchc", Icon = "bi-person-badge-fill", IconClass = "icon-accent" },
                new() { Title = "2. Duyệt hồ sơ nhân sự", Description = "Xem lý lịch, vị trí việc làm, vai trò đề xuất và Phê duyệt / Từ chối hồ sơ do Phòng TC–HC trình lên.", ButtonText = "Đi tới kiểm duyệt", Url = "/NhanSu/DuyetHoSo", Icon = "bi-patch-check-fill", IconClass = "icon-cobalt" },
                new() { Title = "3. Quản lý Cơ cấu Phòng ban", Description = "Xem và quản lý danh mục các phòng ban trong sơ đồ tổ chức công ty.", ButtonText = "Mở danh mục Phòng ban", Url = "/PhongBan", Icon = "bi-diagram-3-fill", IconClass = "icon-green" }
            };

            vm.HoSoList = choDuyet.Take(6).ToList();
        }

        private async Task BuildTpTchcDashboardAsync(RoleDashboardViewModel vm)
        {
            var tdTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu/tchc/ho-so-trinh-duyet");
            await tdTask;

            var td = tdTask.Result.DuLieu ?? new();

            vm.HeaderTag = "Phòng Tổ chức – Hành chính (PTCHC) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Tổ chức – Hành chính";
            vm.Subtitle = "Lập hồ sơ nhân sự (lý lịch) gắn phòng ban, vị trí việc làm, vai trò đề xuất gửi Giám đốc phê duyệt và theo dõi kết quả trình duyệt.";
            vm.ScopeNotice = "Phân cấp Trưởng phòng Tổ chức – Hành chính (tách riêng với Phòng Nhân sự): chuyên lập & gửi hồ sơ nhân sự (lý lịch) trình Giám đốc duyệt; sau khi Giám đốc duyệt, Phòng Nhân sự sẽ tiếp nhận để cấp tài khoản & gán vai trò.";

            vm.Kpis = new()
            {
                new() { Label = "Chờ Giám đốc duyệt", Value = td.Count(x => x.TrangThaiDuyet == "Chờ Giám đốc duyệt").ToString(), SubText = "Đã trình lên Giám đốc", Icon = "bi-hourglass-split", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Giám đốc đã duyệt", Value = td.Count(x => x.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK").ToString(), SubText = "Đã chuyển Phòng Nhân sự cấp TK", Icon = "bi-patch-check-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Bị từ chối cần sửa", Value = td.Count(x => x.TrangThaiDuyet == "Từ chối").ToString(), SubText = "Cần bổ sung & gửi duyệt lại", Icon = "bi-x-octagon-fill", AccentClass = "", IconClass = "icon-ink" },
                new() { Label = "Đã cấp tài khoản", Value = td.Count(x => x.TrangThaiDuyet == "Đã cấp tài khoản").ToString(), SubText = "Phòng Nhân sự đã hoàn tất", Icon = "bi-check-circle-fill", AccentClass = "accent-green", IconClass = "icon-green" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Lập hồ sơ nhân sự trình Giám đốc", Description = "Tạo lý lịch nhân sự mới (Họ tên, CCCD, Email, Phòng ban, Vị trí việc làm, Vai trò đề xuất) và gửi Giám đốc duyệt.", ButtonText = "Lập hồ sơ ngay", Url = "/NhanSu/TrinhDuyetHoSo", Icon = "bi-file-earmark-person-fill", IconClass = "icon-accent" },
                new() { Title = "2. Quản lý Hành chính (Khung)", Description = "Khung quản trị văn thư, hành chính nội bộ cấp Trưởng phòng Tổ chức – Hành chính (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/QuanLyHanhChinh", Icon = "bi-folder-check", IconClass = "icon-cobalt" }
            };

            vm.HoSoList = td.Take(8).ToList();
        }

        private async Task BuildTpNhanSuDashboardAsync(RoleDashboardViewModel vm)
        {
            var tdTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu/tchc/ho-so-trinh-duyet");
            var nsTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu");
            await Task.WhenAll(tdTask, nsTask);

            var td = tdTask.Result.DuLieu ?? new();
            var ns = nsTask.Result.DuLieu ?? new();
            var choCap = td.Where(x => x.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK" && !x.DaCoTaiKhoan).ToList();

            vm.HeaderTag = "Phòng Nhân sự (PNS) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Nhân sự";
            vm.Subtitle = "Theo dõi trạng thái phê duyệt của Giám đốc, điều phối cấp tài khoản người dùng, gán đúng vai trò chức năng và quản lý danh sách nhân sự toàn công ty.";
            vm.ScopeNotice = "Phân cấp Trưởng phòng Nhân sự (tách riêng với Phòng Tổ chức – Hành chính): căn cứ kết quả Giám đốc đã phê duyệt để tạo tài khoản, gán vai trò, gửi thông tin cho nhân sự và quản lý Danh sách Nhân sự toàn công ty.";

            vm.Kpis = new()
            {
                new() { Label = "Đã duyệt — Chờ cấp TK", Value = choCap.Count.ToString(), SubText = "Sẵn sàng tạo TK & gán vai trò", Icon = "bi-key-fill", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Đã cấp tài khoản", Value = td.Count(x => x.TrangThaiDuyet == "Đã cấp tài khoản").ToString(), SubText = "Đã gửi thông tin cho nhân sự", Icon = "bi-envelope-check-fill", AccentClass = "accent-green", IconClass = "icon-green" },
                new() { Label = "Tổng nhân sự công ty", Value = ns.Count.ToString(), SubText = "Đang quản lý trên toàn hệ thống", Icon = "bi-people-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Cấp tài khoản & Gán vai trò", Description = "Xem các hồ sơ Giám đốc đã phê duyệt, tạo tài khoản người dùng, gán vai trò tương ứng và gửi Email thông tin đăng nhập.", ButtonText = "Mở màn hình cấp TK", Url = "/NhanSu/CapTaiKhoanNhanSu", Icon = "bi-key-fill", IconClass = "icon-accent" },
                new() { Title = "2. Danh sách Nhân sự Toàn công ty", Description = "Tra cứu, theo dõi hồ sơ và thông tin nhân sự trên toàn bộ các phòng ban công ty.", ButtonText = "Mở danh sách nhân sự", Url = "/NhanSu", Icon = "bi-people-fill", IconClass = "icon-cobalt" }
            };

            vm.HoSoList = choCap.Count > 0 ? choCap.Take(8).ToList() : td.Take(6).ToList();
        }

        // ==================== MÀN HÌNH TỔNG QUAN TRỐNG CHÀO MỪNG (WELCOME) CHO TOÀN BỘ NHÂN VIÊN ====================
        private static void BuildNvWelcomeDashboard(RoleDashboardViewModel vm, string deptLabel, string welcomeSubtitle)
        {
            string hoTen = vm.CurrentUser?.HoTen ?? "Nhân viên";
            vm.IsManagerRole = false;
            vm.HeaderTag = $"WELCOME · {deptLabel}";
            vm.PageTitle = $"Chào mừng, {hoTen}!";
            vm.Subtitle = welcomeSubtitle;
            vm.ScopeNotice = $"Vai trò hiện tại: Nhân viên — {deptLabel}.";
            vm.Kpis = new();
            vm.QuickActions = new();
            vm.HoSoList = new();
        }

        // ==================== 4 TRƯỞNG PHÒNG CHUYÊN MÔN (BẢNG ĐIỀU HÀNH KHUNG MENU, KHÁC MÀN HÌNH TRỐNG CỦA NHÂN VIÊN) ====================

        private static void BuildTpDauThauDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Đấu thầu (PDT) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Đấu thầu";
            vm.Subtitle = "Không gian điều hành và thanh menu dành riêng cho vai trò Trưởng phòng Đấu thầu (khác hoàn toàn màn hình Welcome của Nhân viên Đấu thầu).";
            vm.ScopeNotice = "Giai đoạn hiện tại chỉ bố trí màn hình, thanh menu chức năng cần thiết và phân quyền chặn 403 cho Trưởng phòng Đấu thầu; nghiệp vụ Đấu thầu chi tiết sẽ cài đặt ở giai đoạn sau.";

            vm.Kpis = new()
            {
                new() { Label = "Mã vai trò hệ thống", Value = "TP_DAUTHAU", SubText = "Cấp Trưởng phòng — Phòng Đấu thầu", Icon = "bi-award-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Trạng thái phân hệ", Value = "Khung Menu", SubText = "Chờ cài đặt nghiệp vụ chi tiết", Icon = "bi-tools", AccentClass = "accent-orange", IconClass = "icon-accent" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "Quản lý & Đóng gói thầu (Khung)", Description = "Menu độc quyền của Trưởng phòng Đấu thầu: quản lý gói thầu và đóng gói chuyển sang Thi công (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/QuanLyDongGoiThau", Icon = "bi-briefcase-fill", IconClass = "icon-accent" }
            };
        }

        private static void BuildTpThiCongDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Thi công (PTC) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Thi công";
            vm.Subtitle = "Không gian điều hành và thanh menu dành riêng cho vai trò Trưởng phòng Thi công (khác hoàn toàn màn hình Welcome của Nhân viên Thi công).";
            vm.ScopeNotice = "Giai đoạn hiện tại chỉ hiển thị đúng thanh menu & khung màn hình chuyên môn của Trưởng phòng Thi công (Công trình trúng thầu, Phân công nhân sự, Giám sát Nhật ký thi công); nghiệp vụ chi tiết triển khai ở giai đoạn sau.";

            vm.Kpis = new()
            {
                new() { Label = "Mã vai trò hệ thống", Value = "TP_THICONG", SubText = "Cấp Trưởng phòng — Phòng Thi công", Icon = "bi-award-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Trạng thái phân hệ", Value = "Khung Menu", SubText = "Chờ cài đặt nghiệp vụ chi tiết", Icon = "bi-tools", AccentClass = "accent-orange", IconClass = "icon-accent" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Công trình trúng thầu (Khung)", Description = "Tiếp nhận bàn giao công trình từ Đấu thầu (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/CongTrinhTrungThau", Icon = "bi-kanban-fill", IconClass = "icon-cobalt" },
                new() { Title = "2. Phân công nhân sự (Khung)", Description = "Menu độc quyền Trưởng phòng Thi công điều phối kỹ sư vào công trình (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/PhanCongNhanSu", Icon = "bi-person-check-fill", IconClass = "icon-accent" },
                new() { Title = "3. Giám sát Nhật ký thi công (Khung)", Description = "Giám sát tổng hợp nhật ký thi công công trường toàn phòng (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/GiamSatThiCong", Icon = "bi-clipboard-data", IconClass = "icon-green" }
            };
        }

        private static void BuildTpVatTuDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Vật tư (PVT) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Vật tư";
            vm.Subtitle = "Không gian điều hành và thanh menu dành riêng cho vai trò Trưởng phòng Vật tư (khác hoàn toàn màn hình Welcome của Nhân viên Vật tư).";
            vm.ScopeNotice = "Giai đoạn hiện tại chỉ hiển thị đúng thanh menu & khung màn hình cho Trưởng phòng Vật tư (Duyệt phiếu vật tư, Tổng hợp vật tư); nghiệp vụ chi tiết triển khai ở giai đoạn sau.";

            vm.Kpis = new()
            {
                new() { Label = "Mã vai trò hệ thống", Value = "TP_VATTU", SubText = "Cấp Trưởng phòng — Phòng Vật tư", Icon = "bi-award-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Trạng thái phân hệ", Value = "Khung Menu", SubText = "Chờ cài đặt nghiệp vụ chi tiết", Icon = "bi-tools", AccentClass = "accent-orange", IconClass = "icon-accent" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Duyệt phiếu vật tư (Khung)", Description = "Menu độc quyền Trưởng phòng Vật tư phê duyệt chuyên môn chuyển Kế toán (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/DuyetPhieuVatTu", Icon = "bi-check2-square", IconClass = "icon-accent" },
                new() { Title = "2. Tổng hợp vật tư (Khung)", Description = "Quản lý danh mục & tổng hợp cung ứng vật tư (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/TongHopVatTu", Icon = "bi-boxes", IconClass = "icon-cobalt" }
            };
        }

        private static void BuildTpKeToanDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Kế toán (PKT) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Kế toán";
            vm.Subtitle = "Không gian điều hành và thanh menu dành riêng cho vai trò Trưởng phòng Kế toán (khác hoàn toàn màn hình Welcome của Nhân viên Kế toán).";
            vm.ScopeNotice = "Giai đoạn hiện tại chỉ hiển thị đúng thanh menu & khung màn hình cho Trưởng phòng Kế toán (Duyệt tài chính, Đối soát tổng hợp); nghiệp vụ chi tiết triển khai ở giai đoạn sau.";

            vm.Kpis = new()
            {
                new() { Label = "Mã vai trò hệ thống", Value = "TP_KETOAN", SubText = "Cấp Trưởng phòng — Phòng Kế toán", Icon = "bi-award-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Trạng thái phân hệ", Value = "Khung Menu", SubText = "Chờ cài đặt nghiệp vụ chi tiết", Icon = "bi-tools", AccentClass = "accent-orange", IconClass = "icon-accent" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Duyệt tài chính (Khung)", Description = "Menu độc quyền Trưởng phòng Kế toán phê duyệt tài chính phiếu vật tư (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/DuyetTaiChinh", Icon = "bi-cash-coin", IconClass = "icon-accent" },
                new() { Title = "2. Đối soát tổng hợp (Khung)", Description = "Đối soát tổng hợp công trình, vật tư và giải ngân (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/DoiSoatTongHop", Icon = "bi-file-earmark-spreadsheet-fill", IconClass = "icon-cobalt" }
            };
        }
    }
}
