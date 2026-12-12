using Microsoft.AspNetCore.Mvc;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NhatKyController : ControllerBase
    {
        private readonly NhatKyBUS _bus;

        public NhatKyController(NhatKyBUS bus)
        {
            _bus = bus;
        }

        // GET: api/NhatKy/cong-trinh/CT01
        [HttpGet("cong-trinh/{maCt}")]
        public IActionResult LayTheoCongTrinh(string maCt)
        {
            return Ok(_bus.LayTheoCongTrinh(maCt));
        }

        // POST: api/NhatKy
        [HttpPost]
        public IActionResult ThemNhatKy([FromBody] TaoNhatKyDTO dto)
        {
            var result = _bus.ThemNhatKy(dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, maNhatKy = result.MaNhatKy });
        }

        // PUT: api/NhatKy/1
        [HttpPut("{id}")]
        public IActionResult CapNhatNhatKy(int id, [FromBody] TaoNhatKyDTO dto)
        {
            var result = _bus.CapNhatNhatKy(id, dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao });
        }

        // DELETE: api/NhatKy/1
        [HttpDelete("{id}")]
        public IActionResult XoaNhatKy(int id)
        {
            var result = _bus.XoaNhatKy(id);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao });
        }
    }
}