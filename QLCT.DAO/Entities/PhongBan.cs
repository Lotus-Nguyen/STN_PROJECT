using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class PhongBan
{
    public int MaPhongBan { get; set; }

    public string MaCode { get; set; } = null!;

    public string TenPhongBan { get; set; } = null!;

    public string? MoTa { get; set; }

    public string TrangThai { get; set; } = null!;

    public DateTime NgayTao { get; set; }

    public virtual ICollection<HoSoNhanSu> HoSoNhanSus { get; set; } = new List<HoSoNhanSu>();
}
