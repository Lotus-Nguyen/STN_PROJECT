using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class PhieuYeuCauVatTu
{
    public int MaPhieu { get; set; }

    public string MaCt { get; set; } = null!;

    public int NguoiYeuCauId { get; set; }

    public DateTime NgayLap { get; set; }

    public string TrangThaiDuyet { get; set; } = null!;

    public string? GhiChu { get; set; }

    public virtual ICollection<ChiTietYeuCauVatTu> ChiTietYeuCauVatTus { get; set; } = new List<ChiTietYeuCauVatTu>();

    public virtual CongTrinh MaCtNavigation { get; set; } = null!;

    public virtual NguoiDung NguoiYeuCau { get; set; } = null!;
}
