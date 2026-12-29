using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class VaiTro
{
    public int MaVaiTro { get; set; }

    public string TenVaiTro { get; set; } = null!;

    public string? TenHienThi { get; set; }

    public string NhanhQuyen { get; set; } = "NghiepVu";

    public string? MoTa { get; set; }

    public virtual ICollection<NguoiDung> NguoiDungs { get; set; } = new List<NguoiDung>();
}
