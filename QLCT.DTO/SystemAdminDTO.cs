using System;

namespace QLCT.DTO
{
    /// <summary>
    /// Thông tin tài khoản ở mức KỸ THUẬT dành riêng cho System Admin (Mục 2.1).
    /// Tuyệt đối không chứa mật khẩu hay thông tin nghiệp vụ/hồ sơ nhân sự công ty.
    /// </summary>
    public class TaiKhoanKyThuatDTO
    {
        public int MaNd { get; set; }
        public string TenDangNhap { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string? Email { get; set; }
        public int MaVaiTro { get; set; }
        public string TenVaiTro { get; set; } = string.Empty;
        public string NhanhQuyen { get; set; } = "NghiepVu";
        public string TrangThai { get; set; } = "Hoạt động";
        public bool LaTaiKhoanCoDinh { get; set; }
        public bool DaBamMatKhauPbkdf2 { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? LanDangNhapCuoi { get; set; }
        public int PhienBanPhien { get; set; }
    }

    /// <summary>
    /// Request khởi tạo tài khoản Giám đốc ban đầu (tồn tại cố định, System Admin không thể khóa/thu hồi/đổi vai trò).
    /// </summary>
    public class KhoiTaoGiamDocDTO
    {
        public string HoTen { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? MatKhau { get; set; }
        public bool GuiEmailThongBao { get; set; } = true;
    }

    public class TrangThaiGiamDocDTO
    {
        public bool DaKhoiTao { get; set; }
        public TaiKhoanKyThuatDTO? TaiKhoanGiamDoc { get; set; }
    }

    /// <summary>
    /// DTO chỉ đọc cho Nhật ký lỗi kỹ thuật (system_error_log) dành riêng cho System Admin.
    /// </summary>
    public class SystemErrorLogDTO
    {
        public long MaLoi { get; set; }
        public string MucDo { get; set; } = "Error";
        public string? NguonLoi { get; set; }
        public string? DuongDanApi { get; set; }
        public int? MaTrangThai { get; set; }
        public string ThongDiepLoi { get; set; } = string.Empty;
        public string? StackTrace { get; set; }
        public int? NguoiDungId { get; set; }
        public string? TenNguoiDung { get; set; }
        public string? IpAddress { get; set; }
        public DateTime ThoiGian { get; set; }
    }

    /// <summary>
    /// Phần 4: Thông tin tệp .log rolling theo ngày trên server dành cho System Admin tra cứu & tải về.
    /// </summary>
    public class LogFileInfoDTO
    {
        public string TenFile { get; set; } = string.Empty;
        public string LoaiLog { get; set; } = "Activity"; // Activity | Error | System
        public string NgayLog { get; set; } = string.Empty;
        public long KichThuocBytes { get; set; }
        public string KichThuocHienThi { get; set; } = string.Empty;
        public int SoDong { get; set; }
        public DateTime LanCapNhatCuoi { get; set; }
    }

    /// <summary>
    /// Phần 4: Xem nhanh nội dung các dòng cuối của một tệp .log trên server.
    /// </summary>
    public class LogFilePreviewDTO
    {
        public string TenFile { get; set; } = string.Empty;
        public string LoaiLog { get; set; } = string.Empty;
        public long KichThuocBytes { get; set; }
        public int TongSoDong { get; set; }
        public int SoDongHienThi { get; set; }
        public string NoiDung { get; set; } = string.Empty;
    }
}
