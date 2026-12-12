using System;

namespace QLCT.DTO
{
    // Admin tạo tài khoản mới và gán quyền Manager (Trưởng phòng Nhân sự / Giám đốc)
    public class TaoTaiKhoanManagerDTO
    {
        public string HoTen { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string? MatKhau { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? MaNhanVien { get; set; }
        public string? SoDienThoai { get; set; }
        public int? MaPhongBan { get; set; }
        public string? CapBac { get; set; } = "Trưởng phòng";
        public string? ChucDanh { get; set; } = "Trưởng phòng Nhân sự";
        public int? NguoiThucHienId { get; set; }
        public bool GuiEmailThongBao { get; set; } = true;
    }

    // Admin gán hoặc thu hồi quyền Manager đối với tài khoản hiện có
    public class CapThuHoiQuyenManagerDTO
    {
        public int MaNd { get; set; }
        public bool CapQuyenManager { get; set; } // true = Gán quyền Manager; false = Thu hồi quyền Manager
        public int? MaVaiTroThayThe { get; set; } // Vai trò sau khi thu hồi (mặc định chuyển về User)
        public int? NguoiThucHienId { get; set; }
        public string? LyDo { get; set; }
    }

    // Admin / Manager khóa, mở khóa hoặc thu hồi tài khoản
    public class CapNhatTrangThaiTaiKhoanDTO
    {
        public int MaNd { get; set; }
        public string? TrangThai { get; set; } = "Hoạt động"; // Hoạt động, Tạm khóa, Đã thu hồi
        public int? NguoiThucHienId { get; set; }
        public string? LyDo { get; set; }
    }

    // Hiển thị Nhật ký thao tác hệ thống cho Admin
    public class NhatKyHeThongDTO
    {
        public int MaNhatKyHt { get; set; }
        public int? NguoiThucHienId { get; set; }
        public string? TenNguoiThucHien { get; set; }
        public string HanhDong { get; set; } = string.Empty;
        public string DoiTuong { get; set; } = string.Empty;
        public string? DoiTuongId { get; set; }
        public string? MoTa { get; set; }
        public string? DuLieuCu { get; set; }
        public string? DuLieuMoi { get; set; }
        public DateTime ThoiGian { get; set; }
    }

    // Hiển thị Lịch sử gửi Email SMTP
    public class LichSuEmailDTO
    {
        public int MaEmail { get; set; }
        public int? NguoiNhanId { get; set; }
        public string? TenNguoiNhan { get; set; }
        public string EmailNhan { get; set; } = string.Empty;
        public string LoaiEmail { get; set; } = string.Empty;
        public string TieuDe { get; set; } = string.Empty;
        public string? NoiDungTomTat { get; set; }
        public string TrangThaiGui { get; set; } = string.Empty;
        public string? LoiChiTiet { get; set; }
        public DateTime ThoiGianGui { get; set; }
    }
}
