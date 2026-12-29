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
    public class CongTrinhController : ControllerBase
    {
        private readonly CongTrinhBUS _bus;
        private readonly NguoiDungBUS _nguoiDungBus;
        private readonly NhanSuBUS _nhanSuBus;

        public CongTrinhController(CongTrinhBUS bus, NguoiDungBUS nguoiDungBus, NhanSuBUS nhanSuBus)
        {
            _bus = bus;
            _nguoiDungBus = nguoiDungBus;
            _nhanSuBus = nhanSuBus;
        }

        private IActionResult? ChanNeuChuaDuyetHoSo()
        {
            var (hopLe, trangThai) = DepartmentScopeHelper.KiemTraHoSoChinhThucChoNhanVien(User, _nhanSuBus);
            if (!hopLe)
            {
                return ApiResult.Forbidden(
                    $"Hồ sơ cá nhân của bạn đang ở trạng thái '{trangThai}' (chưa được duyệt 'Chính thức'). Vui lòng hoàn tất tự khai hồ sơ/CV tại /HoSoCuaToi trước khi truy cập dữ liệu công trình.",
                    "PROFILE_NOT_APPROVED");
            }
            return null;
        }

        // GET: api/CongTrinh?tuKhoa=CT01
        [HttpGet]
        public IActionResult LayDanhSach([FromQuery] string? tuKhoa = null)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var list = _bus.LayDanhSach(tuKhoa);
            return ApiResult.Ok(list, "Lấy danh sách công trình thành công.", meta: new { total = list.Count });
        }

        // GET: api/CongTrinh/cua-toi — Đọc trực tiếp UserId từ JWT Claims (không cần truyền maNd từ client)
        [HttpGet("cua-toi")]
        public IActionResult LayDuAnCuaToiTuToken()
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            int userId = User.GetUserId();
            var result = _bus.LayDuAnCuaToi(userId);
            if (!result.ThanhCong)
                return ApiResult.NotFound(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, "Lấy danh sách dự án đang tham gia thành công.", meta: new { total = result.DuLieu.Count });
        }

        // GET: api/CongTrinh/cua-toi/2 (giữ tương thích ngược, chặn NhanVien xem dự án của người khác)
        [HttpGet("cua-toi/{maNd:int}")]
        public IActionResult LayDuAnCuaToi(int maNd)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            if (!User.IsAdminOrManager() && maNd != User.GetUserId())
                return ApiResult.Forbidden("Bạn chỉ có thể xem danh sách dự án của chính mình.");

            var result = _bus.LayDuAnCuaToi(maNd);
            if (!result.ThanhCong)
                return ApiResult.NotFound(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, "Lấy danh sách dự án đang tham gia thành công.", meta: new { total = result.DuLieu.Count });
        }

        // GET: api/CongTrinh/CT01
        [HttpGet("{maCt}")]
        public IActionResult LayTheoMa(string maCt)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var data = _bus.LayTheoMa(maCt);
            if (data == null)
                return ApiResult.NotFound($"Không tìm thấy công trình '{maCt}'.");

            return ApiResult.Ok(data, "Lấy chi tiết công trình thành công.");
        }

        // POST: api/CongTrinh (Chỉ Giám đốc khởi tạo công trình gốc)
        [HttpPost]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public IActionResult ThemCongTrinh([FromBody] CongTrinhDTO dto)
        {
            dto.NguoiTaoId = User.GetUserId();
            var result = _bus.ThemCongTrinh(dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.OkMessage(result.ThongBao);
        }

        // POST: api/CongTrinh/khoi-tao (Chỉ Giám đốc khởi tạo dự án + giao Manager phụ trách)
        [HttpPost("khoi-tao")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public IActionResult KhoiTaoDuAn([FromBody] KhoiTaoDuAnDTO dto)
        {
            dto.NguoiTaoId = User.GetUserId();

            var result = _bus.KhoiTaoDuAn(dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // PUT: api/CongTrinh/CT01 — Data Scope: Giám đốc, Manager Đấu thầu (PDT) hoặc Thi công (PTC); Kế toán (PKT) chỉ đọc đối soát
        [HttpPut("{maCt}")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult CapNhatCongTrinh(string maCt, [FromBody] CongTrinhDTO dto)
        {
            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanEditProject(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    $"Vi phạm phạm vi phòng ban (Data Scope): Phòng '{(string.IsNullOrEmpty(maCodePb) ? "Chưa gán" : maCodePb)}' chỉ có quyền đọc đối soát, không được chỉnh sửa hồ sơ công trình.",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            var result = _bus.CapNhatCongTrinh(maCt, dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.OkMessage(result.ThongBao);
        }

        // DELETE: api/CongTrinh/CT01 (Chỉ Giám đốc)
        [HttpDelete("{maCt}")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public IActionResult XoaCongTrinh(string maCt)
        {
            var result = _bus.XoaCongTrinh(maCt);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.OkMessage(result.ThongBao);
        }

        // GET: api/CongTrinh/CT01/phan-cong
        [HttpGet("{maCt}/phan-cong")]
        public IActionResult LayBanChiHuy(string maCt)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var list = _bus.LayBanChiHuy(maCt);
            return ApiResult.Ok(list, "Lấy danh sách ban chỉ huy thành công.", meta: new { total = list.Count });
        }

        // POST: api/CongTrinh/phan-cong
        [HttpPost("phan-cong")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult ThemPhanCong([FromBody] PhanCongDTO dto)
        {
            var result = _bus.ThemPhanCong(dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.OkMessage(result.ThongBao);
        }

        // GET: api/CongTrinh/CT01/thong-ke
        [HttpGet("{maCt}/thong-ke")]
        public IActionResult LayThongKe(string maCt)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var result = _bus.LayThongKeCongTrinh(maCt);
            if (!result.ThanhCong)
                return ApiResult.NotFound(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, "Lấy thống kê công trình thành công.");
        }
    }
}
