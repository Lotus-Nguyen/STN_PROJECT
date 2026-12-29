using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLCT.API.Helpers;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = AuthPolicies.BusinessBranch)]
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
            var list = _bus.LayDanhSach();
            return ApiResult.Ok(list, "Lấy danh sách phòng ban thành công.", meta: new { total = list.Count });
        }

        // GET: api/PhongBan/1
        [HttpGet("{id:int}")]
        public IActionResult LayTheoId(int id)
        {
            var data = _bus.LayTheoId(id);
            if (data == null)
                return ApiResult.NotFound($"Không tìm thấy phòng ban có mã ID = {id}.");

            return ApiResult.Ok(data, "Lấy chi tiết phòng ban thành công.");
        }

        // POST: api/PhongBan
        [HttpPost]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult ThemPhongBan([FromBody] PhongBanDTO dto)
        {
            int callerId = User.GetUserId();
            var result = _bus.ThemPhongBan(dto, callerId);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // PUT: api/PhongBan/1
        [HttpPut("{id:int}")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult CapNhatPhongBan(int id, [FromBody] PhongBanDTO dto)
        {
            int callerId = User.GetUserId();
            var result = _bus.CapNhatPhongBan(id, dto, callerId);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // DELETE: api/PhongBan/1
        [HttpDelete("{id:int}")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult XoaPhongBan(int id)
        {
            int callerId = User.GetUserId();
            var result = _bus.XoaPhongBan(id, callerId);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.OkMessage(result.ThongBao);
        }
    }
}
