using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using QLCT.DAO;

namespace QLCT.BUS
{
    public class PasswordResetBUS
    {
        private readonly PasswordResetDAO _dao;
        private readonly NhatKyHeThongDAO _nhatKyDao;

        public PasswordResetBUS(PasswordResetDAO dao, NhatKyHeThongDAO nhatKyDao)
        {
            _dao = dao;
            _nhatKyDao = nhatKyDao;
        }

        public (bool HopLe, string ThongBao, Dictionary<string, string[]>? FieldErrors, bool CoTaiKhoan, int MaNd, string HoTen, string TenDangNhap, string Email, string RawToken, DateTime NgayHetHan)
            YeuCauQuenMatKhau(string? email, string? ipAddress, int expireMinutes = 15)
        {
            if (string.IsNullOrWhiteSpace(email) || !Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                return (
                    false,
                    "Địa chỉ email không hợp lệ.",
                    new Dictionary<string, string[]> { ["email"] = new[] { "Vui lòng nhập địa chỉ email hợp lệ." } },
                    false, 0, string.Empty, string.Empty, string.Empty, string.Empty, DateTime.MinValue);
            }

            var res = _dao.TaoTokenQuenMatKhau(email.Trim(), ipAddress, expireMinutes);
            if (!res.TimThay)
            {
                // Phản hồi trung lập để không lộ danh sách email tồn tại trong hệ thống
                return (
                    true,
                    "Nếu email tồn tại và đang hoạt động trong hệ thống, liên kết đặt lại mật khẩu đã được gửi tới hộp thư của bạn.",
                    null,
                    false, 0, string.Empty, string.Empty, email.Trim(), string.Empty, DateTime.MinValue);
            }

            // Ghi nhật ký hệ thống (tuyệt đối KHÔNG ghi token hay mật khẩu)
            _nhatKyDao.GhiNhatKy(
                res.MaNd,
                "YEU_CAU_QUEN_MAT_KHAU",
                "password_reset_token",
                res.MaNd.ToString(),
                $"Tài khoản '{res.TenDangNhap}' yêu cầu đặt lại mật khẩu qua email '{res.Email}' (hiệu lực {expireMinutes} phút).",
                null,
                $"Email={res.Email}, HetHan={res.NgayHetHan:yyyy-MM-dd HH:mm:ss}");

            return (
                true,
                "Nếu email tồn tại và đang hoạt động trong hệ thống, liên kết đặt lại mật khẩu đã được gửi tới hộp thư của bạn.",
                null,
                true, res.MaNd, res.HoTen, res.TenDangNhap, res.Email, res.RawToken, res.NgayHetHan);
        }

        public (bool ThanhCong, string ErrorCode, string ThongBao, Dictionary<string, string[]>? FieldErrors)
            DatLaiMatKhau(string? rawToken, string? matKhauMoi)
        {
            var fieldErrors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(rawToken))
                fieldErrors["token"] = new[] { "Mã xác thực (token) không được để trống." };
            if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Trim().Length < 6)
                fieldErrors["matKhauMoi"] = new[] { "Mật khẩu mới phải có ít nhất 6 ký tự." };

            if (fieldErrors.Count > 0)
                return (false, "VALIDATION_ERROR", "Dữ liệu đặt lại mật khẩu không hợp lệ.", fieldErrors);

            var res = _dao.DatLaiMatKhauBangToken(rawToken!.Trim(), matKhauMoi!.Trim());
            if (!res.ThanhCong)
                return (false, res.ErrorCode, res.ThongBao, null);

            // Ghi nhật ký hệ thống — tuyệt đối KHÔNG lưu mật khẩu dạng rõ
            _nhatKyDao.GhiNhatKy(
                res.MaNd,
                "DAT_LAI_MAT_KHAU_EMAIL",
                "nguoi_dung",
                res.MaNd?.ToString(),
                $"Tài khoản '{res.TenDangNhap}' đã đặt lại mật khẩu thành công qua token Email (băm PBKDF2 & thu hồi phiên JWT cũ).",
                null,
                "MatKhau=PBKDF2_HASHED, PhienBanPhien=INCREMENTED");

            return (true, string.Empty, res.ThongBao, null);
        }
    }
}
