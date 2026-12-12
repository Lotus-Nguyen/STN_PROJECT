using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DAO.Security;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class NhanSuDAO
    {
        private readonly ProjectQlcongTrinhLtcsdlContext _context;

        public NhanSuDAO(ProjectQlcongTrinhLtcsdlContext context)
        {
            _context = context;
        }

        public List<HoSoNhanSuDTO> LayDanhSach(int? maPhongBan = null, string? trangThai = null, string? tuKhoa = null)
        {
            var query = _context.HoSoNhanSus
                .Include(hs => hs.MaPhongBanNavigation)
                .Include(hs => hs.MaNdNavigation)
                    .ThenInclude(nd => nd.MaVaiTroNavigation)
                .AsQueryable();

            if (maPhongBan.HasValue)
            {
                query = query.Where(hs => hs.MaPhongBan == maPhongBan.Value);
            }

            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                string tt = trangThai.Trim();
                query = query.Where(hs =>
                    hs.TrangThai == tt || hs.MaNdNavigation.TrangThai == tt);
            }

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = tuKhoa.Trim().ToLower();
                query = query.Where(hs =>
                    hs.HoTen.ToLower().Contains(kw) ||
                    hs.MaNhanVien.ToLower().Contains(kw) ||
                    (hs.SoDienThoai != null && hs.SoDienThoai.ToLower().Contains(kw)) ||
                    (hs.EmailCaNhan != null && hs.EmailCaNhan.ToLower().Contains(kw)) ||
                    (hs.MaNdNavigation.Email != null && hs.MaNdNavigation.Email.ToLower().Contains(kw)) ||
                    hs.MaNdNavigation.TenDangNhap.ToLower().Contains(kw));
            }

            return query
                .OrderBy(hs => hs.MaHs)
                .AsEnumerable()
                .Select(MapToDTO)
                .ToList();
        }

        public HoSoNhanSuDTO? LayTheoMaHs(int maHs)
        {
            var entity = _context.HoSoNhanSus
                .Include(hs => hs.MaPhongBanNavigation)
                .Include(hs => hs.MaNdNavigation)
                    .ThenInclude(nd => nd.MaVaiTroNavigation)
                .FirstOrDefault(hs => hs.MaHs == maHs);

            return entity == null ? null : MapToDTO(entity);
        }

        public HoSoNhanSuDTO? LayTheoMaNd(int maNd)
        {
            var entity = _context.HoSoNhanSus
                .Include(hs => hs.MaPhongBanNavigation)
                .Include(hs => hs.MaNdNavigation)
                    .ThenInclude(nd => nd.MaVaiTroNavigation)
                .FirstOrDefault(hs => hs.MaNd == maNd);

            return entity == null ? null : MapToDTO(entity);
        }

        public bool KiemTraTrungMaNhanVien(string maNhanVien, int? boQuaMaHs = null)
        {
            string code = maNhanVien.Trim().ToUpper();
            return _context.HoSoNhanSus.Any(hs =>
                hs.MaNhanVien.ToUpper() == code && (!boQuaMaHs.HasValue || hs.MaHs != boQuaMaHs.Value));
        }

        public bool KiemTraTrungCccd(string soCccd, int? boQuaMaHs = null)
        {
            string cccd = soCccd.Trim();
            return _context.HoSoNhanSus.Any(hs =>
                hs.SoCccd == cccd && (!boQuaMaHs.HasValue || hs.MaHs != boQuaMaHs.Value));
        }

        public string SinhMaNhanVienTuDong()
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

        public int? LayMaVaiTroMacDinhUser()
        {
            return _context.VaiTros
                .Where(vt => vt.TenVaiTro == "User")
                .Select(vt => (int?)vt.MaVaiTro)
                .FirstOrDefault()
                ?? _context.VaiTros
                    .Where(vt => vt.TenVaiTro == "PhongThiCong")
                    .Select(vt => (int?)vt.MaVaiTro)
                    .FirstOrDefault();
        }

        // Tạo đồng thời nguoi_dung + ho_so_nhan_su trong 1 Transaction
        public HoSoNhanSuDTO TaoHoSoVaTaiKhoan(TaoHoSoNhanSuDTO dto, string plainPassword)
        {
            using var tx = _context.Database.BeginTransaction();
            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            var nd = new NguoiDung
            {
                HoTen = dto.HoTen.Trim(),
                TenDangNhap = dto.TenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(plainPassword),
                Email = dto.Email.Trim(),
                MaVaiTro = dto.MaVaiTro,
                TrangThai = "Hoạt động",
                NgayTao = now,
                NguoiTaoId = dto.NguoiTaoId
            };

            _context.NguoiDungs.Add(nd);
            _context.SaveChanges();

            string maNv = string.IsNullOrWhiteSpace(dto.MaNhanVien)
                ? SinhMaNhanVienTuDong()
                : dto.MaNhanVien.Trim().ToUpper();

            var hs = new HoSoNhanSu
            {
                MaNd = nd.MaNd,
                MaNhanVien = maNv,
                HoTen = dto.HoTen.Trim(),
                NgaySinh = dto.NgaySinh,
                GioiTinh = string.IsNullOrWhiteSpace(dto.GioiTinh) ? null : dto.GioiTinh.Trim(),
                SoCccd = string.IsNullOrWhiteSpace(dto.SoCccd) ? null : dto.SoCccd.Trim(),
                SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim(),
                EmailCaNhan = string.IsNullOrWhiteSpace(dto.EmailCaNhan) ? dto.Email.Trim() : dto.EmailCaNhan.Trim(),
                DiaChi = string.IsNullOrWhiteSpace(dto.DiaChi) ? null : dto.DiaChi.Trim(),
                MaPhongBan = dto.MaPhongBan,
                CapBac = string.IsNullOrWhiteSpace(dto.CapBac) ? "Nhân viên" : dto.CapBac.Trim(),
                ChucDanh = string.IsNullOrWhiteSpace(dto.ChucDanh) ? "Nhân viên" : dto.ChucDanh.Trim(),
                TrinhDoChuyenMon = string.IsNullOrWhiteSpace(dto.TrinhDoChuyenMon) ? null : dto.TrinhDoChuyenMon.Trim(),
                NgayVaoLam = dto.NgayVaoLam ?? DateOnly.FromDateTime(DateTime.Now),
                TrangThai = "Đang làm việc",
                GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim(),
                NgayCapNhat = now
            };

            _context.HoSoNhanSus.Add(hs);
            _context.SaveChanges();
            tx.Commit();

            return LayTheoMaHs(hs.MaHs)!;
        }

        public HoSoNhanSuDTO? CapNhatHoSo(int maHs, CapNhatHoSoNhanSuDTO dto)
        {
            var hs = _context.HoSoNhanSus
                .Include(x => x.MaNdNavigation)
                .FirstOrDefault(x => x.MaHs == maHs);

            if (hs == null) return null;

            hs.HoTen = dto.HoTen.Trim();
            hs.NgaySinh = dto.NgaySinh;
            hs.GioiTinh = string.IsNullOrWhiteSpace(dto.GioiTinh) ? null : dto.GioiTinh.Trim();
            hs.SoCccd = string.IsNullOrWhiteSpace(dto.SoCccd) ? null : dto.SoCccd.Trim();
            hs.SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim();
            hs.EmailCaNhan = string.IsNullOrWhiteSpace(dto.EmailCaNhan) ? hs.EmailCaNhan : dto.EmailCaNhan.Trim();
            hs.DiaChi = string.IsNullOrWhiteSpace(dto.DiaChi) ? null : dto.DiaChi.Trim();
            hs.MaPhongBan = dto.MaPhongBan;
            hs.CapBac = string.IsNullOrWhiteSpace(dto.CapBac) ? hs.CapBac : dto.CapBac.Trim();
            hs.ChucDanh = string.IsNullOrWhiteSpace(dto.ChucDanh) ? hs.ChucDanh : dto.ChucDanh.Trim();
            hs.TrinhDoChuyenMon = string.IsNullOrWhiteSpace(dto.TrinhDoChuyenMon) ? null : dto.TrinhDoChuyenMon.Trim();
            hs.NgayVaoLam = dto.NgayVaoLam ?? hs.NgayVaoLam;
            if (!string.IsNullOrWhiteSpace(dto.TrangThai))
                hs.TrangThai = dto.TrangThai.Trim();
            hs.GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim();
            hs.NgayCapNhat = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            // Đồng bộ họ tên & vai trò (nếu có truyền) sang nguoi_dung
            hs.MaNdNavigation.HoTen = hs.HoTen;
            if (dto.MaVaiTro.HasValue && dto.MaVaiTro.Value > 0)
            {
                hs.MaNdNavigation.MaVaiTro = dto.MaVaiTro.Value;
            }

            _context.SaveChanges();
            return LayTheoMaHs(maHs);
        }

        // Thu hồi hoặc khôi phục đồng bộ ở cả nguoi_dung và ho_so_nhan_su
        public HoSoNhanSuDTO? CapNhatTrangThaiDongBo(int maHs, string trangThaiTaiKhoan, string trangThaiHoSo)
        {
            var hs = _context.HoSoNhanSus
                .Include(x => x.MaNdNavigation)
                .FirstOrDefault(x => x.MaHs == maHs);

            if (hs == null) return null;

            hs.TrangThai = trangThaiHoSo;
            hs.NgayCapNhat = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            hs.MaNdNavigation.TrangThai = trangThaiTaiKhoan;

            _context.SaveChanges();
            return LayTheoMaHs(maHs);
        }

        private static HoSoNhanSuDTO MapToDTO(HoSoNhanSu hs)
        {
            return new HoSoNhanSuDTO
            {
                MaHs = hs.MaHs,
                MaNd = hs.MaNd,
                MaNhanVien = hs.MaNhanVien,
                HoTen = hs.HoTen,
                NgaySinh = hs.NgaySinh,
                GioiTinh = hs.GioiTinh,
                SoCccd = hs.SoCccd,
                SoDienThoai = hs.SoDienThoai,
                EmailCaNhan = hs.EmailCaNhan,
                DiaChi = hs.DiaChi,
                MaPhongBan = hs.MaPhongBan,
                MaCodePhongBan = hs.MaPhongBanNavigation?.MaCode,
                TenPhongBan = hs.MaPhongBanNavigation?.TenPhongBan,
                CapBac = hs.CapBac,
                ChucDanh = hs.ChucDanh,
                TrinhDoChuyenMon = hs.TrinhDoChuyenMon,
                NgayVaoLam = hs.NgayVaoLam,
                TrangThai = hs.TrangThai,
                GhiChu = hs.GhiChu,
                NgayCapNhat = hs.NgayCapNhat,
                TenDangNhap = hs.MaNdNavigation?.TenDangNhap ?? string.Empty,
                Email = hs.MaNdNavigation?.Email,
                MaVaiTro = hs.MaNdNavigation?.MaVaiTro ?? 0,
                TenVaiTro = hs.MaNdNavigation?.MaVaiTroNavigation?.TenVaiTro ?? string.Empty,
                TrangThaiTaiKhoan = hs.MaNdNavigation?.TrangThai ?? "Hoạt động",
                LanDangNhapCuoi = hs.MaNdNavigation?.LanDangNhapCuoi
            };
        }
    }
}
