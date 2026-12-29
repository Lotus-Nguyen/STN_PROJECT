using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLCT.DTO
{
    // Dùng khi người dùng gửi thông tin từ Form Đăng nhập
    public class LoginRequestDTO
    {
        public string TenDangNhap { get; set; } = string.Empty;
        public string MatKhau { get; set; } = string.Empty;
    }

    // Dùng để trả thông tin người dùng ra API (đã ẩn MatKhau)
    public class NguoiDungResponseDTO
    {
        public int MaNd { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string? Email { get; set; }
        public int MaVaiTro { get; set; }
        public string TenVaiTro { get; set; } = string.Empty;
        public string NhanhQuyen { get; set; } = "NghiepVu";
        public string TrangThai { get; set; } = "Hoạt động";
        public bool LaTaiKhoanCoDinh { get; set; } = false;
        public int? MaPhongBan { get; set; }
        public string? MaCodePhongBan { get; set; }
        public string? TenPhongBan { get; set; }
        public string? CapBac { get; set; }
        public string? ChucDanh { get; set; }
        public DateTime? LanDangNhapCuoi { get; set; }
        public int PhienBanPhien { get; set; } = 1;
    }

    // AC-07: Kiểm tra phiên đăng nhập còn hiệu lực hay đã bị thu hồi / khóa / đổi vai trò
    public class KiemTraPhienResponseDTO
    {
        public bool HopLe { get; set; }
        public string ThongBao { get; set; } = string.Empty;
        public string? TrangThai { get; set; }
        public int MaVaiTro { get; set; }
        public string? TenVaiTro { get; set; }
        public int PhienBanPhien { get; set; }
    }

    // Dùng khi Admin tạo tài khoản nhân viên mới
    public class TaoNguoiDungDTO
    {
        public string HoTen { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string MatKhau { get; set; } = string.Empty;
        public string? Email { get; set; }
        public int MaVaiTro { get; set; }
    }
}
