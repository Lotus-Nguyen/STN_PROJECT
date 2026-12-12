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
        public string TrangThai { get; set; } = "Hoạt động";
        public int? MaPhongBan { get; set; }
        public string? TenPhongBan { get; set; }
        public string? CapBac { get; set; }
        public string? ChucDanh { get; set; }
        public DateTime? LanDangNhapCuoi { get; set; }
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
