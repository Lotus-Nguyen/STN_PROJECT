using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class PhongBanDAO
    {
        private readonly ProjectQlcongTrinhLtcsdlContext _context;

        public PhongBanDAO(ProjectQlcongTrinhLtcsdlContext context)
        {
            _context = context;
        }

        public List<PhongBanDTO> LayDanhSach()
        {
            return _context.PhongBans
                .Include(pb => pb.HoSoNhanSus)
                .OrderBy(pb => pb.MaPhongBan)
                .AsEnumerable()
                .Select(MapToDTO)
                .ToList();
        }

        public PhongBanDTO? LayTheoId(int maPhongBan)
        {
            var entity = _context.PhongBans
                .Include(pb => pb.HoSoNhanSus)
                .FirstOrDefault(pb => pb.MaPhongBan == maPhongBan);

            return entity == null ? null : MapToDTO(entity);
        }

        public bool KiemTraTonTaiId(int maPhongBan)
        {
            return _context.PhongBans.Any(pb => pb.MaPhongBan == maPhongBan);
        }

        public bool KiemTraTrungMaCode(string maCode, int? boQuaId = null)
        {
            string code = maCode.Trim().ToUpper();
            return _context.PhongBans.Any(pb =>
                pb.MaCode.ToUpper() == code && (!boQuaId.HasValue || pb.MaPhongBan != boQuaId.Value));
        }

        public bool KiemTraTrungTen(string tenPhongBan, int? boQuaId = null)
        {
            string ten = tenPhongBan.Trim().ToLower();
            return _context.PhongBans.Any(pb =>
                pb.TenPhongBan.ToLower() == ten && (!boQuaId.HasValue || pb.MaPhongBan != boQuaId.Value));
        }

        public int DemSoNhanSu(int maPhongBan)
        {
            return _context.HoSoNhanSus.Count(hs => hs.MaPhongBan == maPhongBan);
        }

        public PhongBanDTO ThemPhongBan(PhongBanDTO dto)
        {
            var entity = new PhongBan
            {
                MaCode = dto.MaCode.Trim().ToUpper(),
                TenPhongBan = dto.TenPhongBan.Trim(),
                MoTa = dto.MoTa?.Trim(),
                TrangThai = string.IsNullOrWhiteSpace(dto.TrangThai) ? "Hoạt động" : dto.TrangThai.Trim(),
                NgayTao = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified)
            };

            _context.PhongBans.Add(entity);
            _context.SaveChanges();

            return MapToDTO(entity);
        }

        public PhongBanDTO? CapNhatPhongBan(int maPhongBan, PhongBanDTO dto)
        {
            var entity = _context.PhongBans
                .Include(pb => pb.HoSoNhanSus)
                .FirstOrDefault(pb => pb.MaPhongBan == maPhongBan);

            if (entity == null) return null;

            entity.MaCode = dto.MaCode.Trim().ToUpper();
            entity.TenPhongBan = dto.TenPhongBan.Trim();
            entity.MoTa = dto.MoTa?.Trim();
            if (!string.IsNullOrWhiteSpace(dto.TrangThai))
                entity.TrangThai = dto.TrangThai.Trim();

            _context.SaveChanges();
            return MapToDTO(entity);
        }

        public bool XoaPhongBan(int maPhongBan)
        {
            var entity = _context.PhongBans.Find(maPhongBan);
            if (entity == null) return false;

            _context.PhongBans.Remove(entity);
            _context.SaveChanges();
            return true;
        }

        private static PhongBanDTO MapToDTO(PhongBan pb)
        {
            var truongPhong = pb.HoSoNhanSus
                .FirstOrDefault(hs =>
                    hs.TrangThai == "Đang làm việc" &&
                    (hs.CapBac == "Trưởng phòng" || hs.CapBac == "Ban Giám đốc"));

            return new PhongBanDTO
            {
                MaPhongBan = pb.MaPhongBan,
                MaCode = pb.MaCode,
                TenPhongBan = pb.TenPhongBan,
                MoTa = pb.MoTa,
                TrangThai = pb.TrangThai,
                NgayTao = pb.NgayTao,
                SoLuongNhanSu = pb.HoSoNhanSus.Count,
                TenTruongPhong = truongPhong?.HoTen
            };
        }
    }
}
