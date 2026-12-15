using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class LichSuEmail
{
    public int MaEmail { get; set; }

    public int? NguoiNhanId { get; set; }

    public string EmailNhan { get; set; } = null!;

    public string LoaiEmail { get; set; } = null!;

    public string TieuDe { get; set; } = null!;

    public string? NoiDungTomTat { get; set; }

    public string TrangThaiGui { get; set; } = null!;

    public string? LoiChiTiet { get; set; }

    public DateTime ThoiGianGui { get; set; }

    public int? MaPhanCong { get; set; }

    public string? MaCt { get; set; }

    public string? NoiDungHtml { get; set; }

    public int SoLanGui { get; set; } = 1;

    public DateTime? LanThuLaiCuoi { get; set; }

    public int? NguoiThuLaiId { get; set; }

    public virtual NguoiDung? NguoiNhan { get; set; }

    public virtual PhanCongCongTrinh? MaPhanCongNavigation { get; set; }

    public virtual NguoiDung? NguoiThuLai { get; set; }
}
