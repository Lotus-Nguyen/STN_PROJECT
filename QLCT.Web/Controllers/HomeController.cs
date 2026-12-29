using Microsoft.AspNetCore.Mvc;
using QLCT.DTO;
using QLCT.Web.Models;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    /// <summary>
    /// Phần 4 (V3) — Điều hướng Trang chủ & Xây dựng Màn hình Trang chủ (Dashboard) chuyên biệt
    /// cho từng tổ hợp (Vai trò + Phòng ban). Mỗi role chỉ gọi đúng API thuộc phạm vi của mình.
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
                    await BuildTpDauThauDashboardAsync(vm);
                    break;
                case "NV_DAUTHAU":
                    await BuildNvDauThauDashboardAsync(vm);
                    break;
                case "TP_THICONG":
                    await BuildTpThiCongDashboardAsync(vm);
                    break;
                case "NV_THICONG":
                    await BuildNvThiCongDashboardAsync(vm);
                    break;
                case "TP_VATTU":
                    await BuildTpVatTuDashboardAsync(vm);
                    break;
                case "NV_VATTU":
                    await BuildNvVatTuDashboardAsync(vm);
                    break;
                case "TP_KETOAN":
                    await BuildTpKeToanDashboardAsync(vm);
                    break;
                case "NV_KETOAN":
                    await BuildNvKeToanDashboardAsync(vm);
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

        private async Task BuildGiamDocDashboardAsync(RoleDashboardViewModel vm)
        {
            var choDuyetTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu/cho-duyet?trangThaiDuyet=Ch%E1%BB%9D+Gi%C3%A1m+%C4%91%E1%BB%91c+duy%E1%BB%87t");
            var ctTask = _api.GetAsync<List<CongTrinhDTO>>("api/CongTrinh");
            var pbTask = _api.GetAsync<List<PhongBanDTO>>("api/PhongBan");
            var nsTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu");
            await Task.WhenAll(choDuyetTask, ctTask, pbTask, nsTask);

            var choDuyet = choDuyetTask.Result.DuLieu ?? new();
            var cts = ctTask.Result.DuLieu ?? new();
            var pbs = (pbTask.Result.DuLieu ?? new()).Where(p => p.TrangThai == "Hoạt động").ToList();
            var ns = nsTask.Result.DuLieu ?? new();

            vm.HeaderTag = "Ban Giám đốc — Điều hành Toàn công ty";
            vm.PageTitle = "Trung tâm Điều hành Giám đốc (Manager)";
            vm.Subtitle = "Tạo Trưởng phòng Tổ chức – Hành chính, phê duyệt hồ sơ nhân sự trình duyệt và giám sát tổng thể công trình, cơ cấu phòng ban.";
            vm.ScopeNotice = "Thẩm quyền cấp cao nhất nhánh Nghiệp vụ — tách biệt hoàn toàn với System Admin nhánh Kỹ thuật.";

            vm.Kpis = new()
            {
                new() { Label = "Hồ sơ chờ Giám đốc duyệt", Value = choDuyet.Count.ToString(), SubText = "Do Phòng TC–HC trình lên", Icon = "bi-patch-check-fill", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Công trình toàn công ty", Value = cts.Count.ToString(), SubText = $"{cts.Count(c => c.TrangThai == "Đang thi công" || c.TrangThai == "Đang triển khai")} đang triển khai", Icon = "bi-buildings-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Phòng ban hoạt động", Value = pbs.Count.ToString(), SubText = "BGD, PTCHC, PDT, PTC, PVT, PKT", Icon = "bi-diagram-3-fill", AccentClass = "accent-green", IconClass = "icon-green" },
                new() { Label = "Tổng hồ sơ nhân sự", Value = ns.Count.ToString(), SubText = "Trên toàn hệ thống công ty", Icon = "bi-people-fill", AccentClass = "", IconClass = "icon-ink" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Tạo Trưởng phòng TC–HC", Description = "Khởi tạo tài khoản Trưởng phòng Tổ chức – Hành chính phụ trách nhân sự & hành chính.", ButtonText = "Mở form khởi tạo", Url = "/NhanSu/TaoTruongPhongTchc", Icon = "bi-person-badge-fill", IconClass = "icon-accent" },
                new() { Title = "2. Duyệt hồ sơ nhân sự", Description = "Xem lý lịch, vị trí việc làm, vai trò đề xuất và phê duyệt / từ chối hồ sơ Phòng TC–HC trình.", ButtonText = "Đi tới phê duyệt", Url = "/NhanSu/DuyetHoSo", Icon = "bi-patch-check-fill", IconClass = "icon-cobalt" },
                new() { Title = "3. Giám sát Công trình & Phòng ban", Description = "Theo dõi danh mục công trình đang triển khai và quản trị cơ cấu các phòng ban công ty.", ButtonText = "Xem danh sách Công trình", Url = "/CongTrinh", Icon = "bi-buildings-fill", IconClass = "icon-green" }
            };

            vm.HoSoList = choDuyet.Take(6).ToList();
            vm.CongTrinhList = cts.Take(5).ToList();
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
            vm.Subtitle = "Lập hồ sơ nhân sự (lý lịch) theo vị trí việc làm, gửi Giám đốc phê duyệt và quản lý danh sách nhân sự toàn công ty.";
            vm.ScopeNotice = "Phân cấp Trưởng phòng TC–HC: Có quyền lập hồ sơ trình Giám đốc duyệt & quản lý nhân sự (khác màn hình Nhân viên Hành chính chuyên cấp TK).";

            vm.Kpis = new()
            {
                new() { Label = "Chờ Giám đốc duyệt", Value = td.Count(x => x.TrangThaiDuyet == "Chờ Giám đốc duyệt").ToString(), SubText = "Đã trình lên Giám đốc", Icon = "bi-hourglass-split", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Đã duyệt — Chờ cấp TK", Value = td.Count(x => x.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK").ToString(), SubText = "Chuyển Hành chính cấp tài khoản", Icon = "bi-key-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Bị từ chối cần sửa", Value = td.Count(x => x.TrangThaiDuyet == "Từ chối").ToString(), SubText = "Cần rà soát & gửi lại", Icon = "bi-x-octagon-fill", AccentClass = "", IconClass = "icon-ink" },
                new() { Label = "Nhân sự toàn công ty", Value = ns.Count.ToString(), SubText = "Đang quản lý lý lịch", Icon = "bi-people-fill", AccentClass = "accent-green", IconClass = "icon-green" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Lập hồ sơ nhân sự trình Giám đốc", Description = "Tạo lý lịch nhân sự mới, gắn phòng ban, vị trí việc làm, vai trò đề xuất và gửi Giám đốc duyệt.", ButtonText = "Lập hồ sơ ngay", Url = "/NhanSu/TrinhDuyetHoSo", Icon = "bi-file-earmark-person-fill", IconClass = "icon-accent" },
                new() { Title = "2. Quản lý Danh sách Nhân sự", Description = "Tra cứu, cập nhật hồ sơ nhân sự trên toàn bộ các phòng ban công ty.", ButtonText = "Mở danh sách", Url = "/NhanSu", Icon = "bi-people-fill", IconClass = "icon-cobalt" }
            };

            vm.HoSoList = td.Take(8).ToList();
        }

        private async Task BuildNvTchcDashboardAsync(RoleDashboardViewModel vm)
        {
            var tdTask = _api.GetAsync<List<HoSoNhanSuDTO>>("api/NhanSu/tchc/ho-so-trinh-duyet");
            var ctNsTask = _api.GetAsync<List<NhanSuTheoDoiCongTrinhDTO>>("api/NhanSu/theo-doi-cong-trinh");
            await Task.WhenAll(tdTask, ctNsTask);

            var td = tdTask.Result.DuLieu ?? new();
            var choCap = td.Where(x => x.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK" && !x.DaCoTaiKhoan).ToList();
            var ctNs = ctNsTask.Result.DuLieu ?? new();

            vm.HeaderTag = "Phòng Tổ chức – Hành chính — Cấp Nhân viên Hành chính";
            vm.PageTitle = "Bàn làm việc Nhân viên Hành chính (Cấp TK & Email)";
            vm.Subtitle = "Tiếp nhận kết quả phê duyệt của Giám đốc để cấp tài khoản, gán đúng vai trò theo vị trí việc làm, gửi Email và theo dõi nhân sự công trình.";
            vm.ScopeNotice = "Phân cấp Nhân viên Hành chính: CHỈ cấp tài khoản từ hồ sơ ĐÃ ĐƯỢC GIÁM ĐỐC DUYỆT (không có form lập hồ sơ trình duyệt của Trưởng phòng).";

            vm.Kpis = new()
            {
                new() { Label = "Đã duyệt — Sẵn sàng cấp TK", Value = choCap.Count.ToString(), SubText = "Cần tạo tài khoản & gửi Email", Icon = "bi-key-fill", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Đã cấp tài khoản", Value = td.Count(x => x.TrangThaiDuyet == "Đã cấp tài khoản").ToString(), SubText = "Đã gán role & phát Email", Icon = "bi-envelope-check-fill", AccentClass = "accent-green", IconClass = "icon-green" },
                new() { Label = "Nhân sự đang trên công trình", Value = ctNs.Count(x => x.SoCongTrinhDangThamGia > 0).ToString(), SubText = $"Tổng {ctNs.Count} nhân sự hoạt động", Icon = "bi-person-lines-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Cấp tài khoản & Gửi Email", Description = "Xem các hồ sơ Giám đốc đã phê duyệt, khởi tạo tài khoản + gán vai trò và gửi Email đăng nhập.", ButtonText = "Mở danh sách chờ cấp TK", Url = "/NhanSu/TrinhDuyetHoSo?trangThaiDuyet=%C4%90%C3%A3+duy%E1%BB%87t+-+Ch%E1%BB%9D+c%E1%BA%A5p+TK", Icon = "bi-key-fill", IconClass = "icon-accent" },
                new() { Title = "2. Theo dõi Nhân sự Công trình", Description = "Giám sát tình hình tham gia công trình và hoạt động thi công của nhân sự.", ButtonText = "Xem bảng theo dõi", Url = "/NhanSu/TheoDoiCongTrinh", Icon = "bi-person-lines-fill", IconClass = "icon-cobalt" }
            };

            vm.HoSoList = choCap.Count > 0 ? choCap.Take(8).ToList() : td.Take(6).ToList();
            vm.TheoDoiNhanSuList = ctNs.Take(5).ToList();
        }

        private async Task BuildTpDauThauDashboardAsync(RoleDashboardViewModel vm)
        {
            var res = await _api.GetAsync<List<HoSoDauThauDTO>>("api/DauThau");
            var list = res.DuLieu ?? new();

            vm.HeaderTag = "Phòng Đấu thầu (PDT) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Đấu thầu";
            vm.Subtitle = "Quản lý toàn bộ hồ sơ gói thầu, phê duyệt cập nhật kết quả và thực hiện Đóng gói trúng thầu chuyển giao sang Phòng Thi công.";
            vm.ScopeNotice = "Phân cấp Trưởng phòng Đấu thầu: Có độc quyền nút Đóng gói hoàn tất đấu thầu → tạo Hồ sơ Công trình bàn giao Thi công.";

            vm.Kpis = new()
            {
                new() { Label = "Trúng thầu — Chờ đóng gói", Value = list.Count(x => x.TrangThai == "Trúng thầu").ToString(), SubText = "Sẵn sàng chuyển sang Thi công", Icon = "bi-box-seam-fill", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Đang chuẩn bị / Đã nộp", Value = list.Count(x => x.TrangThai == "Đang chuẩn bị" || x.TrangThai == "Đã nộp thầu").ToString(), SubText = "Đang theo dõi đấu thầu", Icon = "bi-briefcase-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Đã bàn giao Thi công", Value = list.Count(x => x.TrangThai == "Đã chuyển thi công").ToString(), SubText = "Đã khởi tạo hồ sơ công trình", Icon = "bi-check-circle-fill", AccentClass = "accent-green", IconClass = "icon-green" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Quản lý & Đóng gói gói thầu", Description = "Rà soát các gói thầu trúng thầu và bấm Đóng gói chuyển giao sang Phòng Thi công.", ButtonText = "Mở bảng Đấu thầu", Url = "/DauThau", Icon = "bi-briefcase-fill", IconClass = "icon-accent" },
                new() { Title = "2. Tạo gói thầu mới", Description = "Khởi tạo hồ sơ gói thầu mới cho đội ngũ nhân viên đấu thầu triển khai.", ButtonText = "Tạo hồ sơ thầu", Url = "/DauThau/Create", Icon = "bi-plus-circle-fill", IconClass = "icon-cobalt" }
            };

            vm.DauThauList = list.OrderByDescending(x => x.TrangThai == "Trúng thầu").Take(8).ToList();
        }

        private async Task BuildNvDauThauDashboardAsync(RoleDashboardViewModel vm)
        {
            var res = await _api.GetAsync<List<HoSoDauThauDTO>>("api/DauThau");
            var list = res.DuLieu ?? new();

            vm.HeaderTag = "Phòng Đấu thầu (PDT) — Cấp Nhân viên";
            vm.PageTitle = "Bàn làm việc Nhân viên Đấu thầu (Soạn thảo)";
            vm.Subtitle = "Lập mới và cập nhật thông tin hồ sơ các gói thầu đang chuẩn bị / đã nộp theo phân công của Trưởng phòng Đấu thầu.";
            vm.ScopeNotice = "Phân cấp Nhân viên Đấu thầu: Được lập & cập nhật gói thầu; KHÔNG có quyền Đóng gói chuyển sang Phòng Thi công (thuộc thẩm quyền Trưởng phòng).";

            vm.Kpis = new()
            {
                new() { Label = "Gói thầu đang chuẩn bị", Value = list.Count(x => x.TrangThai == "Đang chuẩn bị").ToString(), SubText = "Cần hoàn thiện hồ sơ thầu", Icon = "bi-pencil-square", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Đã nộp thầu", Value = list.Count(x => x.TrangThai == "Đã nộp thầu").ToString(), SubText = "Đang chờ kết quả mở thầu", Icon = "bi-send-check-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Tổng gói thầu phòng PDT", Value = list.Count.ToString(), SubText = "Theo dõi tiến độ chung", Icon = "bi-folder2-open", AccentClass = "accent-green", IconClass = "icon-green" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Soạn thảo & Cập nhật gói thầu", Description = "Mở danh sách gói thầu để cập nhật thông tin chung, mốc mở thầu và giá dự thầu.", ButtonText = "Mở danh sách gói thầu", Url = "/DauThau", Icon = "bi-file-earmark-text-fill", IconClass = "icon-accent" },
                new() { Title = "2. Nhập hồ sơ gói thầu mới", Description = "Khởi tạo nhanh bản thảo gói thầu mới ở trạng thái Đang chuẩn bị.", ButtonText = "Nhập gói thầu mới", Url = "/DauThau/Create", Icon = "bi-plus-square-fill", IconClass = "icon-cobalt" }
            };

            vm.DauThauList = list.Where(x => x.TrangThai != "Đã chuyển thi công").Take(8).ToList();
        }

        private async Task BuildTpThiCongDashboardAsync(RoleDashboardViewModel vm)
        {
            var ctTask = _api.GetAsync<List<CongTrinhDTO>>("api/CongTrinh");
            var vtTask = _api.GetAsync<List<PhieuVatTuDTO>>("api/VatTu");
            await Task.WhenAll(ctTask, vtTask);

            var cts = ctTask.Result.DuLieu ?? new();
            var vts = vtTask.Result.DuLieu ?? new();

            vm.HeaderTag = "Phòng Thi công (PTC) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Thi công (Điều phối)";
            vm.Subtitle = "Tiếp nhận công trình đã trúng thầu, phân công kỹ sư thi công vào từng gói thầu và giám sát tổng hợp nhật ký thi công, phiếu vật tư.";
            vm.ScopeNotice = "Phân cấp Trưởng phòng Thi công: Có thẩm quyền Phân công / Thu hồi nhân sự trên công trình (khác màn hình Nhân viên Thi công hiện trường).";

            vm.Kpis = new()
            {
                new() { Label = "Công trình tiếp nhận", Value = cts.Count.ToString(), SubText = $"{cts.Count(c => c.TrangThai != "Hoàn thành")} đang triển khai", Icon = "bi-kanban-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Phiếu vật tư đang chờ duyệt", Value = vts.Count(v => v.TrangThaiDuyet == "Chờ duyệt" || v.TrangThaiDuyet == "Chờ Kế toán duyệt").ToString(), SubText = $"Tổng {vts.Count} phiếu vật tư", Icon = "bi-box-seam-fill", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Phiếu vật tư đã duyệt mua", Value = vts.Count(v => v.TrangThaiDuyet == "Đã duyệt").ToString(), SubText = "Đủ điều kiện cấp vật tư công trường", Icon = "bi-check-circle-fill", AccentClass = "accent-green", IconClass = "icon-green" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Công trình trúng thầu", Description = "Xem danh sách công trình đã bàn giao từ Đấu thầu và theo dõi tiến độ thực hiện.", ButtonText = "Xem Công trình", Url = "/CongTrinh", Icon = "bi-kanban-fill", IconClass = "icon-cobalt" },
                new() { Title = "2. Phân công nhân sự", Description = "Phân công kỹ sư thi công vào từng công trình và gửi email thông báo tự động.", ButtonText = "Mở bảng Phân công", Url = "/PhanCong", Icon = "bi-person-check-fill", IconClass = "icon-accent" },
                new() { Title = "3. Giám sát Nhật ký & Vật tư", Description = "Kiểm tra nhật ký thi công hằng ngày và tiến độ phê duyệt phiếu đề xuất vật tư.", ButtonText = "Xem Nhật ký", Url = "/NhatKy", Icon = "bi-journal-check", IconClass = "icon-green" }
            };

            vm.CongTrinhList = cts.Take(8).ToList();
        }

        private async Task BuildNvThiCongDashboardAsync(RoleDashboardViewModel vm)
        {
            var daTask = _api.GetAsync<List<DuAnCuaToiDTO>>("api/CongTrinh/cua-toi");
            var vtTask = _api.GetAsync<List<PhieuVatTuDTO>>("api/VatTu");
            await Task.WhenAll(daTask, vtTask);

            var duAns = daTask.Result.DuLieu ?? new();
            var myMaCts = duAns.Select(d => d.MaCt).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var myVts = (vtTask.Result.DuLieu ?? new()).Where(v => myMaCts.Contains(v.MaCt) || v.NguoiYeuCauId == vm.CurrentUser.MaNd).ToList();

            vm.HeaderTag = "Phòng Thi công (PTC) — Cấp Nhân viên hiện trường";
            vm.PageTitle = "Bàn làm việc Nhân viên Thi công";
            vm.Subtitle = "Theo dõi các công trình được Trưởng phòng phân công, ghi nhật ký thi công hằng ngày và lập phiếu đề xuất vật tư gửi Phòng Vật tư.";
            vm.ScopeNotice = "Phân cấp Nhân viên Thi công: Chỉ xem & thao tác trên đúng các công trình được phân công; KHÔNG có quyền phân công nhân sự.";

            vm.Kpis = new()
            {
                new() { Label = "Công trình được giao", Value = duAns.Count.ToString(), SubText = "Đang trực tiếp tham gia", Icon = "bi-easel2-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Phiếu vật tư liên quan", Value = myVts.Count.ToString(), SubText = $"{myVts.Count(v => v.TrangThaiDuyet == "Chờ duyệt")} đang chờ Vật tư duyệt", Icon = "bi-box-seam-fill", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Phiếu đã duyệt mua hàng", Value = myVts.Count(v => v.TrangThaiDuyet == "Đã duyệt").ToString(), SubText = "Kế toán đã duyệt tài chính", Icon = "bi-check-circle-fill", AccentClass = "accent-green", IconClass = "icon-green" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Công trình của tôi", Description = "Xem chi tiết hồ sơ, tiến độ và vai trò của bạn trên các công trình được phân công.", ButtonText = "Xem công trình của tôi", Url = "/DuAnCuaToi", Icon = "bi-easel2-fill", IconClass = "icon-cobalt" },
                new() { Title = "2. Ghi Nhật ký thi công", Description = "Báo cáo khối lượng công việc, nhân công, thời tiết và tỷ lệ hoàn thành hằng ngày.", ButtonText = "Ghi nhật ký ngay", Url = "/NhatKy/Create", Icon = "bi-journal-plus", IconClass = "icon-accent" },
                new() { Title = "3. Lập Phiếu đề xuất vật tư", Description = "Tạo phiếu đề xuất vật tư công trường gửi Phòng Vật tư kiểm tra & phê duyệt.", ButtonText = "Lập phiếu vật tư", Url = "/VatTu/Create", Icon = "bi-box-seam-fill", IconClass = "icon-green" }
            };

            vm.DuAnCuaToiList = duAns;
        }

        private async Task BuildTpVatTuDashboardAsync(RoleDashboardViewModel vm)
        {
            var res = await _api.GetAsync<List<PhieuVatTuDTO>>("api/VatTu");
            var list = res.DuLieu ?? new();
            var choDuyet = list.Where(x => x.TrangThaiDuyet == "Chờ duyệt").ToList();

            vm.HeaderTag = "Phòng Vật tư (PVT) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Vật tư (Phê duyệt chuyên môn)";
            vm.Subtitle = "Kiểm tra, phê duyệt chuyên môn các Phiếu đề xuất vật tư từ Phòng Thi công để chuyển tiếp sang Phòng Kế toán phê duyệt tài chính.";
            vm.ScopeNotice = "Phân cấp Trưởng phòng Vật tư: Có thẩm quyền duyệt chuyên môn Bước 1 (PVT → PKT); không có quyền duyệt tài chính của Kế toán.";

            vm.Kpis = new()
            {
                new() { Label = "Phiếu chờ duyệt chuyên môn", Value = choDuyet.Count.ToString(), SubText = "Cần Trưởng phòng PVT phê duyệt", Icon = "bi-check2-square", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Đã chuyển Kế toán", Value = list.Count(x => x.TrangThaiDuyet == "Chờ Kế toán duyệt").ToString(), SubText = "Đang chờ duyệt tài chính", Icon = "bi-arrow-right-circle-fill", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Đã duyệt mua hàng", Value = list.Count(x => x.TrangThaiDuyet == "Đã duyệt").ToString(), SubText = $"Từ chối: {list.Count(x => x.TrangThaiDuyet == "Từ chối")} phiếu", Icon = "bi-check-circle-fill", AccentClass = "accent-green", IconClass = "icon-green" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Phê duyệt Phiếu vật tư (Bước 1)", Description = "Mở danh sách phiếu đang Chờ duyệt để kiểm tra định mức và phê duyệt chuyển Kế toán.", ButtonText = "Duyệt phiếu chờ xử lý", Url = "/VatTu?trangThai=Ch%E1%BB%9D+duy%E1%BB%87t", Icon = "bi-check2-square", IconClass = "icon-accent" },
                new() { Title = "2. Tổng hợp toàn bộ Phiếu vật tư", Description = "Theo dõi lịch sử tất cả phiếu vật tư đã xử lý và trạng thái mua hàng.", ButtonText = "Xem tổng hợp", Url = "/VatTu", Icon = "bi-boxes", IconClass = "icon-cobalt" }
            };

            vm.PhieuVatTuList = choDuyet.Count > 0 ? choDuyet.Take(8).ToList() : list.Take(8).ToList();
        }

        private async Task BuildNvVatTuDashboardAsync(RoleDashboardViewModel vm)
        {
            var res = await _api.GetAsync<List<PhieuVatTuDTO>>("api/VatTu");
            var list = res.DuLieu ?? new();
            var moiTiepNhan = list.Where(x => x.TrangThaiDuyet == "Chờ duyệt").ToList();

            vm.HeaderTag = "Phòng Vật tư (PVT) — Cấp Nhân viên Tiếp nhận";
            vm.PageTitle = "Bàn làm việc Nhân viên Vật tư (Tiếp nhận & Kiểm tra)";
            vm.Subtitle = "Tiếp nhận phiếu đề xuất vật tư gửi lên từ Phòng Thi công, kiểm tra chi tiết số lượng, chủng loại và tồn kho thực tế.";
            vm.ScopeNotice = "Phân cấp Nhân viên Vật tư: Chỉ tiếp nhận & kiểm tra danh sách phiếu vật tư; KHÔNG có nút phê duyệt chuyển Kế toán (thuộc Trưởng phòng Vật tư).";

            vm.Kpis = new()
            {
                new() { Label = "Phiếu mới tiếp nhận", Value = moiTiepNhan.Count.ToString(), SubText = "Từ Phòng Thi công gửi lên", Icon = "bi-clipboard-check-fill", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Tổng phiếu đang theo dõi", Value = list.Count.ToString(), SubText = $"{list.Count(x => x.TrangThaiDuyet == "Đã duyệt")} đã duyệt hoàn tất", Icon = "bi-box-seam", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Tiếp nhận & Kiểm tra Phiếu vật tư", Description = "Xem chi tiết từng phiếu đề xuất vật tư từ các công trường để đối chiếu tồn kho.", ButtonText = "Mở danh sách tiếp nhận", Url = "/VatTu", Icon = "bi-clipboard-check-fill", IconClass = "icon-accent" }
            };

            vm.PhieuVatTuList = moiTiepNhan.Count > 0 ? moiTiepNhan.Take(8).ToList() : list.Take(8).ToList();
        }

        private async Task BuildTpKeToanDashboardAsync(RoleDashboardViewModel vm)
        {
            var vtTask = _api.GetAsync<List<PhieuVatTuDTO>>("api/VatTu");
            var ctTask = _api.GetAsync<List<CongTrinhDTO>>("api/CongTrinh");
            await Task.WhenAll(vtTask, ctTask);

            var vts = vtTask.Result.DuLieu ?? new();
            var cts = ctTask.Result.DuLieu ?? new();
            var choTaiChinh = vts.Where(x => x.TrangThaiDuyet == "Chờ Kế toán duyệt").ToList();

            vm.HeaderTag = "Phòng Kế toán (PKT) — Cấp Trưởng phòng";
            vm.PageTitle = "Bàn làm việc Trưởng phòng Kế toán (Phê duyệt Tài chính)";
            vm.Subtitle = "Phê duyệt tài chính cho các phiếu vật tư đã được Phòng Vật tư duyệt chuyên môn (trước khi Thi công mua hàng) và đối soát tổng hợp công trình.";
            vm.ScopeNotice = "Phân cấp Trưởng phòng Kế toán: Có thẩm quyền phê duyệt tài chính Bước 2 (PKT → Đã duyệt) & đọc đối soát toàn bộ công trình, nhật ký, vật tư.";

            vm.Kpis = new()
            {
                new() { Label = "Phiếu chờ duyệt tài chính", Value = choTaiChinh.Count.ToString(), SubText = "Đã qua Phòng Vật tư duyệt Bước 1", Icon = "bi-cash-coin", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Đã duyệt chi mua hàng", Value = vts.Count(x => x.TrangThaiDuyet == "Đã duyệt").ToString(), SubText = $"Tổng {vts.Count} phiếu vật tư", Icon = "bi-check-circle-fill", AccentClass = "accent-green", IconClass = "icon-green" },
                new() { Label = "Công trình đối soát", Value = cts.Count.ToString(), SubText = "Quyền đọc đối soát tổng hợp", Icon = "bi-building-check", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Phê duyệt Tài chính (Bước 2)", Description = "Kiểm tra ngân sách và phê duyệt các phiếu vật tư đang ở trạng thái Chờ Kế toán duyệt.", ButtonText = "Duyệt tài chính ngay", Url = "/VatTu?trangThai=Ch%E1%BB%9D+K%E1%BA%BF+to%C3%A1n+duy%E1%BB%87t", Icon = "bi-cash-coin", IconClass = "icon-accent" },
                new() { Title = "2. Đối soát Công trình", Description = "Tra cứu giá trị hợp đồng, tiến độ và tổng hợp công trình trên toàn công ty.", ButtonText = "Mở bảng Công trình", Url = "/CongTrinh", Icon = "bi-building-check", IconClass = "icon-cobalt" },
                new() { Title = "3. Đối soát Nhật ký & Vật tư", Description = "Kiểm tra đối chiếu nhật ký thi công thực tế với lịch sử đề xuất vật tư.", ButtonText = "Tra cứu Nhật ký", Url = "/NhatKy", Icon = "bi-journal-text", IconClass = "icon-green" }
            };

            vm.PhieuVatTuList = choTaiChinh.Count > 0 ? choTaiChinh.Take(8).ToList() : vts.Take(8).ToList();
        }

        private async Task BuildNvKeToanDashboardAsync(RoleDashboardViewModel vm)
        {
            var vtTask = _api.GetAsync<List<PhieuVatTuDTO>>("api/VatTu");
            var ctTask = _api.GetAsync<List<CongTrinhDTO>>("api/CongTrinh");
            await Task.WhenAll(vtTask, ctTask);

            var vts = vtTask.Result.DuLieu ?? new();
            var cts = ctTask.Result.DuLieu ?? new();

            vm.HeaderTag = "Phòng Kế toán (PKT) — Cấp Nhân viên Đối soát (Chỉ đọc)";
            vm.PageTitle = "Bàn làm việc Nhân viên Kế toán (Đối soát Chứng từ)";
            vm.Subtitle = "Tra cứu chỉ đọc (Read-only) danh sách công trình, nhật ký thi công và phiếu vật tư để đối soát chứng từ, công nợ và khối lượng thực tế.";
            vm.ScopeNotice = "Phân cấp Nhân viên Kế toán: Chỉ có quyền ĐỌC ĐỐI SOÁT (Read-only); KHÔNG có nút phê duyệt tài chính và KHÔNG được tạo/sửa/xóa dữ liệu nghiệp vụ.";

            vm.Kpis = new()
            {
                new() { Label = "Công trình đối soát", Value = cts.Count.ToString(), SubText = "Chế độ chỉ đọc (Read-only)", Icon = "bi-folder2-open", AccentClass = "accent-cobalt", IconClass = "icon-cobalt" },
                new() { Label = "Phiếu vật tư đối soát", Value = vts.Count.ToString(), SubText = $"{vts.Count(x => x.TrangThaiDuyet == "Chờ Kế toán duyệt")} đang chờ TP Kế toán duyệt", Icon = "bi-receipt", AccentClass = "accent-orange", IconClass = "icon-accent" },
                new() { Label = "Phiếu đã duyệt chi", Value = vts.Count(x => x.TrangThaiDuyet == "Đã duyệt").ToString(), SubText = "Đối chiếu hóa đơn mua hàng", Icon = "bi-check2-circle", AccentClass = "accent-green", IconClass = "icon-green" }
            };

            vm.QuickActions = new()
            {
                new() { Title = "1. Tra cứu Công trình (Read-only)", Description = "Xem danh sách, giá trị hợp đồng và tiến độ các công trình để đối soát chứng từ.", ButtonText = "Tra cứu Công trình", Url = "/CongTrinh", Icon = "bi-folder2-open", IconClass = "icon-cobalt" },
                new() { Title = "2. Tra cứu Nhật ký thi công (Read-only)", Description = "Đối chiếu khối lượng nhân công, tiến độ ghi nhận thực tế tại hiện trường.", ButtonText = "Tra cứu Nhật ký", Url = "/NhatKy", Icon = "bi-journal-text", IconClass = "icon-ink" },
                new() { Title = "3. Tra cứu Phiếu vật tư (Read-only)", Description = "Xem chi tiết chủng loại, số lượng vật tư và lịch sử duyệt 2 cấp.", ButtonText = "Tra cứu Phiếu vật tư", Url = "/VatTu", Icon = "bi-receipt", IconClass = "icon-green" }
            };

            vm.CongTrinhList = cts.Take(5).ToList();
            vm.PhieuVatTuList = vts.Take(5).ToList();
        }
    }
}
