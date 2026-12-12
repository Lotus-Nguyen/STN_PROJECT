using System;
using System.Security.Cryptography;

namespace QLCT.DAO.Security
{
    /// <summary>
    /// Tiện ích băm và xác thực mật khẩu chuẩn PBKDF2-SHA256.
    /// Hỗ trợ tương thích ngược với các tài khoản mẫu cũ lưu mật khẩu dạng văn bản thuần (như '123456').
    /// </summary>
    public static class PasswordSecurity
    {
        private const string Prefix = "PBKDF2";
        private const int SaltSize = 16;
        private const int KeySize = 32;
        private const int Iterations = 100_000;

        public static bool IsHashed(string? storedPassword)
        {
            return !string.IsNullOrEmpty(storedPassword)
                && storedPassword.StartsWith(Prefix + "$", StringComparison.Ordinal);
        }

        public static string HashPassword(string plainPassword)
        {
            if (string.IsNullOrEmpty(plainPassword))
                throw new ArgumentException("Mật khẩu không được rỗng.", nameof(plainPassword));

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] key = Rfc2898DeriveBytes.Pbkdf2(
                plainPassword,
                salt,
                Iterations,
                HashAlgorithmName.SHA256,
                KeySize);

            return $"{Prefix}${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
        }

        public static bool VerifyPassword(string plainPassword, string? storedPassword)
        {
            if (string.IsNullOrEmpty(plainPassword) || string.IsNullOrEmpty(storedPassword))
                return false;

            // Tương thích ngược với 4 tài khoản test cũ lưu plain-text ('123456')
            if (!IsHashed(storedPassword))
                return string.Equals(plainPassword, storedPassword, StringComparison.Ordinal);

            var parts = storedPassword.Split('$');
            if (parts.Length != 4 || !int.TryParse(parts[1], out int iterations))
                return false;

            try
            {
                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expectedKey = Convert.FromBase64String(parts[3]);
                byte[] actualKey = Rfc2898DeriveBytes.Pbkdf2(
                    plainPassword,
                    salt,
                    iterations,
                    HashAlgorithmName.SHA256,
                    expectedKey.Length);

                return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
