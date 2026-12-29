using System;
using System.Collections.Generic;

namespace QLCT.DTO
{
    /// <summary>
    /// Phần 5: Hồ sơ Đấu thầu (mức khung — thông tin chung, trạng thái gói thầu và thông tin bàn giao sang Thi công).
    /// </summary>
    public class HoSoDauThauDTO
    {
        public string MaGoiThau { get; set; } = string.Empty;
        public string TenGoiThau { get; set; } = string.Empty;
        public string ChuDauTu { get; set; } = string.Empty;
        public string? DiaDiem { get; set; }
        public decimal GiaDuThau { get; set; }
        public DateOnly NgayMoThau { get; set; }
        public DateOnly? NgayNopHoSo { get; set; }
        public DateOnly? NgayKhoiCongDuKien { get; set; }
        public DateOnly? NgayHoanThanhDuKien { get; set; }
        public string? ThoiGianThucHien { get; set; }
        public string? MucTieu { get; set; }
        public string? TomLuoc { get; set; }
        public string TrangThai { get; set; } = "Đang chuẩn bị"; // Đang chuẩn bị | Đã nộp thầu | Trúng thầu | Trượt thầu | Đã chuyển thi công
        public int? NguoiTaoId { get; set; }
        public string? TenNguoiTao { get; set; }
        public DateTime NgayTao { get; set; }
        public int? NguoiDongGoiId { get; set; }
        public string? TenNguoiDongGoi { get; set; }
        public DateTime? NgayDongGoi { get; set; }
        public string? MaCtChuyenGiao { get; set; }
        public string? TenCongTrinhChuyenGiao { get; set; }
        public string? GhiChu { get; set; }
    }

    public class TaoHoSoDauThauDTO
    {
        public string MaGoiThau { get; set; } = string.Empty;
        public string TenGoiThau { get; set; } = string.Empty;
        public string ChuDauTu { get; set; } = string.Empty;
        public string? DiaDiem { get; set; }
        public decimal GiaDuThau { get; set; }
        public DateOnly NgayMoThau { get; set; } = DateOnly.FromDateTime(DateTime.Today);
        public DateOnly? NgayNopHoSo { get; set; }
        public DateOnly? NgayKhoiCongDuKien { get; set; }
        public DateOnly? NgayHoanThanhDuKien { get; set; }
        public string? ThoiGianThucHien { get; set; }
        public string? MucTieu { get; set; }
        public string? TomLuoc { get; set; }
        public string TrangThai { get; set; } = "Đang chuẩn bị";
        public string? GhiChu { get; set; }
    }

    public class CapNhatHoSoDauThauDTO
    {
        public string TenGoiThau { get; set; } = string.Empty;
        public string ChuDauTu { get; set; } = string.Empty;
        public string? DiaDiem { get; set; }
        public decimal GiaDuThau { get; set; }
        public DateOnly NgayMoThau { get; set; }
        public DateOnly? NgayNopHoSo { get; set; }
        public DateOnly? NgayKhoiCongDuKien { get; set; }
        public DateOnly? NgayHoanThanhDuKien { get; set; }
        public string? ThoiGianThucHien { get; set; }
        public string? MucTieu { get; set; }
        public string? TomLuoc { get; set; }
        public string TrangThai { get; set; } = "Đang chuẩn bị";
        public string? GhiChu { get; set; }
    }

    /// <summary>
    /// Request đóng gói hoàn tất đấu thầu (Trúng thầu -> Đã chuyển thi công + tự động tạo Hồ sơ Công trình).
    /// </summary>
    public class DongGoiDauThauDTO
    {
        public string? MaCt { get; set; }
        public int? NguoiQuanLyId { get; set; }
        public DateOnly? NgayKhoiCong { get; set; }
        public DateOnly? NgayHoanThanhDuKien { get; set; }
        public string? GhiChu { get; set; }
    }

    /// <summary>
    /// Phần 5 (Phòng Nhân sự — PNS): Theo dõi danh sách & hoạt động nhân sự đang tham gia công trình.
    /// </summary>
    public class NhanSuTheoDoiCongTrinhDTO
    {
        public int MaNd { get; set; }
        public int? MaHs { get; set; }
        public string MaNhanVien { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string TenVaiTro { get; set; } = string.Empty;
        public string? MaCodePhongBan { get; set; }
        public string? TenPhongBan { get; set; }
        public string? ChucDanh { get; set; }
        public string TrangThaiDuyet { get; set; } = "Chính thức";
        public DateTime? LanDangNhapCuoi { get; set; }
        public int SoCongTrinhDangThamGia { get; set; }
        public int SoLuotGhiNhatKy { get; set; }
        public int SoPhieuVatTuDaLap { get; set; }
        public List<CongTrinhThamGiaTomTatDTO> CongTrinhDangThamGias { get; set; } = new();
    }

    public class CongTrinhThamGiaTomTatDTO
    {
        public string MaCt { get; set; } = string.Empty;
        public string TenCongTrinh { get; set; } = string.Empty;
        public string VaiTroTrongCt { get; set; } = string.Empty;
        public DateOnly NgayThamGia { get; set; }
        public string TrangThaiCongTrinh { get; set; } = string.Empty;
    }
}
