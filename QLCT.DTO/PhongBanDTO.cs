using System;

namespace QLCT.DTO
{
    // Dùng để hiển thị, thêm mới hoặc cập nhật Phòng ban
    public class PhongBanDTO
    {
        public int MaPhongBan { get; set; }
        public string MaCode { get; set; } = string.Empty;
        public string TenPhongBan { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public string? TrangThai { get; set; } = "Hoạt động";
        public DateTime NgayTao { get; set; }

        // Thông tin tổng hợp hiển thị trên giao diện Manager
        public int SoLuongNhanSu { get; set; }
        public string? TenTruongPhong { get; set; }
    }
}
