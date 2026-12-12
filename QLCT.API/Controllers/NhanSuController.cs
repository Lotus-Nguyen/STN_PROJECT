using Microsoft.AspNetCore.Mvc;
using QLCT.API.Services;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NhanSuController : ControllerBase
    {
        private readonly NhanSuBUS _bus;
        private readonly IEmailService _emailService;

        public NhanSuController(NhanSuBUS bus, IEmailService emailService)
        {
            _bus = bus;
            _emailService = emailService;
        }

        // GET: api/NhanSu?maPhongBan=3&trangThai=Đang làm việc&tuKhoa=Tuấn
        [HttpGet]
        public IActionResult LayDanhSach(
            [FromQuery] int? maPhongBan = null,
            [FromQuery] string? trangThai = null,
            [FromQuery] string? tuKhoa = null)
        {
            return Ok(_bus.LayDanhSach(maPhongBan, trangThai, tuKhoa));
        }

        // GET: api/NhanSu/1 (theo mã hồ sơ MaHs)
        [HttpGet("{id:int}")]
        public IActionResult LayChiTiet(int id)
        {
            var data = _bus.LayTheoMaHs(id);
            if (data == null)
                return NotFound(new { message = $"Không tìm thấy hồ sơ nhân sự có mã ID = {id}." });

            return Ok(data);
        }

        // GET: api/NhanSu/theo-tai-khoan/2 (theo mã tài khoản MaNd)
        [HttpGet("theo-tai-khoan/{maNd:int}")]
        public IActionResult LayTheoTaiKhoan(int maNd)
        {
            var data = _bus.LayTheoMaNd(maNd);
            if (data == null)
                return NotFound(new { message = $"Không tìm thấy hồ sơ nhân sự cho tài khoản MaNd = {maNd}." });

            return Ok(data);
        }

        // POST: api/NhanSu (Tạo hồ sơ chi tiết + sinh tài khoản + tự động gửi Email)
        [HttpPost]
        public async Task<IActionResult> TaoHoSoVaTaiKhoan([FromBody] TaoHoSoNhanSuDTO dto)
        {
            var result = _bus.TaoHoSoVaTaiKhoan(dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            bool emailThanhCong = false;
            string thongBaoEmail = "Không gửi email theo cấu hình yêu cầu.";

            if (dto.GuiEmailThongBao && result.DuLieu != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
            {
                var mailRes = await _emailService.GuiEmailCapTaiKhoanAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen,
                    emailNhan: result.DuLieu.Email,
                    tenDangNhap: result.DuLieu.TenDangNhap,
                    matKhau: result.MatKhauTam ?? string.Empty,
                    tenVaiTro: result.DuLieu.TenVaiTro,
                    tenPhongBan: result.DuLieu.TenPhongBan,
                    chucDanh: result.DuLieu.ChucDanh);

                emailThanhCong = mailRes.ThanhCong;
                thongBaoEmail = mailRes.ThongBao;
            }

            return Ok(new
            {
                message = result.ThongBao,
                data = result.DuLieu,
                emailGuiThanhCong = emailThanhCong,
                thongBaoEmail
            });
        }

        // PUT: api/NhanSu/1 (Cập nhật hồ sơ lý lịch nhân sự)
        [HttpPut("{id:int}")]
        public IActionResult CapNhatHoSo(int id, [FromBody] CapNhatHoSoNhanSuDTO dto)
        {
            var result = _bus.CapNhatHoSo(id, dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }

        // PUT: api/NhanSu/1/thu-hoi-tai-khoan
        [HttpPut("{id:int}/thu-hoi-tai-khoan")]
        public IActionResult ThuHoiTaiKhoan(int id, [FromBody] CapNhatTrangThaiTaiKhoanDTO? dto = null)
        {
            var result = _bus.ThuHoiTaiKhoanNhanSu(id, dto?.NguoiThucHienId, dto?.LyDo);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }

        // PUT: api/NhanSu/1/kich-hoat-tai-khoan
        [HttpPut("{id:int}/kich-hoat-tai-khoan")]
        public IActionResult KichHoatTaiKhoan(int id, [FromBody] CapNhatTrangThaiTaiKhoanDTO? dto = null)
        {
            var result = _bus.KichHoatTaiKhoanNhanSu(id, dto?.NguoiThucHienId, dto?.LyDo);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }
    }
}
