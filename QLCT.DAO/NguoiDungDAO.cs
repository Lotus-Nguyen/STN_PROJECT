using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DAO.Security;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class NguoiDungDAO
    {
        private readonly ProjectQlcongTrinhLtcsdlContext _context;

        public NguoiDungDAO(ProjectQlcongTrinhLtcsdlContext context)
        {
            _context = context;
        }

        // 1. Kiểm tra đăng nhập (PBKDF2 + tương thích 4 tài khoản test cũ + chặn tài khoản bị khóa/thu hồi)
        public (NguoiDungResponseDTO? User, string? LyDoTuChoi) KiemTraDangNhap(string tenDangNhap, string matKhau)
        {
            var entity = _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .Include(nd => nd.HoSoNhanSu)
                    .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .FirstOrDefault(nd => nd.TenDangNhap == tenDangNhap);

            if (entity == null || !PasswordSecurity.VerifyPassword(matKhau, entity.MatKhau))
                return (null, "Sai tên đăng nhập hoặc mật khẩu.");

            if (string.Equals(entity.TrangThai, "Tạm khóa", StringComparison.OrdinalIgnoreCase))
                return (null, "Tài khoản đã bị tạm khóa. Vui lòng liên hệ Quản trị hệ thống.");

            if (string.Equals(entity.TrangThai, "Đã thu hồi", StringComparison.OrdinalIgnoreCase))
                return (null, "Tài khoản đã bị thu hồi quyền truy cập.");

            entity.LanDangNhapCuoi = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            _context.SaveChanges();

            return (MapToResponse(entity), null);
        }

        // Giữ nguyên chữ ký hàm cũ để tương thích ngược
        public NguoiDungResponseDTO? DangNhap(string tenDangNhap, string matKhau)
        {
            var (user, _) = KiemTraDangNhap(tenDangNhap, matKhau);
            return user;
        }

        // 2. Lấy danh sách toàn bộ tài khoản (ẩn mật khẩu)
        public List<NguoiDungResponseDTO> LayDanhSach()
        {
            return _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .Include(nd => nd.HoSoNhanSu)
                    .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .OrderBy(nd => nd.MaNd)
                .AsEnumerable()
                .Select(MapToResponse)
                .ToList();
        }

        public NguoiDungResponseDTO? LayTheoId(int maNd)
        {
            var entity = _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .Include(nd => nd.HoSoNhanSu)
                    .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .FirstOrDefault(nd => nd.MaNd == maNd);

            return entity == null ? null : MapToResponse(entity);
        }

        // 3. Kiểm tra trùng tên đăng nhập, email và vai trò
        public bool KiemTraTonTaiTenDangNhap(string tenDangNhap)
        {
            return _context.NguoiDungs.Any(nd => nd.TenDangNhap == tenDangNhap);
        }

        public bool KiemTraTonTaiEmail(string email)
        {
            return _context.NguoiDungs.Any(nd => nd.Email == email);
        }

        public bool KiemTraTonTaiVaiTro(int maVaiTro)
        {
            return _context.VaiTros.Any(vt => vt.MaVaiTro == maVaiTro);
        }

        public int? LayMaVaiTroTheoTen(string tenVaiTro)
        {
            return _context.VaiTros
                .Where(vt => vt.TenVaiTro.ToLower() == tenVaiTro.Trim().ToLower())
                .Select(vt => (int?)vt.MaVaiTro)
                .FirstOrDefault();
        }

        public string? LayTenVaiTro(int maVaiTro)
        {
            return _context.VaiTros
                .Where(vt => vt.MaVaiTro == maVaiTro)
                .Select(vt => vt.TenVaiTro)
                .FirstOrDefault();
        }

        // 4. Thêm tài khoản mới (giữ luồng cũ, băm mật khẩu PBKDF2-SHA256)
        public NguoiDungResponseDTO ThemNguoiDung(TaoNguoiDungDTO dto)
        {
            var entity = new NguoiDung
            {
                HoTen = dto.HoTen.Trim(),
                TenDangNhap = dto.TenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(dto.MatKhau),
                Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
                MaVaiTro = dto.MaVaiTro,
                TrangThai = "Hoạt động",
                NgayTao = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified)
            };

            _context.NguoiDungs.Add(entity);
            _context.SaveChanges();

            return LayTheoId(entity.MaNd)!;
        }

        // 5. Admin tạo tài khoản Manager (kèm hồ sơ nhân sự tương ứng trong 1 transaction)
        public NguoiDungResponseDTO TaoTaiKhoanManager(TaoTaiKhoanManagerDTO dto, int maVaiTroManager, string plainPassword)
        {
            using var tx = _context.Database.BeginTransaction();
            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            var nd = new NguoiDung
            {
                HoTen = dto.HoTen.Trim(),
                TenDangNhap = dto.TenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(plainPassword),
                Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
                MaVaiTro = maVaiTroManager,
                TrangThai = "Hoạt động",
                NgayTao = now,
                NguoiTaoId = dto.NguoiThucHienId
            };

            _context.NguoiDungs.Add(nd);
            _context.SaveChanges();

            // Tự động khởi tạo hồ sơ nhân sự đi kèm cho Manager
            string maNv = string.IsNullOrWhiteSpace(dto.MaNhanVien)
                ? SinhMaNhanVienTuDong()
                : dto.MaNhanVien.Trim().ToUpper();

            var hs = new HoSoNhanSu
            {
                MaNd = nd.MaNd,
                MaNhanVien = maNv,
                HoTen = dto.HoTen.Trim(),
                SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim(),
                EmailCaNhan = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
                MaPhongBan = dto.MaPhongBan,
                CapBac = string.IsNullOrWhiteSpace(dto.CapBac) ? "Trưởng phòng" : dto.CapBac.Trim(),
                ChucDanh = string.IsNullOrWhiteSpace(dto.ChucDanh) ? "Trưởng phòng Nhân sự" : dto.ChucDanh.Trim(),
                NgayVaoLam = DateOnly.FromDateTime(DateTime.Now),
                TrangThai = "Đang làm việc",
                NgayCapNhat = now
            };

            _context.HoSoNhanSus.Add(hs);
            _context.SaveChanges();
            tx.Commit();

            return LayTheoId(nd.MaNd)!;
        }

        // 6. Đổi vai trò cho tài khoản (cấp hoặc thu hồi quyền Manager)
        public NguoiDungResponseDTO? CapNhatVaiTro(int maNd, int maVaiTroMoi)
        {
            var entity = _context.NguoiDungs.Find(maNd);
            if (entity == null) return null;

            entity.MaVaiTro = maVaiTroMoi;
            _context.SaveChanges();

            return LayTheoId(maNd);
        }

        // 7. Khóa / Mở khóa / Thu hồi trạng thái tài khoản
        public NguoiDungResponseDTO? CapNhatTrangThai(int maNd, string trangThaiMoi)
        {
            var entity = _context.NguoiDungs
                .Include(nd => nd.HoSoNhanSu)
                .FirstOrDefault(nd => nd.MaNd == maNd);

            if (entity == null) return null;

            entity.TrangThai = trangThaiMoi;

            // Đồng bộ trạng thái hồ sơ nếu thu hồi hoặc kích hoạt lại
            if (entity.HoSoNhanSu != null)
            {
                if (trangThaiMoi == "Đã thu hồi")
                    entity.HoSoNhanSu.TrangThai = "Đã nghỉ việc";
                else if (trangThaiMoi == "Hoạt động" && entity.HoSoNhanSu.TrangThai == "Đã nghỉ việc")
                    entity.HoSoNhanSu.TrangThai = "Đang làm việc";

                entity.HoSoNhanSu.NgayCapNhat = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            }

            _context.SaveChanges();
            return LayTheoId(maNd);
        }

        // 8. Xóa tài khoản theo mã
        public bool XoaNguoiDung(int maNd)
        {
            var nd = _context.NguoiDungs.Find(maNd);
            if (nd == null) return false;

            _context.NguoiDungs.Remove(nd);
            _context.SaveChanges();
            return true;
        }

        public bool KiemTraTrungMaNhanVien(string maNhanVien)
        {
            string code = maNhanVien.Trim().ToUpper();
            return _context.HoSoNhanSus.Any(hs => hs.MaNhanVien.ToUpper() == code);
        }

        private string SinhMaNhanVienTuDong()
        {
            int nextNum = _context.HoSoNhanSus.Count() + 1;
            string maNv;
            do
            {
                maNv = $"NV{nextNum:D3}";
                nextNum++;
            } while (_context.HoSoNhanSus.Any(hs => hs.MaNhanVien == maNv));

            return maNv;
        }

        private static NguoiDungResponseDTO MapToResponse(NguoiDung nd)
        {
            return new NguoiDungResponseDTO
            {
                MaNd = nd.MaNd,
                HoTen = nd.HoTen,
                TenDangNhap = nd.TenDangNhap,
                Email = nd.Email,
                MaVaiTro = nd.MaVaiTro,
                TenVaiTro = nd.MaVaiTroNavigation?.TenVaiTro ?? string.Empty,
                TrangThai = nd.TrangThai,
                MaPhongBan = nd.HoSoNhanSu?.MaPhongBan,
                TenPhongBan = nd.HoSoNhanSu?.MaPhongBanNavigation?.TenPhongBan,
                CapBac = nd.HoSoNhanSu?.CapBac,
                ChucDanh = nd.HoSoNhanSu?.ChucDanh,
                LanDangNhapCuoi = nd.LanDangNhapCuoi
            };
        }
    }
}
