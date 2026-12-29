using QLCT.DTO;

namespace QLCT.Web.Services
{
    public class NavMenuEntry
    {
        public string Label { get; set; } = string.Empty;
        public string Icon { get; set; } = "bi-circle";
        public string Controller { get; set; } = "Home";
        public string Action { get; set; } = "Index";
        public string? QueryString { get; set; }
        public List<NavMenuEntry> Children { get; set; } = new();
        public bool IsDropdown => Children.Count > 0;

        public string BuildUrl()
        {
            string basePath = Action == "Index" ? $"/{Controller}" : $"/{Controller}/{Action}";
            return string.IsNullOrWhiteSpace(QueryString) ? basePath : $"{basePath}?{QueryString}";
        }
    }

    /// <summary>
    /// Phần 4 (V3) — Menu Engine tập trung cho 12 vai trò độc lập theo (Vai trò + Phòng ban):
    /// Đảm bảo mỗi vai trò chỉ thấy ĐÚNG các menu thuộc thẩm quyền, tuyệt đối không hiển thị dư,
    /// và trong cùng 1 phòng ban thì menu của Trưởng phòng khác hoàn toàn menu của Nhân viên.
    /// </summary>
    public static class RoleMenuService
    {
        public static string GetRoleKey(NguoiDungResponseDTO? user)
        {
            if (user == null) return "GUEST";
            if (SessionHelper.IsAdmin(user)) return "SYSTEM_ADMIN";
            if (SessionHelper.IsGiamDoc(user)) return "GIAM_DOC";

            bool laTp = SessionHelper.IsManager(user);
            if (SessionHelper.IsPhongToChucHanhChinh(user)) return laTp ? "TP_TCHC" : "NV_TCHC";
            if (SessionHelper.IsDepartment(user, "PDT")) return laTp ? "TP_DAUTHAU" : "NV_DAUTHAU";
            if (SessionHelper.IsDepartment(user, "PTC") || SessionHelper.IsPhongThiCong(user)) return laTp ? "TP_THICONG" : "NV_THICONG";
            if (SessionHelper.IsDepartment(user, "PVT") || SessionHelper.IsPhongVatTu(user)) return laTp ? "TP_VATTU" : "NV_VATTU";
            if (SessionHelper.IsDepartment(user, "PKT")) return laTp ? "TP_KETOAN" : "NV_KETOAN";

            return laTp ? "TRUONG_PHONG" : "NHAN_VIEN";
        }

        public static string GetRoleDisplayLabel(NguoiDungResponseDTO? user)
        {
            return GetRoleKey(user) switch
            {
                "SYSTEM_ADMIN" => "Admin hệ thống",
                "GIAM_DOC" => "Giám đốc",
                "TP_TCHC" or "TP_DAUTHAU" or "TP_THICONG" or "TP_VATTU" or "TP_KETOAN" or "TRUONG_PHONG" => "Trưởng phòng",
                _ => "Nhân viên"
            };
        }

        public static string GetDepartmentDisplay(NguoiDungResponseDTO? user)
        {
            if (user == null) return string.Empty;
            if (SessionHelper.IsAdmin(user)) return "Quản trị Kỹ thuật";
            if (SessionHelper.IsGiamDoc(user)) return "Ban Giám đốc";
            return !string.IsNullOrWhiteSpace(user.TenPhongBan) ? user.TenPhongBan : user.TenDangNhap;
        }

        public static List<NavMenuEntry> GetMenus(NguoiDungResponseDTO? user)
        {
            string key = GetRoleKey(user);

            return key switch
            {
                "SYSTEM_ADMIN" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan", Icon = "bi-speedometer2", Controller = "Admin", Action = "Index" },
                    new() { Label = "Khởi tạo Giám đốc", Icon = "bi-person-badge-fill", Controller = "Admin", Action = "KhoiTaoGiamDoc" },
                    new()
                    {
                        Label = "Giám sát Log", Icon = "bi-bug-fill", Controller = "Admin", Action = "ErrorLogs",
                        Children = new List<NavMenuEntry>
                        {
                            new() { Label = "Nhật ký Lỗi (Error Log)", Icon = "bi-exclamation-triangle-fill text-danger", Controller = "Admin", Action = "ErrorLogs" },
                            new() { Label = "Nhật ký Hoạt động (Activity Log)", Icon = "bi-activity text-primary", Controller = "Admin", Action = "NhatKyHeThong" },
                            new() { Label = "Tệp Log Server (.log)", Icon = "bi-file-earmark-text-fill text-dark", Controller = "Admin", Action = "LogFiles" }
                        }
                    }
                },

                "GIAM_DOC" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Tạo TP TC–HC", Icon = "bi-person-badge-fill", Controller = "NhanSu", Action = "TaoTruongPhongTchc" },
                    new() { Label = "Duyệt hồ sơ", Icon = "bi-patch-check-fill", Controller = "NhanSu", Action = "DuyetHoSo" },
                    new() { Label = "Công trình", Icon = "bi-buildings-fill", Controller = "CongTrinh", Action = "Index" },
                    new() { Label = "Phòng ban", Icon = "bi-diagram-3-fill", Controller = "PhongBan", Action = "Index" }
                },

                "TP_TCHC" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan TC–HC", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Lập hồ sơ trình duyệt", Icon = "bi-file-earmark-person-fill", Controller = "NhanSu", Action = "TrinhDuyetHoSo" },
                    new() { Label = "Danh sách Nhân sự", Icon = "bi-people-fill", Controller = "NhanSu", Action = "Index" }
                },

                "NV_TCHC" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Hành chính", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Cấp TK & Gửi Email", Icon = "bi-key-fill", Controller = "NhanSu", Action = "TrinhDuyetHoSo", QueryString = "trangThaiDuyet=%C4%90%C3%A3+duy%E1%BB%87t+-+Ch%E1%BB%9D+c%E1%BA%A5p+TK" },
                    new() { Label = "Theo dõi NS Công trình", Icon = "bi-person-lines-fill", Controller = "NhanSu", Action = "TheoDoiCongTrinh" }
                },

                "TP_DAUTHAU" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Đấu thầu", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Quản lý & Đóng gói thầu", Icon = "bi-briefcase-fill", Controller = "DauThau", Action = "Index" }
                },

                "NV_DAUTHAU" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan công việc", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Soạn thảo gói thầu", Icon = "bi-file-earmark-text-fill", Controller = "DauThau", Action = "Index" }
                },

                "TP_THICONG" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Thi công", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Công trình trúng thầu", Icon = "bi-kanban-fill", Controller = "CongTrinh", Action = "Index" },
                    new() { Label = "Phân công nhân sự", Icon = "bi-person-check-fill", Controller = "PhanCong", Action = "Index" },
                    new()
                    {
                        Label = "Nhật ký & Vật tư", Icon = "bi-clipboard-data", Controller = "NhatKy", Action = "Index",
                        Children = new List<NavMenuEntry>
                        {
                            new() { Label = "Tổng hợp Nhật ký thi công", Icon = "bi-journal-check text-primary", Controller = "NhatKy", Action = "Index" },
                            new() { Label = "Tổng hợp Phiếu vật tư", Icon = "bi-box-seam text-success", Controller = "VatTu", Action = "Index" }
                        }
                    }
                },

                "NV_THICONG" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Công việc", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Công trình của tôi", Icon = "bi-easel2-fill", Controller = "DuAnCuaToi", Action = "Index" },
                    new() { Label = "Ghi nhật ký", Icon = "bi-journal-plus", Controller = "NhatKy", Action = "Index" },
                    new() { Label = "Lập phiếu vật tư", Icon = "bi-box-seam-fill", Controller = "VatTu", Action = "Index" }
                },

                "TP_VATTU" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Vật tư", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Duyệt phiếu vật tư", Icon = "bi-check2-square", Controller = "VatTu", Action = "Index", QueryString = "trangThai=Ch%E1%BB%9D+duy%E1%BB%87t" },
                    new() { Label = "Tổng hợp vật tư", Icon = "bi-boxes", Controller = "VatTu", Action = "Index" }
                },

                "NV_VATTU" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Tiếp nhận", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Tiếp nhận phiếu vật tư", Icon = "bi-clipboard-check-fill", Controller = "VatTu", Action = "Index" }
                },

                "TP_KETOAN" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Kế toán", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Duyệt tài chính", Icon = "bi-cash-coin", Controller = "VatTu", Action = "Index", QueryString = "trangThai=Ch%E1%BB%9D+K%E1%BA%BF+to%C3%A1n+duy%E1%BB%87t" },
                    new()
                    {
                        Label = "Đối soát tổng hợp", Icon = "bi-file-earmark-spreadsheet-fill", Controller = "CongTrinh", Action = "Index",
                        Children = new List<NavMenuEntry>
                        {
                            new() { Label = "Đối soát Công trình", Icon = "bi-building-check text-primary", Controller = "CongTrinh", Action = "Index" },
                            new() { Label = "Đối soát Phiếu vật tư", Icon = "bi-receipt-cutoff text-success", Controller = "VatTu", Action = "Index" },
                            new() { Label = "Đối soát Nhật ký thi công", Icon = "bi-journal-text text-dark", Controller = "NhatKy", Action = "Index" }
                        }
                    }
                },

                "NV_KETOAN" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Đối soát", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Tra cứu Công trình", Icon = "bi-folder2-open", Controller = "CongTrinh", Action = "Index" },
                    new() { Label = "Tra cứu Nhật ký", Icon = "bi-journal-text", Controller = "NhatKy", Action = "Index" },
                    new() { Label = "Tra cứu Phiếu vật tư", Icon = "bi-receipt", Controller = "VatTu", Action = "Index" }
                },

                _ => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Hồ sơ của tôi", Icon = "bi-person-vcard-fill", Controller = "HoSoCuaToi", Action = "Index" }
                }
            };
        }

        public static bool IsMenuActive(NavMenuEntry item, string currentController, string currentAction, string? currentQuery)
        {
            if (item.IsDropdown)
            {
                return item.Children.Any(c => IsMenuActive(c, currentController, currentAction, currentQuery));
            }

            if (!string.Equals(item.Controller, currentController, StringComparison.OrdinalIgnoreCase))
                return false;

            if (!string.Equals(item.Action, currentAction, StringComparison.OrdinalIgnoreCase))
                return false;

            if (!string.IsNullOrWhiteSpace(item.QueryString))
                return !string.IsNullOrWhiteSpace(currentQuery) && currentQuery.Contains("trangThai", StringComparison.OrdinalIgnoreCase);

            // Nếu cùng Controller/Action (VD: /VatTu vs /VatTu?trangThai=...), chỉ active mục không query khi không lọc trangThai
            if (string.Equals(item.Controller, "VatTu", StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.Action, "Index", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(currentQuery)
                && currentQuery.Contains("trangThai=", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }
    }
}
