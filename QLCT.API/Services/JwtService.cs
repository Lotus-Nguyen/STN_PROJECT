using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using QLCT.DTO;

namespace QLCT.API.Services
{
    public class JwtSettings
    {
        public string SecretKey { get; set; } = string.Empty;
        public string Issuer { get; set; } = "QLCT.API";
        public string Audience { get; set; } = "QLCT.Clients";
        public int ExpireMinutes { get; set; } = 480;
    }

    public class JwtService
    {
        private readonly JwtSettings _settings;

        public JwtService(IOptions<JwtSettings> options)
        {
            _settings = options.Value;
        }

        public (string Token, DateTime ExpiresAt) GenerateToken(NguoiDungResponseDTO user)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiresAt = DateTime.UtcNow.AddMinutes(_settings.ExpireMinutes > 0 ? _settings.ExpireMinutes : 480);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.MaNd.ToString()),
                new(ClaimTypes.NameIdentifier, user.MaNd.ToString()),
                new(ClaimTypes.Name, user.TenDangNhap),
                new(ClaimTypes.Role, user.TenVaiTro),
                new("UserId", user.MaNd.ToString()),
                new("Role", user.TenVaiTro),
                new("NhanhQuyen", user.NhanhQuyen ?? "NghiepVu"),
                new("MaPhongBan", user.MaPhongBan?.ToString() ?? string.Empty),
                new("MaCodePhongBan", user.MaCodePhongBan ?? string.Empty),
                new("PhienBanPhien", user.PhienBanPhien.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _settings.Issuer,
                audience: _settings.Audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: expiresAt,
                signingCredentials: creds);

            return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
        }
    }
}
