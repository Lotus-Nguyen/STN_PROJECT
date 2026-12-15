using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class PhanCongCongTrinh
{
    public int MaPhanCong { get; set; }

    public string MaCt { get; set; } = null!;

    public int MaNd { get; set; }

    public string VaiTroTrongCt { get; set; } = null!;

    public DateOnly NgayThamGia { get; set; }

    public DateTime NgayCap { get; set; }

    public string TrangThai { get; set; } = null!;

    public DateTime? NgayThuHoi { get; set; }

    public int? NguoiPhanCongId { get; set; }

    public int? NguoiThuHoiId { get; set; }

    public string? GhiChu { get; set; }

    public virtual CongTrinh MaCtNavigation { get; set; } = null!;

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;

    public virtual NguoiDung? NguoiPhanCong { get; set; }

    public virtual NguoiDung? NguoiThuHoi { get; set; }

    public virtual ICollection<LichSuEmail> LichSuEmails { get; set; } = new List<LichSuEmail>();
}
