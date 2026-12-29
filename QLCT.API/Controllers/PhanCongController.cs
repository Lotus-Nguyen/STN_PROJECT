using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLCT.API.Helpers;
using QLCT.API.Services;
using QLCT.BUS;
using QLCT.DTO;

namespace QLCT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = AuthPolicies.BusinessBranch)]
    public class PhanCongController : ControllerBase
    {
        private readonly PhanCongBUS _bus;
        private readonly IEmailService _emailService;
        private readonly NhanSuBUS _nhanSuBus;
        private readonly NguoiDungBUS _nguoiDungBus;

        public PhanCongController(PhanCongBUS bus, IEmailService emailService, NhanSuBUS nhanSuBus, NguoiDungBUS nguoiDungBus)
        {
            _bus = bus;
            _emailService = emailService;
            _nhanSuBus = nhanSuBus;
            _nguoiDungBus = nguoiDungBus;
        }

        private IActionResult? ChanNeuChuaDuyetHoSo()
        {
            var (hopLe, trangThai) = DepartmentScopeHelper.KiemTraHoSoChinhThucChoNhanVien(User, _nhanSuBus);
            if (!hopLe)
                return ApiResult.Forbidden($"Hồ sơ của bạn đang ở trạng thái '{trangThai}' (chưa được duyệt 'Chính thức'), chưa thể truy cập dữ liệu phân công công trình.", "PROFILE_NOT_APPROVED");
            return null;
        }

        // GET: api/PhanCong/cong-trinh/CT01?chiDangThamGia=false
        [HttpGet("cong-trinh/{maCt}")]
        public IActionResult LayTheoCongTrinh(string maCt, [FromQuery] bool chiDangThamGia = false)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            var list = _bus.LayTheoCongTrinh(maCt, chiDangThamGia);
            return ApiResult.Ok(list, "Lấy danh sách phân công theo công trình thành công.", meta: new { total = list.Count });
        }

        // GET: api/PhanCong/nhan-su/cua-toi — Đọc trực tiếp UserId từ JWT Claims
        [HttpGet("nhan-su/cua-toi")]
        public IActionResult LayPhanCongCuaToi([FromQuery] bool chiDangThamGia = false)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            int userId = User.GetUserId();
            var list = _bus.LayTheoNhanSu(userId, chiDangThamGia);
            return ApiResult.Ok(list, "Lấy danh sách phân công cá nhân thành công.", meta: new { total = list.Count });
        }

        // GET: api/PhanCong/nhan-su/2?chiDangThamGia=false
        [HttpGet("nhan-su/{maNd:int}")]
        public IActionResult LayTheoNhanSu(int maNd, [FromQuery] bool chiDangThamGia = false)
        {
            var blocked = ChanNeuChuaDuyetHoSo();
            if (blocked != null) return blocked;

            if (!User.IsAdminOrManager() && maNd != User.GetUserId())
                return ApiResult.Forbidden("Bạn chỉ có thể xem lịch sử phân công của chính mình.");

            var list = _bus.LayTheoNhanSu(maNd, chiDangThamGia);
            return ApiResult.Ok(list, "Lấy danh sách phân công theo nhân sự thành công.", meta: new { total = list.Count });
        }

        // POST: api/PhanCong (Gán 1 nhân sự vào dự án + gửi email độc lập — CHỈ Giám đốc hoặc Trưởng phòng Thi công PTC)
        [HttpPost]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public async Task<IActionResult> PhanCongNhanSu([FromBody] PhanCongDuAnDTO dto)
        {
            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanManageAssignments(User, maCodePb))
                return ApiResult.Forbidden("Chỉ Giám đốc hoặc Trưởng phòng Thi công (PTC) mới có quyền phân công nhân sự vào công trình.", "DEPARTMENT_SCOPE_FORBIDDEN");

            dto.NguoiPhanCongId = User.GetUserId();

            var result = _bus.PhanCongNhanSu(dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            bool emailThanhCong = false;
            string thongBaoEmail = result.KhongThayDoiTrungLap
                ? "Không gửi lại email vì nhân sự đã có đúng phân công này (AC-04)."
                : "Không gửi email theo cấu hình yêu cầu.";

            if (!result.KhongThayDoiTrungLap && dto.GuiEmailThongBao && result.DuLieu != null && result.CongTrinh != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
            {
                var mailRes = await _emailService.GuiEmailPhanCongDuAnAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen ?? string.Empty,
                    emailNhan: result.DuLieu.Email,
                    maCt: result.CongTrinh.MaCt,
                    tenCongTrinh: result.CongTrinh.TenCongTrinh,
                    vaiTroTrongCt: result.DuLieu.VaiTroTrongCt,
                    thoiGianThucHien: result.CongTrinh.ThoiGianThucHien,
                    mucTieu: result.CongTrinh.MucTieu,
                    tomLuoc: result.CongTrinh.TomLuoc,
                    ngayKhoiCong: result.CongTrinh.NgayKhoiCong,
                    ngayHoanThanhDuKien: result.CongTrinh.NgayHoanThanhDuKien,
                    maPhanCong: result.DuLieu.MaPhanCong);

                emailThanhCong = mailRes.ThanhCong;
                thongBaoEmail = mailRes.ThongBao;
            }

            return ApiResult.Ok(
                result.DuLieu,
                result.ThongBao,
                meta: new
                {
                    khongThayDoiTrungLap = result.KhongThayDoiTrungLap,
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail
                });
        }

        // POST: api/PhanCong/nhieu-nhan-su — CHỈ Giám đốc hoặc Trưởng phòng Thi công (PTC)
        [HttpPost("nhieu-nhan-su")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public async Task<IActionResult> PhanCongNhieuNhanSu([FromBody] List<PhanCongDuAnDTO> danhSach)
        {
            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanManageAssignments(User, maCodePb))
                return ApiResult.Forbidden("Chỉ Giám đốc hoặc Trưởng phòng Thi công (PTC) mới có quyền phân công nhân sự vào công trình.", "DEPARTMENT_SCOPE_FORBIDDEN");

            if (danhSach == null || danhSach.Count == 0)
                return ApiResult.BadRequest("Danh sách phân công không được để trống.");

            int callerId = User.GetUserId();
            var ketQuaList = new List<object>();
            int soThanhCong = 0;

            foreach (var item in danhSach)
            {
                item.NguoiPhanCongId = callerId;
                var result = _bus.PhanCongNhanSu(item);
                bool emailThanhCong = false;
                string thongBaoEmail = "Không gửi email.";

                if (result.ThanhCong)
                {
                    soThanhCong++;
                    if (result.KhongThayDoiTrungLap)
                    {
                        thongBaoEmail = "Không gửi email trùng lặp (AC-04).";
                    }
                    else if (item.GuiEmailThongBao && result.DuLieu != null && result.CongTrinh != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
                    {
                        var mailRes = await _emailService.GuiEmailPhanCongDuAnAsync(
                            nguoiNhanId: result.DuLieu.MaNd,
                            hoTen: result.DuLieu.HoTen ?? string.Empty,
                            emailNhan: result.DuLieu.Email,
                            maCt: result.CongTrinh.MaCt,
                            tenCongTrinh: result.CongTrinh.TenCongTrinh,
                            vaiTroTrongCt: result.DuLieu.VaiTroTrongCt,
                            thoiGianThucHien: result.CongTrinh.ThoiGianThucHien,
                            mucTieu: result.CongTrinh.MucTieu,
                            tomLuoc: result.CongTrinh.TomLuoc,
                            ngayKhoiCong: result.CongTrinh.NgayKhoiCong,
                            ngayHoanThanhDuKien: result.CongTrinh.NgayHoanThanhDuKien,
                            maPhanCong: result.DuLieu.MaPhanCong);

                        emailThanhCong = mailRes.ThanhCong;
                        thongBaoEmail = mailRes.ThongBao;
                    }
                }

                ketQuaList.Add(new
                {
                    maCt = item.MaCt,
                    maNd = item.MaNd,
                    thanhCong = result.ThanhCong,
                    message = result.ThongBao,
                    data = result.DuLieu,
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail
                });
            }

            return ApiResult.Ok(
                ketQuaList,
                $"Đã xử lý {danhSach.Count} phân công ({soThanhCong} thành công, {danhSach.Count - soThanhCong} thất bại).",
                meta: new
                {
                    tongSo = danhSach.Count,
                    soThanhCong,
                    soThatBai = danhSach.Count - soThanhCong
                });
        }

        // PUT: api/PhanCong/thu-hoi — CHỈ Giám đốc hoặc Trưởng phòng Thi công (PTC)
        [HttpPut("thu-hoi")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult ThuHoiQuyen([FromBody] ThuHoiQuyenDTO dto)
        {
            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanManageAssignments(User, maCodePb))
                return ApiResult.Forbidden("Chỉ Giám đốc hoặc Trưởng phòng Thi công (PTC) mới có quyền thu hồi phân công nhân sự.", "DEPARTMENT_SCOPE_FORBIDDEN");

            dto.NguoiThucHienId = User.GetUserId();

            var result = _bus.ThuHoiQuyen(dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }
    }
}
