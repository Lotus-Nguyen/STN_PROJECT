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

        // GET: api/NguoiDung/5/kiem-tra-phien?phienBan=1 (B1 / AC-07: Kiểm tra phiên đang mở còn hiệu lực hay đã bị thu hồi)
        [HttpGet("{id:int}/kiem-tra-phien")]
        public IActionResult KiemTraPhien(int id, [FromQuery] int? phienBan = null)
        {
            var result = _bus.KiemTraPhien(id, phienBan);
            if (!result.HopLe)
                return Unauthorized(new { message = result.ThongBao, data = result });

            return Ok(result);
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
        // LUỒNG ADMIN: CẤP TÀI KHOẢN TỪ HỒ SƠ (FR-02), QUẢN TRỊ MANAGER & NHẬT KÝ
        // ============================================================

        // POST: api/NguoiDung/admin/cap-tai-khoan (FR-02 + B4: Admin cấp tài khoản cho hồ sơ nhân sự chưa có tài khoản)
        [HttpPost("admin/cap-tai-khoan")]
        public async Task<IActionResult> CapTaiKhoanTuHoSo([FromBody] CapTaiKhoanTuHoSoDTO dto)
        {
            var result = _bus.CapTaiKhoanTuHoSo(dto);
            if (!result.ThanhCong)
            {
                if (result.YeuCauDoiChieuEmail)
                {
                    return Conflict(new
                    {
                        message = result.ThongBao,
                        yeuCauDoiChieuEmail = true,
                        taiKhoanTrungEmail = result.TaiKhoanTrungEmail
                    });
                }
                return BadRequest(new { message = result.ThongBao });
            }

            bool emailThanhCong = false;
            string thongBaoEmail = result.MatKhauTam == null
                ? "Không gửi email mật khẩu mới vì đã đối chiếu cấp quyền trên tài khoản hiện có."
                : "Không gửi email theo cấu hình yêu cầu.";

            if (dto.GuiEmailThongBao && result.MatKhauTam != null && result.DuLieu != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
            {
                var mailRes = await _emailService.GuiEmailCapTaiKhoanAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen,
                    emailNhan: result.DuLieu.Email,
                    tenDangNhap: result.DuLieu.TenDangNhap,
                    matKhau: result.MatKhauTam,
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
                doiChieuEmailThanhCong = result.MatKhauTam == null,
                emailGuiThanhCong = emailThanhCong,
                thongBaoEmail
            });
        }

        // POST: api/NguoiDung/admin/tao-manager
        [HttpPost("admin/tao-manager")]
        public async Task<IActionResult> TaoTaiKhoanManager([FromBody] TaoTaiKhoanManagerDTO dto)
        {
            var result = _bus.TaoTaiKhoanManager(dto);
            if (!result.ThanhCong)
            {
                if (result.YeuCauDoiChieuEmail)
                {
                    return Conflict(new
                    {
                        message = result.ThongBao,
                        yeuCauDoiChieuEmail = true,
                        taiKhoanTrungEmail = result.TaiKhoanTrungEmail
                    });
                }
                return BadRequest(new { message = result.ThongBao });
            }

            bool emailThanhCong = false;
            string thongBaoEmail = result.MatKhauTam == null
                ? "Không gửi email mật khẩu mới vì đã đối chiếu cấp quyền Manager trên tài khoản hiện có."
                : "Không gửi email theo cấu hình yêu cầu.";

            if (dto.GuiEmailThongBao && result.MatKhauTam != null && result.DuLieu != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
            {
                var mailRes = await _emailService.GuiEmailCapTaiKhoanAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen,
                    emailNhan: result.DuLieu.Email,
                    tenDangNhap: result.DuLieu.TenDangNhap,
                    matKhau: result.MatKhauTam,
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
                doiChieuEmailThanhCong = result.MatKhauTam == null,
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

        // POST: api/NguoiDung/admin/lich-su-email/12/gui-lai (B2 / AC-08: Gửi lại email lỗi trên cùng bản ghi)
        [HttpPost("admin/lich-su-email/{maEmail:int}/gui-lai")]
        public async Task<IActionResult> GuiLaiEmail(int maEmail, [FromBody] GuiLaiEmailRequestDTO? dto = null)
        {
            if (dto?.NguoiThucHienId.HasValue == true)
            {
                var caller = _bus.LayTheoId(dto.NguoiThucHienId.Value);
                if (caller == null || caller.TrangThai != "Hoạt động" ||
                    (!string.Equals(caller.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase) &&
                     !string.Equals(caller.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase)))
                {
                    return BadRequest(new { message = "Chỉ Admin hoặc Manager đang hoạt động mới có quyền gửi lại email thông báo." });
                }
            }

            var result = await _emailService.GuiLaiEmailAsync(
                maEmail: maEmail,
                nguoiThucHienId: dto?.NguoiThucHienId,
                dungHopThuGiaLap: dto?.DungHopThuGiaLap ?? false);

            if (result.DuLieu == null)
                return NotFound(new { message = result.ThongBao });

            return Ok(new
            {
                thanhCong = result.ThanhCong,
                message = result.ThongBao,
                data = result.DuLieu
            });
        }
    }
}
