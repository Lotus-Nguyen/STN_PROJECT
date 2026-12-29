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
    ///   - Đã cài đặt đầy đủ chức năng: System Admin, Giám đốc (Tạo TP TC–HC, Duyệt hồ sơ, Phòng ban), Phòng TC–HC (Lập hồ sơ trình duyệt, Danh sách nhân sự, Cấp TK & Gửi Email).
    ///   - 4 phòng ban chuyên môn (PDT, PTC, PVT, PKT) & các mục giám sát: chỉ hiển thị đúng thanh menu & khung màn hình theo từng vai trò (Trưởng phòng != Nhân viên), trỏ tới PhanHeController kèm chặn cứng HTTP 403.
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
            if (SessionHelper.IsPhongNhanSu(user)) return laTp ? "TP_NHANSU" : "NV_NHANSU";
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
                "TP_TCHC" or "TP_NHANSU" or "TP_DAUTHAU" or "TP_THICONG" or "TP_VATTU" or "TP_KETOAN" or "TRUONG_PHONG" => "Trưởng phòng",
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
                    new() { Label = "Phòng ban", Icon = "bi-diagram-3-fill", Controller = "PhongBan", Action = "Index" },
                    new() { Label = "Công trình", Icon = "bi-buildings-fill", Controller = "PhanHe", Action = "GiamSatCongTrinh" }
                },

                "TP_TCHC" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Hành chính", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Lập hồ sơ trình duyệt", Icon = "bi-file-earmark-person-fill", Controller = "NhanSu", Action = "TrinhDuyetHoSo" },
                    new() { Label = "Quản lý Hành chính", Icon = "bi-folder-check", Controller = "PhanHe", Action = "QuanLyHanhChinh" }
                },

                "NV_TCHC" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Cấp Email công ty", Icon = "bi-envelope-at-fill", Controller = "PhanHe", Action = "CapEmailHanhChinh" }
                },

                "TP_NHANSU" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Nhân sự", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Cấp TK & Gán vai trò", Icon = "bi-key-fill", Controller = "NhanSu", Action = "CapTaiKhoanNhanSu" },
                    new() { Label = "Danh sách Nhân sự", Icon = "bi-people-fill", Controller = "NhanSu", Action = "Index" }
                },

                "NV_NHANSU" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Cấp TK & Gán vai trò", Icon = "bi-key-fill", Controller = "NhanSu", Action = "CapTaiKhoanNhanSu", QueryString = "trangThaiDuyet=%C4%90%C3%A3+duy%E1%BB%87t+-+Ch%E1%BB%9D+c%E1%BA%A5p+TK" },
                    new() { Label = "Theo dõi NS Công trình", Icon = "bi-person-lines-fill", Controller = "PhanHe", Action = "TheoDoiNhanSuCongTrinh" }
                },

                "TP_DAUTHAU" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Đấu thầu", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Quản lý & Đóng gói thầu", Icon = "bi-briefcase-fill", Controller = "PhanHe", Action = "QuanLyDongGoiThau" }
                },

                "NV_DAUTHAU" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan công việc", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Soạn thảo gói thầu", Icon = "bi-file-earmark-text-fill", Controller = "PhanHe", Action = "SoanThaoGoiThau" }
                },

                "TP_THICONG" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Thi công", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Công trình trúng thầu", Icon = "bi-kanban-fill", Controller = "PhanHe", Action = "CongTrinhTrungThau" },
                    new() { Label = "Phân công nhân sự", Icon = "bi-person-check-fill", Controller = "PhanHe", Action = "PhanCongNhanSu" },
                    new() { Label = "Giám sát Nhật ký thi công", Icon = "bi-clipboard-data", Controller = "PhanHe", Action = "GiamSatThiCong" }
                },

                "NV_THICONG" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Công việc", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Công trình của tôi", Icon = "bi-easel2-fill", Controller = "PhanHe", Action = "CongTrinhCuaToi" },
                    new() { Label = "Ghi nhật ký", Icon = "bi-journal-plus", Controller = "PhanHe", Action = "GhiNhatKyThiCong" },
                    new() { Label = "Đề xuất vật tư thi công", Icon = "bi-box-seam-fill", Controller = "PhanHe", Action = "LapPhieuVatTu" }
                },

                "TP_VATTU" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Vật tư", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Duyệt phiếu vật tư", Icon = "bi-check2-square", Controller = "PhanHe", Action = "DuyetPhieuVatTu" },
                    new() { Label = "Tổng hợp vật tư", Icon = "bi-boxes", Controller = "PhanHe", Action = "TongHopVatTu" }
                },

                "NV_VATTU" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Tiếp nhận", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Tiếp nhận phiếu vật tư", Icon = "bi-clipboard-check-fill", Controller = "PhanHe", Action = "TiepNhanPhieuVatTu" }
                },

                "TP_KETOAN" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Kế toán", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Duyệt tài chính", Icon = "bi-cash-coin", Controller = "PhanHe", Action = "DuyetTaiChinh" },
                    new() { Label = "Đối soát tổng hợp", Icon = "bi-file-earmark-spreadsheet-fill", Controller = "PhanHe", Action = "DoiSoatTongHop" }
                },

                "NV_KETOAN" => new List<NavMenuEntry>
                {
                    new() { Label = "Tổng quan Đối soát", Icon = "bi-speedometer2", Controller = "Home", Action = "Dashboard" },
                    new() { Label = "Đối soát Công trình", Icon = "bi-folder2-open", Controller = "PhanHe", Action = "TraCuuCongTrinh" },
                    new() { Label = "Đối soát Nhật ký", Icon = "bi-journal-text", Controller = "PhanHe", Action = "TraCuuNhatKy" },
                    new() { Label = "Đối soát Chứng từ", Icon = "bi-receipt", Controller = "PhanHe", Action = "TraCuuPhieuVatTu" }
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
                return item.Children.Any(c => IsMenuActive(c, currentController, currentAction, currentQuery));

            return string.Equals(item.Controller, currentController, StringComparison.OrdinalIgnoreCase)
                && string.Equals(item.Action, currentAction, StringComparison.OrdinalIgnoreCase);
        }
    }
}
