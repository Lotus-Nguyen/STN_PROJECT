using System;

namespace QLCT.DTO
{
    /// <summary>
    /// DTO cho User tự khai / cập nhật thông tin cá nhân ở trạng thái 'Nháp' hoặc 'Từ chối' (Phần 3).
    /// User không thể tự sửa Phòng ban, Vai trò, Cấp bậc hay Trạng thái duyệt.
    /// </summary>
    public class TuKhaiHoSoDTO
    {
        public string HoTen { get; set; } = string.Empty;
        public DateOnly? NgaySinh { get; set; }
        public string? GioiTinh { get; set; }
        public string? SoCccd { get; set; }
        public string? SoDienThoai { get; set; }
        public string? EmailCaNhan { get; set; }
        public string? DiaChi { get; set; }
        public string? TrinhDoChuyenMon { get; set; }
        public string? GhiChu { get; set; }
    }

    /// <summary>
    /// DTO khi Giám đốc / Manager phê duyệt hồ sơ ('Chờ duyệt' -> 'Chính thức').
    /// </summary>
    public class PheDuyetHoSoDTO
    {
        public string? GhiChu { get; set; }
        public bool GuiEmailThongBao { get; set; } = true;
        public bool DungHopThuGiaLap { get; set; } = false;
    }

    /// <summary>
    /// DTO khi Giám đốc / Manager từ chối hồ sơ ('Chờ duyệt' -> 'Từ chối', bắt buộc lý do).
    /// </summary>
    public class TuChoiHoSoDTO
    {
        public string LyDoTuChoi { get; set; } = string.Empty;
        public bool GuiEmailThongBao { get; set; } = true;
        public bool DungHopThuGiaLap { get; set; } = false;
    }

    /// <summary>
    /// Chuỗi thông báo & nút điều hướng cho Màn hình trống (Empty State) 3 trường hợp (Phần 3).
    /// Trả về từ GET /api/auth/me để cả QLCT.Web và Frontend BA hiển thị thống nhất.
    /// </summary>
    public class EmptyStateInfoDTO
    {
        /// <summary>NONE | CHUA_HOAN_TAT_HO_SO | CHO_PHE_DUYET | BI_TU_CHOI | CHUA_CO_CONG_TRINH</summary>
        public string Loai { get; set; } = "NONE";
        public string TrangThaiHienTai { get; set; } = string.Empty;
        public string TieuDe { get; set; } = string.Empty;
        public string ThongBaoHuongDan { get; set; } = string.Empty;
        public string? LyDoTuChoi { get; set; }
        public string NhanNutDieuHuong { get; set; } = string.Empty;
        public string DuongDanDieuHuong { get; set; } = string.Empty;
        public bool CanChanDuLieuCongTy { get; set; }
    }
}
