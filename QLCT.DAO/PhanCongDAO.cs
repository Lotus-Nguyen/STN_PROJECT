using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class PhanCongDAO
    {
        private readonly ProjectQlcongTrinhLtcsdlContext _context;

        public PhanCongDAO(ProjectQlcongTrinhLtcsdlContext context)
        {
            _context = context;
        }

        public List<PhanCongDuAnDTO> LayTheoCongTrinh(string maCt, bool chiDangThamGia = false)
        {
            string code = maCt.Trim();
            var query = _context.PhanCongCongTrinhs
                .Include(pc => pc.MaCtNavigation)
                .Include(pc => pc.MaNdNavigation)
                    .ThenInclude(nd => nd.HoSoNhanSu)
                        .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .Include(pc => pc.NguoiPhanCong)
                .Where(pc => pc.MaCt == code);

            if (chiDangThamGia)
                query = query.Where(pc => pc.TrangThai == "Đang tham gia");

            return query
                .OrderByDescending(pc => pc.TrangThai == "Đang tham gia")
                .ThenByDescending(pc => pc.NgayThamGia)
                .AsEnumerable()
                .Select(MapToDTO)
                .ToList();
        }

        public List<PhanCongDuAnDTO> LayTheoNhanSu(int maNd, bool chiDangThamGia = false)
        {
            var query = _context.PhanCongCongTrinhs
                .Include(pc => pc.MaCtNavigation)
                .Include(pc => pc.MaNdNavigation)
                    .ThenInclude(nd => nd.HoSoNhanSu)
                        .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .Include(pc => pc.NguoiPhanCong)
                .Where(pc => pc.MaNd == maNd);

            if (chiDangThamGia)
                query = query.Where(pc => pc.TrangThai == "Đang tham gia");

            return query
                .OrderByDescending(pc => pc.TrangThai == "Đang tham gia")
                .ThenByDescending(pc => pc.NgayThamGia)
                .AsEnumerable()
                .Select(MapToDTO)
                .ToList();
        }

        public PhanCongDuAnDTO? LayChiTiet(string maCt, int maNd)
        {
            var entity = _context.PhanCongCongTrinhs
                .Include(pc => pc.MaCtNavigation)
                .Include(pc => pc.MaNdNavigation)
                    .ThenInclude(nd => nd.HoSoNhanSu)
                        .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .Include(pc => pc.NguoiPhanCong)
                .FirstOrDefault(pc => pc.MaCt == maCt && pc.MaNd == maNd);

            return entity == null ? null : MapToDTO(entity);
        }

        // Gán mới, cập nhật vai trò hoặc cấp lại quyền cho nhân sự từng bị thu hồi (vì PK là (ma_ct, ma_nd))
        public (PhanCongDuAnDTO KetQua, string LoaiThaoTac, string? VaiTroCu) PhanCongHoacCapLai(PhanCongDuAnDTO dto)
        {
            string maCt = dto.MaCt.Trim();
            var existing = _context.PhanCongCongTrinhs.Find(maCt, dto.MaNd);
            string loaiThaoTac;
            string? vaiTroCu = existing?.VaiTroTrongCt;

            if (existing != null)
            {
                loaiThaoTac = existing.TrangThai == "Đã thu hồi" ? "CAP_LAI_PHAN_CONG" : "CAP_NHAT_PHAN_CONG";
                existing.VaiTroTrongCt = dto.VaiTroTrongCt.Trim();
                existing.TrangThai = "Đang tham gia";
                existing.NgayThuHoi = null;
                existing.NgayThamGia = dto.NgayThamGia ?? DateOnly.FromDateTime(DateTime.Now);
                existing.NguoiPhanCongId = dto.NguoiPhanCongId ?? existing.NguoiPhanCongId;
                existing.GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? existing.GhiChu : dto.GhiChu.Trim();
            }
            else
            {
                loaiThaoTac = "PHAN_CONG_DU_AN";
                var entity = new PhanCongCongTrinh
                {
                    MaCt = maCt,
                    MaNd = dto.MaNd,
                    VaiTroTrongCt = dto.VaiTroTrongCt.Trim(),
                    NgayThamGia = dto.NgayThamGia ?? DateOnly.FromDateTime(DateTime.Now),
                    TrangThai = "Đang tham gia",
                    NguoiPhanCongId = dto.NguoiPhanCongId,
                    GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim()
                };
                _context.PhanCongCongTrinhs.Add(entity);
            }

            _context.SaveChanges();
            return (LayChiTiet(maCt, dto.MaNd)!, loaiThaoTac, vaiTroCu);
        }

        public PhanCongDuAnDTO? ThuHoiQuyen(ThuHoiQuyenDTO dto)
        {
            string maCt = dto.MaCt.Trim();
            var entity = _context.PhanCongCongTrinhs.Find(maCt, dto.MaNd);
            if (entity == null) return null;

            entity.TrangThai = "Đã thu hồi";
            entity.NgayThuHoi = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            if (!string.IsNullOrWhiteSpace(dto.LyDo))
                entity.GhiChu = dto.LyDo.Trim();

            _context.SaveChanges();
            return LayChiTiet(maCt, dto.MaNd);
        }

        private static PhanCongDuAnDTO MapToDTO(PhanCongCongTrinh pc)
        {
            return new PhanCongDuAnDTO
            {
                MaCt = pc.MaCt,
                TenCongTrinh = pc.MaCtNavigation?.TenCongTrinh,
                MaNd = pc.MaNd,
                HoTen = pc.MaNdNavigation?.HoTen,
                Email = pc.MaNdNavigation?.Email,
                TenPhongBan = pc.MaNdNavigation?.HoSoNhanSu?.MaPhongBanNavigation?.TenPhongBan,
                CapBac = pc.MaNdNavigation?.HoSoNhanSu?.CapBac,
                ChucDanh = pc.MaNdNavigation?.HoSoNhanSu?.ChucDanh,
                VaiTroTrongCt = pc.VaiTroTrongCt,
                NgayThamGia = pc.NgayThamGia,
                TrangThai = pc.TrangThai,
                NgayThuHoi = pc.NgayThuHoi,
                NguoiPhanCongId = pc.NguoiPhanCongId,
                TenNguoiPhanCong = pc.NguoiPhanCong?.HoTen,
                GhiChu = pc.GhiChu
            };
        }
    }
}
