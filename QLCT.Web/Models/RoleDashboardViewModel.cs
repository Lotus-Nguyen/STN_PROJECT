using QLCT.DTO;

namespace QLCT.Web.Models
{
    public class DashboardKpiCard
    {
        public string Label { get; set; } = string.Empty;
        public string Value { get; set; } = "0";
        public string SubText { get; set; } = string.Empty;
        public string Icon { get; set; } = "bi-bar-chart";
        public string AccentClass { get; set; } = ""; // accent-orange, accent-cobalt, accent-green
        public string IconClass { get; set; } = "icon-accent";
    }

    public class DashboardActionItem
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string ButtonText { get; set; } = "Mở ngay";
        public string Url { get; set; } = "/";
        public string Icon { get; set; } = "bi-arrow-right-circle";
        public string IconClass { get; set; } = "icon-accent";
    }

    /// <summary>
    /// Phần 4 (V3) — ViewModel dùng cho 11 màn hình Trang chủ nghiệp vụ độc lập
    /// (cộng với Admin/Index tạo thành đúng 12 màn hình Dashboard riêng biệt cho 12 Role).
    /// </summary>
    public class RoleDashboardViewModel
    {
        public string RoleKey { get; set; } = string.Empty;
        public string RoleBadge { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string HeaderTag { get; set; } = string.Empty;
        public string PageTitle { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string ScopeNotice { get; set; } = string.Empty;
        public bool IsManagerRole { get; set; }
        public NguoiDungResponseDTO CurrentUser { get; set; } = new();

        public List<DashboardKpiCard> Kpis { get; set; } = new();
        public List<DashboardActionItem> QuickActions { get; set; } = new();

        // Dữ liệu xem nhanh chỉ tải ĐÚNG phạm vi của role hiện tại
        public List<HoSoNhanSuDTO> HoSoList { get; set; } = new();
        public List<HoSoDauThauDTO> DauThauList { get; set; } = new();
        public List<CongTrinhDTO> CongTrinhList { get; set; } = new();
        public List<DuAnCuaToiDTO> DuAnCuaToiList { get; set; } = new();
        public List<PhieuVatTuDTO> PhieuVatTuList { get; set; } = new();
        public List<NhanSuTheoDoiCongTrinhDTO> TheoDoiNhanSuList { get; set; } = new();
    }
}
