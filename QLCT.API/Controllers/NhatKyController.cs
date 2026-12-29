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
    public class NhatKyController : ControllerBase
    {
        private readonly NhatKyBUS _bus;
        private readonly NguoiDungBUS _nguoiDungBus;
        private readonly NhanSuBUS _nhanSuBus;

        public NhatKyController(NhatKyBUS bus, NguoiDungBUS nguoiDungBus, NhanSuBUS nhanSuBus)
        {
            _bus = bus;
            _nguoiDungBus = nguoiDungBus;
            _nhanSuBus = nhanSuBus;
        }

        private IActionResult? ChanNeuChuaDuyetHoSo()
        {
            var (hopLe, trangThai) = DepartmentScopeHelper.KiemTraHoSoChinhThucChoNhanVien(User, _nhanSuBus);
            if (!hopLe)
                return ApiResult.Forbidden($"Hồ sơ của bạn đang ở trạng thái '{trangThai}' (chưa được duyệt 'Chính thức'), chưa thể truy cập Nhật ký thi công.", "PROFILE_NOT_APPROVED");
            return null;
        }

        // GET: api/NhatKy/cong-trinh/CT01 (Giám đốc, PTC, PKT đối soát chỉ đọc — chặn PTCHC, PDT, PVT)
        [HttpGet("cong-trinh/{maCt}")]
        public IActionResult LayTheoCongTrinh(string maCt)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanViewConstructionLogs(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    $"Vi phạm phạm vi phòng ban (Data Scope): Phòng '{(string.IsNullOrEmpty(maCodePb) ? "Chưa gán" : maCodePb)}' không có quyền xem Nhật ký thi công (chỉ Giám đốc, PTC và PKT đối soát).",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            var list = _bus.LayTheoCongTrinh(maCt);
            return ApiResult.Ok(list, "Lấy nhật ký thi công thành công.", meta: new { total = list.Count });
        }

        // POST: api/NhatKy — Áp Data Scope 5 phòng ban: chỉ Giám đốc hoặc Phòng Thi công (PTC) được ghi nhật ký
        [HttpPost]
        public IActionResult ThemNhatKy([FromBody] TaoNhatKyDTO dto)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanWriteConstructionLog(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    $"Vi phạm phạm vi phòng ban (Data Scope): Chỉ Giám đốc hoặc Phòng Thi công (PTC) mới được ghi Nhật ký thi công (phòng hiện tại: {(string.IsNullOrEmpty(maCodePb) ? "Chưa gán" : maCodePb)}).",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            dto.NguoiGhiId = User.GetUserId();

            var result = _bus.ThemNhatKy(dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(new { maNhatKy = result.MaNhatKy }, result.ThongBao);
        }

        // PUT: api/NhatKy/1 — Chỉ Giám đốc hoặc Phòng Thi công (PTC)
        [HttpPut("{id:int}")]
        public IActionResult CapNhatNhatKy(int id, [FromBody] TaoNhatKyDTO dto)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanWriteConstructionLog(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    "Vi phạm phạm vi phòng ban (Data Scope): Chỉ Giám đốc hoặc Phòng Thi công (PTC) mới được cập nhật Nhật ký thi công.",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            dto.NguoiGhiId = User.GetUserId();

            var result = _bus.CapNhatNhatKy(id, dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.OkMessage(result.ThongBao);
        }

        // DELETE: api/NhatKy/1 — Chỉ Giám đốc hoặc Manager Phòng Thi công (PTC)
        [HttpDelete("{id:int}")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult XoaNhatKy(int id)
        {
            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanWriteConstructionLog(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    "Vi phạm phạm vi phòng ban (Data Scope): Chỉ Giám đốc hoặc Manager Phòng Thi công (PTC) mới được xóa Nhật ký thi công.",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            var result = _bus.XoaNhatKy(id);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.OkMessage(result.ThongBao);
        }
    }
}
