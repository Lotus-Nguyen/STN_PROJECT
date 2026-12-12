using System;
using System.Collections.Generic;

namespace QLCT.DTO
{
    // Dữ liệu hiển thị dự án đang được phân công cho màn hình Poster cuộn dọc của User
    public class DuAnCuaToiDTO
    {
        public string MaCt { get; set; } = string.Empty;
        public string TenCongTrinh { get; set; } = string.Empty;
        public string ChuDauTu { get; set; } = string.Empty;
        public string? DiaDiem { get; set; }
        public decimal GiaTriHopDong { get; set; }
        public DateOnly NgayKhoiTao { get; set; }
        public DateOnly NgayKhoiCong { get; set; }
        public DateOnly NgayHoanThanhDuKien { get; set; }
        public string? ThoiGianThucHien { get; set; }
        public string? MucTieu { get; set; }
        public string? TomLuoc { get; set; }
        public string TrangThai { get; set; } = "Đang triển khai";

        // Thông tin phân công của chính User hiện tại
        public string VaiTroTrongCt { get; set; } = string.Empty;
        public DateOnly NgayThamGia { get; set; }
        public string TrangThaiPhanCong { get; set; } = "Đang tham gia";

        // Thống kê nhanh hiển thị trên Hero Banner Poster
        public decimal TienDoHienTai { get; set; }
        public long TongSoNhatKy { get; set; }
        public long TongPhieuVatTu { get; set; }
        public long SoPhieuDaDuyet { get; set; }

        // Danh sách thành viên cùng tham gia dự án
        public List<PhanCongDuAnDTO> DanhSachThanhVien { get; set; } = new();
    }
}
