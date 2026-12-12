using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class ChiTietYeuCauVatTu
{
    public int MaChiTiet { get; set; }

    public int MaPhieu { get; set; }

    public string TenVatTu { get; set; } = null!;

    public string DonViTinh { get; set; } = null!;

    public decimal SoLuongYeuCau { get; set; }

    public virtual PhieuYeuCauVatTu MaPhieuNavigation { get; set; } = null!;
}
