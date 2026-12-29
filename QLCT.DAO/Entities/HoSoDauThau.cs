using System;

namespace QLCT.DAO.Entities;

public partial class HoSoDauThau
{
    public string MaGoiThau { get; set; } = null!;

    public string TenGoiThau { get; set; } = null!;

    public string ChuDauTu { get; set; } = null!;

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

    public int? NguoiTaoId { get; set; }

    public DateTime NgayTao { get; set; }

    public int? NguoiDongGoiId { get; set; }

    public DateTime? NgayDongGoi { get; set; }

    public string? MaCtChuyenGiao { get; set; }

    public string? GhiChu { get; set; }

    public virtual NguoiDung? NguoiTao { get; set; }

    public virtual NguoiDung? NguoiDongGoi { get; set; }

    public virtual CongTrinh? MaCtChuyenGiaoNavigation { get; set; }
}
