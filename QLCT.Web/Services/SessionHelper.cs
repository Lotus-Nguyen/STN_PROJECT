using System.Text.Json;
using Microsoft.AspNetCore.Http;
using QLCT.DTO;

namespace QLCT.Web.Services
{
    public static class SessionHelper
    {
        private const string USER_KEY = "CurrentUser";
        private const string TOKEN_KEY = "JwtAccessToken";

        public static void SetUser(ISession session, NguoiDungResponseDTO user)
        {
            string json = JsonSerializer.Serialize(user);
            session.SetString(USER_KEY, json);
        }

        public static void SetToken(ISession session, string token)
        {
            session.SetString(TOKEN_KEY, token);
        }

        public static string? GetToken(ISession session)
        {
            return session.GetString(TOKEN_KEY);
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
            session.Remove(TOKEN_KEY);
        }

        public static bool IsAdmin(NguoiDungResponseDTO? user)
        {
            return user != null &&
                (user.MaVaiTro == 1
                 || string.Equals(user.TenVaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(user.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsGiamDoc(NguoiDungResponseDTO? user)
        {
            return user != null &&
                (user.MaVaiTro == 6 || string.Equals(user.TenVaiTro, "GiamDoc", StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsManager(NguoiDungResponseDTO? user)
        {
            return user != null &&
                (user.MaVaiTro == 4 || string.Equals(user.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsBusinessManager(NguoiDungResponseDTO? user)
        {
            return IsGiamDoc(user) || IsManager(user);
        }

        public static bool IsAdminOrManager(NguoiDungResponseDTO? user)
        {
            return IsAdmin(user) || IsGiamDoc(user) || IsManager(user);
        }

        public static bool IsDepartment(NguoiDungResponseDTO? user, string maCode)
        {
            return user != null &&
                string.Equals(user.MaCodePhongBan, maCode, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsPhongToChucHanhChinh(NguoiDungResponseDTO? user)
        {
            return IsDepartment(user, "PTCHC");
        }

        public static bool IsPhongNhanSu(NguoiDungResponseDTO? user)
        {
            return IsDepartment(user, "PNS");
        }

        public static bool IsTruongPhongTchc(NguoiDungResponseDTO? user)
        {
            return IsManager(user) && IsPhongToChucHanhChinh(user);
        }

        public static bool IsNhanVienTchc(NguoiDungResponseDTO? user)
        {
            return IsUser(user) && IsPhongToChucHanhChinh(user);
        }

        public static bool IsTruongPhongNhanSu(NguoiDungResponseDTO? user)
        {
            return IsManager(user) && IsPhongNhanSu(user);
        }

        public static bool IsNhanVienNhanSu(NguoiDungResponseDTO? user)
        {
            return IsUser(user) && IsPhongNhanSu(user);
        }

        public static bool IsPhongThiCong(NguoiDungResponseDTO? user)
        {
            return user != null &&
                ((!string.IsNullOrWhiteSpace(user.TenPhongBan)
                  && user.TenPhongBan.Contains("Thi công", StringComparison.OrdinalIgnoreCase))
                 || string.Equals(user.TenVaiTro, "PhongThiCong", StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsPhongVatTu(NguoiDungResponseDTO? user)
        {
            return user != null &&
                ((!string.IsNullOrWhiteSpace(user.TenPhongBan)
                  && user.TenPhongBan.Contains("Vật tư", StringComparison.OrdinalIgnoreCase))
                 || string.Equals(user.TenVaiTro, "PhongVatTu", StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsUser(NguoiDungResponseDTO? user)
        {
            return user != null &&
                (user.MaVaiTro == 5
                 || string.Equals(user.TenVaiTro, "NhanVien", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(user.TenVaiTro, "User", StringComparison.OrdinalIgnoreCase));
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
