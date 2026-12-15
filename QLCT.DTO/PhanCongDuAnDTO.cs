using System;

namespace QLCT.DTO
{
    // Dùng để gán nhân sự + vai trò vào dự án và hiển thị danh sách phân công
    public class PhanCongDuAnDTO
    {
        public int MaPhanCong { get; set; }
        public string MaCt { get; set; } = string.Empty;
        public string? TenCongTrinh { get; set; }
        public int MaNd { get; set; }
        public string? HoTen { get; set; }
        public string? Email { get; set; }
        public string? TenPhongBan { get; set; }
        public string? CapBac { get; set; }
        public string? ChucDanh { get; set; }
        public string VaiTroTrongCt { get; set; } = string.Empty;
        public DateOnly? NgayThamGia { get; set; }
        public DateTime? NgayCap { get; set; }
        public string? TrangThai { get; set; } = "Đang tham gia"; // Đang tham gia, Đã thu hồi
        public DateTime? NgayThuHoi { get; set; }
        public int? NguoiPhanCongId { get; set; }
        public string? TenNguoiPhanCong { get; set; }
        public int? NguoiThuHoiId { get; set; }
        public string? TenNguoiThuHoi { get; set; }
        public string? GhiChu { get; set; }
        public bool GuiEmailThongBao { get; set; } = true;
    }

    // Dùng khi Manager thu hồi quyền của một nhân sự trên dự án cụ thể
    public class ThuHoiQuyenDTO
    {
        public string MaCt { get; set; } = string.Empty;
        public int MaNd { get; set; }
        public int? NguoiThucHienId { get; set; }
        public string? LyDo { get; set; }
        public bool GuiEmailThongBao { get; set; } = false;
    }
}
