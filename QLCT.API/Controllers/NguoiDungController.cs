using Microsoft.AspNetCore.Mvc;
using QLCT.API.Services;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NguoiDungController : ControllerBase
    {
        private readonly NguoiDungBUS _bus;
        private readonly NhatKyHeThongBUS _nhatKyBus;
        private readonly IEmailService _emailService;

        public NguoiDungController(
            NguoiDungBUS bus,
            NhatKyHeThongBUS nhatKyBus,
            IEmailService emailService)
        {
            _bus = bus;
            _nhatKyBus = nhatKyBus;
            _emailService = emailService;
        }

        // POST: api/NguoiDung/login
        [HttpPost("login")]
        public IActionResult DangNhap([FromBody] LoginRequestDTO req)
        {
            var result = _bus.DangNhap(req);
            if (!result.ThanhCong)
                return Unauthorized(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }

        // GET: api/NguoiDung
        [HttpGet]
        public IActionResult LayDanhSach()
        {
            var list = _bus.LayDanhSach();
            return Ok(list);
        }

        // POST: api/NguoiDung
        [HttpPost]
        public IActionResult ThemNguoiDung([FromBody] TaoNguoiDungDTO dto)
        {
            var result = _bus.ThemNguoiDung(dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }

        // DELETE: api/NguoiDung/5
        [HttpDelete("{id}")]
        public IActionResult XoaNguoiDung(int id)
        {
            var result = _bus.XoaNguoiDung(id);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao });
        }

        // ============================================================
        // LUỒNG ADMIN: QUẢN TRỊ MANAGER, TRẠNG THÁI TÀI KHOẢN & NHẬT KÝ
        // ============================================================

        // POST: api/NguoiDung/admin/tao-manager
        [HttpPost("admin/tao-manager")]
        public async Task<IActionResult> TaoTaiKhoanManager([FromBody] TaoTaiKhoanManagerDTO dto)
        {
            var result = _bus.TaoTaiKhoanManager(dto);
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

        // PUT: api/NguoiDung/admin/3/cap-quyen-manager
        [HttpPut("admin/{id:int}/cap-quyen-manager")]
        public IActionResult CapQuyenManager(int id, [FromBody] CapThuHoiQuyenManagerDTO? dto = null)
        {
            var result = _bus.CapQuyenManager(id, dto?.NguoiThucHienId, dto?.LyDo);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }

        // PUT: api/NguoiDung/admin/3/thu-hoi-manager
        [HttpPut("admin/{id:int}/thu-hoi-manager")]
        public IActionResult ThuHoiQuyenManager(int id, [FromBody] CapThuHoiQuyenManagerDTO? dto = null)
        {
            var result = _bus.ThuHoiQuyenManager(id, dto?.MaVaiTroThayThe, dto?.NguoiThucHienId, dto?.LyDo);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }

        // PUT: api/NguoiDung/admin/3/trang-thai
        [HttpPut("admin/{id:int}/trang-thai")]
        public IActionResult CapNhatTrangThaiTaiKhoan(int id, [FromBody] CapNhatTrangThaiTaiKhoanDTO dto)
        {
            dto.MaNd = id;
            var result = _bus.CapNhatTrangThaiTaiKhoan(id, dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }

        // GET: api/NguoiDung/admin/nhat-ky-he-thong?hanhDong=...&nguoiThucHienId=...&soLuong=100
        [HttpGet("admin/nhat-ky-he-thong")]
        public IActionResult LayNhatKyHeThong(
            [FromQuery] string? hanhDong = null,
            [FromQuery] int? nguoiThucHienId = null,
            [FromQuery] int soLuong = 100)
        {
            return Ok(_nhatKyBus.LayDanhSachNhatKy(hanhDong, nguoiThucHienId, soLuong));
        }

        // GET: api/NguoiDung/admin/lich-su-email?nguoiNhanId=...&loaiEmail=...&soLuong=100
        [HttpGet("admin/lich-su-email")]
        public IActionResult LayLichSuEmail(
            [FromQuery] int? nguoiNhanId = null,
            [FromQuery] string? loaiEmail = null,
            [FromQuery] int soLuong = 100)
        {
            return Ok(_nhatKyBus.LayLichSuEmail(nguoiNhanId, loaiEmail, soLuong));
        }
    }
}
