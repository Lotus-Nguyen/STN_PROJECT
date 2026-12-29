using QLCT.DTO;

namespace QLCT.Web.Models
{
    public class AdminDashboardViewModel
    {
        public bool DaKhoiTaoGiamDoc { get; set; }
        public TaiKhoanKyThuatDTO? TaiKhoanGiamDoc { get; set; }
        public int TongTaiKhoan { get; set; }
        public int SoTaiKhoanCoDinh { get; set; }
        public int SoTaiKhoanBiKhoaHoacThuHoi { get; set; }
        public int TongErrorLog { get; set; }
        public int TongNhatKyHeThong { get; set; }
        public int TongFileLog { get; set; }
        public int TongEmailDaGui { get; set; }
        public int SoEmailThanhCong { get; set; }
        public List<SystemErrorLogDTO> ErrorLogGanDay { get; set; } = new();
        public List<NhatKyHeThongDTO> NhatKyGanDay { get; set; } = new();
        public List<LichSuEmailDTO> EmailGanDay { get; set; } = new();
    }

    public class AdminKhoiTaoGiamDocViewModel
    {
        public bool DaKhoiTao { get; set; }
        public TaiKhoanKyThuatDTO? TaiKhoanGiamDoc { get; set; }
        public KhoiTaoGiamDocDTO Form { get; set; } = new() { GuiEmailThongBao = true };
    }

    public class AdminQuanLyTaiKhoanViewModel
    {
        public List<NguoiDungResponseDTO> DanhSachTaiKhoan { get; set; } = new();
        public List<HoSoNhanSuDTO> DanhSachHoSoChuaCoTaiKhoan { get; set; } = new();
        public List<PhongBanDTO> DanhSachPhongBan { get; set; } = new();
        public TaoTaiKhoanManagerDTO FormTaoManager { get; set; } = new();
    }

    public class PhanCongIndexViewModel
    {
        public string? MaCtDangChon { get; set; }
        public CongTrinhDTO? CongTrinhDangChon { get; set; }
        public List<CongTrinhDTO> DanhSachCongTrinh { get; set; } = new();
        public List<HoSoNhanSuDTO> DanhSachNhanSuHoatDong { get; set; } = new();
        public List<PhanCongDuAnDTO> DangThamGia { get; set; } = new();
        public List<PhanCongDuAnDTO> LichSuThuHoi { get; set; } = new();
        public List<LichSuEmailDTO> EmailPhanCongGanDay { get; set; } = new();
    }
}
