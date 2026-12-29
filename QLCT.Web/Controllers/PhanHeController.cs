using Microsoft.AspNetCore.Mvc;
using QLCT.Web.Filters;
using QLCT.Web.Models;
using QLCT.Web.Services;

namespace QLCT.Web.Controllers
{
    /// <summary>
    /// Controller khung màn hình chức năng cho các phân hệ chuyên môn chưa cài đặt nghiệp vụ ở giai đoạn hiện tại.
    /// Mỗi action gắn chặt [RequireRoleKeys(...)] đúng theo từng vai trò (Trưởng phòng vs Nhân viên)
    /// để kiểm chứng hiển thị đúng menu cần thiết và chặn cứng HTTP 403 Forbidden khi truy cập trái quyền.
    /// </summary>
    [BlockSystemAdmin]
    public class PhanHeController : Controller
    {
        private IActionResult RenderFrame(
            string moduleTag,
            string menuTitle,
            string description,
            string differenceNote,
            string icon,
            params string[] plannedCapabilities)
        {
            var user = SessionHelper.GetUser(HttpContext.Session);
            var vm = new PhanHeFrameViewModel
            {
                RoleKey = RoleMenuService.GetRoleKey(user),
                RoleLabel = RoleMenuService.GetRoleDisplayLabel(user),
                DepartmentName = RoleMenuService.GetDepartmentDisplay(user),
                ModuleTag = moduleTag,
                MenuTitle = menuTitle,
                Description = description,
                DifferenceNote = differenceNote,
                Icon = icon,
                PlannedCapabilities = plannedCapabilities.ToList()
            };
            return View("KhungChucNang", vm);
        }

        // ==================== GIÁM ĐỐC ====================
        [HttpGet]
        [RequireRoleKeys("GIAM_DOC")]
        public IActionResult GiamSatCongTrinh() => RenderFrame(
            "Ban Giám đốc — Giám sát tổng thể",
            "Giám sát Công trình toàn công ty",
            "Khu vực dành riêng cho Giám đốc theo dõi tiến độ tổng thể, trạng thái triển khai và báo cáo tổng hợp các công trình của công ty.",
            "Ở giai đoạn hiện tại chỉ bố trí khung menu theo vai trò Giám đốc; dữ liệu và chức năng giám sát công trình chi tiết sẽ triển khai ở giai đoạn tiếp theo.",
            "bi-buildings-fill",
            "Xem tổng hợp danh sách công trình toàn công ty",
            "Theo dõi tiến độ, hợp đồng và báo cáo cảnh báo trễ hạn",
            "Phê duyệt các đề xuất cấp Ban Giám đốc");

        // ==================== PHÒNG TỔ CHỨC – HÀNH CHÍNH (PTCHC — RIÊNG BIỆT) ====================
        [HttpGet]
        [RequireRoleKeys("TP_TCHC")]
        public IActionResult QuanLyHanhChinh() => RenderFrame(
            "Phòng Tổ chức – Hành chính (PTCHC) — Cấp Trưởng phòng",
            "Quản lý Văn thư & Hành chính Nội bộ",
            "Khu vực dành riêng cho Trưởng phòng Tổ chức – Hành chính quản trị quy chế, văn thư hành chính và hồ sơ nội bộ của công ty.",
            "Khác với Nhân viên Hành chính (chỉ có menu Cấp Email công ty) và tách riêng với Phòng Nhân sự (cấp tài khoản & danh sách nhân sự).",
            "bi-folder-check",
            "Quản trị văn bản, quyết định bổ nhiệm và biểu mẫu hành chính",
            "Theo dõi công tác hành chính định kỳ của các phòng ban");

        [HttpGet]
        [RequireRoleKeys("NV_TCHC")]
        public IActionResult CapEmailHanhChinh() => RenderFrame(
            "Phòng Tổ chức – Hành chính (PTCHC) — Cấp Nhân viên",
            "Cấp & Quản lý Email Công ty cho các Tài khoản",
            "Khu vực dành riêng cho Nhân viên Hành chính thực hiện cấp mới, đồng bộ hộp thư email tên miền công ty (@saotrungnam.vn) cho các tài khoản nhân sự.",
            "Nhân viên Hành chính chỉ có menu riêng này (không có form lập hồ sơ trình duyệt của Trưởng phòng Hành chính và không có menu cấp tài khoản/gán vai trò của Phòng Nhân sự).",
            "bi-envelope-at-fill",
            "Cấp địa chỉ email công ty (@saotrungnam.vn) cho nhân sự mới",
            "Quản lý danh bạ hộp thư nội bộ và thu hồi email khi nghỉ việc");

        // ==================== NHÂN VIÊN PHÒNG NHÂN SỰ (PNS — RIÊNG BIỆT) ====================
        [HttpGet]
        [RequireRoleKeys("NV_NHANSU")]
        public IActionResult TheoDoiNhanSuCongTrinh() => RenderFrame(
            "Phòng Nhân sự (PNS) — Cấp Nhân viên",
            "Theo dõi Nhân sự tham gia Công trình",
            "Khu vực dành cho Nhân viên Phòng Nhân sự theo dõi tình hình điều động và tham gia công trình của nhân sự sau khi đã cấp tài khoản.",
            "Khác với Trưởng phòng Nhân sự (quản lý Danh sách Nhân sự toàn công ty), chức năng này hiển thị trên menu Nhân viên Nhân sự và sẽ kết nối dữ liệu công trình ở giai đoạn tiếp theo.",
            "bi-person-lines-fill",
            "Tra cứu nhân sự đang tham gia từng công trình",
            "Theo dõi lịch sử điều động và biến động nhân sự");

        // ==================== PHÒNG ĐẤU THẦU (PDT) ====================
        [HttpGet]
        [RequireRoleKeys("TP_DAUTHAU")]
        public IActionResult QuanLyDongGoiThau() => RenderFrame(
            "Phòng Đấu thầu (PDT) — Cấp Trưởng phòng",
            "Quản lý & Đóng gói Gói thầu chuyển Thi công",
            "Khu vực dành riêng cho Trưởng phòng Đấu thầu rà soát hồ sơ gói thầu, phê duyệt kết quả trúng thầu và đóng gói bàn giao sang Phòng Thi công.",
            "Chỉ Trưởng phòng Đấu thầu mới có menu và quyền truy cập URL này; Nhân viên Đấu thầu cố truy cập trực tiếp sẽ bị chặn HTTP 403 Forbidden.",
            "bi-briefcase-fill",
            "Quản lý toàn bộ danh mục gói thầu của phòng",
            "Rà soát giá dự thầu và kết quả mở thầu",
            "Đóng gói hồ sơ trúng thầu bàn giao Phòng Thi công");

        [HttpGet]
        [RequireRoleKeys("NV_DAUTHAU")]
        public IActionResult SoanThaoGoiThau() => RenderFrame(
            "Phòng Đấu thầu (PDT) — Cấp Nhân viên",
            "Soạn thảo Hồ sơ Gói thầu",
            "Khu vực dành riêng cho Nhân viên Đấu thầu soạn thảo, cập nhật thông tin chung và tài liệu của các gói thầu được giao.",
            "Màn hình Nhân viên Đấu thầu tách biệt với Trưởng phòng: không có chức năng phê duyệt hay đóng gói bàn giao sang Thi công.",
            "bi-file-earmark-text-fill",
            "Lập bản thảo thông tin gói thầu được phân công",
            "Cập nhật tiến độ chuẩn bị và nộp hồ sơ dự thầu");

        // ==================== PHÒNG THI CÔNG (PTC) ====================
        [HttpGet]
        [RequireRoleKeys("TP_THICONG")]
        public IActionResult CongTrinhTrungThau() => RenderFrame(
            "Phòng Thi công (PTC) — Cấp Trưởng phòng",
            "Tiếp nhận Công trình Trúng thầu",
            "Khu vực dành riêng cho Trưởng phòng Thi công tiếp nhận hồ sơ công trình trúng thầu bàn giao từ Phòng Đấu thầu và lập kế hoạch triển khai.",
            "Chỉ Trưởng phòng Thi công mới thấy menu này; Nhân viên Thi công cố truy cập sẽ bị chặn HTTP 403 Forbidden.",
            "bi-kanban-fill",
            "Tiếp nhận bàn giao công trình từ Phòng Đấu thầu",
            "Thiết lập mốc tiến độ và kế hoạch thi công");

        [HttpGet]
        [RequireRoleKeys("TP_THICONG")]
        public IActionResult PhanCongNhanSu() => RenderFrame(
            "Phòng Thi công (PTC) — Cấp Trưởng phòng",
            "Phân công Nhân sự vào Công trình",
            "Khu vực dành riêng cho Trưởng phòng Thi công điều phối kỹ sư thi công vào từng gói thầu/công trình phụ trách.",
            "Màn hình độc quyền của Trưởng phòng Thi công — Nhân viên Thi công không thấy menu này và bị chặn HTTP 403 nếu gõ tay URL.",
            "bi-person-check-fill",
            "Chọn công trình và phân công kỹ sư thi công theo vai trò",
            "Thu hồi / điều chuyển nhân sự giữa các công trình");

        [HttpGet]
        [RequireRoleKeys("TP_THICONG")]
        public IActionResult GiamSatThiCong() => RenderFrame(
            "Phòng Thi công (PTC) — Cấp Trưởng phòng",
            "Giám sát Nhật ký Thi công Toàn phòng",
            "Khu vực dành cho Trưởng phòng Thi công theo dõi tổng hợp nhật ký thi công hiện trường và tiến độ của các đội thi công.",
            "Khác với Nhân viên Thi công (chỉ thao tác trên công trình cá nhân được giao).",
            "bi-clipboard-data",
            "Theo dõi tổng hợp nhật ký thi công của các kỹ sư hiện trường",
            "Kiểm soát tiến độ hoàn thành hạng mục và sự cố phát sinh");

        [HttpGet]
        [RequireRoleKeys("NV_THICONG")]
        public IActionResult CongTrinhCuaToi() => RenderFrame(
            "Phòng Thi công (PTC) — Cấp Nhân viên",
            "Công trình được Phân công của tôi",
            "Khu vực dành riêng cho Nhân viên Thi công xem danh sách và thông tin chi tiết các công trình mà bản thân đang được phân công thực hiện.",
            "Nhân viên Thi công chỉ nhìn thấy công trình của riêng mình, không thấy menu Phân công nhân sự hay quản trị công trình của Trưởng phòng.",
            "bi-easel2-fill",
            "Xem danh sách công trình cá nhân được phân công",
            "Theo dõi vai trò, thời hạn và tiến độ công trình phụ trách");

        [HttpGet]
        [RequireRoleKeys("NV_THICONG")]
        public IActionResult GhiNhatKyThiCong() => RenderFrame(
            "Phòng Thi công (PTC) — Cấp Nhân viên",
            "Ghi Nhật ký Thi công Hiện trường",
            "Khu vực dành riêng cho Nhân viên Thi công cập nhật nhật ký công việc hằng ngày, số lượng nhân công, thời tiết và tỷ lệ hoàn thành.",
            "Chỉ xuất hiện trên thanh menu của Nhân viên Thi công.",
            "bi-journal-plus",
            "Ghi nhận nhật ký thi công hằng ngày tại hiện trường",
            "Báo cáo sự cố phát sinh và tỷ lệ hoàn thành hạng mục");

        [HttpGet]
        [RequireRoleKeys("NV_THICONG")]
        public IActionResult LapPhieuVatTu() => RenderFrame(
            "Phòng Thi công (PTC) — Cấp Nhân viên",
            "Đề xuất Vật tư Thi công Hiện trường",
            "Khu vực dành riêng cho Nhân viên Thi công gửi phiếu đề xuất nhu cầu vật tư tại công trường sang Phòng Vật tư kiểm tra.",
            "Nhân viên Thi công chỉ có chức năng gửi đề xuất hiện trường, không có quyền phê duyệt hay quản lý kho của Phòng Vật tư.",
            "bi-box-seam-fill",
            "Lập phiếu đề xuất nhu cầu vật tư cho công trình đang phụ trách",
            "Theo dõi trạng thái xử lý phiếu đã gửi sang Phòng Vật tư");

        // ==================== PHÒNG VẬT TƯ (PVT) ====================
        [HttpGet]
        [RequireRoleKeys("TP_VATTU")]
        public IActionResult DuyetPhieuVatTu() => RenderFrame(
            "Phòng Vật tư (PVT) — Cấp Trưởng phòng",
            "Phê duyệt Chuyên môn Phiếu Vật tư (Chuyển Kế toán)",
            "Khu vực dành riêng cho Trưởng phòng Vật tư kiểm tra định mức và phê duyệt chuyên môn phiếu vật tư để chuyển tiếp sang Phòng Kế toán.",
            "Độc quyền cấp Trưởng phòng Vật tư — Nhân viên Vật tư không có menu này và bị chặn HTTP 403 nếu gõ tay URL.",
            "bi-check2-square",
            "Xem danh sách phiếu vật tư chờ phê duyệt chuyên môn",
            "Phê duyệt chuyển Phòng Kế toán hoặc từ chối kèm lý do");

        [HttpGet]
        [RequireRoleKeys("TP_VATTU")]
        public IActionResult TongHopVatTu() => RenderFrame(
            "Phòng Vật tư (PVT) — Cấp Trưởng phòng",
            "Tổng hợp Danh mục & Cung ứng Vật tư",
            "Khu vực dành cho Trưởng phòng Vật tư quản lý danh mục vật tư chuẩn và báo cáo tổng hợp tình hình cung ứng theo công trình.",
            "Chỉ hiển thị trên thanh menu của Trưởng phòng Vật tư.",
            "bi-boxes",
            "Quản lý danh mục chủng loại, đơn vị tính vật tư",
            "Tổng hợp nhu cầu vật tư toàn công ty theo từng giai đoạn");

        [HttpGet]
        [RequireRoleKeys("NV_VATTU")]
        public IActionResult TiepNhanPhieuVatTu() => RenderFrame(
            "Phòng Vật tư (PVT) — Cấp Nhân viên",
            "Tiếp nhận & Kiểm tra Phiếu Đề xuất Vật tư",
            "Khu vực dành riêng cho Nhân viên Vật tư tiếp nhận phiếu gửi từ Phòng Thi công, kiểm tra tồn kho và rà soát số lượng trước khi báo Trưởng phòng.",
            "Khác với Trưởng phòng Vật tư: Nhân viên Vật tư chỉ tiếp nhận & kiểm tra, không có quyền phê duyệt chuyển sang Phòng Kế toán.",
            "bi-clipboard-check-fill",
            "Tiếp nhận danh sách phiếu đề xuất vật tư từ hiện trường",
            "Kiểm tra tồn kho và đối chiếu định mức sơ bộ");

        // ==================== PHÒNG KẾ TOÁN (PKT) ====================
        [HttpGet]
        [RequireRoleKeys("TP_KETOAN")]
        public IActionResult DuyetTaiChinh() => RenderFrame(
            "Phòng Kế toán (PKT) — Cấp Trưởng phòng",
            "Phê duyệt Tài chính Phiếu Vật tư",
            "Khu vực dành riêng cho Trưởng phòng Kế toán phê duyệt ngân sách/tài chính cho các phiếu vật tư trước khi Phòng Thi công tiến hành mua hàng.",
            "Độc quyền cấp Trưởng phòng Kế toán — Nhân viên Kế toán không thấy menu này và bị chặn HTTP 403 nếu gõ tay URL.",
            "bi-cash-coin",
            "Kiểm tra dự toán và phê duyệt tài chính phiếu vật tư",
            "Từ chối giải ngân kèm lý do nếu vượt định mức ngân sách");

        [HttpGet]
        [RequireRoleKeys("TP_KETOAN")]
        public IActionResult DoiSoatTongHop() => RenderFrame(
            "Phòng Kế toán (PKT) — Cấp Trưởng phòng",
            "Đối soát Tổng hợp Công trình & Vật tư",
            "Khu vực dành cho Trưởng phòng Kế toán đối soát tổng hợp chi phí vật tư, hợp đồng công trình và tiến độ giải ngân.",
            "Khác với Nhân viên Kế toán (chỉ có 3 mục tra cứu chỉ đọc từng phân hệ).",
            "bi-file-earmark-spreadsheet-fill",
            "Đối soát tổng hợp giá trị hợp đồng và chi phí theo công trình",
            "Tổng hợp báo cáo tài chính trình Ban Giám đốc");

        [HttpGet]
        [RequireRoleKeys("NV_KETOAN")]
        public IActionResult TraCuuCongTrinh() => RenderFrame(
            "Phòng Kế toán (PKT) — Cấp Nhân viên (Chỉ đọc)",
            "Đối soát Công trình (Chế độ Chỉ đọc)",
            "Khu vực dành riêng cho Nhân viên Kế toán tra cứu danh sách công trình, hợp đồng và tiến độ ở chế độ Chỉ đọc (Read-only).",
            "Nhân viên Kế toán chỉ có quyền đọc đối soát, không có quyền phê duyệt tài chính hay chỉnh sửa dữ liệu.",
            "bi-folder2-open",
            "Xem danh sách công trình và thông tin hợp đồng (Read-only)",
            "Đối chiếu giá trị hợp đồng và thời gian thực hiện");

        [HttpGet]
        [RequireRoleKeys("NV_KETOAN")]
        public IActionResult TraCuuNhatKy() => RenderFrame(
            "Phòng Kế toán (PKT) — Cấp Nhân viên (Chỉ đọc)",
            "Đối soát Nhật ký Thi công (Chế độ Chỉ đọc)",
            "Khu vực dành riêng cho Nhân viên Kế toán tra cứu nhật ký thi công ở chế độ Chỉ đọc để đối chiếu nhân công và tiến độ thực tế.",
            "Chỉ hiển thị ở chế độ xem (Read-only), không có nút ghi/sửa/xóa nhật ký.",
            "bi-journal-text",
            "Tra cứu lịch sử nhật ký thi công theo từng công trình",
            "Đối chiếu khối lượng hoàn thành phục vụ quyết toán");

        [HttpGet]
        [RequireRoleKeys("NV_KETOAN")]
        public IActionResult TraCuuPhieuVatTu() => RenderFrame(
            "Phòng Kế toán (PKT) — Cấp Nhân viên (Chỉ đọc)",
            "Đối soát Chứng từ & Phiếu Đề xuất (Chế độ Chỉ đọc)",
            "Khu vực dành riêng cho Nhân viên Kế toán tra cứu chứng từ và phiếu đề xuất ở chế độ Chỉ đọc phục vụ kiểm tra hạch toán.",
            "Không có nút phê duyệt tài chính (chức năng phê duyệt chỉ nằm trên màn hình của Trưởng phòng Kế toán).",
            "bi-receipt",
            "Tra cứu danh sách và chi tiết chứng từ/phiếu mua sắm (Read-only)",
            "Đối chiếu hóa đơn và lịch sử phê duyệt tài chính");
    }
}
