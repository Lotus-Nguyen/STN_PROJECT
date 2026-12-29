using System;
using System.Collections.Generic;

namespace QLCT.DAO.Entities;

public partial class NguoiDung
{
    public int MaNd { get; set; }

    public string HoTen { get; set; } = null!;

    public string TenDangNhap { get; set; } = null!;

    public string MatKhau { get; set; } = null!;

    public string? Email { get; set; }

    public int MaVaiTro { get; set; }

    public string TrangThai { get; set; } = null!;

    public DateTime NgayTao { get; set; }

    public int? NguoiTaoId { get; set; }

    public DateTime? LanDangNhapCuoi { get; set; }

    public int PhienBanPhien { get; set; } = 1;

    public bool LaTaiKhoanCoDinh { get; set; } = false;

    public virtual ICollection<CongTrinh> CongTrinhs { get; set; } = new List<CongTrinh>();

    public virtual ICollection<CongTrinh> CongTrinhQuanLys { get; set; } = new List<CongTrinh>();

    public virtual HoSoNhanSu? HoSoNhanSu { get; set; }

    public virtual ICollection<HoSoNhanSu> HoSoNhanSuNguoiDuyets { get; set; } = new List<HoSoNhanSu>();

    public virtual ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = new List<PasswordResetToken>();

    public virtual ICollection<SystemErrorLog> SystemErrorLogs { get; set; } = new List<SystemErrorLog>();

    public virtual ICollection<NguoiDung> InverseNguoiTao { get; set; } = new List<NguoiDung>();

    public virtual ICollection<LichSuEmail> LichSuEmails { get; set; } = new List<LichSuEmail>();

    public virtual ICollection<LichSuEmail> LichSuEmailNguoiThuLais { get; set; } = new List<LichSuEmail>();

    public virtual VaiTro MaVaiTroNavigation { get; set; } = null!;

    public virtual NguoiDung? NguoiTao { get; set; }

    public virtual ICollection<NhatKyHeThong> NhatKyHeThongs { get; set; } = new List<NhatKyHeThong>();

    public virtual ICollection<NhatKyThiCong> NhatKyThiCongs { get; set; } = new List<NhatKyThiCong>();

    public virtual ICollection<PhanCongCongTrinh> PhanCongCongTrinhMaNdNavigations { get; set; } = new List<PhanCongCongTrinh>();

    public virtual ICollection<PhanCongCongTrinh> PhanCongCongTrinhNguoiPhanCongs { get; set; } = new List<PhanCongCongTrinh>();

    public virtual ICollection<PhanCongCongTrinh> PhanCongCongTrinhNguoiThuHois { get; set; } = new List<PhanCongCongTrinh>();

    public virtual ICollection<PhieuYeuCauVatTu> PhieuYeuCauVatTus { get; set; } = new List<PhieuYeuCauVatTu>();
}
