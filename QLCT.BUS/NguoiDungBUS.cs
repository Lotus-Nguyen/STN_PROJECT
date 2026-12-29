using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Security.Cryptography;
using QLCT.DAO;
using QLCT.DTO;

namespace QLCT.BUS
{
    public class NguoiDungBUS
    {
        private readonly NguoiDungDAO _dao;
        private readonly NhatKyHeThongDAO _nhatKyDao;
        private readonly PhongBanDAO _phongBanDao;
        private readonly NhanSuDAO _nhanSuDao;

        private static readonly HashSet<string> CapBacHopLe = new()
        {
            "Ban Giám đốc", "Trưởng phòng", "Phó phòng", "Nhân viên"
        };

        public NguoiDungBUS(
            NguoiDungDAO dao,
            NhatKyHeThongDAO nhatKyDao,
            PhongBanDAO phongBanDao,
            NhanSuDAO nhanSuDao)
        {
            _dao = dao;
            _nhatKyDao = nhatKyDao;
            _phongBanDao = phongBanDao;
            _nhanSuDao = nhanSuDao;
        }

        public (bool ThanhCong, string ThongBao, NguoiDungResponseDTO? DuLieu) DangNhap(LoginRequestDTO req, string? ipAddress = null)
        {
            if (string.IsNullOrWhiteSpace(req.TenDangNhap) || string.IsNullOrWhiteSpace(req.MatKhau))
                return (false, "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.", null);

            string username = req.TenDangNhap.Trim();
            var (user, lyDoTuChoi) = _dao.KiemTraDangNhap(username, req.MatKhau);
            if (user == null)
            {
                string lyDo = lyDoTuChoi ?? "Sai tên đăng nhập hoặc mật khẩu.";
                // Phần 4: Ghi nhận đăng nhập thất bại vào DB & file .log (tuyệt đối không lưu mật khẩu)
                _nhatKyDao.GhiNhatKy(
                    null,
                    "DANG_NHAP_THAT_BAI",
                    "nguoi_dung",
                    username,
                    $"Đăng nhập thất bại cho tài khoản '{username}' (IP: {ipAddress ?? "unknown"}). Lý do: {lyDo}");

                return (false, lyDo, null);
            }

            _nhatKyDao.GhiNhatKy(
                user.MaNd,
                "DANG_NHAP",
                "nguoi_dung",
                user.MaNd.ToString(),
                $"Tài khoản '{user.TenDangNhap}' ({user.TenVaiTro}) đăng nhập hệ thống (IP: {ipAddress ?? "unknown"}).");

            return (true, "Đăng nhập thành công.", user);
        }

        /// <summary>
        /// Phần 4: Ghi nhận thời điểm đăng xuất vào User Activity Log (DB + file .log)
        /// đồng thời tăng PhienBanPhien để vô hiệu hóa ngay JWT hiện tại.
        /// </summary>
        public (bool ThanhCong, string ThongBao) DangXuat(int maNd, string? tenDangNhap, string? vaiTro, string? ipAddress = null)
        {
            if (maNd <= 0)
                return (false, "Không xác định được tài khoản cần đăng xuất.");

            _dao.TangPhienBanPhien(maNd);

            string userLabel = string.IsNullOrWhiteSpace(tenDangNhap) ? $"UserId={maNd}" : tenDangNhap;
            string roleLabel = string.IsNullOrWhiteSpace(vaiTro) ? "Unknown" : vaiTro;
            _nhatKyDao.GhiNhatKy(
                maNd,
                "DANG_XUAT",
                "nguoi_dung",
                maNd.ToString(),
                $"Tài khoản '{userLabel}' ({roleLabel}) đăng xuất khỏi hệ thống (IP: {ipAddress ?? "unknown"}). JWT cũ đã bị thu hồi.");

            return (true, "Đăng xuất thành công và đã ghi nhận nhật ký hệ thống.");
        }

        public List<NguoiDungResponseDTO> LayDanhSach()
        {
            return _dao.LayDanhSach();
        }

        public List<NguoiDungResponseDTO> LayDanhSachNghiepVu(int? maPhongBanFilter = null)
        {
            return _dao.LayDanhSachNghiepVu(maPhongBanFilter);
        }

        // Mục 2.2: Khởi tạo tài khoản tinh gọn (chọn phòng ban qua Combobox, tự tạo hồ sơ 'Nháp')
        //   - Giám đốc: được tạo cả Manager và NhanVien cho bất kỳ phòng ban nào
        //   - Manager (Trưởng phòng): CHỈ được tạo NhanVien thuộc ĐÚNG phòng ban của mình
        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, Dictionary<string, string[]>? FieldErrors, NguoiDungResponseDTO? DuLieu, string? MatKhauTam)
            TaoTaiKhoanTinhGon(TaoTaiKhoanTinhGonDTO dto, int callerId, string callerRole, int? callerMaPhongBan)
        {
            bool laGiamDoc = string.Equals(callerRole, "GiamDoc", StringComparison.OrdinalIgnoreCase);
            bool laManager = string.Equals(callerRole, "Manager", StringComparison.OrdinalIgnoreCase);

            if (!laGiamDoc && !laManager)
                return (false, 403, "FORBIDDEN", "Chỉ Giám đốc hoặc Manager (Trưởng phòng) mới có quyền khởi tạo tài khoản nhân sự.", null, null, null);

            var fieldErrors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(dto.HoTen))
                fieldErrors["hoTen"] = new[] { "Họ tên không được để trống." };
            if (string.IsNullOrWhiteSpace(dto.TenDangNhap) || dto.TenDangNhap.Trim().Length < 3)
                fieldErrors["tenDangNhap"] = new[] { "Tên đăng nhập phải có ít nhất 3 ký tự." };
            if (string.IsNullOrWhiteSpace(dto.Email) || !LaEmailHopLe(dto.Email))
                fieldErrors["email"] = new[] { "Địa chỉ email không hợp lệ." };
            if (!string.IsNullOrWhiteSpace(dto.MatKhau) && dto.MatKhau.Trim().Length < 6)
                fieldErrors["matKhau"] = new[] { "Mật khẩu phải có ít nhất 6 ký tự (hoặc để trống để hệ thống tự sinh)." };

            string vaiTroChuan = string.IsNullOrWhiteSpace(dto.VaiTro) ? "NhanVien" : dto.VaiTro.Trim();
            bool taoManager = string.Equals(vaiTroChuan, "Manager", StringComparison.OrdinalIgnoreCase);
            bool taoNhanVien = string.Equals(vaiTroChuan, "NhanVien", StringComparison.OrdinalIgnoreCase);

            if (!taoManager && !taoNhanVien)
            {
                fieldErrors["vaiTro"] = new[] { "Vai trò khởi tạo chỉ chấp nhận 'Manager' hoặc 'NhanVien' (không thể tạo SystemAdmin hay Giám đốc tại đây)." };
            }

            if (fieldErrors.Count > 0)
                return (false, 400, "VALIDATION_ERROR", "Thông tin khởi tạo tài khoản không hợp lệ.", fieldErrors, null, null);

            // Ràng buộc phân cấp cho Manager: CHỈ được tạo NhanVien thuộc ĐÚNG phòng ban của mình
            if (laManager)
            {
                if (!taoNhanVien)
                {
                    return (
                        false,
                        403,
                        "FORBIDDEN_ROLE_ESCALATION",
                        "Manager (Trưởng phòng) chỉ được phép tạo tài khoản vai trò 'NhanVien', không có quyền tạo tài khoản Manager hay cấp cao hơn.",
                        null,
                        null,
                        null);
                }

                // Lấy phòng ban thực tế từ DB/Claims của Manager
                int? pbCuaManager = callerMaPhongBan ?? _dao.LayTheoId(callerId)?.MaPhongBan;
                if (!pbCuaManager.HasValue || pbCuaManager.Value <= 0)
                {
                    return (
                        false,
                        403,
                        "MANAGER_MISSING_DEPARTMENT",
                        "Tài khoản Manager của bạn chưa được gán phòng ban quản lý nên chưa thể tạo tài khoản nhân viên.",
                        null,
                        null,
                        null);
                }

                if (dto.MaPhongBan.HasValue && dto.MaPhongBan.Value != pbCuaManager.Value)
                {
                    return (
                        false,
                        403,
                        "OUT_OF_DEPARTMENT_SCOPE",
                        "Vi phạm phạm vi phòng ban (Data Scope): Manager chỉ được tạo và gán tài khoản cho Nhân viên thuộc đúng phòng ban của mình.",
                        new Dictionary<string, string[]> { ["maPhongBan"] = new[] { "Không thể gán nhân sự sang phòng ban khác phòng bạn phụ trách." } },
                        null,
                        null);
                }

                dto.MaPhongBan = pbCuaManager.Value;
            }
            else
            {
                // Giám đốc bắt buộc chọn phòng ban qua Combobox cho Manager/Nhân viên
                if (!dto.MaPhongBan.HasValue || dto.MaPhongBan.Value <= 0)
                {
                    return (
                        false,
                        400,
                        "VALIDATION_ERROR",
                        "Vui lòng chọn phòng ban (Combobox) cho tài khoản mới.",
                        new Dictionary<string, string[]> { ["maPhongBan"] = new[] { "Phòng ban không được để trống." } },
                        null,
                        null);
                }
            }

            if (!_phongBanDao.KiemTraTonTaiId(dto.MaPhongBan!.Value))
            {
                return (
                    false,
                    400,
                    "DEPARTMENT_NOT_FOUND",
                    $"Phòng ban có mã '{dto.MaPhongBan.Value}' không tồn tại.",
                    new Dictionary<string, string[]> { ["maPhongBan"] = new[] { "Phòng ban không tồn tại." } },
                    null,
                    null);
            }

            if (_dao.KiemTraTonTaiTenDangNhap(dto.TenDangNhap.Trim()))
            {
                return (
                    false,
                    409,
                    "DUPLICATE_USERNAME",
                    $"Tên đăng nhập '{dto.TenDangNhap.Trim()}' đã tồn tại trong hệ thống.",
                    new Dictionary<string, string[]> { ["tenDangNhap"] = new[] { "Tên đăng nhập đã được sử dụng." } },
                    null,
                    null);
            }

            if (_dao.KiemTraTonTaiEmail(dto.Email.Trim()))
            {
                return (
                    false,
                    409,
                    "DUPLICATE_EMAIL",
                    $"Email '{dto.Email.Trim()}' đã được sử dụng bởi tài khoản khác.",
                    new Dictionary<string, string[]> { ["email"] = new[] { "Email đã được sử dụng." } },
                    null,
                    null);
            }

            int maVaiTroMoi = taoManager
                ? (_dao.LayMaVaiTroTheoTen("Manager") ?? 4)
                : (_dao.LayMaVaiTroTheoTen("NhanVien") ?? 5);

            string matKhauGoc = string.IsNullOrWhiteSpace(dto.MatKhau)
                ? SinhMatKhauNgauNhien()
                : dto.MatKhau.Trim();

            var created = _dao.TaoTaiKhoanTinhGon(dto, maVaiTroMoi, matKhauGoc, callerId);

            // Ghi nhật ký hệ thống — tuyệt đối KHÔNG lưu mật khẩu dạng rõ
            _nhatKyDao.GhiNhatKy(
                callerId,
                "TAO_TAI_KHOAN_TINH_GON",
                "nguoi_dung",
                created.MaNd.ToString(),
                $"{callerRole} khởi tạo tài khoản tinh gọn '{created.TenDangNhap}' ({created.HoTen}, Vai trò: {created.TenVaiTro}, Phòng: {created.TenPhongBan}) — hồ sơ ở trạng thái 'Nháp'.",
                null,
                $"VaiTro={created.TenVaiTro}, PhongBan={created.MaCodePhongBan}, TrangThaiHoSo=Nháp, MatKhau=PBKDF2_HASHED");

            return (
                true,
                200,
                null,
                $"Khởi tạo tài khoản '{created.TenDangNhap}' ({created.TenVaiTro} — {created.TenPhongBan}) thành công. Hồ sơ nhân sự đã ở trạng thái 'Nháp' chờ tự khai báo.",
                null,
                created,
                matKhauGoc);
        }

        // Phần 3 (V3) — Bước 1: Giám đốc tạo tài khoản Trưởng phòng Tổ chức – Hành chính (phụ trách hành chính)
        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, Dictionary<string, string[]>? FieldErrors, NguoiDungResponseDTO? DuLieu, string? MatKhauTam)
            TaoTruongPhongToChucHanhChinh(TaoTruongPhongTchcDTO dto, int giamDocId)
        {
            if (!_dao.LaGiamDoc(giamDocId))
            {
                return (
                    false,
                    403,
                    "FORBIDDEN_DIRECTOR_ONLY",
                    "Chỉ Giám đốc mới có quyền tạo tài khoản cho Trưởng phòng Tổ chức – Hành chính.",
                    null,
                    null,
                    null);
            }

            var fieldErrors = new Dictionary<string, string[]>();
            if (dto == null || string.IsNullOrWhiteSpace(dto.HoTen))
                fieldErrors["hoTen"] = new[] { "Họ và tên Trưởng phòng TC–HC không được để trống." };
            if (dto == null || string.IsNullOrWhiteSpace(dto.TenDangNhap) || dto.TenDangNhap.Trim().Length < 3)
                fieldErrors["tenDangNhap"] = new[] { "Tên đăng nhập phải có ít nhất 3 ký tự." };
            if (dto == null || string.IsNullOrWhiteSpace(dto.Email) || !LaEmailHopLe(dto.Email))
                fieldErrors["email"] = new[] { "Địa chỉ email không hợp lệ." };
            if (dto != null && !string.IsNullOrWhiteSpace(dto.MatKhau) && dto.MatKhau.Trim().Length < 6)
                fieldErrors["matKhau"] = new[] { "Mật khẩu phải có ít nhất 6 ký tự (hoặc để trống để hệ thống tự sinh)." };

            if (fieldErrors.Count > 0)
                return (false, 400, "VALIDATION_ERROR", "Thông tin tạo Trưởng phòng Tổ chức – Hành chính chưa hợp lệ.", fieldErrors, null, null);

            int? maPbPtchc = _dao.LayMaPhongBanTheoCode("PTCHC");
            if (!maPbPtchc.HasValue)
            {
                return (
                    false,
                    400,
                    "PTCHC_DEPARTMENT_MISSING",
                    "Không tìm thấy Phòng Tổ chức – Hành chính (PTCHC) đang hoạt động. Vui lòng chạy Migration V007 trước.",
                    null,
                    null,
                    null);
            }

            if (_dao.DaCoTruongPhongHoatDong(maPbPtchc.Value))
            {
                return (
                    false,
                    409,
                    "TP_TCHC_ALREADY_EXISTS",
                    "Phòng Tổ chức – Hành chính (PTCHC) đã có 1 Trưởng phòng đang hoạt động. Mỗi phòng ban chỉ được bố trí duy nhất 1 Trưởng phòng.",
                    null,
                    null,
                    null);
            }

            string username = dto!.TenDangNhap.Trim();
            string email = dto.Email.Trim();

            if (_dao.KiemTraTonTaiTenDangNhap(username))
                return (false, 409, "DUPLICATE_USERNAME", $"Tên đăng nhập '{username}' đã tồn tại trong hệ thống.", new Dictionary<string, string[]> { ["tenDangNhap"] = new[] { "Tên đăng nhập đã tồn tại." } }, null, null);

            if (_dao.KiemTraTonTaiEmail(email))
                return (false, 409, "DUPLICATE_EMAIL", $"Email '{email}' đã được sử dụng bởi tài khoản khác.", new Dictionary<string, string[]> { ["email"] = new[] { "Email đã được sử dụng." } }, null, null);

            int maVaiTroTruongPhong = _dao.LayMaVaiTroTheoTen("Manager") ?? 4;
            string matKhauGoc = string.IsNullOrWhiteSpace(dto.MatKhau)
                ? SinhMatKhauNgauNhien()
                : dto.MatKhau.Trim();

            var created = _dao.TaoTruongPhongToChucHanhChinh(dto, maPbPtchc.Value, maVaiTroTruongPhong, matKhauGoc, giamDocId);

            _nhatKyDao.GhiNhatKy(
                giamDocId,
                "TAO_TRUONG_PHONG_TCHC",
                "nguoi_dung",
                created.MaNd.ToString(),
                $"Giám đốc tạo tài khoản Trưởng phòng Tổ chức – Hành chính '{created.TenDangNhap}' ({created.HoTen}, Phòng: {created.TenPhongBan}).",
                null,
                $"VaiTro=Trưởng phòng (Manager), PhongBan=PTCHC, TrangThaiHoSo=Chính thức, MatKhau=PBKDF2_HASHED");

            return (
                true,
                200,
                null,
                $"Giám đốc đã tạo tài khoản Trưởng phòng Tổ chức – Hành chính '{created.TenDangNhap}' ({created.HoTen}) thành công!",
                null,
                created,
                matKhauGoc);
        }

        public NguoiDungResponseDTO? LayTheoId(int maNd)
        {
            return _dao.LayTheoId(maNd);
        }

        // B1 (AC-07): Xác thực phiên đăng nhập đang mở theo trạng thái & security stamp trong DB
        public KiemTraPhienResponseDTO KiemTraPhien(int maNd, int? phienBan = null)
        {
            return _dao.KiemTraPhien(maNd, phienBan);
        }

        public (bool ThanhCong, string ThongBao, NguoiDungResponseDTO? DuLieu) ThemNguoiDung(TaoNguoiDungDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.HoTen) ||
                string.IsNullOrWhiteSpace(dto.TenDangNhap) ||
                string.IsNullOrWhiteSpace(dto.MatKhau))
            {
                return (false, "Họ tên, tên đăng nhập và mật khẩu không được để trống.", null);
            }

            if (_dao.KiemTraTonTaiTenDangNhap(dto.TenDangNhap.Trim()))
                return (false, $"Tên đăng nhập '{dto.TenDangNhap.Trim()}' đã tồn tại.", null);

            if (!string.IsNullOrWhiteSpace(dto.Email) && _dao.KiemTraTonTaiEmail(dto.Email.Trim()))
                return (false, $"Email '{dto.Email.Trim()}' đã được sử dụng.", null);

            if (!_dao.KiemTraTonTaiVaiTro(dto.MaVaiTro))
                return (false, $"Mã vai trò '{dto.MaVaiTro}' không tồn tại trong hệ thống.", null);

            dto.TenDangNhap = dto.TenDangNhap.Trim();
            var ketQua = _dao.ThemNguoiDung(dto);
            return (true, "Tạo tài khoản thành công.", ketQua);
        }

        // FR-02 / AC-01 / AC-02 / B4: Admin cấp tài khoản đăng nhập gắn vào Hồ sơ nhân sự do Manager đã lập
        public (bool ThanhCong, string ThongBao, NguoiDungResponseDTO? DuLieu, string? MatKhauTam, bool YeuCauDoiChieuEmail, NguoiDungResponseDTO? TaiKhoanTrungEmail) CapTaiKhoanTuHoSo(CapTaiKhoanTuHoSoDTO dto)
        {
            if (!dto.NguoiThucHienId.HasValue || !_dao.LaQuanTriNghiepVuCaoNhat(dto.NguoiThucHienId))
                return (false, "Chỉ Giám đốc mới có thẩm quyền cấp tài khoản và phân quyền hệ thống nghiệp vụ.", null, null, false, null);

            if (dto.MaHs <= 0)
                return (false, "Vui lòng chọn hồ sơ nhân sự hợp lệ cần cấp tài khoản.", null, null, false, null);

            var hoSo = _nhanSuDao.LayTheoMaHs(dto.MaHs);
            if (hoSo == null)
                return (false, $"Không tìm thấy hồ sơ nhân sự có mã ID = {dto.MaHs}.", null, null, false, null);

            if (hoSo.DaCoTaiKhoan)
                return (false, $"Hồ sơ '{hoSo.HoTen}' ({hoSo.MaNhanVien}) đã được cấp tài khoản '{hoSo.TenDangNhap}' trước đó.", null, null, false, null);

            if (hoSo.TrangThai == "Đã nghỉ việc")
                return (false, $"Không thể cấp tài khoản cho nhân sự '{hoSo.HoTen}' vì hồ sơ đang ở trạng thái Đã nghỉ việc.", null, null, false, null);

            if (string.IsNullOrWhiteSpace(dto.TenDangNhap))
                return (false, "Tên đăng nhập không được để trống.", null, null, false, null);

            if (string.IsNullOrWhiteSpace(dto.Email) || !LaEmailHopLe(dto.Email))
                return (false, "Địa chỉ email không hợp lệ.", null, null, false, null);

            // AC-02: Không cho phép trùng tên đăng nhập
            if (_dao.KiemTraTonTaiTenDangNhap(dto.TenDangNhap.Trim()))
                return (false, $"Tên đăng nhập '{dto.TenDangNhap.Trim()}' đã tồn tại trong hệ thống (AC-02).", null, null, false, null);

            if (dto.MaVaiTro <= 0)
            {
                dto.MaVaiTro = _dao.LayMaVaiTroTheoTen("NhanVien") ?? _dao.LayMaVaiTroTheoTen("User") ?? 5;
            }
            else if (!_dao.KiemTraTonTaiVaiTro(dto.MaVaiTro))
            {
                return (false, $"Mã vai trò '{dto.MaVaiTro}' không tồn tại trong hệ thống.", null, null, false, null);
            }

            // B4 (Mục 4 đặc tả BA): Xử lý trùng Email -> yêu cầu đối chiếu; nếu xác nhận cùng 1 người thì cấp thêm quyền trên tài khoản cũ
            var tkTrungEmail = _dao.LayTheoEmail(dto.Email);
            if (tkTrungEmail != null)
            {
                if (!dto.XacNhanDoiChieuEmail)
                {
                    return (
                        false,
                        $"Email '{dto.Email.Trim()}' đã thuộc về tài khoản '{tkTrungEmail.TenDangNhap}' (Họ tên: {tkTrungEmail.HoTen}, Vai trò: {tkTrungEmail.TenVaiTro}, Trạng thái: {tkTrungEmail.TrangThai}). Vui lòng đối chiếu hồ sơ hiện có: nếu đúng cùng một nhân sự, hãy chọn xác nhận đối chiếu để cấp/cập nhật quyền trên tài khoản này thay vì tạo mới.",
                        null,
                        null,
                        true,
                        tkTrungEmail);
                }

                if (tkTrungEmail.TrangThai != "Hoạt động")
                    return (false, $"Không thể đối chiếu cấp quyền vì tài khoản '{tkTrungEmail.TenDangNhap}' đang ở trạng thái '{tkTrungEmail.TrangThai}'.", null, null, false, tkTrungEmail);

                if (LaTenAdmin(tkTrungEmail.TenVaiTro))
                    return (true, $"Đối chiếu thành công: Tài khoản '{tkTrungEmail.TenDangNhap}' ({tkTrungEmail.HoTen}) đã giữ quyền SystemAdmin cao nhất, giữ nguyên tài khoản hiện có.", tkTrungEmail, null, false, tkTrungEmail);

                if (tkTrungEmail.LaTaiKhoanCoDinh || LaTenGiamDoc(tkTrungEmail.TenVaiTro))
                    return (false, $"Tài khoản '{tkTrungEmail.TenDangNhap}' ({tkTrungEmail.HoTen}) là tài khoản cố định ({tkTrungEmail.TenVaiTro}), không thể thay đổi vai trò qua đối chiếu email.", null, null, false, tkTrungEmail);

                var capNhat = _dao.CapNhatVaiTro(tkTrungEmail.MaNd, dto.MaVaiTro);
                _nhatKyDao.GhiNhatKy(
                    dto.NguoiThucHienId,
                    "DOI_CHIEU_EMAIL_CAP_QUYEN",
                    "nguoi_dung",
                    tkTrungEmail.MaNd.ToString(),
                    $"Đối chiếu trùng email '{dto.Email.Trim()}': cập nhật quyền trên tài khoản hiện có '{tkTrungEmail.TenDangNhap}' ({tkTrungEmail.HoTen}) từ '{tkTrungEmail.TenVaiTro}' sang '{capNhat?.TenVaiTro}' (không tạo tài khoản trùng).",
                    tkTrungEmail.TenVaiTro,
                    capNhat?.TenVaiTro);

                return (true, $"Đã đối chiếu trùng email: cập nhật vai trò '{capNhat?.TenVaiTro}' trên tài khoản hiện có '{tkTrungEmail.TenDangNhap}' ({tkTrungEmail.HoTen}) thay vì tạo tài khoản trùng.", capNhat, null, false, tkTrungEmail);
            }

            string matKhauGoc = string.IsNullOrWhiteSpace(dto.MatKhau)
                ? SinhMatKhauNgauNhien()
                : dto.MatKhau.Trim();

            if (matKhauGoc.Length < 6)
                return (false, "Mật khẩu phải có ít nhất 6 ký tự.", null, null, false, null);

            var ketQua = _dao.CapTaiKhoanTuHoSo(dto, matKhauGoc);
            if (ketQua == null)
                return (false, "Không thể cấp tài khoản cho hồ sơ nhân sự này (hồ sơ không tồn tại hoặc đã có tài khoản).", null, null, false, null);

            _nhatKyDao.GhiNhatKy(
                dto.NguoiThucHienId,
                "CAP_TAI_KHOAN_USER",
                "nguoi_dung",
                ketQua.MaNd.ToString(),
                $"Admin cấp tài khoản '{ketQua.TenDangNhap}' (Vai trò: {ketQua.TenVaiTro}) cho hồ sơ {hoSo.MaNhanVien} ({hoSo.HoTen}).",
                $"MaHs={hoSo.MaHs}, TrangThaiTK=Chưa cấp tài khoản",
                $"MaNd={ketQua.MaNd}, VaiTro={ketQua.TenVaiTro}, Email={ketQua.Email}");

            return (true, $"Cấp tài khoản '{ketQua.TenDangNhap}' cho nhân sự '{hoSo.HoTen}' thành công.", ketQua, matKhauGoc, false, null);
        }

        // Luồng Admin: Tạo tài khoản Manager mới + hồ sơ nhân sự đi kèm (hỗ trợ B4 đối chiếu trùng email)
        public (bool ThanhCong, string ThongBao, NguoiDungResponseDTO? DuLieu, string? MatKhauTam, bool YeuCauDoiChieuEmail, NguoiDungResponseDTO? TaiKhoanTrungEmail) TaoTaiKhoanManager(TaoTaiKhoanManagerDTO dto)
        {
            if (!dto.NguoiThucHienId.HasValue || !_dao.LaQuanTriNghiepVuCaoNhat(dto.NguoiThucHienId))
                return (false, "Chỉ Giám đốc mới có thẩm quyền tạo tài khoản Manager (Trưởng phòng).", null, null, false, null);

            if (string.IsNullOrWhiteSpace(dto.HoTen) || string.IsNullOrWhiteSpace(dto.TenDangNhap))
                return (false, "Họ tên và tên đăng nhập không được để trống.", null, null, false, null);

            if (string.IsNullOrWhiteSpace(dto.Email) || !LaEmailHopLe(dto.Email))
                return (false, "Email không hợp lệ.", null, null, false, null);

            if (_dao.KiemTraTonTaiTenDangNhap(dto.TenDangNhap.Trim()))
                return (false, $"Tên đăng nhập '{dto.TenDangNhap.Trim()}' đã tồn tại (AC-02).", null, null, false, null);

            var maVaiTroManager = _dao.LayMaVaiTroTheoTen("Manager");
            if (!maVaiTroManager.HasValue)
                return (false, "Không tìm thấy vai trò 'Manager' trong cơ sở dữ liệu.", null, null, false, null);

            // B4: Đối chiếu trùng Email
            var tkTrungEmail = _dao.LayTheoEmail(dto.Email);
            if (tkTrungEmail != null)
            {
                if (!dto.XacNhanDoiChieuEmail)
                {
                    return (
                        false,
                        $"Email '{dto.Email.Trim()}' đã thuộc về tài khoản '{tkTrungEmail.TenDangNhap}' (Họ tên: {tkTrungEmail.HoTen}, Vai trò: {tkTrungEmail.TenVaiTro}). Vui lòng đối chiếu: nếu đúng cùng nhân sự, hãy xác nhận đối chiếu để cấp quyền Manager ngay trên tài khoản này thay vì tạo tài khoản mới.",
                        null,
                        null,
                        true,
                        tkTrungEmail);
                }

                if (tkTrungEmail.TrangThai != "Hoạt động")
                    return (false, $"Không thể cấp quyền Manager vì tài khoản '{tkTrungEmail.TenDangNhap}' đang ở trạng thái '{tkTrungEmail.TrangThai}'.", null, null, false, tkTrungEmail);

                if (LaTenAdmin(tkTrungEmail.TenVaiTro))
                    return (false, "Tài khoản trùng email đang là SystemAdmin, không thể hạ xuống Manager.", null, null, false, tkTrungEmail);

                if (tkTrungEmail.LaTaiKhoanCoDinh || LaTenGiamDoc(tkTrungEmail.TenVaiTro))
                    return (false, $"Tài khoản trùng email '{tkTrungEmail.TenDangNhap}' là tài khoản cố định ({tkTrungEmail.TenVaiTro}), không thể hạ xuống Manager.", null, null, false, tkTrungEmail);

                var capNhat = _dao.CapNhatVaiTro(tkTrungEmail.MaNd, maVaiTroManager.Value);
                _nhatKyDao.GhiNhatKy(
                    dto.NguoiThucHienId,
                    "DOI_CHIEU_EMAIL_CAP_QUYEN",
                    "nguoi_dung",
                    tkTrungEmail.MaNd.ToString(),
                    $"Đối chiếu trùng email '{dto.Email.Trim()}': cấp quyền Manager ngay trên tài khoản hiện có '{tkTrungEmail.TenDangNhap}' ({tkTrungEmail.HoTen}).",
                    tkTrungEmail.TenVaiTro,
                    "Manager");

                return (true, $"Đã đối chiếu trùng email: cấp quyền Manager trên tài khoản hiện có '{tkTrungEmail.TenDangNhap}' ({tkTrungEmail.HoTen}) thay vì tạo trùng.", capNhat, null, false, tkTrungEmail);
            }

            if (dto.MaPhongBan.HasValue && !_phongBanDao.KiemTraTonTaiId(dto.MaPhongBan.Value))
                return (false, $"Phòng ban có mã '{dto.MaPhongBan.Value}' không tồn tại.", null, null, false, null);

            if (!string.IsNullOrWhiteSpace(dto.MaNhanVien) && _dao.KiemTraTrungMaNhanVien(dto.MaNhanVien))
                return (false, $"Mã nhân viên '{dto.MaNhanVien.Trim().ToUpper()}' đã tồn tại.", null, null, false, null);

            if (!string.IsNullOrWhiteSpace(dto.CapBac) && !CapBacHopLe.Contains(dto.CapBac.Trim()))
                return (false, "Cấp bậc chỉ nhận: 'Ban Giám đốc', 'Trưởng phòng', 'Phó phòng', 'Nhân viên'.", null, null, false, null);

            string matKhauGoc = string.IsNullOrWhiteSpace(dto.MatKhau)
                ? SinhMatKhauNgauNhien()
                : dto.MatKhau.Trim();

            if (matKhauGoc.Length < 6)
                return (false, "Mật khẩu phải có ít nhất 6 ký tự.", null, null, false, null);

            var ketQua = _dao.TaoTaiKhoanManager(dto, maVaiTroManager.Value, matKhauGoc);

            _nhatKyDao.GhiNhatKy(
                dto.NguoiThucHienId,
                "TAO_TAI_KHOAN_MANAGER",
                "nguoi_dung",
                ketQua.MaNd.ToString(),
                $"Admin tạo tài khoản Manager '{ketQua.TenDangNhap}' ({ketQua.HoTen}).",
                null,
                $"VaiTro=Manager, PhongBan={ketQua.TenPhongBan}, CapBac={ketQua.CapBac}");

            return (true, "Tạo tài khoản Manager thành công.", ketQua, matKhauGoc, false, null);
        }

        // Luồng Admin: Cấp quyền Manager cho tài khoản hiện có
        public (bool ThanhCong, string ThongBao, NguoiDungResponseDTO? DuLieu) CapQuyenManager(
            int maNd,
            int? nguoiThucHienId = null,
            string? lyDo = null)
        {
            if (!nguoiThucHienId.HasValue || !_dao.LaQuanTriNghiepVuCaoNhat(nguoiThucHienId))
                return (false, "Chỉ Giám đốc mới có thẩm quyền cấp quyền Manager.", null);

            var user = _dao.LayTheoId(maNd);
            if (user == null)
                return (false, $"Không tìm thấy tài khoản có mã ID = {maNd}.", null);

            if (LaTenAdmin(user.TenVaiTro))
                return (false, "Không thể đổi vai trò của tài khoản Quản trị hệ thống (SystemAdmin) sang Manager.", null);

            if (user.LaTaiKhoanCoDinh || LaTenGiamDoc(user.TenVaiTro))
                return (false, $"Tài khoản '{user.TenDangNhap}' là tài khoản cố định ({user.TenVaiTro}), không thể thay đổi vai trò sang Manager.", null);

            if (string.Equals(user.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase))
                return (false, $"Tài khoản '{user.TenDangNhap}' hiện đã có quyền Manager.", null);

            if (user.TrangThai != "Hoạt động")
                return (false, $"Không thể cấp quyền Manager cho tài khoản đang ở trạng thái '{user.TrangThai}'.", null);

            var maVaiTroManager = _dao.LayMaVaiTroTheoTen("Manager");
            if (!maVaiTroManager.HasValue)
                return (false, "Không tìm thấy vai trò 'Manager' trong cơ sở dữ liệu.", null);

            var ketQua = _dao.CapNhatVaiTro(maNd, maVaiTroManager.Value);

            _nhatKyDao.GhiNhatKy(
                nguoiThucHienId,
                "CAP_QUYEN_MANAGER",
                "nguoi_dung",
                maNd.ToString(),
                $"Cấp quyền Manager cho tài khoản '{user.TenDangNhap}' ({user.HoTen})." + (string.IsNullOrWhiteSpace(lyDo) ? "" : $" Lý do: {lyDo.Trim()}"),
                user.TenVaiTro,
                "Manager");

            return (true, $"Đã cấp quyền Manager cho '{user.HoTen}'.", ketQua);
        }

        // Luồng Admin: Thu hồi quyền Manager về vai trò nhân viên thường
        public (bool ThanhCong, string ThongBao, NguoiDungResponseDTO? DuLieu) ThuHoiQuyenManager(
            int maNd,
            int? maVaiTroThayThe = null,
            int? nguoiThucHienId = null,
            string? lyDo = null)
        {
            if (!nguoiThucHienId.HasValue || !_dao.LaQuanTriNghiepVuCaoNhat(nguoiThucHienId))
                return (false, "Chỉ Giám đốc mới có thẩm quyền thu hồi quyền Manager.", null);

            if (nguoiThucHienId.Value == maNd)
                return (false, "Quản trị viên không thể tự thu hồi quyền của chính mình.", null);

            var user = _dao.LayTheoId(maNd);
            if (user == null)
                return (false, $"Không tìm thấy tài khoản có mã ID = {maNd}.", null);

            if (LaTenAdmin(user.TenVaiTro))
                return (false, "Không thể thu hồi quyền của tài khoản Quản trị hệ thống (SystemAdmin).", null);

            if (user.LaTaiKhoanCoDinh || LaTenGiamDoc(user.TenVaiTro))
                return (false, $"Không thể thu hồi quyền của tài khoản cố định '{user.TenDangNhap}' ({user.TenVaiTro}).", null);

            if (!string.Equals(user.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase))
                return (false, $"Tài khoản '{user.TenDangNhap}' hiện không giữ quyền Manager (vai trò hiện tại: {user.TenVaiTro}).", null);

            int roleMoi;
            if (maVaiTroThayThe.HasValue && maVaiTroThayThe.Value > 0)
            {
                var tenRoleMoi = _dao.LayTenVaiTro(maVaiTroThayThe.Value);
                if (tenRoleMoi == null)
                    return (false, $"Mã vai trò thay thế '{maVaiTroThayThe.Value}' không tồn tại.", null);

                if (LaTenAdmin(tenRoleMoi) ||
                    LaTenGiamDoc(tenRoleMoi) ||
                    string.Equals(tenRoleMoi, "Manager", StringComparison.OrdinalIgnoreCase))
                    return (false, "Vai trò sau khi thu hồi quyền Manager không thể là SystemAdmin, GiamDoc hoặc Manager.", null);

                roleMoi = maVaiTroThayThe.Value;
            }
            else
            {
                var defaultUserRole = _dao.LayMaVaiTroTheoTen("NhanVien")
                    ?? _dao.LayMaVaiTroTheoTen("User")
                    ?? 5;
                roleMoi = defaultUserRole;
            }

            var ketQua = _dao.CapNhatVaiTro(maNd, roleMoi);

            _nhatKyDao.GhiNhatKy(
                nguoiThucHienId,
                "THU_HOI_QUYEN_MANAGER",
                "nguoi_dung",
                maNd.ToString(),
                $"Thu hồi quyền Manager của tài khoản '{user.TenDangNhap}' ({user.HoTen})." + (string.IsNullOrWhiteSpace(lyDo) ? "" : $" Lý do: {lyDo.Trim()}"),
                "Manager",
                ketQua?.TenVaiTro);

            return (true, $"Đã thu hồi quyền Manager của '{user.HoTen}' (chuyển về vai trò '{ketQua?.TenVaiTro}').", ketQua);
        }

        // Luồng Admin: Khóa / Mở khóa / Thu hồi trạng thái tài khoản
        public (bool ThanhCong, string ThongBao, NguoiDungResponseDTO? DuLieu) CapNhatTrangThaiTaiKhoan(
            int maNd,
            CapNhatTrangThaiTaiKhoanDTO dto)
        {
            if (!dto.NguoiThucHienId.HasValue || !_dao.LaQuanTriNghiepVuCaoNhat(dto.NguoiThucHienId))
                return (false, "Chỉ Giám đốc mới có thẩm quyền khóa, mở khóa hoặc thu hồi tài khoản nghiệp vụ.", null);

            if (dto.NguoiThucHienId.Value == maNd)
                return (false, "Quản trị viên không thể tự khóa hoặc thu hồi tài khoản của chính mình.", null);

            var user = _dao.LayTheoId(maNd);
            if (user == null)
                return (false, $"Không tìm thấy tài khoản có mã ID = {maNd}.", null);

            string? trangThaiChuan = ChuanHoaTrangThaiTaiKhoan(dto.TrangThai);
            if (trangThaiChuan == null)
                return (false, "Trạng thái không hợp lệ. Chỉ chấp nhận: 'Hoạt động', 'Tạm khóa' hoặc 'Đã thu hồi'.", null);

            if (LaTenAdmin(user.TenVaiTro) && trangThaiChuan != "Hoạt động")
                return (false, "Không thể khóa hoặc thu hồi tài khoản Quản trị hệ thống (SystemAdmin).", null);

            if (user.LaTaiKhoanCoDinh && trangThaiChuan != "Hoạt động")
                return (false, $"Không thể khóa hoặc thu hồi tài khoản cố định '{user.TenDangNhap}' ({user.TenVaiTro}).", null);

            var ketQua = _dao.CapNhatTrangThai(maNd, trangThaiChuan);

            string hanhDong = trangThaiChuan switch
            {
                "Tạm khóa" => "KHOA_TAI_KHOAN",
                "Đã thu hồi" => "THU_HOI_TAI_KHOAN",
                _ => "MO_KHOA_TAI_KHOAN"
            };

            _nhatKyDao.GhiNhatKy(
                dto.NguoiThucHienId,
                hanhDong,
                "nguoi_dung",
                maNd.ToString(),
                $"Đổi trạng thái tài khoản '{user.TenDangNhap}' ({user.HoTen}) từ '{user.TrangThai}' sang '{trangThaiChuan}'."
                    + (string.IsNullOrWhiteSpace(dto.LyDo) ? "" : $" Lý do: {dto.LyDo.Trim()}"),
                user.TrangThai,
                trangThaiChuan);

            return (true, $"Đã cập nhật trạng thái tài khoản '{user.TenDangNhap}' thành '{trangThaiChuan}'.", ketQua);
        }

        public (bool ThanhCong, string ThongBao) XoaNguoiDung(int maNd)
        {
            try
            {
                bool ok = _dao.XoaNguoiDung(maNd);
                if (!ok) return (false, "Không tìm thấy tài khoản cần xóa.");
                return (true, "Xóa tài khoản thành công.");
            }
            catch
            {
                return (false, "Không thể xóa tài khoản này vì đang có dữ liệu phân công, nhật ký hoặc phiếu vật tư liên quan.");
            }
        }

        private static string? ChuanHoaTrangThaiTaiKhoan(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return null;
            string s = input.Trim().ToLower();
            return s switch
            {
                "hoạt động" or "hoat_dong" or "active" => "Hoạt động",
                "tạm khóa" or "tam_khoa" or "khoa" or "locked" => "Tạm khóa",
                "đã thu hồi" or "da_thu_hoi" or "thu_hoi" or "revoked" => "Đã thu hồi",
                _ => null
            };
        }

        private static bool LaEmailHopLe(string email)
        {
            try
            {
                var addr = new MailAddress(email.Trim());
                return addr.Address == email.Trim();
            }
            catch
            {
                return false;
            }
        }

        private static bool LaTenAdmin(string? tenVaiTro) =>
            string.Equals(tenVaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(tenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase);

        private static bool LaTenGiamDoc(string? tenVaiTro) =>
            string.Equals(tenVaiTro, "GiamDoc", StringComparison.OrdinalIgnoreCase);

        private static string SinhMatKhauNgauNhien()
        {
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lower = "abcdefghijkmnopqrstuvwxyz";
            const string digits = "23456789";
            const string special = "@#$!";
            const string all = upper + lower + digits + special;

            char[] chars = new char[10];
            chars[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
            chars[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
            chars[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
            chars[3] = special[RandomNumberGenerator.GetInt32(special.Length)];
            for (int i = 4; i < chars.Length; i++)
                chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];

            for (int i = chars.Length - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }

            return new string(chars);
        }
    }
}
