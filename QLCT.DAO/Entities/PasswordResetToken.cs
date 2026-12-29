using System;

namespace QLCT.DAO.Entities;

public partial class PasswordResetToken
{
    public long MaToken { get; set; }

    public int MaNd { get; set; }

    public string TokenHash { get; set; } = null!;

    public string EmailNhan { get; set; } = null!;

    public DateTime NgayTao { get; set; }

    public DateTime NgayHetHan { get; set; }

    public bool DaSuDung { get; set; }

    public DateTime? NgaySuDung { get; set; }

    public string? IpYeuCau { get; set; }

    public virtual NguoiDung MaNdNavigation { get; set; } = null!;
}
