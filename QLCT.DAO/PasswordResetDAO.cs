using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DAO.Security;

namespace QLCT.DAO
{
    public class PasswordResetDAO
    {
        private readonly ProjectQlcongTrinhSTNContext _context;

        public PasswordResetDAO(ProjectQlcongTrinhSTNContext context)
        {
            _context = context;
        }

        public static string ComputeSha256Hex(string raw)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        public static string GenerateSecureToken()
        {
            byte[] bytes = RandomNumberGenerator.GetBytes(32);
            return Convert.ToBase64String(bytes)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        public (bool TimThay, int MaNd, string HoTen, string TenDangNhap, string Email, string RawToken, DateTime NgayHetHan)
            TaoTokenQuenMatKhau(string email, string? ipAddress, int expireMinutes = 15)
        {
            string normalized = email.Trim().ToLower();
            var user = _context.NguoiDungs
                .FirstOrDefault(nd => nd.Email != null && nd.Email.ToLower() == normalized);

            if (user == null || !string.Equals(user.TrangThai, "Hoạt động", StringComparison.OrdinalIgnoreCase))
                return (false, 0, string.Empty, string.Empty, string.Empty, string.Empty, DateTime.MinValue);

            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            var expiresAt = DateTime.SpecifyKind(now.AddMinutes(expireMinutes > 0 ? expireMinutes : 15), DateTimeKind.Unspecified);

            // Vô hiệu hóa các token cũ chưa sử dụng của cùng tài khoản (tuân thủ CHECK chk_reset_token_ngay_su_dung)
            var oldTokens = _context.PasswordResetTokens
                .Where(t => t.MaNd == user.MaNd && !t.DaSuDung)
                .ToList();
            foreach (var old in oldTokens)
            {
                old.DaSuDung = true;
                old.NgaySuDung = now;
            }

            string rawToken = GenerateSecureToken();
            string tokenHash = ComputeSha256Hex(rawToken);

            _context.PasswordResetTokens.Add(new PasswordResetToken
            {
                MaNd = user.MaNd,
                TokenHash = tokenHash,
                EmailNhan = user.Email!,
                NgayTao = now,
                NgayHetHan = expiresAt,
                DaSuDung = false,
                NgaySuDung = null,
                IpYeuCau = ipAddress
            });

            _context.SaveChanges();

            return (true, user.MaNd, user.HoTen, user.TenDangNhap, user.Email!, rawToken, expiresAt);
        }

        public (bool ThanhCong, string ErrorCode, string ThongBao, int? MaNd, string? TenDangNhap)
            DatLaiMatKhauBangToken(string rawToken, string matKhauMoi)
        {
            string tokenHash = ComputeSha256Hex(rawToken.Trim());
            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            var tokenEntity = _context.PasswordResetTokens
                .Include(t => t.MaNdNavigation)
                .FirstOrDefault(t => t.TokenHash == tokenHash);

            if (tokenEntity == null)
                return (false, "INVALID_RESET_TOKEN", "Mã xác thực đặt lại mật khẩu không tồn tại hoặc không hợp lệ.", null, null);

            if (tokenEntity.DaSuDung)
                return (false, "RESET_TOKEN_USED", "Mã xác thực này đã được sử dụng trước đó. Vui lòng yêu cầu mã mới.", null, null);

            if (tokenEntity.NgayHetHan <= now)
                return (false, "RESET_TOKEN_EXPIRED", "Mã xác thực đặt lại mật khẩu đã hết hạn. Vui lòng yêu cầu gửi lại email mới.", null, null);

            var user = tokenEntity.MaNdNavigation;
            if (user == null || !string.Equals(user.TrangThai, "Hoạt động", StringComparison.OrdinalIgnoreCase))
                return (false, "ACCOUNT_INACTIVE", "Tài khoản không ở trạng thái hoạt động nên không thể đặt lại mật khẩu.", null, null);

            using var tx = _context.Database.BeginTransaction();
            try
            {
                // Bắt buộc băm một chiều bằng PBKDF2-SHA256, không bao giờ lưu mật khẩu dạng rõ
                user.MatKhau = PasswordSecurity.HashPassword(matKhauMoi);
                // Tăng PhienBanPhien để vô hiệu hóa toàn bộ JWT phiên cũ (AC-07)
                user.PhienBanPhien += 1;

                tokenEntity.DaSuDung = true;
                tokenEntity.NgaySuDung = now;

                _context.SaveChanges();
                tx.Commit();

                return (true, string.Empty, "Đặt lại mật khẩu thành công! Mật khẩu mới đã được mã hóa một chiều (PBKDF2). Vui lòng đăng nhập lại.", user.MaNd, user.TenDangNhap);
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }
    }
}
