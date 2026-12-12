using System.Text.Json;
using Microsoft.AspNetCore.Http;
using QLCT.DTO;

namespace QLCT.Web.Services
{
    public static class SessionHelper
    {
        private const string USER_KEY = "CurrentUser";

        public static void SetUser(ISession session, NguoiDungResponseDTO user)
        {
            string json = JsonSerializer.Serialize(user);
            session.SetString(USER_KEY, json);
        }

        public static NguoiDungResponseDTO? GetUser(ISession session)
        {
            string? json = session.GetString(USER_KEY);
            if (string.IsNullOrEmpty(json)) return null;
            return JsonSerializer.Deserialize<NguoiDungResponseDTO>(json);
        }

        public static void Clear(ISession session)
        {
            session.Remove(USER_KEY);
        }

        public static bool IsAdmin(NguoiDungResponseDTO? user)
        {
            return user != null &&
                (user.MaVaiTro == 1 || string.Equals(user.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsManager(NguoiDungResponseDTO? user)
        {
            return user != null &&
                (user.MaVaiTro == 4 || string.Equals(user.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsAdminOrManager(NguoiDungResponseDTO? user)
        {
            return IsAdmin(user) || IsManager(user);
        }

        public static bool IsPhongThiCong(NguoiDungResponseDTO? user)
        {
            return user != null &&
                (user.MaVaiTro == 2 || string.Equals(user.TenVaiTro, "PhongThiCong", StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsPhongVatTu(NguoiDungResponseDTO? user)
        {
            return user != null &&
                (user.MaVaiTro == 3 || string.Equals(user.TenVaiTro, "PhongVatTu", StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsUser(NguoiDungResponseDTO? user)
        {
            return user != null &&
                (user.MaVaiTro == 5 || string.Equals(user.TenVaiTro, "User", StringComparison.OrdinalIgnoreCase));
        }

        public static string GetInitials(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "U";
            var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 1) return parts[0][0].ToString().ToUpper();
            return $"{parts[0][0]}{parts[^1][0]}".ToUpper();
        }
    }
}
