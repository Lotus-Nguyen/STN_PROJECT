using System.Security.Claims;
using QLCT.BUS;

namespace QLCT.API.Helpers
{
    /// <summary>
    /// Ràng buộc Phạm vi Dữ liệu (Data Scope) theo mô hình Giám đốc -> Manager -> Nhân viên 5 phòng ban (Mục 2.2):
    ///   - PDT: Phòng Đấu thầu
    ///   - PTC: Phòng Thi công
    ///   - PVT: Phòng Vật tư
    ///   - PKT: Phòng Kế toán (đọc đối soát & duyệt tài chính vật tư)
    ///   - PNS: Phòng Nhân sự (theo dõi nhân sự toàn công ty)
    ///   - GiamDoc: Không bắt buộc gắn 1 phòng ban, toàn quyền xem & phê duyệt toàn công ty
    /// </summary>
    public static class DepartmentScopeHelper
    {
        public const string PDT = "PDT";     // Phòng Đấu thầu
        public const string PTC = "PTC";     // Phòng Thi công
        public const string PVT = "PVT";     // Phòng Vật tư
        public const string PKT = "PKT";     // Phòng Kế toán
        public const string PNS = "PNS";     // Phòng Nhân sự (có sẵn — cấp tài khoản, gán vai trò & quản lý nhân sự)
        public const string PTCHC = "PTCHC"; // Phòng Tổ chức – Hành chính (riêng biệt — lập hồ sơ trình duyệt & hành chính/email)

        public static bool IsPhongToChucHanhChinh(string? maCodePb)
        {
            return string.Equals(maCodePb, PTCHC, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsPhongNhanSu(string? maCodePb)
        {
            return string.Equals(maCodePb, PNS, StringComparison.OrdinalIgnoreCase);
        }

        public static (int? MaPhongBan, string MaCodePhongBan) ResolveDepartment(ClaimsPrincipal user, NguoiDungBUS nguoiDungBus)
        {
            int? maPb = user.GetMaPhongBan();
            string maCode = user.GetMaCodePhongBan();

            if (!maPb.HasValue || string.IsNullOrWhiteSpace(maCode))
            {
                var fresh = nguoiDungBus.LayTheoId(user.GetUserId());
                if (fresh != null)
                {
                    maPb ??= fresh.MaPhongBan;
                    if (string.IsNullOrWhiteSpace(maCode))
                        maCode = (fresh.MaCodePhongBan ?? string.Empty).Trim().ToUpperInvariant();
                }
            }

            return (maPb, maCode);
        }

        /// <summary>Giám đốc hoặc Trưởng phòng Nhân sự (PNS) được xem danh sách nhân sự toàn công ty</summary>
        public static bool CanViewAllCompanyHr(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return user.IsManager() && IsPhongNhanSu(maCodePb);
        }

        /// <summary>Giám đốc, Phòng Tổ chức – Hành chính (PTCHC: lập/theo dõi hồ sơ trình duyệt) hoặc Phòng Nhân sự (PNS: xem kết quả duyệt để cấp tài khoản)</summary>
        public static bool CanAccessToChucHanhChinh(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return IsPhongToChucHanhChinh(maCodePb) || IsPhongNhanSu(maCodePb);
        }

        /// <summary>Xem Nhật ký thi công: Giám đốc, Phòng Thi công (PTC) và Phòng Kế toán (PKT đối soát chỉ đọc)</summary>
        public static bool CanViewConstructionLogs(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return string.Equals(maCodePb, PTC, StringComparison.OrdinalIgnoreCase)
                || string.Equals(maCodePb, PKT, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Chỉ Giám đốc hoặc nhân sự/Trưởng phòng Phòng Thi công (PTC) được ghi/sửa Nhật ký thi công</summary>
        public static bool CanWriteConstructionLog(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return string.Equals(maCodePb, PTC, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Xem danh sách Phiếu vật tư: Giám đốc, Phòng Thi công (PTC), Phòng Vật tư (PVT), Phòng Kế toán (PKT)</summary>
        public static bool CanViewMaterialRequests(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return string.Equals(maCodePb, PTC, StringComparison.OrdinalIgnoreCase)
                || string.Equals(maCodePb, PVT, StringComparison.OrdinalIgnoreCase)
                || string.Equals(maCodePb, PKT, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Chỉ Giám đốc hoặc Phòng Thi công (PTC) được lập Phiếu đề xuất vật tư</summary>
        public static bool CanCreateMaterialRequest(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return string.Equals(maCodePb, PTC, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Phần 4 (V3) — Bước 1 duyệt chuyên môn (PVT -> PKT): CHỈ Giám đốc hoặc Trưởng phòng Vật tư (Manager + PVT)</summary>
        public static bool CanApproveMaterialStep1(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return user.IsManager() && string.Equals(maCodePb, PVT, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Phần 4 (V3) — Bước 2 duyệt tài chính (PKT -> Đã duyệt): CHỈ Giám đốc hoặc Trưởng phòng Kế toán (Manager + PKT)</summary>
        public static bool CanApproveMaterialStep2(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return user.IsManager() && string.Equals(maCodePb, PKT, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Chỉ Giám đốc, Trưởng phòng Vật tư (PVT) hoặc Trưởng phòng Kế toán (PKT) được duyệt Phiếu vật tư (chặn Nhân viên PVT/PKT)</summary>
        public static bool CanApproveMaterialRequest(ClaimsPrincipal user, string maCodePb)
        {
            return CanApproveMaterialStep1(user, maCodePb) || CanApproveMaterialStep2(user, maCodePb);
        }

        /// <summary>Phân công / thu hồi nhân sự công trình: CHỈ Giám đốc hoặc Trưởng phòng Thi công (Manager + PTC)</summary>
        public static bool CanManageAssignments(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return user.IsManager() && string.Equals(maCodePb, PTC, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Chỉnh sửa thông tin Công trình: Giám đốc, Trưởng phòng Đấu thầu (PDT) hoặc Trưởng phòng Thi công (PTC)</summary>
        public static bool CanEditProject(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return user.IsManager() &&
                (string.Equals(maCodePb, PDT, StringComparison.OrdinalIgnoreCase)
                 || string.Equals(maCodePb, PTC, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Phần 5: Xem Hồ sơ đấu thầu: Giám đốc, Phòng Đấu thầu (PDT), Phòng Kế toán (PKT đối soát) &amp; Trưởng phòng Thi công (PTC theo dõi bàn giao)</summary>
        public static bool CanViewBidding(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return string.Equals(maCodePb, PDT, StringComparison.OrdinalIgnoreCase)
                || string.Equals(maCodePb, PKT, StringComparison.OrdinalIgnoreCase)
                || (user.IsManager() && string.Equals(maCodePb, PTC, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Tạo/sửa Hồ sơ đấu thầu: Giám đốc, Trưởng phòng PDT và Nhân viên PDT</summary>
        public static bool CanManageBidding(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return string.Equals(maCodePb, PDT, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Phần 4 (V3): Đóng gói hoàn tất đấu thầu chuyển sang Thi công: CHỈ Giám đốc hoặc Trưởng phòng Đấu thầu (chặn Nhân viên Đấu thầu)</summary>
        public static bool CanPackageBidding(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc()) return true;
            return user.IsManager() && string.Equals(maCodePb, PDT, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Phần 5: Theo dõi danh sách & hoạt động nhân sự công trình: Giám đốc, Phòng Nhân sự (PNS), Phòng Kế toán (PKT đối soát) hoặc Manager</summary>
        public static bool CanMonitorProjectStaff(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsGiamDoc() || user.IsManager()) return true;
            return IsPhongNhanSu(maCodePb)
                || string.Equals(maCodePb, PKT, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Phần 3: Chặn rò rỉ dữ liệu công ty khi Nhân viên chưa có hồ sơ được duyệt ('Chính thức' hoặc 'Đã cấp tài khoản' từ luồng TC–HC).
        /// </summary>
        public static (bool HopLe, string TrangThaiHienTai) KiemTraHoSoChinhThucChoNhanVien(
            ClaimsPrincipal user,
            NhanSuBUS nhanSuBus)
        {
            if (user.IsGiamDoc() || user.IsManager())
                return (true, "Chính thức");

            var hoSo = nhanSuBus.LayTheoMaNd(user.GetUserId());
            if (hoSo == null)
                return (false, "Chưa có hồ sơ");

            bool ok = string.Equals(hoSo.TrangThaiDuyet, "Chính thức", StringComparison.OrdinalIgnoreCase)
                || string.Equals(hoSo.TrangThaiDuyet, "Đã cấp tài khoản", StringComparison.OrdinalIgnoreCase);
            return (ok, hoSo.TrangThaiDuyet);
        }

        public static string DescribeScope(ClaimsPrincipal user, string maCodePb)
        {
            if (user.IsSystemAdmin()) return "Nhánh Kỹ thuật (ngoài dữ liệu nghiệp vụ công ty)";
            if (user.IsGiamDoc()) return "Toàn công ty (Giám đốc — không bị giới hạn phòng ban)";

            return maCodePb switch
            {
                PTCHC => "Phòng Tổ chức – Hành chính (PTCHC) — lập hồ sơ trình Giám đốc duyệt, cấp tài khoản & gửi email",
                PDT => "Phòng Đấu thầu (PDT) — gói thầu & chuyển giao hồ sơ thi công",
                PTC => "Phòng Thi công (PTC) — nhật ký thi công, tiến độ & đề xuất vật tư",
                PVT => "Phòng Vật tư (PVT) — kiểm tra & phê duyệt phiếu đề xuất vật tư",
                PKT => "Phòng Kế toán (PKT) — đọc đối soát công trình/nhật ký & duyệt tài chính vật tư",
                PNS => "Phòng Nhân sự (PNS) — theo dõi nhân sự toàn công ty & phân công công trình",
                _ => user.IsManager() ? "Trưởng phòng theo phạm vi phòng ban được gán" : "Nhân viên theo phòng ban & công trình được phân công"
            };
        }
    }
}
