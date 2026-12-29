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
    public class VatTuController : ControllerBase
    {
        private readonly VatTuBUS _bus;
        private readonly NguoiDungBUS _nguoiDungBus;
        private readonly NhanSuBUS _nhanSuBus;

        public VatTuController(VatTuBUS bus, NguoiDungBUS nguoiDungBus, NhanSuBUS nhanSuBus)
        {
            _bus = bus;
            _nguoiDungBus = nguoiDungBus;
            _nhanSuBus = nhanSuBus;
        }

        private IActionResult? ChanNeuChuaDuyetHoSo()
        {
            var (hopLe, trangThai) = DepartmentScopeHelper.KiemTraHoSoChinhThucChoNhanVien(User, _nhanSuBus);
            if (!hopLe)
                return ApiResult.Forbidden($"Hồ sơ của bạn đang ở trạng thái '{trangThai}' (chưa được duyệt 'Chính thức'), chưa thể truy cập dữ liệu vật tư.", "PROFILE_NOT_APPROVED");
            return null;
        }

        // GET: api/VatTu?maCt=CT01&trangThai=Chờ duyệt (Giám đốc, PTC, PVT, PKT đối soát — chặn PTCHC, PDT)
        [HttpGet]
        public IActionResult LayDanhSachPhieu([FromQuery] string? maCt = null, [FromQuery] string? trangThai = null)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanViewMaterialRequests(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    $"Vi phạm phạm vi phòng ban (Data Scope): Phòng '{(string.IsNullOrEmpty(maCodePb) ? "Chưa gán" : maCodePb)}' không có quyền xem Phiếu yêu cầu vật tư (chỉ Giám đốc, PTC, PVT, PKT).",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            var list = _bus.LayDanhSachPhieu(maCt, trangThai);
            return ApiResult.Ok(list, "Lấy danh sách phiếu yêu cầu vật tư thành công.", meta: new { total = list.Count });
        }

        // GET: api/VatTu/1
        [HttpGet("{id:int}")]
        public IActionResult LayChiTietPhieu(int id)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanViewMaterialRequests(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    "Bạn không có quyền xem chi tiết Phiếu yêu cầu vật tư.",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            var data = _bus.LayChiTietPhieu(id);
            if (data == null)
                return ApiResult.NotFound($"Không tìm thấy phiếu vật tư có mã '{id}'.");

            return ApiResult.Ok(data, "Lấy chi tiết phiếu vật tư thành công.");
        }

        // POST: api/VatTu — Data Scope 5 phòng ban: chỉ Giám đốc hoặc Phòng Thi công (PTC) được lập phiếu đề xuất vật tư
        [HttpPost]
        public IActionResult TaoPhieuVatTu([FromBody] TaoPhieuVatTuDTO dto)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanCreateMaterialRequest(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    $"Vi phạm phạm vi phòng ban (Data Scope): Chỉ Giám đốc hoặc Phòng Thi công (PTC) mới được lập Phiếu đề xuất vật tư (phòng hiện tại: {(string.IsNullOrEmpty(maCodePb) ? "Chưa gán" : maCodePb)}).",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            dto.NguoiYeuCauId = User.GetUserId();

            var result = _bus.TaoPhieuVatTu(dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(new { maPhieu = result.MaPhieu }, result.ThongBao);
        }

        // PUT: api/VatTu/2/duyet — Phần 5: Duyệt 2 bước nối tiếp (Bước 1: PVT duyệt -> 'Chờ Kế toán duyệt'; Bước 2: PKT duyệt tài chính -> 'Đã duyệt')
        [HttpPut("{id:int}/duyet")]
        public IActionResult DuyetPhieuVatTu(int id, [FromBody] DuyetPhieuVatTuDTO dto)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanApproveMaterialRequest(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    "Chỉ Trưởng phòng Vật tư (duyệt chuyên môn Bước 1), Trưởng phòng Kế toán (duyệt tài chính Bước 2) hoặc Giám đốc mới có quyền phê duyệt Phiếu vật tư. Nhân viên chỉ được tiếp nhận/kiểm tra/đối soát.",
                    "FORBIDDEN_MANAGER_ONLY");
            }

            var result = _bus.DuyetPhieuTheoCap(id, User.GetUserId(), User.GetRole(), maCodePb, dto);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 404) return ApiResult.NotFound(result.ThongBao, result.ErrorCode ?? "NOT_FOUND");
                if (result.HttpStatus == 403) return ApiResult.Forbidden(result.ThongBao, result.ErrorCode ?? "FORBIDDEN");
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR");
            }

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // PUT: api/VatTu/2/duyet-vat-tu — Bước 1 (Phòng Vật tư - PVT): duyệt chuyên môn & chuyển tiếp sang Phòng Kế toán
        [HttpPut("{id:int}/duyet-vat-tu")]
        public IActionResult DuyetBuocVatTu(int id, [FromBody] DuyetPhieuVatTuDTO dto)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanApproveMaterialStep1(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    "Chỉ Trưởng phòng Vật tư (PVT) hoặc Giám đốc mới có quyền duyệt chuyên môn (Bước 1). Nhân viên Vật tư chỉ được tiếp nhận & kiểm tra.",
                    "FORBIDDEN_MANAGER_ONLY");
            }

            var result = _bus.DuyetPhieuTheoCap(id, User.GetUserId(), User.GetRole(), maCodePb, dto);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 404) return ApiResult.NotFound(result.ThongBao, result.ErrorCode ?? "NOT_FOUND");
                if (result.HttpStatus == 403) return ApiResult.Forbidden(result.ThongBao, result.ErrorCode ?? "FORBIDDEN");
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR");
            }

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // PUT: api/VatTu/2/duyet-tai-chinh — Bước 2 (Phòng Kế toán - PKT): phê duyệt tài chính trước khi Thi công mua hàng
        [HttpPut("{id:int}/duyet-tai-chinh")]
        public IActionResult DuyetBuocTaiChinh(int id, [FromBody] DuyetPhieuVatTuDTO dto)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanApproveMaterialStep2(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    "Chỉ Trưởng phòng Kế toán (PKT) hoặc Giám đốc mới có quyền phê duyệt tài chính (Bước 2). Nhân viên Kế toán chỉ có quyền đối soát chỉ đọc.",
                    "FORBIDDEN_MANAGER_ONLY");
            }

            var result = _bus.DuyetPhieuTheoCap(id, User.GetUserId(), User.GetRole(), maCodePb, dto);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 404) return ApiResult.NotFound(result.ThongBao, result.ErrorCode ?? "NOT_FOUND");
                if (result.HttpStatus == 403) return ApiResult.Forbidden(result.ThongBao, result.ErrorCode ?? "FORBIDDEN");
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR");
            }

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // DELETE: api/VatTu/2 — Chỉ Giám đốc hoặc Phòng Thi công (PTC) xóa phiếu Chờ duyệt
        [HttpDelete("{id:int}")]
        public IActionResult XoaPhieuVatTu(int id)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanCreateMaterialRequest(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    "Vi phạm phạm vi phòng ban (Data Scope): Chỉ Giám đốc hoặc Phòng Thi công (PTC) mới được xóa phiếu đề xuất vật tư đang chờ duyệt.",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            var result = _bus.XoaPhieuVatTu(id);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.OkMessage(result.ThongBao);
        }
    }
}
