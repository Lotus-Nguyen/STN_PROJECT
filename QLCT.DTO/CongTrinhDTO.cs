using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLCT.DTO
{
    // Dùng để hiển thị, thêm mới hoặc cập nhật hồ sơ công trình
    public class CongTrinhDTO
    {
        public string MaCt { get; set; } = string.Empty;
        public string TenCongTrinh { get; set; } = string.Empty;
        public string ChuDauTu { get; set; } = string.Empty;
        public string? DiaDiem { get; set; }
        public decimal GiaTriHopDong { get; set; }
        public DateOnly NgayKhoiCong { get; set; }
        public DateOnly NgayHoanThanhDuKien { get; set; }
        public string? TrangThai { get; set; } = "Đang triển khai";
        public DateOnly? NgayKhoiTao { get; set; }
        public string? ThoiGianThucHien { get; set; }
        public string? MucTieu { get; set; }
        public string? TomLuoc { get; set; }
        public int? NguoiTaoId { get; set; }
        public int? NguoiQuanLyId { get; set; }
        public string? TenNguoiQuanLy { get; set; }
        public string? MaGoiThau { get; set; }
    }

    // Dùng để phân công và xem Ban chỉ huy công trường
    public class PhanCongDTO
    {
        public string MaCt { get; set; } = string.Empty;
        public int MaNd { get; set; }
        public string? HoTen { get; set; }
        public string VaiTroTrongCt { get; set; } = string.Empty;
        public DateOnly NgayThamGia { get; set; }
        public string TrangThai { get; set; } = "Đang tham gia";
        public string? GhiChu { get; set; }
    }

    // Hứng kết quả trả về từ Function fn_thong_ke_cong_trinh trong PostgreSQL
    public class ThongKeCongTrinhDTO
    {
        public string MaCt { get; set; } = string.Empty;
        public string TenCongTrinh { get; set; } = string.Empty;
        public string TrangThai { get; set; } = string.Empty;
        public long TongSoNhatKy { get; set; }
        public decimal TienDoHienTai { get; set; }
        public long TongPhieuVatTu { get; set; }
        public long SoPhieuDaDuyet { get; set; }
    }
}
