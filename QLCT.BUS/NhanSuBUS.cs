using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Security.Cryptography;
using QLCT.DAO;
using QLCT.DTO;

namespace QLCT.BUS
{
    public class NhanSuBUS
    {
        private readonly NhanSuDAO _dao;
        private readonly NguoiDungDAO _nguoiDungDao;
        private readonly PhongBanDAO _phongBanDao;
        private readonly NhatKyHeThongDAO _nhatKyDao;

        private static readonly HashSet<string> CapBacHopLe = new()
        {
            "Ban Giám đốc", "Trưởng phòng", "Phó phòng", "Nhân viên"
        };

        private static readonly HashSet<string> GioiTinhHopLe = new()
        {
            "Nam", "Nữ", "Khác"
        };

        private static readonly HashSet<string> TrangThaiHoSoHopLe = new()
        {
            "Đang làm việc", "Tạm nghỉ", "Đã nghỉ việc"
        };

        public NhanSuBUS(
            NhanSuDAO dao,
            NguoiDungDAO nguoiDungDao,
            PhongBanDAO phongBanDao,
            NhatKyHeThongDAO nhatKyDao)
        {
            _dao = dao;
            _nguoiDungDao = nguoiDungDao;
            _phongBanDao = phongBanDao;
            _nhatKyDao = nhatKyDao;
        }

        public List<HoSoNhanSuDTO> LayDanhSach(int? maPhongBan = null, string? trangThai = null, string? tuKhoa = null)
        {
            return _dao.LayDanhSach(maPhongBan, trangThai, tuKhoa);
        }

        // FR-02 / FR-03: Danh sách hồ sơ nhân sự do Manager lập, đang chờ Admin cấp tài khoản
        public List<HoSoNhanSuDTO> LayDanhSachChuaCoTaiKhoan()
        {
            return _dao.LayDanhSachChuaCoTaiKhoan();
        }

        public HoSoNhanSuDTO? LayTheoMaHs(int maHs)
        {
            return _dao.LayTheoMaHs(maHs);
        }

        public HoSoNhanSuDTO? LayTheoMaNd(int maNd)
        {
            return _dao.LayTheoMaNd(maNd);
        }

        // FR-03: Manager chỉ lập hồ sơ lý lịch nhân sự theo đơn vị (CHƯA tạo tài khoản đăng nhập)
        public (bool ThanhCong, string ThongBao, HoSoNhanSuDTO? DuLieu) LapHoSoChiLyLich(LapHoSoNhanSuDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.HoTen))
                return (false, "Họ tên nhân sự không được để trống.", null);

            if (!string.IsNullOrWhiteSpace(dto.EmailCaNhan))
            {
                if (!LaEmailHopLe(dto.EmailCaNhan))
                    return (false, "Địa chỉ email cá nhân không hợp lệ.", null);

                // B4: Đối chiếu trùng Email với hồ sơ/tài khoản hiện có theo Mục 4 đặc tả BA
                var hoSoTrung = _dao.TimHoSoTheoEmail(dto.EmailCaNhan);
                if (hoSoTrung != null)
                {
                    string thongTinTk = hoSoTrung.DaCoTaiKhoan
                        ? $"Tài khoản '{hoSoTrung.TenDangNhap}' ({hoSoTrung.TenVaiTro})"
                        : "Chưa cấp tài khoản";
                    return (false, $"Email '{dto.EmailCaNhan.Trim()}' đã thuộc về hồ sơ [{hoSoTrung.MaNhanVien}] {hoSoTrung.HoTen} (Phòng ban: {hoSoTrung.TenPhongBan ?? "Chưa gán"}, {thongTinTk}). Vui lòng đối chiếu hồ sơ hiện có thay vì lập trùng.", null);
                }
            }

            if (dto.MaPhongBan.HasValue && !_phongBanDao.KiemTraTonTaiId(dto.MaPhongBan.Value))
                return (false, $"Phòng ban có mã '{dto.MaPhongBan.Value}' không tồn tại.", null);

            if (!string.IsNullOrWhiteSpace(dto.MaNhanVien) && _dao.KiemTraTrungMaNhanVien(dto.MaNhanVien))
                return (false, $"Mã nhân viên '{dto.MaNhanVien.Trim().ToUpper()}' đã tồn tại.", null);

            if (!string.IsNullOrWhiteSpace(dto.SoCccd) && _dao.KiemTraTrungCccd(dto.SoCccd))
                return (false, $"Số CCCD '{dto.SoCccd.Trim()}' đã tồn tại trong hệ thống.", null);

            if (!string.IsNullOrWhiteSpace(dto.CapBac) && !CapBacHopLe.Contains(dto.CapBac.Trim()))
                return (false, "Cấp bậc chỉ nhận: 'Ban Giám đốc', 'Trưởng phòng', 'Phó phòng', 'Nhân viên'.", null);

            if (!string.IsNullOrWhiteSpace(dto.GioiTinh) && !GioiTinhHopLe.Contains(dto.GioiTinh.Trim()))
                return (false, "Giới tính chỉ nhận: 'Nam', 'Nữ', 'Khác'.", null);

            var ketQua = _dao.LapHoSoChiLyLich(dto);

            _nhatKyDao.GhiNhatKy(
                dto.NguoiTaoId,
                "LAP_HO_SO_NHAN_SU",
                "ho_so_nhan_su",
                ketQua.MaHs.ToString(),
                $"Lập hồ sơ nhân sự {ketQua.MaNhanVien} ({ketQua.HoTen}) — chờ Admin cấp tài khoản.",
                null,
                $"PhongBan={ketQua.TenPhongBan}, CapBac={ketQua.CapBac}, ChucDanh={ketQua.ChucDanh}, TrangThaiTK=Chưa cấp tài khoản");

            return (true, "Lập hồ sơ nhân sự thành công. Hồ sơ đã sẵn sàng để Quản trị hệ thống (Admin) cấp tài khoản đăng nhập.", ketQua);
        }

        // Tạo hồ sơ nhân sự + sinh tài khoản đồng thời (Chỉ Admin được phép theo FR-02 / AC-01)
        public (bool ThanhCong, string ThongBao, HoSoNhanSuDTO? DuLieu, string? MatKhauTam) TaoHoSoVaTaiKhoan(TaoHoSoNhanSuDTO dto)
        {
            if (!dto.NguoiTaoId.HasValue || !_nguoiDungDao.LaQuanTriNghiepVuCaoNhat(dto.NguoiTaoId))
                return (false, "Chỉ Giám đốc mới có thẩm quyền tạo đồng thời hồ sơ và tài khoản đăng nhập đầy đủ.", null, null);

            if (string.IsNullOrWhiteSpace(dto.HoTen) || string.IsNullOrWhiteSpace(dto.TenDangNhap))
                return (false, "Họ tên và tên đăng nhập không được để trống.", null, null);

            if (string.IsNullOrWhiteSpace(dto.Email) || !LaEmailHopLe(dto.Email))
                return (false, "Địa chỉ email không hợp lệ.", null, null);

            if (_nguoiDungDao.KiemTraTonTaiTenDangNhap(dto.TenDangNhap.Trim()))
                return (false, $"Tên đăng nhập '{dto.TenDangNhap.Trim()}' đã tồn tại.", null, null);

            if (_nguoiDungDao.KiemTraTonTaiEmail(dto.Email.Trim()))
                return (false, $"Email '{dto.Email.Trim()}' đã được sử dụng cho tài khoản khác.", null, null);

            if (dto.MaPhongBan.HasValue && !_phongBanDao.KiemTraTonTaiId(dto.MaPhongBan.Value))
                return (false, $"Phòng ban có mã '{dto.MaPhongBan.Value}' không tồn tại.", null, null);

            if (!string.IsNullOrWhiteSpace(dto.MaNhanVien) && _dao.KiemTraTrungMaNhanVien(dto.MaNhanVien))
                return (false, $"Mã nhân viên '{dto.MaNhanVien.Trim().ToUpper()}' đã tồn tại.", null, null);

            if (!string.IsNullOrWhiteSpace(dto.SoCccd) && _dao.KiemTraTrungCccd(dto.SoCccd))
                return (false, $"Số CCCD '{dto.SoCccd.Trim()}' đã tồn tại trong hệ thống.", null, null);

            if (!string.IsNullOrWhiteSpace(dto.CapBac) && !CapBacHopLe.Contains(dto.CapBac.Trim()))
                return (false, "Cấp bậc chỉ nhận: 'Ban Giám đốc', 'Trưởng phòng', 'Phó phòng', 'Nhân viên'.", null, null);

            if (!string.IsNullOrWhiteSpace(dto.GioiTinh) && !GioiTinhHopLe.Contains(dto.GioiTinh.Trim()))
                return (false, "Giới tính chỉ nhận: 'Nam', 'Nữ', 'Khác'.", null, null);

            // Mặc định vai trò User nếu không truyền MaVaiTro
            if (dto.MaVaiTro <= 0)
            {
                var defaultRole = _dao.LayMaVaiTroMacDinhUser();
                if (!defaultRole.HasValue)
                    return (false, "Không tìm thấy vai trò mặc định 'User' trong hệ thống.", null, null);
                dto.MaVaiTro = defaultRole.Value;
            }
            else if (!_nguoiDungDao.KiemTraTonTaiVaiTro(dto.MaVaiTro))
            {
                return (false, $"Mã vai trò '{dto.MaVaiTro}' không tồn tại.", null, null);
            }

            // Nếu không truyền mật khẩu thì tự sinh mật khẩu ngẫu nhiên an toàn
            string matKhauGoc = string.IsNullOrWhiteSpace(dto.MatKhau)
                ? SinhMatKhauNgauNhien()
                : dto.MatKhau.Trim();

            if (matKhauGoc.Length < 6)
                return (false, "Mật khẩu phải có ít nhất 6 ký tự.", null, null);

            var ketQua = _dao.TaoHoSoVaTaiKhoan(dto, matKhauGoc);

            _nhatKyDao.GhiNhatKy(
                dto.NguoiTaoId,
                "TAO_NHAN_SU",
                "ho_so_nhan_su",
                ketQua.MaHs.ToString(),
                $"Tạo hồ sơ nhân sự {ketQua.MaNhanVien} ({ketQua.HoTen}) và tài khoản '{ketQua.TenDangNhap}' ({ketQua.TenVaiTro}).",
                null,
                $"MaNd={ketQua.MaNd}, PhongBan={ketQua.TenPhongBan}, CapBac={ketQua.CapBac}, ChucDanh={ketQua.ChucDanh}");

            return (true, "Tạo hồ sơ nhân sự và tài khoản thành công.", ketQua, matKhauGoc);
        }

        public (bool ThanhCong, string ThongBao, HoSoNhanSuDTO? DuLieu) CapNhatHoSo(int maHs, CapNhatHoSoNhanSuDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.HoTen))
                return (false, "Họ tên không được để trống.", null);

            var cu = _dao.LayTheoMaHs(maHs);
            if (cu == null)
                return (false, $"Không tìm thấy hồ sơ nhân sự có mã ID = {maHs}.", null);

            if (dto.MaPhongBan.HasValue && !_phongBanDao.KiemTraTonTaiId(dto.MaPhongBan.Value))
                return (false, $"Phòng ban có mã '{dto.MaPhongBan.Value}' không tồn tại.", null);

            if (!string.IsNullOrWhiteSpace(dto.SoCccd) && _dao.KiemTraTrungCccd(dto.SoCccd, maHs))
                return (false, $"Số CCCD '{dto.SoCccd.Trim()}' đã thuộc về nhân sự khác.", null);

            if (!string.IsNullOrWhiteSpace(dto.EmailCaNhan))
            {
                if (!LaEmailHopLe(dto.EmailCaNhan))
                    return (false, "Địa chỉ email cá nhân không hợp lệ.", null);

                var hoSoTrung = _dao.TimHoSoTheoEmail(dto.EmailCaNhan, maHs);
                if (hoSoTrung != null)
                    return (false, $"Email '{dto.EmailCaNhan.Trim()}' đã được sử dụng bởi hồ sơ [{hoSoTrung.MaNhanVien}] {hoSoTrung.HoTen}. Vui lòng đối chiếu hồ sơ hiện có.", null);
            }

            if (!string.IsNullOrWhiteSpace(dto.CapBac) && !CapBacHopLe.Contains(dto.CapBac.Trim()))
                return (false, "Cấp bậc chỉ nhận: 'Ban Giám đốc', 'Trưởng phòng', 'Phó phòng', 'Nhân viên'.", null);

            if (!string.IsNullOrWhiteSpace(dto.GioiTinh) && !GioiTinhHopLe.Contains(dto.GioiTinh.Trim()))
                return (false, "Giới tính chỉ nhận: 'Nam', 'Nữ', 'Khác'.", null);

            if (!string.IsNullOrWhiteSpace(dto.TrangThai) && !TrangThaiHoSoHopLe.Contains(dto.TrangThai.Trim()))
                return (false, "Trạng thái hồ sơ chỉ nhận: 'Đang làm việc', 'Tạm nghỉ', 'Đã nghỉ việc'.", null);

            if (dto.MaVaiTro.HasValue && dto.MaVaiTro.Value > 0)
            {
                if (!_nguoiDungDao.KiemTraTonTaiVaiTro(dto.MaVaiTro.Value))
                    return (false, $"Mã vai trò '{dto.MaVaiTro.Value}' không tồn tại.", null);

                // AC-01 / FR-02: Chỉ Admin mới được thay đổi vai trò hệ thống hoặc cấp quyền Admin/Manager
                if (dto.MaVaiTro.Value != cu.MaVaiTro && (!dto.NguoiThucHienId.HasValue || !_nguoiDungDao.LaAdmin(dto.NguoiThucHienId)))
                    return (false, "Chỉ Quản trị hệ thống (Admin) mới có quyền thay đổi vai trò hệ thống hoặc cấp quyền Admin/Manager (AC-01).", null);
            }

            var ketQua = _dao.CapNhatHoSo(maHs, dto);

            _nhatKyDao.GhiNhatKy(
                dto.NguoiThucHienId,
                "CAP_NHAT_NHAN_SU",
                "ho_so_nhan_su",
                maHs.ToString(),
                $"Cập nhật hồ sơ nhân sự {ketQua!.MaNhanVien} ({ketQua.HoTen}).",
                $"PhongBan={cu.TenPhongBan}, CapBac={cu.CapBac}, ChucDanh={cu.ChucDanh}, TrangThai={cu.TrangThai}",
                $"PhongBan={ketQua.TenPhongBan}, CapBac={ketQua.CapBac}, ChucDanh={ketQua.ChucDanh}, TrangThai={ketQua.TrangThai}");

            return (true, "Cập nhật hồ sơ nhân sự thành công.", ketQua);
        }

        public (bool ThanhCong, string ThongBao, HoSoNhanSuDTO? DuLieu) ThuHoiTaiKhoanNhanSu(int maHs, int? nguoiThucHienId = null, string? lyDo = null)
        {
            // FR-02: Chỉ Admin có thẩm quyền thu hồi tài khoản đăng nhập
            if (!nguoiThucHienId.HasValue || !_nguoiDungDao.LaQuanTriNghiepVuCaoNhat(nguoiThucHienId))
                return (false, "Chỉ Giám đốc mới có thẩm quyền thu hồi tài khoản đăng nhập nghiệp vụ.", null);

            var cu = _dao.LayTheoMaHs(maHs);
            if (cu == null)
                return (false, $"Không tìm thấy hồ sơ nhân sự có mã ID = {maHs}.", null);

            if (!cu.DaCoTaiKhoan || !cu.MaNd.HasValue)
                return (false, $"Hồ sơ nhân sự '{cu.HoTen}' chưa được cấp tài khoản đăng nhập nên không thể thu hồi.", null);

            if (string.Equals(cu.TenVaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(cu.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase))
                return (false, "Không thể thu hồi tài khoản của Quản trị hệ thống (SystemAdmin).", null);

            var tkLienKet = _nguoiDungDao.LayTheoId(cu.MaNd.Value);
            if (tkLienKet != null && tkLienKet.LaTaiKhoanCoDinh)
                return (false, $"Không thể thu hồi tài khoản cố định '{tkLienKet.TenDangNhap}' ({tkLienKet.TenVaiTro}).", null);

            if (nguoiThucHienId.Value == cu.MaNd.Value)
                return (false, "Không thể tự thu hồi tài khoản của chính mình.", null);

            var ketQua = _dao.CapNhatTrangThaiDongBo(maHs, "Đã thu hồi", "Đã nghỉ việc");

            _nhatKyDao.GhiNhatKy(
                nguoiThucHienId,
                "THU_HOI_TAI_KHOAN",
                "ho_so_nhan_su",
                maHs.ToString(),
                $"Thu hồi tài khoản '{cu.TenDangNhap}' ({cu.HoTen})." + (string.IsNullOrWhiteSpace(lyDo) ? "" : $" Lý do: {lyDo.Trim()}"),
                $"TK={cu.TrangThaiTaiKhoan}, HS={cu.TrangThai}",
                "TK=Đã thu hồi, HS=Đã nghỉ việc");

            return (true, $"Đã thu hồi tài khoản của nhân sự '{cu.HoTen}'.", ketQua);
        }

        public (bool ThanhCong, string ThongBao, HoSoNhanSuDTO? DuLieu) KichHoatTaiKhoanNhanSu(int maHs, int? nguoiThucHienId = null, string? lyDo = null)
        {
            // FR-02: Chỉ Admin có thẩm quyền kích hoạt / mở khóa tài khoản đăng nhập
            if (!nguoiThucHienId.HasValue || !_nguoiDungDao.LaQuanTriNghiepVuCaoNhat(nguoiThucHienId))
                return (false, "Chỉ Giám đốc mới có thẩm quyền khôi phục/kích hoạt tài khoản đăng nhập nghiệp vụ.", null);

            var cu = _dao.LayTheoMaHs(maHs);
            if (cu == null)
                return (false, $"Không tìm thấy hồ sơ nhân sự có mã ID = {maHs}.", null);

            if (!cu.DaCoTaiKhoan || !cu.MaNd.HasValue)
                return (false, $"Hồ sơ nhân sự '{cu.HoTen}' chưa được cấp tài khoản đăng nhập. Vui lòng cấp tài khoản tại trang Quản lý Tài khoản.", null);

            var ketQua = _dao.CapNhatTrangThaiDongBo(maHs, "Hoạt động", "Đang làm việc");

            _nhatKyDao.GhiNhatKy(
                nguoiThucHienId,
                "KICH_HOAT_TAI_KHOAN",
                "ho_so_nhan_su",
                maHs.ToString(),
                $"Khôi phục/kích hoạt tài khoản '{cu.TenDangNhap}' ({cu.HoTen})." + (string.IsNullOrWhiteSpace(lyDo) ? "" : $" Ghi chú: {lyDo.Trim()}"),
                $"TK={cu.TrangThaiTaiKhoan}, HS={cu.TrangThai}",
                "TK=Hoạt động, HS=Đang làm việc");

            return (true, $"Đã kích hoạt lại tài khoản của nhân sự '{cu.HoTen}'.", ketQua);
        }

        // ============================================================
        // PHẦN 3: HỒ SƠ TỰ KHAI (NHÁP -> CHỜ DUYỆT -> CHÍNH THỨC / TỪ CHỐI) & CV
        // ============================================================

        public List<HoSoNhanSuDTO> LayDanhSachTheoTrangThaiDuyet(int? maPhongBan = null, string? trangThaiDuyet = null)
        {
            return _dao.LayDanhSachTheoTrangThaiDuyet(maPhongBan, trangThaiDuyet);
        }

        public List<NhanSuTheoDoiCongTrinhDTO> LayDanhSachTheoDoiCongTrinh(
            int? maPhongBan = null,
            string? maCt = null,
            string? tuKhoa = null,
            bool chiDangThamGia = false)
        {
            return _dao.LayDanhSachTheoDoiCongTrinh(maPhongBan, maCt, tuKhoa, chiDangThamGia);
        }

        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, Dictionary<string, string[]>? FieldErrors, HoSoNhanSuDTO? DuLieu)
            TuKhaiHoSo(int userId, TuKhaiHoSoDTO dto)
        {
            var hs = _dao.LayTheoMaNd(userId);
            if (hs == null)
                return (false, 404, "PROFILE_NOT_FOUND", "Tài khoản của bạn chưa có hồ sơ nhân sự để tự khai.", null, null);

            if (hs.TrangThaiDuyet != "Nháp" && hs.TrangThaiDuyet != "Từ chối")
            {
                return (
                    false,
                    400,
                    "INVALID_PROFILE_STATE",
                    $"Hồ sơ đang ở trạng thái '{hs.TrangThaiDuyet}', không thể tự chỉnh sửa. Chỉ có thể sửa khi hồ sơ ở trạng thái 'Nháp' hoặc 'Từ chối'.",
                    null,
                    null);
            }

            var fieldErrors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(dto.HoTen))
                fieldErrors["hoTen"] = new[] { "Họ và tên không được để trống." };
            if (!string.IsNullOrWhiteSpace(dto.GioiTinh) && !GioiTinhHopLe.Contains(dto.GioiTinh.Trim()))
                fieldErrors["gioiTinh"] = new[] { "Giới tính chỉ chấp nhận: 'Nam', 'Nữ', 'Khác'." };
            if (!string.IsNullOrWhiteSpace(dto.EmailCaNhan) && !LaEmailHopLe(dto.EmailCaNhan))
                fieldErrors["emailCaNhan"] = new[] { "Email cá nhân không đúng định dạng." };
            if (!string.IsNullOrWhiteSpace(dto.SoCccd) && _dao.KiemTraTrungCccd(dto.SoCccd, boQuaMaHs: hs.MaHs))
                fieldErrors["soCccd"] = new[] { $"Số CCCD '{dto.SoCccd.Trim()}' đã được đăng ký ở hồ sơ khác." };

            if (fieldErrors.Count > 0)
                return (false, 400, "VALIDATION_ERROR", "Thông tin tự khai hồ sơ chưa hợp lệ.", fieldErrors, null);

            var ketQua = _dao.CapNhatTuKhai(hs.MaHs, dto);

            _nhatKyDao.GhiNhatKy(
                userId,
                "TU_KHAI_HO_SO",
                "ho_so_nhan_su",
                hs.MaHs.ToString(),
                $"Nhân sự '{hs.TenDangNhap}' ({dto.HoTen.Trim()}) tự cập nhật thông tin hồ sơ cá nhân (trạng thái: {hs.TrangThaiDuyet}).",
                null,
                $"SDT={dto.SoDienThoai}, TrinhDo={dto.TrinhDoChuyenMon}");

            return (true, 200, null, "Đã lưu thông tin tự khai hồ sơ thành công.", null, ketQua);
        }

        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, string? DuongDanCvCu, HoSoNhanSuDTO? DuLieu)
            LuuDuongDanCvTuKhai(int userId, string duongDanCvMoi)
        {
            var hs = _dao.LayTheoMaNd(userId);
            if (hs == null)
                return (false, 404, "PROFILE_NOT_FOUND", "Tài khoản của bạn chưa có hồ sơ nhân sự.", null, null);

            if (hs.TrangThaiDuyet != "Nháp" && hs.TrangThaiDuyet != "Từ chối")
            {
                return (
                    false,
                    400,
                    "INVALID_PROFILE_STATE",
                    $"Không thể tải lên CV mới khi hồ sơ đang ở trạng thái '{hs.TrangThaiDuyet}'.",
                    null,
                    null);
            }

            string? cvCu = hs.DuongDanCv;
            var ketQua = _dao.CapNhatDuongDanCv(hs.MaHs, duongDanCvMoi);

            _nhatKyDao.GhiNhatKy(
                userId,
                "UPLOAD_CV_HO_SO",
                "ho_so_nhan_su",
                hs.MaHs.ToString(),
                $"Nhân sự '{hs.TenDangNhap}' tải lên tệp CV mới cho hồ sơ {hs.MaNhanVien}.",
                cvCu,
                duongDanCvMoi);

            return (true, 200, null, "Tải lên CV (PDF/DOCX) thành công.", cvCu, ketQua);
        }

        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, Dictionary<string, string[]>? FieldErrors, HoSoNhanSuDTO? DuLieu)
            GuiYeuCauPheDuyet(int userId)
        {
            var hs = _dao.LayTheoMaNd(userId);
            if (hs == null)
                return (false, 404, "PROFILE_NOT_FOUND", "Tài khoản của bạn chưa có hồ sơ nhân sự.", null, null);

            if (hs.TrangThaiDuyet != "Nháp" && hs.TrangThaiDuyet != "Từ chối")
            {
                return (
                    false,
                    400,
                    "INVALID_PROFILE_STATE",
                    $"Hồ sơ đang ở trạng thái '{hs.TrangThaiDuyet}', không thể gửi duyệt lại.",
                    null,
                    null);
            }

            // Kiểm tra điều kiện đủ trước khi chuyển Nháp/Từ chối -> Chờ duyệt
            var fieldErrors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(hs.HoTen))
                fieldErrors["hoTen"] = new[] { "Vui lòng cập nhật Họ và tên." };
            if (string.IsNullOrWhiteSpace(hs.SoDienThoai))
                fieldErrors["soDienThoai"] = new[] { "Vui lòng cập nhật Số điện thoại." };
            if (string.IsNullOrWhiteSpace(hs.SoCccd))
                fieldErrors["soCccd"] = new[] { "Vui lòng cập nhật Số CCCD." };
            if (string.IsNullOrWhiteSpace(hs.DiaChi))
                fieldErrors["diaChi"] = new[] { "Vui lòng cập nhật Địa chỉ liên hệ." };
            if (string.IsNullOrWhiteSpace(hs.TrinhDoChuyenMon))
                fieldErrors["trinhDoChuyenMon"] = new[] { "Vui lòng cập nhật Trình độ chuyên môn." };
            if (string.IsNullOrWhiteSpace(hs.DuongDanCv))
                fieldErrors["cvFile"] = new[] { "Vui lòng tải lên tệp CV (PDF hoặc DOCX) trước khi gửi phê duyệt." };

            if (fieldErrors.Count > 0)
            {
                return (
                    false,
                    400,
                    "INCOMPLETE_PROFILE",
                    "Hồ sơ chưa đầy đủ thông tin bắt buộc hoặc chưa tải lên CV (PDF/DOCX). Vui lòng hoàn thiện trước khi gửi phê duyệt.",
                    fieldErrors,
                    null);
            }

            string trangThaiCu = hs.TrangThaiDuyet;
            var ketQua = _dao.ChuyenTrangThaiGuiDuyet(hs.MaHs);

            _nhatKyDao.GhiNhatKy(
                userId,
                "GUI_DUYET_HO_SO",
                "ho_so_nhan_su",
                hs.MaHs.ToString(),
                $"Nhân sự '{hs.TenDangNhap}' ({hs.HoTen}) gửi yêu cầu phê duyệt hồ sơ {hs.MaNhanVien}.",
                $"TrangThaiDuyet={trangThaiCu}",
                "TrangThaiDuyet=Chờ duyệt");

            return (true, 200, null, "Đã gửi yêu cầu phê duyệt hồ sơ thành công! Hồ sơ của bạn đang chuyển sang trạng thái 'Chờ duyệt'.", null, ketQua);
        }

        public List<HoSoNhanSuDTO> LayDanhSachTrinhDuyetTchc(string? trangThaiDuyet = null)
        {
            return _dao.LayDanhSachTrinhDuyetTchc(trangThaiDuyet);
        }

        // Phần 3 (V3) — Bước 2: Trưởng phòng Tổ chức – Hành chính lập hồ sơ (lý lịch) trình Giám đốc duyệt
        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, Dictionary<string, string[]>? FieldErrors, HoSoNhanSuDTO? DuLieu)
            LapHoSoTrinhGiamDoc(LapHoSoTrinhDuyetDTO dto, int nguoiLapId, string callerRole, string callerMaCodePb)
        {
            bool laGiamDoc = string.Equals(callerRole, "GiamDoc", StringComparison.OrdinalIgnoreCase);
            bool laTruongPhongTchc = string.Equals(callerRole, "Manager", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(callerMaCodePb, "PTCHC", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(callerMaCodePb, "PNS", StringComparison.OrdinalIgnoreCase));

            if (!laGiamDoc && !laTruongPhongTchc)
            {
                return (
                    false,
                    403,
                    "FORBIDDEN_TCHC_MANAGER_ONLY",
                    "Chỉ Trưởng phòng Tổ chức – Hành chính (PTCHC) mới có quyền lập hồ sơ nhân sự trình Giám đốc phê duyệt.",
                    null,
                    null);
            }

            var fieldErrors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(dto.HoTen))
                fieldErrors["hoTen"] = new[] { "Họ tên nhân sự không được để trống." };
            if (string.IsNullOrWhiteSpace(dto.EmailCaNhan) || !LaEmailHopLe(dto.EmailCaNhan))
                fieldErrors["emailCaNhan"] = new[] { "Email nhận thông tin tài khoản không hợp lệ." };
            if (dto.MaPhongBan <= 0 || !_phongBanDao.KiemTraTonTaiId(dto.MaPhongBan))
                fieldErrors["maPhongBan"] = new[] { "Vui lòng chọn phòng ban hợp lệ." };
            if (string.IsNullOrWhiteSpace(dto.ViTriViecLam))
                fieldErrors["viTriViecLam"] = new[] { "Vị trí việc làm không được để trống." };
            if (dto.VaiTroDeXuat != 4 && dto.VaiTroDeXuat != 5)
                fieldErrors["vaiTroDeXuat"] = new[] { "Vai trò đề xuất chỉ được chọn Trưởng phòng (4) hoặc Nhân viên (5)." };

            if (!string.IsNullOrWhiteSpace(dto.MaNhanVien) && _dao.KiemTraTrungMaNhanVien(dto.MaNhanVien))
                fieldErrors["maNhanVien"] = new[] { $"Mã nhân viên '{dto.MaNhanVien.Trim().ToUpper()}' đã tồn tại." };
            if (!string.IsNullOrWhiteSpace(dto.SoCccd) && _dao.KiemTraTrungCccd(dto.SoCccd))
                fieldErrors["soCccd"] = new[] { $"Số CCCD '{dto.SoCccd.Trim()}' đã tồn tại trong hệ thống." };

            if (!string.IsNullOrWhiteSpace(dto.EmailCaNhan) && LaEmailHopLe(dto.EmailCaNhan))
            {
                var trungEmail = _dao.TimHoSoTheoEmail(dto.EmailCaNhan);
                if (trungEmail != null)
                    fieldErrors["emailCaNhan"] = new[] { $"Email '{dto.EmailCaNhan.Trim()}' đã thuộc về hồ sơ [{trungEmail.MaNhanVien}] {trungEmail.HoTen}." };
            }

            if (fieldErrors.Count > 0)
                return (false, 400, "VALIDATION_ERROR", "Thông tin hồ sơ nhân sự trình duyệt chưa hợp lệ.", fieldErrors, null);

            var ketQua = _dao.LapHoSoTrinhGiamDoc(dto, nguoiLapId);
            string tenVaiTroDeXuat = dto.VaiTroDeXuat == 4 ? "Trưởng phòng" : "Nhân viên";

            _nhatKyDao.GhiNhatKy(
                nguoiLapId,
                "TCHC_LAP_HO_SO_TRINH_DUYET",
                "ho_so_nhan_su",
                ketQua.MaHs.ToString(),
                $"Phòng TC–HC lập hồ sơ {ketQua.MaNhanVien} ({ketQua.HoTen}) — Phòng: {ketQua.TenPhongBan}, Vị trí: {ketQua.ViTriViecLam}, Vai trò đề xuất: {tenVaiTroDeXuat} (Trạng thái: {ketQua.TrangThaiDuyet}).",
                null,
                $"TrangThaiDuyet={ketQua.TrangThaiDuyet}, VaiTroDeXuat={tenVaiTroDeXuat}");

            string msg = dto.GuiDuyetNgay
                ? $"Đã lập hồ sơ '{ketQua.HoTen}' ({ketQua.MaNhanVien}) và gửi Giám đốc phê duyệt thành công!"
                : $"Đã lưu nháp hồ sơ '{ketQua.HoTen}' ({ketQua.MaNhanVien}). Bạn có thể bấm 'Gửi Giám đốc duyệt' khi hoàn tất.";

            return (true, 200, null, msg, null, ketQua);
        }

        // Phần 3 (V3) — Bước 2b: Trưởng phòng TC–HC gửi hồ sơ ('Nháp' / 'Từ chối') lên Giám đốc duyệt
        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, HoSoNhanSuDTO? DuLieu)
            GuiHoSoTrinhGiamDoc(int maHs, int nguoiLapId, string callerRole, string callerMaCodePb)
        {
            bool laGiamDoc = string.Equals(callerRole, "GiamDoc", StringComparison.OrdinalIgnoreCase);
            bool laTruongPhongTchc = string.Equals(callerRole, "Manager", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(callerMaCodePb, "PTCHC", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(callerMaCodePb, "PNS", StringComparison.OrdinalIgnoreCase));

            if (!laGiamDoc && !laTruongPhongTchc)
                return (false, 403, "FORBIDDEN_TCHC_MANAGER_ONLY", "Chỉ Trưởng phòng Tổ chức – Hành chính mới có quyền gửi hồ sơ trình Giám đốc phê duyệt.", null);

            var hs = _dao.LayTheoMaHs(maHs);
            if (hs == null)
                return (false, 404, "NOT_FOUND", $"Không tìm thấy hồ sơ nhân sự có mã ID = {maHs}.", null);

            if (hs.DaCoTaiKhoan)
                return (false, 400, "ACCOUNT_ALREADY_ISSUED", "Hồ sơ này đã được cấp tài khoản.", null);

            if (hs.TrangThaiDuyet != "Nháp" && hs.TrangThaiDuyet != "Từ chối")
                return (false, 400, "INVALID_PROFILE_STATE", $"Chỉ có thể gửi Giám đốc duyệt khi hồ sơ ở trạng thái 'Nháp' hoặc 'Từ chối' (hiện tại: '{hs.TrangThaiDuyet}').", null);

            string cu = hs.TrangThaiDuyet;
            var ketQua = _dao.ChuyenTrangThaiTrinhGiamDoc(maHs);

            _nhatKyDao.GhiNhatKy(
                nguoiLapId,
                "TCHC_GUI_GIAM_DOC_DUYET",
                "ho_so_nhan_su",
                maHs.ToString(),
                $"Trưởng phòng TC–HC gửi hồ sơ {hs.MaNhanVien} ({hs.HoTen}) trình Giám đốc phê duyệt.",
                $"TrangThaiDuyet={cu}",
                "TrangThaiDuyet=Chờ Giám đốc duyệt");

            return (true, 200, null, $"Đã gửi hồ sơ '{hs.HoTen}' ({hs.MaNhanVien}) lên Giám đốc phê duyệt.", ketQua);
        }

        // Phần 3 (V3) — Bước 4: Phòng TC–HC cấp tài khoản + gán vai trò từ hồ sơ ĐÃ ĐƯỢC GIÁM ĐỐC DUYỆT
        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, Dictionary<string, string[]>? FieldErrors, HoSoNhanSuDTO? DuLieu, string? MatKhauTam)
            TchcCapTaiKhoanTuHoSoDaDuyet(TchcCapTaiKhoanDTO dto, int nguoiCapId, string callerRole, string callerMaCodePb)
        {
            bool laGiamDoc = string.Equals(callerRole, "GiamDoc", StringComparison.OrdinalIgnoreCase);
            bool laPhongTchc = string.Equals(callerMaCodePb, "PTCHC", StringComparison.OrdinalIgnoreCase)
                || string.Equals(callerMaCodePb, "PNS", StringComparison.OrdinalIgnoreCase);

            if (!laGiamDoc && !laPhongTchc)
            {
                return (
                    false,
                    403,
                    "FORBIDDEN_TCHC_ONLY",
                    "Chỉ Phòng Tổ chức – Hành chính (PTCHC) mới có quyền cấp tài khoản người dùng từ hồ sơ đã được Giám đốc phê duyệt.",
                    null,
                    null,
                    null);
            }

            if (dto == null || dto.MaHs <= 0)
                return (false, 400, "VALIDATION_ERROR", "Vui lòng chọn hồ sơ nhân sự hợp lệ cần cấp tài khoản.", null, null, null);

            var hs = _dao.LayTheoMaHs(dto.MaHs);
            if (hs == null)
                return (false, 404, "NOT_FOUND", $"Không tìm thấy hồ sơ nhân sự có mã ID = {dto.MaHs}.", null, null, null);

            if (hs.DaCoTaiKhoan)
                return (false, 409, "ACCOUNT_ALREADY_ISSUED", $"Hồ sơ '{hs.HoTen}' ({hs.MaNhanVien}) đã được cấp tài khoản '{hs.TenDangNhap}' trước đó.", null, null, null);

            // RÀNG BUỘC CỐT LÕI BƯỚC 4: Tuyệt đối KHÔNG cho cấp tài khoản nếu Giám đốc chưa phê duyệt!
            if (!string.Equals(hs.TrangThaiDuyet, "Đã duyệt - Chờ cấp TK", StringComparison.OrdinalIgnoreCase))
            {
                return (
                    false,
                    400,
                    "PROFILE_NOT_APPROVED_BY_DIRECTOR",
                    $"Không thể cấp tài khoản! Hồ sơ '{hs.HoTen}' hiện đang ở trạng thái '{hs.TrangThaiDuyet}'. Bắt buộc phải được Giám đốc phê duyệt ('Đã duyệt - Chờ cấp TK') trước khi Phòng TC–HC cấp tài khoản.",
                    null,
                    null,
                    null);
            }

            int maVaiTroChon = (dto.MaVaiTro.HasValue && dto.MaVaiTro.Value > 0)
                ? dto.MaVaiTro.Value
                : (hs.VaiTroDeXuat ?? 5);

            // Chặn leo thang quyền: không bao giờ được cấp SystemAdmin (1) hoặc GiamDoc (6)
            if (maVaiTroChon != 4 && maVaiTroChon != 5)
            {
                return (
                    false,
                    403,
                    "FORBIDDEN_ROLE_ESCALATION",
                    "Phòng Tổ chức – Hành chính chỉ được gán vai trò Trưởng phòng (4) hoặc Nhân viên (5), tuyệt đối không được cấp quyền SystemAdmin hoặc Giám đốc.",
                    new Dictionary<string, string[]> { ["maVaiTro"] = new[] { "Chỉ chấp nhận vai trò Trưởng phòng (4) hoặc Nhân viên (5)." } },
                    null,
                    null);
            }

            string emailCap = string.IsNullOrWhiteSpace(dto.Email) ? (hs.EmailCaNhan ?? string.Empty).Trim() : dto.Email.Trim();
            var fieldErrors = new Dictionary<string, string[]>();

            if (string.IsNullOrWhiteSpace(dto.TenDangNhap) || dto.TenDangNhap.Trim().Length < 3)
                fieldErrors["tenDangNhap"] = new[] { "Tên đăng nhập phải có ít nhất 3 ký tự." };
            if (string.IsNullOrWhiteSpace(emailCap) || !LaEmailHopLe(emailCap))
                fieldErrors["email"] = new[] { "Địa chỉ email cấp tài khoản không hợp lệ." };
            if (!string.IsNullOrWhiteSpace(dto.MatKhau) && dto.MatKhau.Trim().Length < 6)
                fieldErrors["matKhau"] = new[] { "Mật khẩu phải có ít nhất 6 ký tự (hoặc để trống để hệ thống tự sinh)." };

            if (fieldErrors.Count > 0)
                return (false, 400, "VALIDATION_ERROR", "Thông tin cấp tài khoản chưa hợp lệ.", fieldErrors, null, null);

            string username = dto.TenDangNhap.Trim();
            if (_nguoiDungDao.KiemTraTonTaiTenDangNhap(username))
                return (false, 409, "DUPLICATE_USERNAME", $"Tên đăng nhập '{username}' đã tồn tại trong hệ thống.", new Dictionary<string, string[]> { ["tenDangNhap"] = new[] { "Tên đăng nhập đã tồn tại." } }, null, null);

            if (_nguoiDungDao.KiemTraTonTaiEmail(emailCap))
                return (false, 409, "DUPLICATE_EMAIL", $"Email '{emailCap}' đã được gắn cho một tài khoản khác.", new Dictionary<string, string[]> { ["email"] = new[] { "Email đã được sử dụng." } }, null, null);

            string matKhauGoc = string.IsNullOrWhiteSpace(dto.MatKhau)
                ? SinhMatKhauNgauNhien()
                : dto.MatKhau.Trim();

            var ketQua = _dao.CapTaiKhoanChoHoSoDaDuyet(hs.MaHs, username, emailCap, matKhauGoc, maVaiTroChon, nguoiCapId);
            if (ketQua == null)
                return (false, 400, "ISSUE_ACCOUNT_FAILED", "Không thể tạo tài khoản cho hồ sơ này.", null, null, null);

            string tenVaiTroHienThi = maVaiTroChon == 4 ? "Trưởng phòng" : "Nhân viên";
            _nhatKyDao.GhiNhatKy(
                nguoiCapId,
                "TCHC_CAP_TAI_KHOAN",
                "ho_so_nhan_su",
                hs.MaHs.ToString(),
                $"Phòng TC–HC cấp tài khoản '{username}' (Vai trò: {tenVaiTroHienThi}, Phòng: {ketQua.TenPhongBan}, Vị trí: {ketQua.ViTriViecLam}) từ hồ sơ đã được Giám đốc duyệt [{hs.MaNhanVien}].",
                "TrangThaiDuyet=Đã duyệt - Chờ cấp TK",
                $"TrangThaiDuyet=Đã cấp tài khoản, MaNd={ketQua.MaNd}, VaiTro={tenVaiTroHienThi}, MatKhau=PBKDF2_HASHED");

            return (
                true,
                200,
                null,
                $"Đã cấp tài khoản '{username}' ({tenVaiTroHienThi} — {ketQua.TenPhongBan}) cho '{ketQua.HoTen}' thành công!",
                null,
                ketQua,
                matKhauGoc);
        }

        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, HoSoNhanSuDTO? DuLieu)
            PheDuyetHoSo(int maHs, int nguoiDuyetId, string nguoiDuyetRole, int? nguoiDuyetMaPb, string nguoiDuyetMaCodePb, string? ghiChu = null)
        {
            var check = KiemTraQuyenDuyetHoSo(maHs, nguoiDuyetId, nguoiDuyetRole, nguoiDuyetMaPb, nguoiDuyetMaCodePb);
            if (!check.HopLe || check.HoSo == null)
                return (false, check.HttpStatus, check.ErrorCode, check.ThongBao, null);

            var hs = check.HoSo;
            bool laLuongTchc = string.Equals(hs.TrangThaiDuyet, "Chờ Giám đốc duyệt", StringComparison.OrdinalIgnoreCase);
            string trangThaiDich = laLuongTchc ? "Đã duyệt - Chờ cấp TK" : "Chính thức";
            var ketQua = _dao.PheDuyetHoSo(maHs, nguoiDuyetId, ghiChu, trangThaiDich);

            _nhatKyDao.GhiNhatKy(
                nguoiDuyetId,
                laLuongTchc ? "GIAM_DOC_DUYET_HO_SO_TCHC" : "PHE_DUYET_HO_SO",
                "ho_so_nhan_su",
                maHs.ToString(),
                laLuongTchc
                    ? $"Giám đốc phê duyệt hồ sơ {hs.MaNhanVien} ({hs.HoTen}, Phòng: {hs.TenPhongBan}, Vị trí: {hs.ViTriViecLam}) — chuyển Phòng TC–HC cấp tài khoản."
                    : $"{nguoiDuyetRole} phê duyệt hồ sơ {hs.MaNhanVien} ({hs.HoTen}) chuyển sang trạng thái 'Chính thức'.",
                $"TrangThaiDuyet={hs.TrangThaiDuyet}",
                $"TrangThaiDuyet={trangThaiDich}");

            string msg = laLuongTchc
                ? $"Giám đốc đã phê duyệt hồ sơ '{hs.HoTen}' ({hs.MaNhanVien}). Hồ sơ đã chuyển sang trạng thái 'Đã duyệt - Chờ cấp TK' để Phòng Tổ chức – Hành chính cấp tài khoản."
                : $"Đã phê duyệt hồ sơ '{hs.HoTen}' ({hs.MaNhanVien}) sang trạng thái 'Chính thức'.";

            return (true, 200, null, msg, ketQua);
        }

        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, Dictionary<string, string[]>? FieldErrors, HoSoNhanSuDTO? DuLieu)
            TuChoiHoSo(int maHs, int nguoiDuyetId, string nguoiDuyetRole, int? nguoiDuyetMaPb, string nguoiDuyetMaCodePb, string? lyDoTuChoi)
        {
            if (string.IsNullOrWhiteSpace(lyDoTuChoi) || lyDoTuChoi.Trim().Length < 5)
            {
                return (
                    false,
                    400,
                    "VALIDATION_ERROR",
                    "Vui lòng nhập lý do từ chối cụ thể (ít nhất 5 ký tự) để nhân sự biết cần chỉnh sửa nội dung gì.",
                    new Dictionary<string, string[]> { ["lyDoTuChoi"] = new[] { "Lý do từ chối không được để trống (tối thiểu 5 ký tự)." } },
                    null);
            }

            var check = KiemTraQuyenDuyetHoSo(maHs, nguoiDuyetId, nguoiDuyetRole, nguoiDuyetMaPb, nguoiDuyetMaCodePb);
            if (!check.HopLe || check.HoSo == null)
                return (false, check.HttpStatus, check.ErrorCode, check.ThongBao, null, null);

            var hs = check.HoSo;
            var ketQua = _dao.TuChoiHoSo(maHs, nguoiDuyetId, lyDoTuChoi.Trim());

            _nhatKyDao.GhiNhatKy(
                nguoiDuyetId,
                "TU_CHOI_HO_SO",
                "ho_so_nhan_su",
                maHs.ToString(),
                $"{nguoiDuyetRole} từ chối hồ sơ {hs.MaNhanVien} ({hs.HoTen}). Lý do: {lyDoTuChoi.Trim()}",
                "TrangThaiDuyet=Chờ duyệt",
                $"TrangThaiDuyet=Từ chối, LyDo={lyDoTuChoi.Trim()}");

            return (true, 200, null, $"Đã từ chối hồ sơ '{hs.HoTen}' ({hs.MaNhanVien}) kèm lý do để nhân sự chỉnh sửa và gửi lại.", null, ketQua);
        }

        private (bool HopLe, int HttpStatus, string? ErrorCode, string ThongBao, HoSoNhanSuDTO? HoSo)
            KiemTraQuyenDuyetHoSo(int maHs, int nguoiDuyetId, string nguoiDuyetRole, int? nguoiDuyetMaPb, string nguoiDuyetMaCodePb)
        {
            var hs = _dao.LayTheoMaHs(maHs);
            if (hs == null)
                return (false, 404, "NOT_FOUND", $"Không tìm thấy hồ sơ nhân sự có mã ID = {maHs}.", null);

            if (hs.MaNd.HasValue && hs.MaNd.Value == nguoiDuyetId)
                return (false, 403, "SELF_APPROVAL_FORBIDDEN", "Bạn không thể tự phê duyệt hoặc từ chối hồ sơ của chính mình.", null);

            bool laGiamDoc = string.Equals(nguoiDuyetRole, "GiamDoc", StringComparison.OrdinalIgnoreCase);
            bool laManager = string.Equals(nguoiDuyetRole, "Manager", StringComparison.OrdinalIgnoreCase);

            if (!laGiamDoc && !laManager)
                return (false, 403, "FORBIDDEN", "Chỉ Giám đốc hoặc Manager mới có quyền phê duyệt hồ sơ nhân sự.", null);

            bool laChoGiamDocDuyet = string.Equals(hs.TrangThaiDuyet, "Chờ Giám đốc duyệt", StringComparison.OrdinalIgnoreCase);
            bool laChoDuyetTuKhai = string.Equals(hs.TrangThaiDuyet, "Chờ duyệt", StringComparison.OrdinalIgnoreCase);

            if (!laChoGiamDocDuyet && !laChoDuyetTuKhai)
            {
                return (false, 400, "INVALID_PROFILE_STATE", $"Chỉ có thể phê duyệt/từ chối hồ sơ đang ở trạng thái 'Chờ Giám đốc duyệt' hoặc 'Chờ duyệt' (hiện tại: '{hs.TrangThaiDuyet}').", null);
            }

            if (laChoGiamDocDuyet && !laGiamDoc)
            {
                return (false, 403, "FORBIDDEN_DIRECTOR_ONLY", "Hồ sơ do Phòng Tổ chức – Hành chính trình lên chỉ do Giám đốc phê duyệt hoặc từ chối.", null);
            }

            if (laManager)
            {
                if (string.Equals(hs.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(hs.TenVaiTro, "GiamDoc", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, 403, "FORBIDDEN_ROLE_HIERARCHY", "Chỉ Giám đốc mới có thẩm quyền phê duyệt hồ sơ của Manager / Trưởng phòng.", null);
                }

                bool laTchc = string.Equals(nguoiDuyetMaCodePb, "PTCHC", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(nguoiDuyetMaCodePb, "PNS", StringComparison.OrdinalIgnoreCase);
                if (!laTchc && hs.MaPhongBan != nguoiDuyetMaPb)
                {
                    return (false, 403, "OUT_OF_DEPARTMENT_SCOPE", "Vi phạm phạm vi phòng ban (Data Scope): Trưởng phòng chỉ được phê duyệt hồ sơ nhân viên thuộc đúng phòng ban mình quản lý.", null);
                }
            }

            return (true, 200, null, string.Empty, hs);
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

            // Xáo trộn vị trí các ký tự
            for (int i = chars.Length - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }

            return new string(chars);
        }
    }
}
