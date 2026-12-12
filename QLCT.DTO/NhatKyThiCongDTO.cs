using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLCT.DTO
{
    // Dùng để trả danh sách nhật ký ra giao diện
    public class NhatKyThiCongDTO
    {
        public int MaNhatKy { get; set; }
        public string MaCt { get; set; } = string.Empty;
        public int NguoiGhiId { get; set; }
        public string? TenNguoiGhi { get; set; }
        public DateOnly NgayGhi { get; set; }
        public string? ThoiTiet { get; set; }
        public int SoLuongNhanCong { get; set; }
        public string NoiDungCongViec { get; set; } = string.Empty;
        public string? SuCo { get; set; }
        public decimal TyLeHoanThanh { get; set; }
    }

    // Dùng khi kỹ sư gửi dữ liệu lập nhật ký mới
    public class TaoNhatKyDTO
    {
        public string MaCt { get; set; } = string.Empty;
        public int NguoiGhiId { get; set; }
        public DateOnly NgayGhi { get; set; }
        public string? ThoiTiet { get; set; }
        public int SoLuongNhanCong { get; set; }
        public string NoiDungCongViec { get; set; } = string.Empty;
        public string? SuCo { get; set; }
        public decimal TyLeHoanThanh { get; set; }
    }
}