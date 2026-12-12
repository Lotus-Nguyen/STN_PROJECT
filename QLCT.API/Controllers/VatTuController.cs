using Microsoft.AspNetCore.Mvc;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VatTuController : ControllerBase
    {
        private readonly VatTuBUS _bus;

        public VatTuController(VatTuBUS bus)
        {
            _bus = bus;
        }

        // GET: api/VatTu?maCt=CT01&trangThai=Chờ duyệt
        [HttpGet]
        public IActionResult LayDanhSachPhieu([FromQuery] string? maCt = null, [FromQuery] string? trangThai = null)
        {
            return Ok(_bus.LayDanhSachPhieu(maCt, trangThai));
        }

        // GET: api/VatTu/1
        [HttpGet("{id}")]
        public IActionResult LayChiTietPhieu(int id)
        {
            var data = _bus.LayChiTietPhieu(id);
            if (data == null)
                return NotFound(new { message = $"Không tìm thấy phiếu vật tư có mã '{id}'." });

            return Ok(data);
        }

        // POST: api/VatTu
        [HttpPost]
        public IActionResult TaoPhieuVatTu([FromBody] TaoPhieuVatTuDTO dto)
        {
            var result = _bus.TaoPhieuVatTu(dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao, maPhieu = result.MaPhieu });
        }

        // PUT: api/VatTu/2/duyet
        [HttpPut("{id}/duyet")]
        public IActionResult DuyetPhieuVatTu(int id, [FromBody] DuyetPhieuVatTuDTO dto)
        {
            var result = _bus.DuyetPhieuVatTu(id, dto);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao });
        }

        // DELETE: api/VatTu/2
        [HttpDelete("{id}")]
        public IActionResult XoaPhieuVatTu(int id)
        {
            var result = _bus.XoaPhieuVatTu(id);
            if (!result.ThanhCong)
                return BadRequest(new { message = result.ThongBao });

            return Ok(new { message = result.ThongBao });
        }
    }
}