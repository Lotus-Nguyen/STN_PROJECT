using System;

namespace QLCT.DTO
{
    /// <summary>
    /// Phần 3 (V3) — Bước 1: Giám đốc tạo tài khoản cho Trưởng phòng Tổ chức – Hành chính (PTCHC).
    /// </summary>
    public class TaoTruongPhongTchcDTO
    {
        public string HoTen { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? MatKhau { get; set; }
        public string? SoDienThoai { get; set; }
        public string? ChucDanh { get; set; } = "Trưởng phòng Tổ chức – Hành chính";
        public bool GuiEmailThongBao { get; set; } = true;
        public bool DungHopThuGiaLap { get; set; } = true;
    }

    /// <summary>
    /// Phần 3 (V3) — Bước 2: Trưởng phòng Tổ chức – Hành chính lập hồ sơ nhân sự (lý lịch)
    /// gắn phòng ban, vị trí việc làm, vai trò đề xuất và gửi Giám đốc phê duyệt.
    /// </summary>
    public class LapHoSoTrinhDuyetDTO
    {
        public string? MaNhanVien { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public DateOnly? NgaySinh { get; set; }
        public string? GioiTinh { get; set; } = "Nam";
        public string? SoCccd { get; set; }
        public string? SoDienThoai { get; set; }
        public string EmailCaNhan { get; set; } = string.Empty;
        public string? DiaChi { get; set; }
        public int MaPhongBan { get; set; }
        public string CapBac { get; set; } = "Nhân viên"; // Trưởng phòng | Nhân viên
        public string ChucDanh { get; set; } = string.Empty;
        public string ViTriViecLam { get; set; } = string.Empty;
        public int VaiTroDeXuat { get; set; } = 5; // 4 = Trưởng phòng (Manager), 5 = Nhân viên (NhanVien)
        public string? TrinhDoChuyenMon { get; set; }
        public DateOnly? NgayVaoLam { get; set; }
        public string? GhiChu { get; set; }
        public bool GuiDuyetNgay { get; set; } = true;
    }

    /// <summary>
    /// Phần 3 (V3) — Bước 4 & 5: Phòng Tổ chức – Hành chính cấp tài khoản từ hồ sơ đã được Giám đốc duyệt,
    /// gán vai trò tương ứng vị trí việc làm và gửi email thông tin đăng nhập cho nhân sự.
    /// </summary>
    public class TchcCapTaiKhoanDTO
    {
        public int MaHs { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? MatKhau { get; set; }
        public int? MaVaiTro { get; set; } // 4 = Trưởng phòng (Manager), 5 = Nhân viên (NhanVien); null -> lấy VaiTroDeXuat
        public bool GuiEmailThongBao { get; set; } = true;
        public bool DungHopThuGiaLap { get; set; } = true;
    }
}
