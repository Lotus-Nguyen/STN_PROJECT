using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace QLCT.DTO
{
    // Từng dòng vật tư nằm trong một phiếu yêu cầu
    public class ChiTietVatTuDTO
    {
        public int MaChiTiet { get; set; }
        public string TenVatTu { get; set; } = string.Empty;
        public string DonViTinh { get; set; } = string.Empty;
        public decimal SoLuongYeuCau { get; set; }
    }

    // Thông tin đầy đủ của 1 phiếu yêu cầu vật tư (gồm cả danh sách chi tiết & truy vết duyệt 2 cấp PVT -> PKT)
    public class PhieuVatTuDTO
    {
        public int MaPhieu { get; set; }
        public string MaCt { get; set; } = string.Empty;
        public string? TenCongTrinh { get; set; }
        public int NguoiYeuCauId { get; set; }
        public string? TenNguoiYeuCau { get; set; }
        public DateTime NgayLap { get; set; }
        public string TrangThaiDuyet { get; set; } = "Chờ duyệt"; // Chờ duyệt | Chờ Kế toán duyệt | Đã duyệt | Từ chối
        public string? GhiChu { get; set; }
        public int? NguoiDuyetVtId { get; set; }
        public string? TenNguoiDuyetVt { get; set; }
        public DateTime? NgayDuyetVt { get; set; }
        public int? NguoiDuyetKtId { get; set; }
        public string? TenNguoiDuyetKt { get; set; }
        public DateTime? NgayDuyetKt { get; set; }
        public List<ChiTietVatTuDTO> ChiTietVatTus { get; set; } = new();
    }

    // Dùng khi công trường tạo phiếu mới kèm danh sách vật tư cần xin
    public class TaoPhieuVatTuDTO
    {
        public string MaCt { get; set; } = string.Empty;
        public int NguoiYeuCauId { get; set; }
        public string? GhiChu { get; set; }
        public List<ChiTietVatTuDTO> ChiTietVatTus { get; set; } = new();
    }

    // Dùng khi Phòng Vật tư duyệt hoặc từ chối phiếu
    public class DuyetPhieuVatTuDTO
    {
        public string TrangThaiDuyet { get; set; } = string.Empty; // "Đã duyệt" hoặc "Từ chối"
        public string? GhiChu { get; set; }
    }
}
