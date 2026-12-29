namespace QLCT.API.Helpers
{
    public static class AuthPolicies
    {
        /// <summary>Chỉ Nhánh Kỹ thuật (SystemAdmin) — đứng ngoài dữ liệu nghiệp vụ công ty</summary>
        public const string SystemAdminOnly = "SystemAdminOnly";

        /// <summary>Quản lý nghiệp vụ cao nhất: chỉ Giám đốc (loại trừ SystemAdmin)</summary>
        public const string GiamDocOnly = "GiamDocOnly";

        /// <summary>Cấp quản lý Nhánh Nghiệp vụ: Giám đốc hoặc Manager (loại trừ tuyệt đối SystemAdmin)</summary>
        public const string BusinessManager = "BusinessManager";

        /// <summary>Toàn bộ Nhánh Nghiệp vụ doanh nghiệp: Giám đốc, Manager, Nhân viên (CHẶN TUYỆT ĐỐI SystemAdmin)</summary>
        public const string BusinessBranch = "BusinessBranch";

        /// <summary>Quản trị log/email cấp cao (giữ tương thích cho endpoint nhật ký dùng chung)</summary>
        public const string AdminOrGiamDoc = "AdminOrGiamDoc";

        /// <summary>Giữ tương thích tên cũ khi cần</summary>
        public const string AdminOrManager = "AdminOrManager";
    }
}
