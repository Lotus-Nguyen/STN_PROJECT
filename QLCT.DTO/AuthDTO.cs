namespace QLCT.DTO
{
    public class LoginResponseDTO
    {
        public string AccessToken { get; set; } = string.Empty;
        public string TokenType { get; set; } = "Bearer";
        public DateTime ExpiresAt { get; set; }
        public NguoiDungResponseDTO User { get; set; } = new();
    }

    public class AuthMeResponseDTO
    {
        public NguoiDungResponseDTO User { get; set; } = new();
        public HoSoTrangThaiMeDTO? HoSo { get; set; }
        public EmptyStateInfoDTO? EmptyState { get; set; }
        public int SoDuAnDangThamGia { get; set; }
        public List<string> Permissions { get; set; } = new();
        public List<MenuItemDTO> Menus { get; set; } = new();
    }

    public class HoSoTrangThaiMeDTO
    {
        public int MaHs { get; set; }
        public string MaNhanVien { get; set; } = string.Empty;
        public int? MaPhongBan { get; set; }
        public string? MaCodePhongBan { get; set; }
        public string? TenPhongBan { get; set; }
        public string CapBac { get; set; } = string.Empty;
        public string ChucDanh { get; set; } = string.Empty;
        public string TrangThaiLamViec { get; set; } = string.Empty;
        public string TrangThaiDuyet { get; set; } = "Nháp";
        public string? LyDoTuChoi { get; set; }
        public string? DuongDanCv { get; set; }
        public int? NguoiDuyetId { get; set; }
        public string? TenNguoiDuyet { get; set; }
        public DateTime? NgayDuyet { get; set; }
    }

    public class MenuItemDTO
    {
        public string Code { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
    }

    public class ForgotPasswordRequestDTO
    {
        public string Email { get; set; } = string.Empty;
        /// <summary>True: ghi file .eml vào thư mục TestMailbox cục bộ để test khi chưa cấu hình SMTP thật</summary>
        public bool DungHopThuGiaLap { get; set; } = false;
    }

    public class ResetPasswordRequestDTO
    {
        public string Token { get; set; } = string.Empty;
        public string MatKhauMoi { get; set; } = string.Empty;
    }
}
