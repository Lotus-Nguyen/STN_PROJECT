using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class NhatKyHeThong
{
    public int MaNhatKyHt { get; set; }

    public int? NguoiThucHienId { get; set; }

    public string HanhDong { get; set; } = null!;

    public string DoiTuong { get; set; } = null!;

    public string? DoiTuongId { get; set; }

    public string? MoTa { get; set; }

    public string? DuLieuCu { get; set; }

    public string? DuLieuMoi { get; set; }

    public DateTime ThoiGian { get; set; }

    public virtual NguoiDung? NguoiThucHien { get; set; }
}
