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

        private static readonly HashSet<string> CapBacHopLe = new()
        {
            "Ban Giám đốc", "Trưởng phòng", "Phó phòng", "Nhân viên"
        };

        public NguoiDungBUS(
            NguoiDungDAO dao,
            NhatKyHeThongDAO nhatKyDao,
            PhongBanDAO phongBanDao)
        {
            _dao = dao;
            _nhatKyDao = nhatKyDao;
            _phongBanDao = phongBanDao;
        }

        public (bool ThanhCong, string ThongBao, NguoiDungResponseDTO? DuLieu) DangNhap(LoginRequestDTO req)
        {
            if (string.IsNullOrWhiteSpace(req.TenDangNhap) || string.IsNullOrWhiteSpace(req.MatKhau))
                return (false, "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.", null);

            var (user, lyDoTuChoi) = _dao.KiemTraDangNhap(req.TenDangNhap.Trim(), req.MatKhau);
            if (user == null)
                return (false, lyDoTuChoi ?? "Sai tên đăng nhập hoặc mật khẩu.", null);

            _nhatKyDao.GhiNhatKy(
                user.MaNd,
                "DANG_NHAP",
                "nguoi_dung",
                user.MaNd.ToString(),
                $"Tài khoản '{user.TenDangNhap}' ({user.TenVaiTro}) đăng nhập hệ thống.");

            return (true, "Đăng nhập thành công.", user);
        }

        public List<NguoiDungResponseDTO> LayDanhSach()
        {
            return _dao.LayDanhSach();
        }

        public NguoiDungResponseDTO? LayTheoId(int maNd)
        {
            return _dao.LayTheoId(maNd);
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

        // Luồng Admin: Tạo tài khoản Manager mới + hồ sơ nhân sự đi kèm
        public (bool ThanhCong, string ThongBao, NguoiDungResponseDTO? DuLieu, string? MatKhauTam) TaoTaiKhoanManager(TaoTaiKhoanManagerDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.HoTen) || string.IsNullOrWhiteSpace(dto.TenDangNhap))
                return (false, "Họ tên và tên đăng nhập không được để trống.", null, null);

            if (string.IsNullOrWhiteSpace(dto.Email) || !LaEmailHopLe(dto.Email))
                return (false, "Email không hợp lệ.", null, null);

            if (_dao.KiemTraTonTaiTenDangNhap(dto.TenDangNhap.Trim()))
                return (false, $"Tên đăng nhập '{dto.TenDangNhap.Trim()}' đã tồn tại.", null, null);

            if (_dao.KiemTraTonTaiEmail(dto.Email.Trim()))
                return (false, $"Email '{dto.Email.Trim()}' đã được sử dụng.", null, null);

            if (dto.MaPhongBan.HasValue && !_phongBanDao.KiemTraTonTaiId(dto.MaPhongBan.Value))
                return (false, $"Phòng ban có mã '{dto.MaPhongBan.Value}' không tồn tại.", null, null);

            if (!string.IsNullOrWhiteSpace(dto.MaNhanVien) && _dao.KiemTraTrungMaNhanVien(dto.MaNhanVien))
                return (false, $"Mã nhân viên '{dto.MaNhanVien.Trim().ToUpper()}' đã tồn tại.", null, null);

            if (!string.IsNullOrWhiteSpace(dto.CapBac) && !CapBacHopLe.Contains(dto.CapBac.Trim()))
                return (false, "Cấp bậc chỉ nhận: 'Ban Giám đốc', 'Trưởng phòng', 'Phó phòng', 'Nhân viên'.", null, null);

            var maVaiTroManager = _dao.LayMaVaiTroTheoTen("Manager");
            if (!maVaiTroManager.HasValue)
                return (false, "Không tìm thấy vai trò 'Manager' trong cơ sở dữ liệu.", null, null);

            string matKhauGoc = string.IsNullOrWhiteSpace(dto.MatKhau)
                ? SinhMatKhauNgauNhien()
                : dto.MatKhau.Trim();

            if (matKhauGoc.Length < 6)
                return (false, "Mật khẩu phải có ít nhất 6 ký tự.", null, null);

            var ketQua = _dao.TaoTaiKhoanManager(dto, maVaiTroManager.Value, matKhauGoc);

            _nhatKyDao.GhiNhatKy(
                dto.NguoiThucHienId,
                "TAO_TAI_KHOAN_MANAGER",
                "nguoi_dung",
                ketQua.MaNd.ToString(),
                $"Admin tạo tài khoản Manager '{ketQua.TenDangNhap}' ({ketQua.HoTen}).",
                null,
                $"VaiTro=Manager, PhongBan={ketQua.TenPhongBan}, CapBac={ketQua.CapBac}");

            return (true, "Tạo tài khoản Manager thành công.", ketQua, matKhauGoc);
        }

        // Luồng Admin: Cấp quyền Manager cho tài khoản hiện có
        public (bool ThanhCong, string ThongBao, NguoiDungResponseDTO? DuLieu) CapQuyenManager(
            int maNd,
            int? nguoiThucHienId = null,
            string? lyDo = null)
        {
            var user = _dao.LayTheoId(maNd);
            if (user == null)
                return (false, $"Không tìm thấy tài khoản có mã ID = {maNd}.", null);

            if (string.Equals(user.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase))
                return (false, "Không thể đổi vai trò của tài khoản Quản trị hệ thống (Admin) sang Manager.", null);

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
            if (nguoiThucHienId.HasValue && nguoiThucHienId.Value == maNd)
                return (false, "Quản trị viên không thể tự thu hồi quyền của chính mình.", null);

            var user = _dao.LayTheoId(maNd);
            if (user == null)
                return (false, $"Không tìm thấy tài khoản có mã ID = {maNd}.", null);

            if (string.Equals(user.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase))
                return (false, "Không thể thu hồi quyền của tài khoản Quản trị hệ thống (Admin).", null);

            if (!string.Equals(user.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase))
                return (false, $"Tài khoản '{user.TenDangNhap}' hiện không giữ quyền Manager (vai trò hiện tại: {user.TenVaiTro}).", null);

            int roleMoi;
            if (maVaiTroThayThe.HasValue && maVaiTroThayThe.Value > 0)
            {
                var tenRoleMoi = _dao.LayTenVaiTro(maVaiTroThayThe.Value);
                if (tenRoleMoi == null)
                    return (false, $"Mã vai trò thay thế '{maVaiTroThayThe.Value}' không tồn tại.", null);

                if (string.Equals(tenRoleMoi, "Admin", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(tenRoleMoi, "Manager", StringComparison.OrdinalIgnoreCase))
                    return (false, "Vai trò sau khi thu hồi quyền Manager không thể là Admin hoặc Manager.", null);

                roleMoi = maVaiTroThayThe.Value;
            }
            else
            {
                var defaultUserRole = _dao.LayMaVaiTroTheoTen("User")
                    ?? _dao.LayMaVaiTroTheoTen("PhongThiCong");
                if (!defaultUserRole.HasValue)
                    return (false, "Không tìm thấy vai trò nhân viên mặc định để chuyển đổi.", null);

                roleMoi = defaultUserRole.Value;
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
            if (dto.NguoiThucHienId.HasValue && dto.NguoiThucHienId.Value == maNd)
                return (false, "Quản trị viên không thể tự khóa hoặc thu hồi tài khoản của chính mình.", null);

            var user = _dao.LayTheoId(maNd);
            if (user == null)
                return (false, $"Không tìm thấy tài khoản có mã ID = {maNd}.", null);

            string? trangThaiChuan = ChuanHoaTrangThaiTaiKhoan(dto.TrangThai);
            if (trangThaiChuan == null)
                return (false, "Trạng thái không hợp lệ. Chỉ chấp nhận: 'Hoạt động', 'Tạm khóa' hoặc 'Đã thu hồi'.", null);

            if (string.Equals(user.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase) && trangThaiChuan != "Hoạt động")
                return (false, "Không thể khóa hoặc thu hồi tài khoản Quản trị hệ thống (Admin).", null);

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
