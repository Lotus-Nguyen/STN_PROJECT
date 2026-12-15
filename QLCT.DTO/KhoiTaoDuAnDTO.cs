using System;

namespace QLCT.DTO
{
    // Manager khởi tạo dự án mới (mã dự án, tên, ngày khởi tạo, thời gian thực hiện, mục tiêu, tóm lược...)
    public class KhoiTaoDuAnDTO
    {
        public string MaCt { get; set; } = string.Empty;
        public string TenCongTrinh { get; set; } = string.Empty;
        public string ChuDauTu { get; set; } = string.Empty;
        public string? DiaDiem { get; set; }
        public decimal GiaTriHopDong { get; set; }
        public DateOnly? NgayKhoiTao { get; set; }
        public DateOnly NgayKhoiCong { get; set; }
        public DateOnly NgayHoanThanhDuKien { get; set; }
        public string? ThoiGianThucHien { get; set; }
        public string? MucTieu { get; set; }
        public string? TomLuoc { get; set; }
        public string? TrangThai { get; set; } = "Đang triển khai";
        public int? NguoiTaoId { get; set; }
        public int? NguoiQuanLyId { get; set; } // Admin giao Manager phụ trách phạm vi dự án (FR-04 / FR-05 / AC-05)
    }
}
