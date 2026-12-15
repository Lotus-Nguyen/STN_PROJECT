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
            if (!dto.NguoiTaoId.HasValue || !_nguoiDungDao.LaAdmin(dto.NguoiTaoId))
                return (false, "Chỉ Quản trị hệ thống (Admin) mới có thẩm quyền tạo tài khoản đăng nhập (FR-02). Manager vui lòng dùng chức năng lập hồ sơ nhân sự (POST /api/NhanSu/ho-so).", null, null);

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
            if (!nguoiThucHienId.HasValue || !_nguoiDungDao.LaAdmin(nguoiThucHienId))
                return (false, "Chỉ Quản trị hệ thống (Admin) mới có thẩm quyền thu hồi tài khoản đăng nhập (FR-02).", null);

            var cu = _dao.LayTheoMaHs(maHs);
            if (cu == null)
                return (false, $"Không tìm thấy hồ sơ nhân sự có mã ID = {maHs}.", null);

            if (!cu.DaCoTaiKhoan || !cu.MaNd.HasValue)
                return (false, $"Hồ sơ nhân sự '{cu.HoTen}' chưa được cấp tài khoản đăng nhập nên không thể thu hồi.", null);

            if (string.Equals(cu.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase))
                return (false, "Không thể thu hồi tài khoản của Quản trị hệ thống (Admin).", null);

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
            if (!nguoiThucHienId.HasValue || !_nguoiDungDao.LaAdmin(nguoiThucHienId))
                return (false, "Chỉ Quản trị hệ thống (Admin) mới có thẩm quyền khôi phục/kích hoạt tài khoản đăng nhập (FR-02).", null);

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
