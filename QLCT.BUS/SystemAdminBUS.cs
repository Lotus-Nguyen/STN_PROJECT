using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using QLCT.DAO;
using QLCT.DTO;

namespace QLCT.BUS
{
    public class SystemAdminBUS
    {
        private readonly SystemAdminDAO _dao;
        private readonly NhatKyHeThongDAO _nhatKyDao;

        public SystemAdminBUS(SystemAdminDAO dao, NhatKyHeThongDAO nhatKyDao)
        {
            _dao = dao;
            _nhatKyDao = nhatKyDao;
        }

        public TrangThaiGiamDocDTO LayTrangThaiGiamDoc()
        {
            var gd = _dao.LayGiamDocCoDinh();
            return new TrangThaiGiamDocDTO
            {
                DaKhoiTao = gd != null,
                TaiKhoanGiamDoc = gd
            };
        }

        public (bool ThanhCong, string ThongBao, string? ErrorCode, Dictionary<string, string[]>? FieldErrors, TaiKhoanKyThuatDTO? DuLieu, string? MatKhauTam) KhoiTaoGiamDocCoDinh(
            KhoiTaoGiamDocDTO dto,
            int systemAdminId)
        {
            var fieldErrors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(dto.HoTen))
                fieldErrors["hoTen"] = new[] { "Họ tên Giám đốc không được để trống." };
            if (string.IsNullOrWhiteSpace(dto.TenDangNhap) || dto.TenDangNhap.Trim().Length < 3)
                fieldErrors["tenDangNhap"] = new[] { "Tên đăng nhập phải có ít nhất 3 ký tự." };
            if (string.IsNullOrWhiteSpace(dto.Email) || !Regex.IsMatch(dto.Email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                fieldErrors["email"] = new[] { "Email Giám đốc không hợp lệ." };
            if (!string.IsNullOrWhiteSpace(dto.MatKhau) && dto.MatKhau.Trim().Length < 6)
                fieldErrors["matKhau"] = new[] { "Mật khẩu phải có ít nhất 6 ký tự (hoặc bỏ trống để hệ thống tự sinh)." };

            if (fieldErrors.Count > 0)
                return (false, "Thông tin khởi tạo Giám đốc không hợp lệ.", "VALIDATION_ERROR", fieldErrors, null, null);

            var existingGd = _dao.LayGiamDocCoDinh();
            if (existingGd != null)
            {
                return (
                    false,
                    $"Tài khoản Giám đốc cố định đã được khởi tạo trước đó ('{existingGd.TenDangNhap}' - {existingGd.HoTen}). Không thể khởi tạo trùng hoặc thay thế.",
                    "DIRECTOR_ALREADY_INITIALIZED",
                    null,
                    existingGd,
                    null);
            }

            if (_dao.KiemTraTrungTenDangNhap(dto.TenDangNhap))
            {
                return (
                    false,
                    $"Tên đăng nhập '{dto.TenDangNhap.Trim()}' đã tồn tại trong hệ thống.",
                    "DUPLICATE_USERNAME",
                    new Dictionary<string, string[]> { ["tenDangNhap"] = new[] { "Tên đăng nhập đã được sử dụng." } },
                    null,
                    null);
            }

            if (_dao.KiemTraTrungEmail(dto.Email))
            {
                return (
                    false,
                    $"Email '{dto.Email.Trim()}' đã được sử dụng bởi tài khoản khác.",
                    "DUPLICATE_EMAIL",
                    new Dictionary<string, string[]> { ["email"] = new[] { "Email đã được sử dụng." } },
                    null,
                    null);
            }

            var maVaiTroGiamDoc = _dao.LayMaVaiTroGiamDoc();
            if (!maVaiTroGiamDoc.HasValue)
                return (false, "Không tìm thấy vai trò 'GiamDoc' trong cơ sở dữ liệu (cần chạy Migration V005).", "ROLE_NOT_FOUND", null, null, null);

            string matKhauGoc = string.IsNullOrWhiteSpace(dto.MatKhau)
                ? SinhMatKhauManh()
                : dto.MatKhau.Trim();

            var created = _dao.KhoiTaoGiamDocCoDinh(dto, maVaiTroGiamDoc.Value, matKhauGoc, systemAdminId);

            // Ghi nhật ký hệ thống — tuyệt đối KHÔNG lưu mật khẩu dạng rõ
            _nhatKyDao.GhiNhatKy(
                systemAdminId,
                "KHOI_TAO_GIAM_DOC",
                "nguoi_dung",
                created.MaNd.ToString(),
                $"SystemAdmin khởi tạo tài khoản Giám đốc cố định '{created.TenDangNhap}' ({created.HoTen}). Tài khoản này được bảo vệ cố định, không thể bị thu hồi.",
                null,
                $"VaiTro=GiamDoc, Email={created.Email}, LaTaiKhoanCoDinh=True, MatKhau=PBKDF2_HASHED");

            return (
                true,
                $"Khởi tạo tài khoản Giám đốc cố định '{created.TenDangNhap}' ({created.HoTen}) thành công. Mật khẩu đã được băm một chiều PBKDF2.",
                null,
                null,
                created,
                matKhauGoc);
        }

        public List<TaiKhoanKyThuatDTO> LayDanhSachTaiKhoanKyThuat()
        {
            return _dao.LayDanhSachTaiKhoanKyThuat();
        }

        public List<SystemErrorLogDTO> LayDanhSachErrorLog(
            string? mucDo = null,
            string? tuKhoa = null,
            int soLuong = 100,
            DateTime? tuNgay = null,
            DateTime? denNgay = null)
        {
            return _dao.LayDanhSachErrorLog(mucDo, tuKhoa, soLuong, tuNgay, denNgay);
        }

        private static string SinhMatKhauManh()
        {
            const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            const string lower = "abcdefghijkmnopqrstuvwxyz";
            const string digits = "23456789";
            const string special = "@#$!";
            const string all = upper + lower + digits + special;

            char[] chars = new char[12];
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
