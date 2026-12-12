using QLCT.DTO;

namespace QLCT.Web.Models
{
    public class CongTrinhDetailsViewModel
    {
        public CongTrinhDTO CongTrinh { get; set; } = new();
        public ThongKeCongTrinhDTO? ThongKe { get; set; }
        public List<PhanCongDTO> BanChiHuy { get; set; } = new();
        public List<NguoiDungResponseDTO> DanhSachNhanSu { get; set; } = new();
    }
}