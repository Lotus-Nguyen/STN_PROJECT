using System;

namespace QLCT.DTO
{
    // Hồ sơ lý lịch chi tiết nhân sự kèm thông tin phòng ban và trạng thái tài khoản (nếu đã được Admin cấp)
    public class HoSoNhanSuDTO
    {
        public int MaHs { get; set; }
        public int? MaNd { get; set; }
        public bool DaCoTaiKhoan => MaNd.HasValue && MaNd.Value > 0;
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public DateOnly? NgaySinh { get; set; }
        public string? GioiTinh { get; set; }
        public string? SoCccd { get; set; }
        public string? SoDienThoai { get; set; }
        public string? EmailCaNhan { get; set; }
        public string? DiaChi { get; set; }
        public int? MaPhongBan { get; set; }
        public string? MaCodePhongBan { get; set; }
        public string? TenPhongBan { get; set; }
        public string CapBac { get; set; } = "Nhân viên"; // Ban Giám đốc, Trưởng phòng, Phó phòng, Nhân viên
        public string ChucDanh { get; set; } = "Nhân viên";
        public string? TrinhDoChuyenMon { get; set; }
        public DateOnly? NgayVaoLam { get; set; }
        public string TrangThai { get; set; } = "Đang làm việc"; // Đang làm việc, Tạm nghỉ, Đã nghỉ việc
        public string? GhiChu { get; set; }
        public DateTime NgayCapNhat { get; set; }
        public string TrangThaiDuyet { get; set; } = "Nháp"; // Nháp, Chờ duyệt, Chính thức, Từ chối
        public string? LyDoTuChoi { get; set; }
        public string? DuongDanCv { get; set; }
        public int? NguoiDuyetId { get; set; }
        public string? TenNguoiDuyet { get; set; }
        public DateTime? NgayDuyet { get; set; }
        public int? NguoiLapId { get; set; }
        public string? TenNguoiLap { get; set; }
        public string? ViTriViecLam { get; set; }
        public int? VaiTroDeXuat { get; set; }
        public string? TenVaiTroDeXuat { get; set; }

        // Thông tin tài khoản gắn kèm
        public string TenDangNhap { get; set; } = string.Empty;
        public string? Email { get; set; }
        public int MaVaiTro { get; set; }
        public string TenVaiTro { get; set; } = string.Empty;
        public string TrangThaiTaiKhoan { get; set; } = "Chưa cấp tài khoản"; // Hoạt động, Tạm khóa, Đã thu hồi, Chưa cấp tài khoản
        public DateTime? LanDangNhapCuoi { get; set; }
    }

    // FR-03: Manager chỉ lập Hồ sơ lý lịch nhân sự theo đơn vị (CHƯA tạo tài khoản đăng nhập)
    public class LapHoSoNhanSuDTO
    {
        public string? MaNhanVien { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public DateOnly? NgaySinh { get; set; }
        public string? GioiTinh { get; set; }
        public string? SoCccd { get; set; }
        public string? SoDienThoai { get; set; }
        public string? EmailCaNhan { get; set; }
        public string? DiaChi { get; set; }
        public int? MaPhongBan { get; set; }
        public string? CapBac { get; set; } = "Nhân viên";
        public string? ChucDanh { get; set; } = "Nhân viên";
        public string? TrinhDoChuyenMon { get; set; }
        public DateOnly? NgayVaoLam { get; set; }
        public string? GhiChu { get; set; }
        public int? NguoiTaoId { get; set; }
    }

    // Dùng khi Manager tạo mới đồng thời Hồ sơ nhân sự chi tiết + Tài khoản đăng nhập
    public class TaoHoSoNhanSuDTO
    {
        // Thông tin tài khoản
        public string TenDangNhap { get; set; } = string.Empty;
        public string? MatKhau { get; set; }
        public string Email { get; set; } = string.Empty;
        public int MaVaiTro { get; set; }

        // Thông tin lý lịch nhân sự
        public string? MaNhanVien { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public DateOnly? NgaySinh { get; set; }
        public string? GioiTinh { get; set; }
        public string? SoCccd { get; set; }
        public string? SoDienThoai { get; set; }
        public string? EmailCaNhan { get; set; }
        public string? DiaChi { get; set; }
        public int? MaPhongBan { get; set; }
        public string? CapBac { get; set; } = "Nhân viên";
        public string? ChucDanh { get; set; } = "Nhân viên";
        public string? TrinhDoChuyenMon { get; set; }
        public DateOnly? NgayVaoLam { get; set; }
        public string? GhiChu { get; set; }

        public int? NguoiTaoId { get; set; }
        public bool GuiEmailThongBao { get; set; } = true;
    }

    // Dùng khi Manager cập nhật lý lịch nhân sự (không đổi mật khẩu)
    public class CapNhatHoSoNhanSuDTO
    {
        public string HoTen { get; set; } = string.Empty;
        public DateOnly? NgaySinh { get; set; }
        public string? GioiTinh { get; set; }
        public string? SoCccd { get; set; }
        public string? SoDienThoai { get; set; }
        public string? EmailCaNhan { get; set; }
        public string? DiaChi { get; set; }
        public int? MaPhongBan { get; set; }
        public string? CapBac { get; set; } = "Nhân viên";
        public string? ChucDanh { get; set; } = "Nhân viên";
        public string? TrinhDoChuyenMon { get; set; }
        public DateOnly? NgayVaoLam { get; set; }
        public string? TrangThai { get; set; } = "Đang làm việc";
        public string? GhiChu { get; set; }
        public int? MaVaiTro { get; set; }
        public int? NguoiThucHienId { get; set; }
    }
}
