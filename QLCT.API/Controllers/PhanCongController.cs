using Microsoft.AspNetCore.Mvc;
using QLCT.API.Services;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PhanCongController : ControllerBase
    {
        private readonly PhanCongBUS _bus;
        private readonly IEmailService _emailService;

        public PhanCongController(PhanCongBUS bus, IEmailService emailService)
        {
            _bus = bus;
            _emailService = emailService;
        }

        // GET: api/PhanCong/cong-trinh/CT01?chiDangThamGia=false
        [HttpGet("cong-trinh/{maCt}")]
        public IActionResult LayTheoCongTrinh(string maCt, [FromQuery] bool chiDangThamGia = false)
        {
            return Ok(_bus.LayTheoCongTrinh(maCt, chiDangThamGia));
        }

        // GET: api/PhanCong/nhan-su/2?chiDangThamGia=false
        [HttpGet("nhan-su/{maNd:int}")]
        public IActionResult LayTheoNhanSu(int maNd, [FromQuery] bool chiDangThamGia = false)
        {
            return Ok(_bus.LayTheoNhanSu(maNd, chiDangThamGia));
        }

        // POST: api/PhanCong (Gán 1 nhân sự vào dự án + gửi email độc lập)
        [HttpPost]
        public async Task<IActionResult> PhanCongNhanSu([FromBody] PhanCongDuAnDTO dto)
        {
            var result = _bus.PhanCongNhanSu(dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            bool emailThanhCong = false;
            string thongBaoEmail = result.KhongThayDoiTrungLap
                ? "Không gửi lại email vì nhân sự đã có đúng phân công này (AC-04)."
                : "Không gửi email theo cấu hình yêu cầu.";

            if (!result.KhongThayDoiTrungLap && dto.GuiEmailThongBao && result.DuLieu != null && result.CongTrinh != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
            {
                var mailRes = await _emailService.GuiEmailPhanCongDuAnAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen ?? string.Empty,
                    emailNhan: result.DuLieu.Email,
                    maCt: result.CongTrinh.MaCt,
                    tenCongTrinh: result.CongTrinh.TenCongTrinh,
                    vaiTroTrongCt: result.DuLieu.VaiTroTrongCt,
                    thoiGianThucHien: result.CongTrinh.ThoiGianThucHien,
                    mucTieu: result.CongTrinh.MucTieu,
                    tomLuoc: result.CongTrinh.TomLuoc,
                    ngayKhoiCong: result.CongTrinh.NgayKhoiCong,
                    ngayHoanThanhDuKien: result.CongTrinh.NgayHoanThanhDuKien,
                    maPhanCong: result.DuLieu.MaPhanCong);

                emailThanhCong = mailRes.ThanhCong;
                thongBaoEmail = mailRes.ThongBao;
            }

            return Ok(new
            {
                message = result.ThongBao,
                data = result.DuLieu,
                khongThayDoiTrungLap = result.KhongThayDoiTrungLap,
                emailGuiThanhCong = emailThanhCong,
                thongBaoEmail
            });
        }

        // POST: api/PhanCong/nhieu-nhan-su (Gán nhiều nhân sự vào dự án + gửi email độc lập từng user)
        [HttpPost("nhieu-nhan-su")]
        public async Task<IActionResult> PhanCongNhieuNhanSu([FromBody] List<PhanCongDuAnDTO> danhSach)
        {
            if (danhSach == null || danhSach.Count == 0)
                return BadRequest(new { message = "Danh sách phân công không được để trống." });

            var ketQuaList = new List<object>();
            int soThanhCong = 0;

            foreach (var item in danhSach)
            {
                var result = _bus.PhanCongNhanSu(item);
                bool emailThanhCong = false;
                string thongBaoEmail = "Không gửi email.";

                if (result.ThanhCong)
                {
                    soThanhCong++;
                    if (result.KhongThayDoiTrungLap)
                    {
                        thongBaoEmail = "Không gửi email trùng lặp (AC-04).";
                    }
                    else if (item.GuiEmailThongBao && result.DuLieu != null && result.CongTrinh != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
                    {
                        var mailRes = await _emailService.GuiEmailPhanCongDuAnAsync(
                            nguoiNhanId: result.DuLieu.MaNd,
                            hoTen: result.DuLieu.HoTen ?? string.Empty,
                            emailNhan: result.DuLieu.Email,
                            maCt: result.CongTrinh.MaCt,
                            tenCongTrinh: result.CongTrinh.TenCongTrinh,
                            vaiTroTrongCt: result.DuLieu.VaiTroTrongCt,
                            thoiGianThucHien: result.CongTrinh.ThoiGianThucHien,
                            mucTieu: result.CongTrinh.MucTieu,
                            tomLuoc: result.CongTrinh.TomLuoc,
                            ngayKhoiCong: result.CongTrinh.NgayKhoiCong,
                            ngayHoanThanhDuKien: result.CongTrinh.NgayHoanThanhDuKien,
                            maPhanCong: result.DuLieu.MaPhanCong);

                        emailThanhCong = mailRes.ThanhCong;
                        thongBaoEmail = mailRes.ThongBao;
                    }
                }

                ketQuaList.Add(new
                {
                    maCt = item.MaCt,
                    maNd = item.MaNd,
                    thanhCong = result.ThanhCong,
                    message = result.ThongBao,
                    data = result.DuLieu,
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail
                });
            }

            return Ok(new
            {
                message = $"Đã xử lý {danhSach.Count} phân công ({soThanhCong} thành công, {danhSach.Count - soThanhCong} thất bại).",
                tongSo = danhSach.Count,
                soThanhCong,
                chiTiet = ketQuaList
            });
        }

        // PUT: api/PhanCong/thu-hoi (Thu hồi quyền nhân sự trên dự án)
        [HttpPut("thu-hoi")]
        public IActionResult ThuHoiQuyen([FromBody] ThuHoiQuyenDTO dto)
        {
            var result = _bus.ThuHoiQuyen(dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }
    }
}
