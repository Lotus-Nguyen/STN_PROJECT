using System;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLCT.API.Helpers;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    /// <summary>
    /// Phần 5 (Phòng Đấu thầu — PDT): Quản lý Hồ sơ đấu thầu (mức khung)
    /// và đóng gói hoàn tất đấu thầu khi Trúng thầu để chuyển giao sang Hồ sơ thi công (cong_trinh).
    /// Phòng Kế toán (PKT) & Phòng Thi công (PTC) được cấp quyền ĐỌC đối soát/theo dõi bàn giao.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = AuthPolicies.BusinessBranch)]
    public class DauThauController : ControllerBase
    {
        private readonly DauThauBUS _bus;
        private readonly NguoiDungBUS _nguoiDungBus;
        private readonly NhanSuBUS _nhanSuBus;

        public DauThauController(DauThauBUS bus, NguoiDungBUS nguoiDungBus, NhanSuBUS nhanSuBus)
        {
            _bus = bus;
            _nguoiDungBus = nguoiDungBus;
            _nhanSuBus = nhanSuBus;
        }

        private IActionResult? ChanNeuChuaDuyetHoSo()
        {
            var (hopLe, trangThai) = DepartmentScopeHelper.KiemTraHoSoChinhThucChoNhanVien(User, _nhanSuBus);
            if (!hopLe)
                return ApiResult.Forbidden($"Hồ sơ của bạn đang ở trạng thái '{trangThai}' (chưa được duyệt 'Chính thức'), chưa thể truy cập Hồ sơ đấu thầu.", "PROFILE_NOT_APPROVED");
            return null;
        }

        // GET: api/DauThau?trangThai=Trúng thầu&tuKhoa=GT2026
        [HttpGet]
        public IActionResult LayDanhSach([FromQuery] string? trangThai = null, [FromQuery] string? tuKhoa = null)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanViewBidding(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    $"Vi phạm phạm vi phòng ban (Data Scope): Phòng '{(string.IsNullOrEmpty(maCodePb) ? "Chưa gán" : maCodePb)}' không có quyền xem Hồ sơ đấu thầu (chỉ Giám đốc, PDT, PKT đối soát và PTC).",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            var list = _bus.LayDanhSach(trangThai, tuKhoa);
            return ApiResult.Ok(
                list,
                "Lấy danh sách hồ sơ đấu thầu thành công.",
                meta: new
                {
                    total = list.Count,
                    soDangChuanBi = list.Count(x => x.TrangThai == "Đang chuẩn bị"),
                    soDaNop = list.Count(x => x.TrangThai == "Đã nộp thầu"),
                    soTrungThau = list.Count(x => x.TrangThai == "Trúng thầu"),
                    soDaChuyenThiCong = list.Count(x => x.TrangThai == "Đã chuyển thi công"),
                    coQuyenChinhSua = DepartmentScopeHelper.CanManageBidding(User, maCodePb),
                    coQuyenDongGoi = DepartmentScopeHelper.CanPackageBidding(User, maCodePb)
                });
        }

        // GET: api/DauThau/GT2026-01
        [HttpGet("{maGoiThau}")]
        public IActionResult LayTheoMa(string maGoiThau)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanViewBidding(User, maCodePb))
                return ApiResult.Forbidden("Bạn không có quyền xem chi tiết Hồ sơ đấu thầu.", "DEPARTMENT_SCOPE_FORBIDDEN");

            var data = _bus.LayTheoMa(maGoiThau);
            if (data == null)
                return ApiResult.NotFound($"Không tìm thấy hồ sơ đấu thầu '{maGoiThau}'.", "BID_NOT_FOUND");

            return ApiResult.Ok(data, "Lấy chi tiết hồ sơ đấu thầu thành công.");
        }

        // POST: api/DauThau — Chỉ Giám đốc hoặc Phòng Đấu thầu (PDT)
        [HttpPost]
        public IActionResult ThemMoi([FromBody] TaoHoSoDauThauDTO dto)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanManageBidding(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    $"Vi phạm phạm vi phòng ban (Data Scope): Chỉ Giám đốc hoặc Phòng Đấu thầu (PDT) mới được tạo Hồ sơ đấu thầu (phòng hiện tại: {(string.IsNullOrEmpty(maCodePb) ? "Chưa gán" : maCodePb)}).",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            var res = _bus.ThemMoi(dto, User.GetUserId());
            if (!res.ThanhCong)
            {
                if (res.HttpStatus == 409) return ApiResult.Conflict(res.ThongBao, res.ErrorCode ?? "CONFLICT");
                return ApiResult.BadRequest(res.ThongBao, res.ErrorCode ?? "VALIDATION_ERROR", res.FieldErrors);
            }

            return ApiResult.Ok(res.DuLieu, res.ThongBao);
        }

        // PUT: api/DauThau/GT2026-01 — Chỉ Giám đốc hoặc Phòng Đấu thầu (PDT)
        [HttpPut("{maGoiThau}")]
        public IActionResult CapNhat(string maGoiThau, [FromBody] CapNhatHoSoDauThauDTO dto)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanManageBidding(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    "Vi phạm phạm vi phòng ban (Data Scope): Chỉ Giám đốc hoặc Phòng Đấu thầu (PDT) mới được cập nhật Hồ sơ đấu thầu.",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            var res = _bus.CapNhat(maGoiThau, dto, User.GetUserId());
            if (!res.ThanhCong)
            {
                if (res.HttpStatus == 404) return ApiResult.NotFound(res.ThongBao, res.ErrorCode ?? "BID_NOT_FOUND");
                return ApiResult.BadRequest(res.ThongBao, res.ErrorCode ?? "VALIDATION_ERROR", res.FieldErrors);
            }

            return ApiResult.Ok(res.DuLieu, res.ThongBao);
        }

        // POST: api/DauThau/GT2026-01/dong-goi — Phần 4 (V3): CHỈ Giám đốc hoặc Trưởng phòng Đấu thầu (PDT) mới được đóng gói chuyển Thi công
        [HttpPost("{maGoiThau}/dong-goi")]
        public IActionResult DongGoiChuyenThiCong(string maGoiThau, [FromBody] DongGoiDauThauDTO? dto = null)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanPackageBidding(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    "Chỉ Trưởng phòng Đấu thầu (PDT) hoặc Giám đốc mới có quyền đóng gói bàn giao hồ sơ đấu thầu sang Thi công. Nhân viên Đấu thầu chỉ được lập/cập nhật gói thầu.",
                    "FORBIDDEN_MANAGER_ONLY");
            }

            var res = _bus.DongGoiChuyenThiCong(maGoiThau, dto, User.GetUserId());
            if (!res.ThanhCong)
            {
                if (res.HttpStatus == 404) return ApiResult.NotFound(res.ThongBao, res.ErrorCode ?? "BID_NOT_FOUND");
                if (res.HttpStatus == 409) return ApiResult.Conflict(res.ThongBao, res.ErrorCode ?? "CONFLICT", res.HoSoDauThau);
                return ApiResult.BadRequest(res.ThongBao, res.ErrorCode ?? "VALIDATION_ERROR");
            }

            return ApiResult.Ok(
                new
                {
                    hoSoDauThau = res.HoSoDauThau,
                    congTrinhMoi = res.CongTrinhMoi
                },
                res.ThongBao);
        }
    }
}
