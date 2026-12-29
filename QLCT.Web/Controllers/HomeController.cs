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
                    await BuildNvTchcDashboardAsync(vm);
                    break;
                case "TP_DAUTHAU":
                    BuildTpDauThauDashboard(vm);
                    break;
                case "NV_DAUTHAU":
                    BuildNvDauThauDashboard(vm);
                    break;
                case "TP_THICONG":
                    BuildTpThiCongDashboard(vm);
                    break;
                case "NV_THICONG":
                    BuildNvThiCongDashboard(vm);
                    break;
                case "TP_VATTU":
                    BuildTpVatTuDashboard(vm);
                    break;
                case "NV_VATTU":
                    BuildNvVatTuDashboard(vm);
                    break;
                case "TP_KETOAN":
                    BuildTpKeToanDashboard(vm);
                    break;
                case "NV_KETOAN":
                    BuildNvKeToanDashboard(vm);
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
            var nsTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu");
            await Task.WhenAll(tdTask, nsTask);

            var td = tdTask.Result.DuLieu ?? new();
            var ns = nsTask.Result.DuLieu ?? new();

            vm.HeaderTag = "Phòng Tổ chức – Hành chính — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Tổ chức – Hành chính";
            vm.Subtitle = "Lập hồ sơ nhân sự (lý lịch) gắn phòng ban, vị trí việc làm, vai trò đề xuất để gửi Giám đốc phê duyệt và quản lý danh sách nhân sự toàn công ty.";
            vm.ScopeNotice = "Phân cấp Trưởng phòng TC–HC: Lập & gửi hồ sơ nhân sự trình Giám đốc duyệt, theo dõi trạng thái duyệt và quản lý Danh sách Nhân sự (khác màn hình Nhân viên Hành chính).";

            vm.Kpis = new()
            {
                new() { Label = "Chờ Giám đốc duyệt", Value = td.Count(x => x.TrangThaiDuyet == "Chờ Giám đốc duyệt").ToString(), SubText = "Đã trình lên Giám đốc", Icon = "bi-hourglass-split", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Đã duyệt — Chờ cấp TK", Value = td.Count(x => x.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK").ToString(), SubText = "Chuyển Hành chính cấp tài khoản", Icon = "bi-key-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Bị từ chối cần sửa", Value = td.Count(x => x.TrangThaiDuyet == "Từ chối").ToString(), SubText = "Cần rà soát & gửi lại", Icon = "bi-x-octagon-fill", AccentClass = "", IconClass = "icon-ink" },
                new() { Label = "Nhân sự toàn công ty", Value = ns.Count.ToString(), SubText = "Đang quản lý lý lịch", Icon = "bi-people-fill", AccentClass = "accent-green", IconClass = "icon-green" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Lập hồ sơ nhân sự trình Giám đốc", Description = "Tạo lý lịch nhân sự mới (Họ tên, CCCD, Email, Phòng ban, Vị trí việc làm, Vai trò đề xuất) và gửi Giám đốc duyệt.", ButtonText = "Lập hồ sơ ngay", Url = "/NhanSu/TrinhDuyetHoSo", Icon = "bi-file-earmark-person-fill", IconClass = "icon-accent" },
                new() { Title = "2. Quản lý Danh sách Nhân sự", Description = "Tra cứu, cập nhật hồ sơ nhân sự trên toàn bộ các phòng ban công ty.", ButtonText = "Mở danh sách", Url = "/NhanSu", Icon = "bi-people-fill", IconClass = "icon-cobalt" }
            };

            vm.HoSoList = td.Take(8).ToList();
        }

        private async Task BuildNvTchcDashboardAsync(RoleDashboardViewModel vm)
        {
            var tdTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu/tchc/ho-so-trinh-duyet");
            await tdTask;

            var td = tdTask.Result.DuLieu ?? new();
            var choCap = td.Where(x => x.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK" && !x.DaCoTaiKhoan).ToList();

            vm.HeaderTag = "Phòng Tổ chức – Hành chính — Cấp Nhân viên Hành chính";
            vm.PageTitle = "Bàn làm việc Nhân viên Hành chính (Cấp TK & Email)";
            vm.Subtitle = "Xem trạng thái phê duyệt từ Giám đốc, tạo tài khoản người dùng, gán đúng vai trò theo vị trí việc làm và gửi Email thông tin đăng nhập cho nhân sự.";
            vm.ScopeNotice = "Phân cấp Nhân viên Hành chính: CHỈ cấp tài khoản từ hồ sơ đã được Giám đốc duyệt (không có form lập hồ sơ trình duyệt hay menu Danh sách Nhân sự của Trưởng phòng).";

            vm.Kpis = new()
            {
                new() { Label = "Đã duyệt — Sẵn sàng cấp TK", Value = choCap.Count.ToString(), SubText = "Cần tạo tài khoản & gửi Email", Icon = "bi-key-fill", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Đã cấp tài khoản", Value = td.Count(x => x.TrangThaiDuyet == "Đã cấp tài khoản").ToString(), SubText = "Đã gán vai trò & gửi Email", Icon = "bi-envelope-check-fill", AccentClass = "accent-green", IconClass = "icon-green" },
                new() { Label = "Đang chờ Giám đốc duyệt", Value = td.Count(x => x.TrangThaiDuyet == "Chờ Giám đốc duyệt").ToString(), SubText = "Chưa đủ điều kiện cấp tài khoản", Icon = "bi-hourglass-split", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Cấp tài khoản & Gửi Email", Description = "Xem các hồ sơ Giám đốc đã phê duyệt, tạo tài khoản đăng nhập + gán đúng vai trò và tự động gửi Email.", ButtonText = "Mở danh sách chờ cấp TK", Url = "/NhanSu/TrinhDuyetHoSo?trangThaiDuyet=%C4%90%C3%A3+duy%E1%BB%87t+-+Ch%E1%BB%9D+c%E1%BA%A5p+TK", Icon = "bi-key-fill", IconClass = "icon-accent" },
                new() { Title = "2. Theo dõi NS Công trình (Khung)", Description = "Khung màn hình theo dõi nhân sự tham gia công trình — sẽ tích hợp dữ liệu công trình ở giai đoạn tiếp theo.", ButtonText = "Xem khung chức năng", Url = "/PhanHe/TheoDoiNhanSuCongTrinh", Icon = "bi-person-lines-fill", IconClass = "icon-cobalt" }
            };

            vm.HoSoList = choCap.Count > 0 ? choCap.Take(8).ToList() : td.Take(6).ToList();
        }

        // ==================== 8 ROLE THUỘC 4 PHÒNG BAN CHUYÊN MÔN (KHUNG MENU & MÀN HÌNH RIÊNG, CHƯA CÀI NGHIỆP VỤ) ====================

        private static void BuildTpDauThauDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Đấu thầu (PDT) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Đấu thầu";
            vm.Subtitle = "Không gian làm việc và thanh menu dành riêng cho vai trò Trưởng phòng Đấu thầu (khác với màn hình Nhân viên Đấu thầu).";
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

        private static void BuildNvDauThauDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Đấu thầu (PDT) — Cấp Nhân viên";
            vm.PageTitle = "Bàn làm việc Nhân viên Đấu thầu";
            vm.Subtitle = "Không gian làm việc và thanh menu dành riêng cho vai trò Nhân viên Đấu thầu (tách biệt với Trưởng phòng Đấu thầu).";
            vm.ScopeNotice = "Giai đoạn hiện tại chỉ hiển thị đúng menu cần thiết cho Nhân viên Đấu thầu (không có mục Đóng gói chuyển Thi công của Trưởng phòng; gõ tay URL ngoài quyền bị chặn 403).";

            vm.Kpis = new()
            {
                new() { Label = "Mã vai trò hệ thống", Value = "NV_DAUTHAU", SubText = "Cấp Nhân viên — Phòng Đấu thầu", Icon = "bi-person-workspace", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Trạng thái phân hệ", Value = "Khung Menu", SubText = "Chờ cài đặt nghiệp vụ chi tiết", Icon = "bi-tools", AccentClass = "accent-orange", IconClass = "icon-accent" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "Soạn thảo gói thầu (Khung)", Description = "Menu riêng của Nhân viên Đấu thầu: soạn thảo và cập nhật gói thầu được phân công (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/SoanThaoGoiThau", Icon = "bi-file-earmark-text-fill", IconClass = "icon-accent" }
            };
        }

        private static void BuildTpThiCongDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Thi công (PTC) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Thi công";
            vm.Subtitle = "Không gian làm việc và thanh menu dành riêng cho vai trò Trưởng phòng Thi công (khác hoàn toàn Nhân viên Thi công).";
            vm.ScopeNotice = "Giai đoạn hiện tại chỉ hiển thị đúng thanh menu & khung màn hình cho Trưởng phòng Thi công (Công trình trúng thầu, Phân công nhân sự, Nhật ký & Vật tư); nghiệp vụ chi tiết triển khai ở giai đoạn sau.";

            vm.Kpis = new()
            {
                new() { Label = "Mã vai trò hệ thống", Value = "TP_THICONG", SubText = "Cấp Trưởng phòng — Phòng Thi công", Icon = "bi-award-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Trạng thái phân hệ", Value = "Khung Menu", SubText = "Chờ cài đặt nghiệp vụ chi tiết", Icon = "bi-tools", AccentClass = "accent-orange", IconClass = "icon-accent" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Công trình trúng thầu (Khung)", Description = "Tiếp nhận bàn giao công trình từ Đấu thầu (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/CongTrinhTrungThau", Icon = "bi-kanban-fill", IconClass = "icon-cobalt" },
                new() { Title = "2. Phân công nhân sự (Khung)", Description = "Menu độc quyền Trưởng phòng Thi công điều phối kỹ sư vào công trình (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/PhanCongNhanSu", Icon = "bi-person-check-fill", IconClass = "icon-accent" },
                new() { Title = "3. Nhật ký & Vật tư (Khung)", Description = "Giám sát tổng hợp nhật ký thi công và phiếu vật tư toàn phòng (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/GiamSatThiCong", Icon = "bi-clipboard-data", IconClass = "icon-green" }
            };
        }

        private static void BuildNvThiCongDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Thi công (PTC) — Cấp Nhân viên";
            vm.PageTitle = "Bàn làm việc Nhân viên Thi công";
            vm.Subtitle = "Không gian làm việc và thanh menu dành riêng cho vai trò Nhân viên Thi công (không có menu Phân công nhân sự của Trưởng phòng).";
            vm.ScopeNotice = "Giai đoạn hiện tại chỉ hiển thị đúng 3 menu tác nghiệp cần thiết cho Nhân viên Thi công (Công trình của tôi, Ghi nhật ký, Lập phiếu vật tư); gõ tay URL của Trưởng phòng bị chặn 403.";

            vm.Kpis = new()
            {
                new() { Label = "Mã vai trò hệ thống", Value = "NV_THICONG", SubText = "Cấp Nhân viên — Phòng Thi công", Icon = "bi-person-workspace", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Trạng thái phân hệ", Value = "Khung Menu", SubText = "Chờ cài đặt nghiệp vụ chi tiết", Icon = "bi-tools", AccentClass = "accent-orange", IconClass = "icon-accent" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Công trình của tôi (Khung)", Description = "Xem các công trình cá nhân được phân công thực hiện (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/CongTrinhCuaToi", Icon = "bi-easel2-fill", IconClass = "icon-cobalt" },
                new() { Title = "2. Ghi nhật ký thi công (Khung)", Description = "Cập nhật nhật ký công trường hằng ngày (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/GhiNhatKyThiCong", Icon = "bi-journal-plus", IconClass = "icon-accent" },
                new() { Title = "3. Lập phiếu vật tư (Khung)", Description = "Tạo phiếu đề xuất vật tư gửi Phòng Vật tư (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/LapPhieuVatTu", Icon = "bi-box-seam-fill", IconClass = "icon-green" }
            };
        }

        private static void BuildTpVatTuDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Vật tư (PVT) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Vật tư";
            vm.Subtitle = "Không gian làm việc và thanh menu dành riêng cho vai trò Trưởng phòng Vật tư (khác với màn hình Nhân viên Vật tư).";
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

        private static void BuildNvVatTuDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Vật tư (PVT) — Cấp Nhân viên";
            vm.PageTitle = "Bàn làm việc Nhân viên Vật tư";
            vm.Subtitle = "Không gian làm việc và thanh menu dành riêng cho vai trò Nhân viên Vật tư (không có menu Duyệt phiếu của Trưởng phòng).";
            vm.ScopeNotice = "Giai đoạn hiện tại chỉ hiển thị đúng menu Tiếp nhận phiếu vật tư cho Nhân viên Vật tư; gõ tay URL Duyệt phiếu của Trưởng phòng sẽ bị chặn 403.";

            vm.Kpis = new()
            {
                new() { Label = "Mã vai trò hệ thống", Value = "NV_VATTU", SubText = "Cấp Nhân viên — Phòng Vật tư", Icon = "bi-person-workspace", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Trạng thái phân hệ", Value = "Khung Menu", SubText = "Chờ cài đặt nghiệp vụ chi tiết", Icon = "bi-tools", AccentClass = "accent-orange", IconClass = "icon-accent" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "Tiếp nhận phiếu vật tư (Khung)", Description = "Menu riêng của Nhân viên Vật tư tiếp nhận & kiểm tra đề xuất từ Thi công (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/TiepNhanPhieuVatTu", Icon = "bi-clipboard-check-fill", IconClass = "icon-accent" }
            };
        }

        private static void BuildTpKeToanDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Kế toán (PKT) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Kế toán";
            vm.Subtitle = "Không gian làm việc và thanh menu dành riêng cho vai trò Trưởng phòng Kế toán (khác với màn hình chỉ đọc của Nhân viên Kế toán).";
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

        private static void BuildNvKeToanDashboard(RoleDashboardViewModel vm)
        {
            vm.HeaderTag = "Phòng Kế toán (PKT) — Cấp Nhân viên (Chỉ đọc)";
            vm.PageTitle = "Bàn làm việc Nhân viên Kế toán";
            vm.Subtitle = "Không gian làm việc và thanh menu dành riêng cho vai trò Nhân viên Kế toán (không có menu Duyệt tài chính của Trưởng phòng).";
            vm.ScopeNotice = "Giai đoạn hiện tại chỉ hiển thị đúng 3 menu Tra cứu chỉ đọc (Công trình, Nhật ký, Phiếu vật tư) cho Nhân viên Kế toán; gõ tay URL Duyệt tài chính của Trưởng phòng bị chặn 403.";

            vm.Kpis = new()
            {
                new() { Label = "Mã vai trò hệ thống", Value = "NV_KETOAN", SubText = "Cấp Nhân viên — Phòng Kế toán", Icon = "bi-person-workspace", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Trạng thái phân hệ", Value = "Khung Menu", SubText = "Chỉ đọc · Chờ cài đặt chi tiết", Icon = "bi-tools", AccentClass = "accent-orange", IconClass = "icon-accent" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Tra cứu Công trình (Khung)", Description = "Tra cứu chỉ đọc danh sách công trình để đối soát chứng từ (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/TraCuuCongTrinh", Icon = "bi-folder2-open", IconClass = "icon-cobalt" },
                new() { Title = "2. Tra cứu Nhật ký (Khung)", Description = "Tra cứu chỉ đọc nhật ký thi công hiện trường (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/TraCuuNhatKy", Icon = "bi-journal-text", IconClass = "icon-ink" },
                new() { Title = "3. Tra cứu Phiếu vật tư (Khung)", Description = "Tra cứu chỉ đọc danh sách phiếu vật tư để đối chiếu hóa đơn (chưa cài đặt chức năng chi tiết).", ButtonText = "Mở khung màn hình", Url = "/PhanHe/TraCuuPhieuVatTu", Icon = "bi-receipt", IconClass = "icon-green" }
            };
        }
    }
}
