using Microsoft.AspNetCore.Mvc;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CongTrinhController : ControllerBase
    {
        private readonly CongTrinhBUS _bus;

        public CongTrinhController(CongTrinhBUS bus)
        {
            _bus = bus;
        }

        // GET: api/CongTrinh?tuKhoa=CT01
        [HttpGet]
        public IActionResult LayDanhSach([FromQuery] string? tuKhoa = null)
        {
            return Ok(_bus.LayDanhSach(tuKhoa));
        }

        // GET: api/CongTrinh/cua-toi/2 (Chỉ trả về các dự án mà User đang 'Đang tham gia')
        [HttpGet("cua-toi/{maNd:int}")]
        public IActionResult LayDuAnCuaToi(int maNd)
        {
            var result = _bus.LayDuAnCuaToi(maNd);
            if (!result.ThanhCong)
                return NotFound(new { message = result.ThongBao });

            return Ok(result.DuLieu);
        }

        // GET: api/CongTrinh/CT01
        [HttpGet("{maCt}")]
        public IActionResult LayTheoMa(string maCt)
        {
            var data = _bus.LayTheoMa(maCt);
            if (data == null)
                return NotFound(new { message = $"Không tìm thấy công trình '{maCt}'." });

            return Ok(data);
        }

        // POST: api/CongTrinh (giữ nguyên tương thích luồng cũ)
        [HttpPost]
        public IActionResult ThemCongTrinh([FromBody] CongTrinhDTO dto)
        {
            var result = _bus.ThemCongTrinh(dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao });
        }

        // POST: api/CongTrinh/khoi-tao (FR-04: Chỉ Admin khởi tạo dự án đủ trường mở rộng + giao Manager phụ trách)
        [HttpPost("khoi-tao")]
        public IActionResult KhoiTaoDuAn([FromBody] KhoiTaoDuAnDTO dto)
        {
            var result = _bus.KhoiTaoDuAn(dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }

        // PUT: api/CongTrinh/CT01 (hỗ trợ sửa cả các trường mới: mục tiêu, tóm lược, thời gian thực hiện...)
        [HttpPut("{maCt}")]
        public IActionResult CapNhatCongTrinh(string maCt, [FromBody] CongTrinhDTO dto)
        {
            var result = _bus.CapNhatCongTrinh(maCt, dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao });
        }

        // DELETE: api/CongTrinh/CT01
        [HttpDelete("{maCt}")]
        public IActionResult XoaCongTrinh(string maCt)
        {
            var result = _bus.XoaCongTrinh(maCt);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao });
        }

        // GET: api/CongTrinh/CT01/phan-cong
        [HttpGet("{maCt}/phan-cong")]
        public IActionResult LayBanChiHuy(string maCt)
        {
            return Ok(_bus.LayBanChiHuy(maCt));
        }

        // POST: api/CongTrinh/phan-cong
        [HttpPost("phan-cong")]
        public IActionResult ThemPhanCong([FromBody] PhanCongDTO dto)
        {
            var result = _bus.ThemPhanCong(dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao });
        }

        // GET: api/CongTrinh/CT01/thong-ke (Gọi Function PostgreSQL fn_thong_ke_cong_trinh)
        [HttpGet("{maCt}/thong-ke")]
        public IActionResult LayThongKe(string maCt)
        {
            var result = _bus.LayThongKeCongTrinh(maCt);
            if (!result.ThanhCong)
                return NotFound(new { message = result.ThongBao });

            return Ok(result.DuLieu);
        }
    }
}
