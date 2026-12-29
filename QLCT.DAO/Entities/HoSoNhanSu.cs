using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class HoSoNhanSu
{
    public int MaHs { get; set; }

    public int? MaNd { get; set; }

    public string MaNhanVien { get; set; } = null!;

    public string HoTen { get; set; } = null!;

    public DateOnly? NgaySinh { get; set; }

    public string? GioiTinh { get; set; }

    public string? SoCccd { get; set; }

    public string? SoDienThoai { get; set; }

    public string? EmailCaNhan { get; set; }

    public string? DiaChi { get; set; }

    public int? MaPhongBan { get; set; }

    public string CapBac { get; set; } = null!;

    public string ChucDanh { get; set; } = null!;

    public string? TrinhDoChuyenMon { get; set; }

    public DateOnly? NgayVaoLam { get; set; }

    public string TrangThai { get; set; } = null!;

    public string? GhiChu { get; set; }

    public DateTime NgayCapNhat { get; set; }

    public string TrangThaiDuyet { get; set; } = "Nháp";

    public string? LyDoTuChoi { get; set; }

    public string? DuongDanCv { get; set; }

    public int? NguoiDuyetId { get; set; }

    public DateTime? NgayDuyet { get; set; }

    public int? NguoiLapId { get; set; }

    public string? ViTriViecLam { get; set; }

    public int? VaiTroDeXuat { get; set; }

    public virtual NguoiDung? MaNdNavigation { get; set; }

    public virtual NguoiDung? NguoiDuyet { get; set; }

    public virtual NguoiDung? NguoiLap { get; set; }

    public virtual VaiTro? VaiTroDeXuatNavigation { get; set; }

    public virtual PhongBan? MaPhongBanNavigation { get; set; }
}
