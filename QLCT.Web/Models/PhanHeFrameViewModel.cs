namespace QLCT.Web.Models
{
    /// <summary>
    /// ViewModel cho màn hình khung menu chức năng theo vai trò (chưa cài đặt nghiệp vụ chi tiết ở giai đoạn hiện tại).
    /// </summary>
    public class PhanHeFrameViewModel
    {
        public string RoleKey { get; set; } = string.Empty;
        public string RoleLabel { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string ModuleTag { get; set; } = string.Empty;
        public string MenuTitle { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string DifferenceNote { get; set; } = string.Empty;
        public string Icon { get; set; } = "bi-window-sidebar";
        public List<string> PlannedCapabilities { get; set; } = new();
    }
}
