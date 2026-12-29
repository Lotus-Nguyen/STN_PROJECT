using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DAO.Security;
using QLCT.DTO;

namespace QLCT.DAO
{
    /// <summary>
    /// DAO Nhánh Kỹ thuật dành riêng cho System Admin (Mục 2.1):
    /// chỉ đọc thông tin tài khoản kỹ thuật, khởi tạo Giám đốc cố định và đọc Error Log.
    /// Tuyệt đối không truy vấn bảng dữ liệu nghiệp vụ (ho_so_nhan_su, cong_trinh, phan_cong, nhat_ky_thi_cong, vat_tu...).
    /// </summary>
    public class SystemAdminDAO
    {
        private readonly ProjectQlcongTrinhSTNContext _context;

        public SystemAdminDAO(ProjectQlcongTrinhSTNContext context)
        {
            _context = context;
        }

        public TaiKhoanKyThuatDTO? LayGiamDocCoDinh()
        {
            var gd = _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .FirstOrDefault(nd =>
                    nd.LaTaiKhoanCoDinh &&
                    (nd.MaVaiTro == 6 || (nd.MaVaiTroNavigation != null && nd.MaVaiTroNavigation.TenVaiTro == "GiamDoc")));

            return gd == null ? null : MapKyThuat(gd);
        }

        public int? LayMaVaiTroGiamDoc()
        {
            return _context.VaiTros
                .Where(vt => vt.TenVaiTro == "GiamDoc" || vt.MaVaiTro == 6)
                .Select(vt => (int?)vt.MaVaiTro)
                .FirstOrDefault();
        }

        public bool KiemTraTrungTenDangNhap(string tenDangNhap)
        {
            string u = tenDangNhap.Trim().ToLower();
            return _context.NguoiDungs.Any(nd => nd.TenDangNhap.ToLower() == u);
        }

        public bool KiemTraTrungEmail(string email)
        {
            string e = email.Trim().ToLower();
            return _context.NguoiDungs.Any(nd => nd.Email != null && nd.Email.ToLower() == e);
        }

        public TaiKhoanKyThuatDTO KhoiTaoGiamDocCoDinh(KhoiTaoGiamDocDTO dto, int maVaiTroGiamDoc, string matKhauGoc, int systemAdminId)
        {
            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            var entity = new NguoiDung
            {
                HoTen = dto.HoTen.Trim(),
                TenDangNhap = dto.TenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(matKhauGoc), // Luôn băm một chiều PBKDF2-SHA256
                Email = dto.Email.Trim(),
                MaVaiTro = maVaiTroGiamDoc,
                TrangThai = "Hoạt động",
                NgayTao = now,
                NguoiTaoId = systemAdminId,
                PhienBanPhien = 1,
                LaTaiKhoanCoDinh = true // Gắn cờ bảo vệ tuyệt đối ở cả BUS lẫn Trigger PostgreSQL
            };

            _context.NguoiDungs.Add(entity);
            _context.SaveChanges();

            var created = _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .First(nd => nd.MaNd == entity.MaNd);

            return MapKyThuat(created);
        }

        public List<TaiKhoanKyThuatDTO> LayDanhSachTaiKhoanKyThuat()
        {
            return _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .OrderBy(nd => nd.MaNd)
                .AsEnumerable()
                .Select(MapKyThuat)
                .ToList();
        }

        public List<SystemErrorLogDTO> LayDanhSachErrorLog(
            string? mucDo = null,
            string? tuKhoa = null,
            int soLuong = 100,
            DateTime? tuNgay = null,
            DateTime? denNgay = null)
        {
            if (soLuong <= 0 || soLuong > 500) soLuong = 100;

            var query = _context.SystemErrorLogs
                .Include(e => e.NguoiDung)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(mucDo))
            {
                string m = mucDo.Trim();
                query = query.Where(e => e.MucDo == m);
            }

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = tuKhoa.Trim().ToLower();
                query = query.Where(e =>
                    e.ThongDiepLoi.ToLower().Contains(kw) ||
                    (e.DuongDanApi != null && e.DuongDanApi.ToLower().Contains(kw)) ||
                    (e.NguonLoi != null && e.NguonLoi.ToLower().Contains(kw)));
            }

            if (tuNgay.HasValue)
            {
                var start = DateTime.SpecifyKind(tuNgay.Value.Date, DateTimeKind.Unspecified);
                query = query.Where(e => e.ThoiGian >= start);
            }

            if (denNgay.HasValue)
            {
                var endExclusive = DateTime.SpecifyKind(denNgay.Value.Date.AddDays(1), DateTimeKind.Unspecified);
                query = query.Where(e => e.ThoiGian < endExclusive);
            }

            return query
                .OrderByDescending(e => e.ThoiGian)
                .ThenByDescending(e => e.MaLoi)
                .Take(soLuong)
                .Select(e => new SystemErrorLogDTO
                {
                    MaLoi = e.MaLoi,
                    MucDo = e.MucDo,
                    NguonLoi = e.NguonLoi,
                    DuongDanApi = e.DuongDanApi,
                    MaTrangThai = e.MaTrangThai,
                    ThongDiepLoi = e.ThongDiepLoi,
                    StackTrace = e.StackTrace,
                    NguoiDungId = e.NguoiDungId,
                    TenNguoiDung = e.NguoiDung != null ? e.NguoiDung.HoTen : null,
                    IpAddress = e.IpAddress,
                    ThoiGian = e.ThoiGian
                })
                .ToList();
        }

        private static TaiKhoanKyThuatDTO MapKyThuat(NguoiDung nd)
        {
            return new TaiKhoanKyThuatDTO
            {
                MaNd = nd.MaNd,
                TenDangNhap = nd.TenDangNhap,
                HoTen = nd.HoTen,
                Email = nd.Email,
                MaVaiTro = nd.MaVaiTro,
                TenVaiTro = nd.MaVaiTroNavigation?.TenVaiTro ?? string.Empty,
                NhanhQuyen = nd.MaVaiTroNavigation?.NhanhQuyen ?? "NghiepVu",
                TrangThai = nd.TrangThai,
                LaTaiKhoanCoDinh = nd.LaTaiKhoanCoDinh,
                DaBamMatKhauPbkdf2 = PasswordSecurity.IsHashed(nd.MatKhau),
                NgayTao = nd.NgayTao,
                LanDangNhapCuoi = nd.LanDangNhapCuoi,
                PhienBanPhien = nd.PhienBanPhien
            };
        }
    }
}
