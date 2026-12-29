using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class CongTrinh
{
    public string MaCt { get; set; } = null!;

    public string TenCongTrinh { get; set; } = null!;

    public string ChuDauTu { get; set; } = null!;

    public string? DiaDiem { get; set; }

    public decimal GiaTriHopDong { get; set; }

    public DateOnly NgayKhoiCong { get; set; }

    public DateOnly NgayHoanThanhDuKien { get; set; }

    public string TrangThai { get; set; } = null!;

    public DateOnly NgayKhoiTao { get; set; }

    public string? ThoiGianThucHien { get; set; }

    public string? MucTieu { get; set; }

    public string? TomLuoc { get; set; }

    public int? NguoiTaoId { get; set; }

    public int? NguoiQuanLyId { get; set; }

    public string? MaGoiThau { get; set; }

    public virtual NguoiDung? NguoiTao { get; set; }

    public virtual NguoiDung? NguoiQuanLy { get; set; }

    public virtual HoSoDauThau? MaGoiThauNavigation { get; set; }

    public virtual ICollection<NhatKyThiCong> NhatKyThiCongs { get; set; } = new List<NhatKyThiCong>();

    public virtual ICollection<PhanCongCongTrinh> PhanCongCongTrinhs { get; set; } = new List<PhanCongCongTrinh>();

    public virtual ICollection<PhieuYeuCauVatTu> PhieuYeuCauVatTus { get; set; } = new List<PhieuYeuCauVatTu>();
}
