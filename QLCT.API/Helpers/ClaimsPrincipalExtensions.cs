using System.Security.Claims;

namespace QLCT.API.Helpers
{
    public static class ClaimsPrincipalExtensions
    {
        public static int GetUserId(this ClaimsPrincipal user)
        {
            var raw = user.FindFirst("UserId")?.Value
                ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? user.FindFirst("sub")?.Value;

            return int.TryParse(raw, out int id) ? id : 0;
        }

        public static string GetRole(this ClaimsPrincipal user)
        {
            return user.FindFirst("Role")?.Value
                ?? user.FindFirst(ClaimTypes.Role)?.Value
                ?? string.Empty;
        }

        public static string GetNhanhQuyen(this ClaimsPrincipal user)
        {
            return user.FindFirst("NhanhQuyen")?.Value ?? "NghiepVu";
        }

        public static int? GetMaPhongBan(this ClaimsPrincipal user)
        {
            var raw = user.FindFirst("MaPhongBan")?.Value;
            return int.TryParse(raw, out int maPb) && maPb > 0 ? maPb : null;
        }

        public static string GetMaCodePhongBan(this ClaimsPrincipal user)
        {
            return (user.FindFirst("MaCodePhongBan")?.Value ?? string.Empty).Trim().ToUpperInvariant();
        }

        public static int? GetPhienBanPhien(this ClaimsPrincipal user)
        {
            var raw = user.FindFirst("PhienBanPhien")?.Value;
            return int.TryParse(raw, out int ver) && ver > 0 ? ver : null;
        }

        public static bool IsSystemAdmin(this ClaimsPrincipal user)
        {
            var role = user.GetRole();
            return string.Equals(role, "SystemAdmin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsGiamDoc(this ClaimsPrincipal user)
        {
            return string.Equals(user.GetRole(), "GiamDoc", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsManager(this ClaimsPrincipal user)
        {
            return string.Equals(user.GetRole(), "Manager", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsAdminOrManager(this ClaimsPrincipal user)
        {
            return user.IsSystemAdmin() || user.IsGiamDoc() || user.IsManager();
        }
    }
}
