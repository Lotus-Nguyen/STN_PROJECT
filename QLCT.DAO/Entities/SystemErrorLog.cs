using System;

namespace QLCT.DAO.Entities;

public partial class SystemErrorLog
{
    public long MaLoi { get; set; }

    public string MucDo { get; set; } = "Error";

    public string? NguonLoi { get; set; }

    public string? DuongDanApi { get; set; }

    public int? MaTrangThai { get; set; }

    public string ThongDiepLoi { get; set; } = null!;

    public string? StackTrace { get; set; }

    public int? NguoiDungId { get; set; }

    public string? IpAddress { get; set; }

    public DateTime ThoiGian { get; set; }

    public virtual NguoiDung? NguoiDung { get; set; }
}
