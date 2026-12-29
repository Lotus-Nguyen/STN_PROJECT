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
    public class NhanSuController : ControllerBase
    {
        private readonly NhanSuBUS _bus;
        private readonly NguoiDungBUS _nguoiDungBus;
        private readonly IEmailService _emailService;
        private readonly IWebHostEnvironment _env;

        private const long MaxCvBytes = 5 * 1024 * 1024; // 5 MB

        public NhanSuController(
            NhanSuBUS bus,
            NguoiDungBUS nguoiDungBus,
            IEmailService emailService,
            IWebHostEnvironment env)
        {
            _bus = bus;
            _nguoiDungBus = nguoiDungBus;
            _emailService = emailService;
            _env = env;
        }

        // GET: api/NhanSu — Áp Data Scope: Giám đốc & Manager(PNS) xem toàn công ty; Manager phòng khác chỉ xem đúng phòng mình
        [HttpGet]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult LayDanhSach(
            [FromQuery] int? maPhongBan = null,
            [FromQuery] string? trangThai = null,
            [FromQuery] string? tuKhoa = null)
        {
            var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            bool xemToanCongTy = DepartmentScopeHelper.CanViewAllCompanyHr(User, maCodePb);

            if (!xemToanCongTy)
            {
                if (!callerMaPb.HasValue)
                    return ApiResult.Forbidden("Tài khoản Manager của bạn chưa được gán phòng ban quản lý.", "MANAGER_MISSING_DEPARTMENT");

                if (maPhongBan.HasValue && maPhongBan.Value != callerMaPb.Value)
                    return ApiResult.Forbidden("Vi phạm phạm vi dữ liệu (Data Scope): Manager chỉ được xem hồ sơ nhân sự thuộc đúng phòng ban của mình.", "OUT_OF_DEPARTMENT_SCOPE");

                maPhongBan = callerMaPb.Value;
            }

            var list = _bus.LayDanhSach(maPhongBan, trangThai, tuKhoa);
            return ApiResult.Ok(
                list,
                "Lấy danh sách hồ sơ nhân sự thành công.",
                meta: new
                {
                    total = list.Count,
                    dataScope = DepartmentScopeHelper.DescribeScope(User, maCodePb),
                    maPhongBanFilter = maPhongBan
                });
        }

        // GET: api/NhanSu/chua-co-tai-khoan — Áp Data Scope theo phòng ban
        [HttpGet("chua-co-tai-khoan")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult LayDanhSachChuaCoTaiKhoan()
        {
            var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            bool xemToanCongTy = DepartmentScopeHelper.CanViewAllCompanyHr(User, maCodePb);

            var list = _bus.LayDanhSachChuaCoTaiKhoan();
            if (!xemToanCongTy && callerMaPb.HasValue)
                list = list.Where(hs => hs.MaPhongBan == callerMaPb.Value).ToList();

            return ApiResult.Ok(list, "Lấy danh sách hồ sơ chưa cấp tài khoản thành công.", meta: new { total = list.Count });
        }

        // GET: api/NhanSu/ho-so-cua-toi — Đọc trực tiếp từ JWT Claims
        [HttpGet("ho-so-cua-toi")]
        public IActionResult LayHoSoCuaToi()
        {
            int userId = User.GetUserId();
            var data = _bus.LayTheoMaNd(userId);
            if (data == null)
                return ApiResult.NotFound("Bạn chưa có hồ sơ nhân sự trong hệ thống.");

            return ApiResult.Ok(data, "Lấy hồ sơ nhân sự cá nhân thành công.");
        }

        // GET: api/NhanSu/1 (theo mã hồ sơ MaHs) — Kiểm tra Data Scope phòng ban
        [HttpGet("{id:int}")]
        public IActionResult LayChiTiet(int id)
        {
            var data = _bus.LayTheoMaHs(id);
            if (data == null)
                return ApiResult.NotFound($"Không tìm thấy hồ sơ nhân sự có mã ID = {id}.");

            if (data.MaNd == User.GetUserId())
                return ApiResult.Ok(data, "Lấy chi tiết hồ sơ nhân sự thành công.");

            if (!User.IsAdminOrManager())
                return ApiResult.Forbidden("Bạn không có quyền xem hồ sơ của nhân sự khác.");

            var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanViewAllCompanyHr(User, maCodePb) && data.MaPhongBan != callerMaPb)
                return ApiResult.Forbidden("Vi phạm phạm vi dữ liệu (Data Scope): Hồ sơ nhân sự này thuộc phòng ban khác.", "OUT_OF_DEPARTMENT_SCOPE");

            return ApiResult.Ok(data, "Lấy chi tiết hồ sơ nhân sự thành công.");
        }

        // GET: api/NhanSu/theo-tai-khoan/2 — Kiểm tra Data Scope phòng ban
        [HttpGet("theo-tai-khoan/{maNd:int}")]
        public IActionResult LayTheoTaiKhoan(int maNd)
        {
            if (maNd != User.GetUserId() && !User.IsAdminOrManager())
                return ApiResult.Forbidden("Bạn không có quyền xem hồ sơ của nhân sự khác.");

            var data = _bus.LayTheoMaNd(maNd);
            if (data == null)
                return ApiResult.NotFound($"Không tìm thấy hồ sơ nhân sự cho tài khoản MaNd = {maNd}.");

            if (maNd != User.GetUserId())
            {
                var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
                if (!DepartmentScopeHelper.CanViewAllCompanyHr(User, maCodePb) && data.MaPhongBan != callerMaPb)
                    return ApiResult.Forbidden("Vi phạm phạm vi dữ liệu (Data Scope): Hồ sơ nhân sự này thuộc phòng ban khác.", "OUT_OF_DEPARTMENT_SCOPE");
            }

            return ApiResult.Ok(data, "Lấy hồ sơ nhân sự theo tài khoản thành công.");
        }

        // POST: api/NhanSu/ho-so — Manager ngoài PNS chỉ được lập hồ sơ thuộc đúng phòng mình
        [HttpPost("ho-so")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult LapHoSoChiLyLich([FromBody] LapHoSoNhanSuDTO dto)
        {
            dto.NguoiTaoId = User.GetUserId();
            var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanViewAllCompanyHr(User, maCodePb))
            {
                if (!callerMaPb.HasValue)
                    return ApiResult.Forbidden("Tài khoản Manager của bạn chưa được gán phòng ban.", "MANAGER_MISSING_DEPARTMENT");
                if (dto.MaPhongBan.HasValue && dto.MaPhongBan.Value != callerMaPb.Value)
                    return ApiResult.Forbidden("Vi phạm phạm vi dữ liệu (Data Scope): Manager chỉ được lập hồ sơ cho nhân sự thuộc đúng phòng ban của mình.", "OUT_OF_DEPARTMENT_SCOPE");
                dto.MaPhongBan = callerMaPb.Value;
            }

            var result = _bus.LapHoSoChiLyLich(dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // POST: api/NhanSu (Chỉ Giám đốc tạo đồng thời hồ sơ chi tiết + tài khoản)
        [HttpPost]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public async Task<IActionResult> TaoHoSoVaTaiKhoan([FromBody] TaoHoSoNhanSuDTO dto)
        {
            dto.NguoiTaoId = User.GetUserId();

            var result = _bus.TaoHoSoVaTaiKhoan(dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            bool emailThanhCong = false;
            string thongBaoEmail = "Không gửi email theo cấu hình yêu cầu.";

            if (dto.GuiEmailThongBao && result.DuLieu != null && !string.IsNullOrWhiteSpace(result.DuLieu.Email))
            {
                var mailRes = await _emailService.GuiEmailCapTaiKhoanAsync(
                    nguoiNhanId: result.DuLieu.MaNd,
                    hoTen: result.DuLieu.HoTen,
                    emailNhan: result.DuLieu.Email,
                    tenDangNhap: result.DuLieu.TenDangNhap,
                    matKhau: result.MatKhauTam ?? string.Empty,
                    tenVaiTro: result.DuLieu.TenVaiTro,
                    tenPhongBan: result.DuLieu.TenPhongBan,
                    chucDanh: result.DuLieu.ChucDanh);

                emailThanhCong = mailRes.ThanhCong;
                thongBaoEmail = mailRes.ThongBao;
            }

            return ApiResult.Ok(
                result.DuLieu,
                result.ThongBao,
                meta: new
                {
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail
                });
        }

        // PUT: api/NhanSu/1 — Manager ngoài PNS chỉ được sửa hồ sơ thuộc đúng phòng mình
        [HttpPut("{id:int}")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult CapNhatHoSo(int id, [FromBody] CapNhatHoSoNhanSuDTO dto)
        {
            dto.NguoiThucHienId = User.GetUserId();

            var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanViewAllCompanyHr(User, maCodePb))
            {
                var hienTai = _bus.LayTheoMaHs(id);
                if (hienTai == null)
                    return ApiResult.NotFound($"Không tìm thấy hồ sơ nhân sự có mã ID = {id}.");

                if (hienTai.MaPhongBan != callerMaPb || (dto.MaPhongBan.HasValue && dto.MaPhongBan.Value != callerMaPb))
                    return ApiResult.Forbidden("Vi phạm phạm vi dữ liệu (Data Scope): Manager chỉ được cập nhật hồ sơ nhân sự trong đúng phòng ban của mình.", "OUT_OF_DEPARTMENT_SCOPE");
            }

            var result = _bus.CapNhatHoSo(id, dto);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // PUT: api/NhanSu/1/thu-hoi-tai-khoan (Chỉ Giám đốc)
        [HttpPut("{id:int}/thu-hoi-tai-khoan")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public IActionResult ThuHoiTaiKhoan(int id, [FromBody] CapNhatTrangThaiTaiKhoanDTO? dto = null)
        {
            int callerId = User.GetUserId();
            var result = _bus.ThuHoiTaiKhoanNhanSu(id, callerId, dto?.LyDo);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // PUT: api/NhanSu/1/kich-hoat-tai-khoan (Chỉ Giám đốc)
        [HttpPut("{id:int}/kich-hoat-tai-khoan")]
        [Authorize(Policy = AuthPolicies.GiamDocOnly)]
        public IActionResult KichHoatTaiKhoan(int id, [FromBody] CapNhatTrangThaiTaiKhoanDTO? dto = null)
        {
            int callerId = User.GetUserId();
            var result = _bus.KichHoatTaiKhoanNhanSu(id, callerId, dto?.LyDo);
            if (!result.ThanhCong)
                return ApiResult.BadRequest(result.ThongBao);

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // ============================================================
        // PHẦN 3: HỒ SƠ TỰ KHAI (NHÁP -> CHỜ DUYỆT -> CHÍNH THỨC / TỪ CHỐI) & CV
        // ============================================================

        // PUT: api/NhanSu/tu-khai — User tự khai / cập nhật hồ sơ cá nhân ở trạng thái 'Nháp' hoặc 'Từ chối'
        [HttpPut("tu-khai")]
        public IActionResult TuKhaiHoSo([FromBody] TuKhaiHoSoDTO dto)
        {
            int userId = User.GetUserId();
            var result = _bus.TuKhaiHoSo(userId, dto);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 404)
                    return ApiResult.NotFound(result.ThongBao, result.ErrorCode ?? "PROFILE_NOT_FOUND");
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR", result.FieldErrors);
            }

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // POST: api/NhanSu/tu-khai/upload-cv — User tải lên CV (chỉ nhận PDF hoặc DOCX <= 5MB, kiểm tra Magic Bytes)
        [HttpPost("tu-khai/upload-cv")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxCvBytes + 1024 * 1024)]
        public async Task<IActionResult> UploadCv(IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return ApiResult.BadRequest(
                    "Vui lòng chọn tệp CV (PDF hoặc DOCX) để tải lên.",
                    "VALIDATION_ERROR",
                    new Dictionary<string, string[]> { ["file"] = new[] { "Tệp CV không được để trống." } });
            }

            if (file.Length > MaxCvBytes)
            {
                return ApiResult.BadRequest(
                    "Dung lượng tệp CV vượt quá giới hạn 5 MB.",
                    "FILE_TOO_LARGE",
                    new Dictionary<string, string[]> { ["file"] = new[] { "Kích thước tệp tối đa là 5 MB." } });
            }

            string ext = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
            if (ext != ".pdf" && ext != ".docx")
            {
                return ApiResult.BadRequest(
                    "Định dạng tệp không được hỗ trợ. Chỉ chấp nhận tệp CV định dạng PDF (.pdf) hoặc Word (.docx).",
                    "INVALID_FILE_TYPE",
                    new Dictionary<string, string[]> { ["file"] = new[] { "Chỉ chấp nhận tệp .pdf hoặc .docx." } });
            }

            // Kiểm tra Magic Bytes thực tế của tệp chống giả mạo đổi đuôi file
            byte[] header = new byte[4];
            using (var checkStream = file.OpenReadStream())
            {
                int read = await checkStream.ReadAsync(header, 0, 4);
                if (read < 4)
                    return ApiResult.BadRequest("Tệp tải lên bị hỏng hoặc không đủ dữ liệu.", "INVALID_FILE_CONTENT");
            }

            bool validPdf = ext == ".pdf" && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46; // %PDF
            bool validDocx = ext == ".docx" && header[0] == 0x50 && header[1] == 0x4B && (header[2] == 0x03 || header[2] == 0x05 || header[2] == 0x07); // PK..

            if (!validPdf && !validDocx)
            {
                return ApiResult.BadRequest(
                    $"Nội dung tệp không khớp định dạng {ext.ToUpperInvariant()} hợp lệ (kiểm tra chữ ký file thất bại).",
                    "INVALID_FILE_SIGNATURE",
                    new Dictionary<string, string[]> { ["file"] = new[] { "Tệp không đúng chuẩn PDF/DOCX thực tế." } });
            }

            int userId = User.GetUserId();
            var hsHienTai = _bus.LayTheoMaNd(userId);
            if (hsHienTai == null)
                return ApiResult.NotFound("Tài khoản của bạn chưa có hồ sơ nhân sự.", "PROFILE_NOT_FOUND");

            if (hsHienTai.TrangThaiDuyet != "Nháp" && hsHienTai.TrangThaiDuyet != "Từ chối")
                return ApiResult.BadRequest($"Không thể tải lên CV khi hồ sơ đang ở trạng thái '{hsHienTai.TrangThaiDuyet}'.", "INVALID_PROFILE_STATE");

            string uploadRoot = Path.Combine(_env.ContentRootPath, "Uploads", "CV");
            Directory.CreateDirectory(uploadRoot);

            string safeFileName = $"cv_hs{hsHienTai.MaHs}_nd{userId}_{DateTime.Now:yyyyMMddHHmmss}{ext}";
            string fullPath = Path.Combine(uploadRoot, safeFileName);
            string relativePath = $"Uploads/CV/{safeFileName}";

            await using (var fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
            {
                await file.CopyToAsync(fs);
            }

            var result = _bus.LuuDuongDanCvTuKhai(userId, relativePath);
            if (!result.ThanhCong)
            {
                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "UPLOAD_FAILED");
            }

            // Dọn file CV cũ nếu có
            if (!string.IsNullOrWhiteSpace(result.DuongDanCvCu) && !string.Equals(result.DuongDanCvCu, relativePath, StringComparison.OrdinalIgnoreCase))
            {
                string oldPath = Path.Combine(_env.ContentRootPath, result.DuongDanCvCu.Replace('/', Path.DirectorySeparatorChar));
                if (System.IO.File.Exists(oldPath))
                {
                    try { System.IO.File.Delete(oldPath); } catch { }
                }
            }

            return ApiResult.Ok(
                result.DuLieu,
                result.ThongBao,
                meta: new
                {
                    fileName = safeFileName,
                    sizeBytes = file.Length,
                    contentType = ext == ".pdf" ? "application/pdf" : "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                });
        }

        // POST: api/NhanSu/tu-khai/gui-duyet — Gửi yêu cầu phê duyệt ('Nháp' / 'Từ chối' -> 'Chờ duyệt')
        [HttpPost("tu-khai/gui-duyet")]
        public IActionResult GuiYeuCauPheDuyet()
        {
            int userId = User.GetUserId();
            var result = _bus.GuiYeuCauPheDuyet(userId);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 404)
                    return ApiResult.NotFound(result.ThongBao, result.ErrorCode ?? "PROFILE_NOT_FOUND");
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR", result.FieldErrors);
            }

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // GET: api/NhanSu/1/cv — Xem / tải tệp CV (chính chủ, Giám đốc, Manager PNS, hoặc Manager đúng phòng ban)
        [HttpGet("{id:int}/cv")]
        public IActionResult TaiCv(int id)
        {
            var hs = _bus.LayTheoMaHs(id);
            if (hs == null)
                return ApiResult.NotFound($"Không tìm thấy hồ sơ nhân sự có mã ID = {id}.");

            bool laChinhChu = hs.MaNd.HasValue && hs.MaNd.Value == User.GetUserId();
            if (!laChinhChu)
            {
                if (!User.IsAdminOrManager())
                    return ApiResult.Forbidden("Bạn không có quyền xem/tải CV của nhân sự khác.");

                var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
                if (!DepartmentScopeHelper.CanViewAllCompanyHr(User, maCodePb) && hs.MaPhongBan != callerMaPb)
                    return ApiResult.Forbidden("Vi phạm phạm vi dữ liệu (Data Scope): Không thể tải CV của nhân sự phòng ban khác.", "OUT_OF_DEPARTMENT_SCOPE");
            }

            if (string.IsNullOrWhiteSpace(hs.DuongDanCv))
                return ApiResult.NotFound("Hồ sơ này chưa tải lên tệp CV.", "CV_NOT_FOUND");

            string fullPath = Path.GetFullPath(Path.Combine(_env.ContentRootPath, hs.DuongDanCv.Replace('/', Path.DirectorySeparatorChar)));
            string allowedRoot = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "Uploads", "CV"));
            if (!fullPath.StartsWith(allowedRoot, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(fullPath))
                return ApiResult.NotFound("Không tìm thấy tệp CV trên máy chủ.", "CV_FILE_MISSING");

            string ext = Path.GetExtension(fullPath).ToLowerInvariant();
            string contentType = ext == ".pdf"
                ? "application/pdf"
                : "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
            string downloadName = $"CV_{hs.MaNhanVien}{ext}";

            return PhysicalFile(fullPath, contentType, downloadName);
        }

        // GET: api/NhanSu/cho-duyet?trangThaiDuyet=Chờ duyệt — Giám đốc / Manager xem danh sách hồ sơ theo trạng thái duyệt
        [HttpGet("cho-duyet")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult LayDanhSachChoDuyet([FromQuery] string? trangThaiDuyet = null)
        {
            var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            bool xemToanCongTy = DepartmentScopeHelper.CanViewAllCompanyHr(User, maCodePb);
            int? filterPb = xemToanCongTy ? null : callerMaPb;

            if (!xemToanCongTy && !filterPb.HasValue)
                return ApiResult.Forbidden("Tài khoản Manager của bạn chưa được gán phòng ban quản lý.", "MANAGER_MISSING_DEPARTMENT");

            var list = _bus.LayDanhSachTheoTrangThaiDuyet(filterPb, trangThaiDuyet);
            return ApiResult.Ok(
                list,
                "Lấy danh sách hồ sơ phê duyệt thành công.",
                meta: new
                {
                    total = list.Count,
                    soChoGiamDocDuyet = list.Count(x => x.TrangThaiDuyet == "Chờ Giám đốc duyệt"),
                    soDaDuyetChoCapTk = list.Count(x => x.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK"),
                    soDaCapTaiKhoan = list.Count(x => x.TrangThaiDuyet == "Đã cấp tài khoản"),
                    soChoDuyet = list.Count(x => x.TrangThaiDuyet == "Chờ duyệt"),
                    soNhap = list.Count(x => x.TrangThaiDuyet == "Nháp"),
                    soTuChoi = list.Count(x => x.TrangThaiDuyet == "Từ chối"),
                    soChinhThuc = list.Count(x => x.TrangThaiDuyet == "Chính thức"),
                    dataScope = DepartmentScopeHelper.DescribeScope(User, maCodePb)
                });
        }

        // ============================================================
        // PHẦN 3 (V3): LUỒNG PHÒNG TỔ CHỨC – HÀNH CHÍNH (PTCHC)
        //   Bước 2: Trưởng phòng TC–HC lập hồ sơ (lý lịch) gửi Giám đốc duyệt
        //   Bước 3: Giám đốc phê duyệt ('Đã duyệt - Chờ cấp TK') hoặc Từ chối
        //   Bước 4 & 5: Phòng TC–HC thấy kết quả duyệt -> cấp TK + gán vai trò + gửi Email
        // ============================================================

        // GET: api/NhanSu/tchc/ho-so-trinh-duyet — Giám đốc & Phòng Tổ chức – Hành chính xem toàn bộ hồ sơ trình duyệt & trạng thái cấp TK
        [HttpGet("tchc/ho-so-trinh-duyet")]
        public IActionResult LayDanhSachTrinhDuyetTchc([FromQuery] string? trangThaiDuyet = null)
        {
            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanAccessToChucHanhChinh(User, maCodePb))
                return ApiResult.Forbidden("Chỉ Giám đốc hoặc Phòng Tổ chức – Hành chính (PTCHC) mới có quyền truy cập danh sách hồ sơ trình duyệt.", "FORBIDDEN_TCHC_ONLY");

            var list = _bus.LayDanhSachTrinhDuyetTchc(trangThaiDuyet);
            return ApiResult.Ok(
                list,
                "Lấy danh sách hồ sơ trình duyệt Phòng Tổ chức – Hành chính thành công.",
                meta: new
                {
                    total = list.Count,
                    soNhap = list.Count(x => x.TrangThaiDuyet == "Nháp"),
                    soChoGiamDocDuyet = list.Count(x => x.TrangThaiDuyet == "Chờ Giám đốc duyệt"),
                    soDaDuyetChoCapTk = list.Count(x => x.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK"),
                    soTuChoi = list.Count(x => x.TrangThaiDuyet == "Từ chối"),
                    soDaCapTaiKhoan = list.Count(x => x.TrangThaiDuyet == "Đã cấp tài khoản")
                });
        }

        // POST: api/NhanSu/tchc/lap-ho-so — Bước 2: Trưởng phòng TC–HC tạo hồ sơ nhân sự (lý lịch) và gửi Giám đốc duyệt
        [HttpPost("tchc/lap-ho-so")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult TchcLapHoSoTrinhDuyet([FromBody] LapHoSoTrinhDuyetDTO dto)
        {
            int callerId = User.GetUserId();
            string callerRole = User.GetRole();
            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);

            var result = _bus.LapHoSoTrinhGiamDoc(dto, callerId, callerRole, maCodePb);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 403)
                    return ApiResult.Forbidden(result.ThongBao, result.ErrorCode ?? "FORBIDDEN");
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR", result.FieldErrors);
            }

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // POST: api/NhanSu/tchc/12/gui-giam-doc-duyet — Bước 2b: Gửi (hoặc gửi lại sau khi sửa) hồ sơ lên Giám đốc duyệt
        [HttpPost("tchc/{id:int}/gui-giam-doc-duyet")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public IActionResult TchcGuiGiamDocDuyet(int id)
        {
            int callerId = User.GetUserId();
            string callerRole = User.GetRole();
            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);

            var result = _bus.GuiHoSoTrinhGiamDoc(id, callerId, callerRole, maCodePb);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 403) return ApiResult.Forbidden(result.ThongBao, result.ErrorCode ?? "FORBIDDEN");
                if (result.HttpStatus == 404) return ApiResult.NotFound(result.ThongBao, result.ErrorCode ?? "NOT_FOUND");
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR");
            }

            return ApiResult.Ok(result.DuLieu, result.ThongBao);
        }

        // POST: api/NhanSu/tchc/cap-tai-khoan — Bước 4 & 5: Phòng TC–HC cấp tài khoản, gán vai trò theo vị trí & gửi Email
        [HttpPost("tchc/cap-tai-khoan")]
        public async Task<IActionResult> TchcCapTaiKhoan([FromBody] TchcCapTaiKhoanDTO dto)
        {
            int callerId = User.GetUserId();
            string callerRole = User.GetRole();
            var (_, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);

            var result = _bus.TchcCapTaiKhoanTuHoSoDaDuyet(dto, callerId, callerRole, maCodePb);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 403) return ApiResult.Forbidden(result.ThongBao, result.ErrorCode ?? "FORBIDDEN");
                if (result.HttpStatus == 404) return ApiResult.NotFound(result.ThongBao, result.ErrorCode ?? "NOT_FOUND");
                if (result.HttpStatus == 409) return ApiResult.Conflict(result.ThongBao, result.ErrorCode ?? "CONFLICT");
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR", result.FieldErrors);
            }

            bool emailThanhCong = false;
            string thongBaoEmail = "Không gửi email theo cấu hình yêu cầu.";
            var hs = result.DuLieu;

            if (dto.GuiEmailThongBao && hs != null && !string.IsNullOrWhiteSpace(result.MatKhauTam))
            {
                string emailNhan = hs.Email ?? hs.EmailCaNhan ?? string.Empty;
                if (!string.IsNullOrWhiteSpace(emailNhan))
                {
                    string tenVaiTroEmail = hs.MaVaiTro == 4 ? "Trưởng phòng" : "Nhân viên";
                    var mailRes = await _emailService.GuiEmailCapTaiKhoanAsync(
                        nguoiNhanId: hs.MaNd,
                        hoTen: hs.HoTen,
                        emailNhan: emailNhan,
                        tenDangNhap: hs.TenDangNhap,
                        matKhau: result.MatKhauTam,
                        tenVaiTro: tenVaiTroEmail,
                        tenPhongBan: hs.TenPhongBan,
                        chucDanh: hs.ViTriViecLam ?? hs.ChucDanh,
                        dungHopThuGiaLap: dto.DungHopThuGiaLap);

                    emailThanhCong = mailRes.ThanhCong;
                    thongBaoEmail = mailRes.ThongBao;
                }
            }

            return ApiResult.Ok(
                hs,
                result.ThongBao,
                meta: new
                {
                    vaiTroHienThi = hs?.MaVaiTro == 4 ? "Trưởng phòng" : "Nhân viên",
                    phongBan = hs?.MaCodePhongBan,
                    viTriViecLam = hs?.ViTriViecLam,
                    trangThaiDuyet = hs?.TrangThaiDuyet,
                    emailGuiThanhCong = emailThanhCong,
                    thongBaoEmail
                });
        }

        // PUT: api/NhanSu/1/phe-duyet — Giám đốc / Manager phê duyệt ('Chờ duyệt' -> 'Chính thức')
        [HttpPut("{id:int}/phe-duyet")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public async Task<IActionResult> PheDuyetHoSo(int id, [FromBody] PheDuyetHoSoDTO? dto = null)
        {
            int callerId = User.GetUserId();
            string callerRole = User.GetRole();
            var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);

            var result = _bus.PheDuyetHoSo(id, callerId, callerRole, callerMaPb, maCodePb, dto?.GhiChu);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 404) return ApiResult.NotFound(result.ThongBao, result.ErrorCode ?? "NOT_FOUND");
                if (result.HttpStatus == 403) return ApiResult.Forbidden(result.ThongBao, result.ErrorCode ?? "FORBIDDEN");
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR");
            }

            bool emailOk = false;
            string emailMsg = "Không gửi email theo cấu hình yêu cầu.";
            string? emailNhan = result.DuLieu?.Email ?? result.DuLieu?.EmailCaNhan;
            if ((dto?.GuiEmailThongBao ?? true) && result.DuLieu != null && !string.IsNullOrWhiteSpace(emailNhan))
            {
                var mailRes = await _emailService.GuiEmailKetQuaDuyetHoSoAsync(
                    result.DuLieu.MaNd,
                    result.DuLieu.HoTen,
                    emailNhan,
                    daPheDuyet: true,
                    lyDoTuChoi: null,
                    dungHopThuGiaLap: dto?.DungHopThuGiaLap ?? false);
                emailOk = mailRes.ThanhCong;
                emailMsg = mailRes.ThongBao;
            }

            return ApiResult.Ok(result.DuLieu, result.ThongBao, meta: new { emailGuiThanhCong = emailOk, thongBaoEmail = emailMsg });
        }

        // PUT: api/NhanSu/1/tu-choi — Giám đốc / Manager từ chối kèm lý do ('Chờ duyệt' -> 'Từ chối')
        [HttpPut("{id:int}/tu-choi")]
        [Authorize(Policy = AuthPolicies.BusinessManager)]
        public async Task<IActionResult> TuChoiHoSo(int id, [FromBody] TuChoiHoSoDTO dto)
        {
            int callerId = User.GetUserId();
            string callerRole = User.GetRole();
            var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);

            var result = _bus.TuChoiHoSo(id, callerId, callerRole, callerMaPb, maCodePb, dto?.LyDoTuChoi);
            if (!result.ThanhCong)
            {
                if (result.HttpStatus == 404) return ApiResult.NotFound(result.ThongBao, result.ErrorCode ?? "NOT_FOUND");
                if (result.HttpStatus == 403) return ApiResult.Forbidden(result.ThongBao, result.ErrorCode ?? "FORBIDDEN");
                return ApiResult.BadRequest(result.ThongBao, result.ErrorCode ?? "VALIDATION_ERROR", result.FieldErrors);
            }

            bool emailOk = false;
            string emailMsg = "Không gửi email theo cấu hình yêu cầu.";
            string? emailNhan = result.DuLieu?.Email ?? result.DuLieu?.EmailCaNhan;
            if ((dto?.GuiEmailThongBao ?? true) && result.DuLieu != null && !string.IsNullOrWhiteSpace(emailNhan))
            {
                var mailRes = await _emailService.GuiEmailKetQuaDuyetHoSoAsync(
                    result.DuLieu.MaNd,
                    result.DuLieu.HoTen,
                    emailNhan,
                    daPheDuyet: false,
                    lyDoTuChoi: dto?.LyDoTuChoi,
                    dungHopThuGiaLap: dto?.DungHopThuGiaLap ?? false);
                emailOk = mailRes.ThanhCong;
                emailMsg = mailRes.ThongBao;
            }

            return ApiResult.Ok(result.DuLieu, result.ThongBao, meta: new { emailGuiThanhCong = emailOk, thongBaoEmail = emailMsg });
        }

        // ============================================================
        // PHẦN 5 (PHÒNG NHÂN SỰ — PNS): THEO DÕI DANH SÁCH & HOẠT ĐỘNG NHÂN SỰ CÔNG TRÌNH
        // ============================================================

        // GET: api/NhanSu/theo-doi-cong-trinh?maCt=CT01&tuKhoa=...&chiDangThamGia=false
        [HttpGet("theo-doi-cong-trinh")]
        public IActionResult TheoDoiNhanSuCongTrinh(
            [FromQuery] string? maCt = null,
            [FromQuery] string? tuKhoa = null,
            [FromQuery] bool chiDangThamGia = false)
        {
            var (hopLe, trangThai) = DepartmentScopeHelper.KiemTraHoSoChinhThucChoNhanVien(User, _bus);
            if (!hopLe)
                return ApiResult.Forbidden($"Hồ sơ của bạn đang ở trạng thái '{trangThai}' (chưa 'Chính thức'), chưa thể xem báo cáo nhân sự công trình.", "PROFILE_NOT_APPROVED");

            var (callerMaPb, maCodePb) = DepartmentScopeHelper.ResolveDepartment(User, _nguoiDungBus);
            if (!DepartmentScopeHelper.CanMonitorProjectStaff(User, maCodePb))
            {
                return ApiResult.Forbidden(
                    "Chỉ Giám đốc, Phòng Nhân sự (PNS), Phòng Kế toán (đối soát) hoặc Manager mới có quyền theo dõi danh sách & hoạt động nhân sự công trình.",
                    "DEPARTMENT_SCOPE_FORBIDDEN");
            }

            bool xemToanCongTy = User.IsGiamDoc()
                || string.Equals(maCodePb, DepartmentScopeHelper.PNS, StringComparison.OrdinalIgnoreCase)
                || string.Equals(maCodePb, DepartmentScopeHelper.PKT, StringComparison.OrdinalIgnoreCase);

            int? filterPb = xemToanCongTy ? null : callerMaPb;
            var list = _bus.LayDanhSachTheoDoiCongTrinh(filterPb, maCt, tuKhoa, chiDangThamGia);

            return ApiResult.Ok(
                list,
                "Lấy danh sách theo dõi nhân sự & hoạt động công trình thành công.",
                meta: new
                {
                    total = list.Count,
                    soDangThamGiaCongTrinh = list.Count(x => x.SoCongTrinhDangThamGia > 0),
                    tongLuotGhiNhatKy = list.Sum(x => x.SoLuotGhiNhatKy),
                    tongPhieuVatTu = list.Sum(x => x.SoPhieuVatTuDaLap),
                    dataScope = DepartmentScopeHelper.DescribeScope(User, maCodePb),
                    ghiChuPhamVi = "Phần tính lương nhân sự tạm để chờ chốt phạm vi sau buổi khảo sát thực tế tại STN."
                });
        }
    }
}
