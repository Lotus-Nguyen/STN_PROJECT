using Microsoft.AspNetCore.Mvc;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PhongBanController : ControllerBase
    {
        private readonly PhongBanBUS _bus;

        public PhongBanController(PhongBanBUS bus)
        {
            _bus = bus;
        }

        // GET: api/PhongBan
        [HttpGet]
        public IActionResult LayDanhSach()
        {
            return Ok(_bus.LayDanhSach());
        }

        // GET: api/PhongBan/1
        [HttpGet("{id:int}")]
        public IActionResult LayTheoId(int id)
        {
            var data = _bus.LayTheoId(id);
            if (data == null)
                return NotFound(new { message = $"Không tìm thấy phòng ban có mã ID = {id}." });

            return Ok(data);
        }

        // POST: api/PhongBan
        [HttpPost]
        public IActionResult ThemPhongBan([FromBody] PhongBanDTO dto, [FromQuery] int? nguoiThucHienId = null)
        {
            var result = _bus.ThemPhongBan(dto, nguoiThucHienId);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }

        // PUT: api/PhongBan/1
        [HttpPut("{id:int}")]
        public IActionResult CapNhatPhongBan(int id, [FromBody] PhongBanDTO dto, [FromQuery] int? nguoiThucHienId = null)
        {
            var result = _bus.CapNhatPhongBan(id, dto, nguoiThucHienId);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, data = result.DuLieu });
        }

        // DELETE: api/PhongBan/1
        [HttpDelete("{id:int}")]
        public IActionResult XoaPhongBan(int id, [FromQuery] int? nguoiThucHienId = null)
        {
            var result = _bus.XoaPhongBan(id, nguoiThucHienId);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao });
        }
    }
}
