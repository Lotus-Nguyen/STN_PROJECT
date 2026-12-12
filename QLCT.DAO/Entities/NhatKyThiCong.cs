using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class NhatKyThiCong
{
    public int MaNhatKy { get; set; }

    public string MaCt { get; set; } = null!;

    public int NguoiGhiId { get; set; }

    public DateOnly NgayGhi { get; set; }

    public string? ThoiTiet { get; set; }

    public int SoLuongNhanCong { get; set; }

    public string NoiDungCongViec { get; set; } = null!;

    public string? SuCo { get; set; }

    public decimal TyLeHoanThanh { get; set; }

    public virtual CongTrinh MaCtNavigation { get; set; } = null!;

    public virtual NguoiDung NguoiGhi { get; set; } = null!;
}
