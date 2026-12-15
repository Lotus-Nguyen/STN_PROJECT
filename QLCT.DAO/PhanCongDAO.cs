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
                .Include(pc => pc.NguoiThuHoi)
                .Where(pc => pc.MaCt == code);

            if (chiDangThamGia)
                query = query.Where(pc => pc.TrangThai == "Đang tham gia");

            return query
                .OrderByDescending(pc => pc.TrangThai == "Đang tham gia")
                .ThenByDescending(pc => pc.NgayCap)
                .ThenByDescending(pc => pc.MaPhanCong)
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
                .Include(pc => pc.NguoiThuHoi)
                .Where(pc => pc.MaNd == maNd);

            if (chiDangThamGia)
                query = query.Where(pc => pc.TrangThai == "Đang tham gia");

            return query
                .OrderByDescending(pc => pc.TrangThai == "Đang tham gia")
                .ThenByDescending(pc => pc.NgayCap)
                .ThenByDescending(pc => pc.MaPhanCong)
                .AsEnumerable()
                .Select(MapToDTO)
                .ToList();
        }

        public PhanCongDuAnDTO? LayTheoMaPhanCong(int maPhanCong)
        {
            var entity = _context.PhanCongCongTrinhs
                .Include(pc => pc.MaCtNavigation)
                .Include(pc => pc.MaNdNavigation)
                    .ThenInclude(nd => nd.HoSoNhanSu)
                        .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .Include(pc => pc.NguoiPhanCong)
                .Include(pc => pc.NguoiThuHoi)
                .FirstOrDefault(pc => pc.MaPhanCong == maPhanCong);

            return entity == null ? null : MapToDTO(entity);
        }

        // Ưu tiên lấy bản ghi đang 'Đang tham gia'; nếu không có thì lấy bản ghi lịch sử mới nhất
        public PhanCongDuAnDTO? LayChiTiet(string maCt, int maNd)
        {
            string code = maCt.Trim();
            var entity = _context.PhanCongCongTrinhs
                .Include(pc => pc.MaCtNavigation)
                .Include(pc => pc.MaNdNavigation)
                    .ThenInclude(nd => nd.HoSoNhanSu)
                        .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .Include(pc => pc.NguoiPhanCong)
                .Include(pc => pc.NguoiThuHoi)
                .Where(pc => pc.MaCt == code && pc.MaNd == maNd)
                .OrderByDescending(pc => pc.TrangThai == "Đang tham gia")
                .ThenByDescending(pc => pc.NgayCap)
                .ThenByDescending(pc => pc.MaPhanCong)
                .FirstOrDefault();

            return entity == null ? null : MapToDTO(entity);
        }

        // B3 & AC-04: Lưu đủ lịch sử nhiều đợt cấp/thu hồi (INSERT dòng mới khi cấp lại sau thu hồi; không tạo trùng khi đang tham gia cùng vai trò)
        public (PhanCongDuAnDTO KetQua, string LoaiThaoTac, string? VaiTroCu) PhanCongHoacCapLai(PhanCongDuAnDTO dto)
        {
            string maCt = dto.MaCt.Trim();
            var active = _context.PhanCongCongTrinhs
                .FirstOrDefault(pc => pc.MaCt == maCt && pc.MaNd == dto.MaNd && pc.TrangThai == "Đang tham gia");

            string vaiTroMoi = dto.VaiTroTrongCt.Trim();

            if (active != null)
            {
                // AC-04: Gửi lặp cùng thao tác (cùng người + dự án + vai trò đang hiệu lực) -> idempotent, không tạo bản ghi trùng
                if (string.Equals(active.VaiTroTrongCt.Trim(), vaiTroMoi, StringComparison.OrdinalIgnoreCase))
                {
                    return (LayTheoMaPhanCong(active.MaPhanCong)!, "KHONG_DOI_TRUNG_LAP", active.VaiTroTrongCt);
                }

                string vaiTroCu = active.VaiTroTrongCt;
                active.VaiTroTrongCt = vaiTroMoi;
                active.NguoiPhanCongId = dto.NguoiPhanCongId ?? active.NguoiPhanCongId;
                if (!string.IsNullOrWhiteSpace(dto.GhiChu))
                    active.GhiChu = dto.GhiChu.Trim();

                _context.SaveChanges();
                return (LayTheoMaPhanCong(active.MaPhanCong)!, "CAP_NHAT_PHAN_CONG", vaiTroCu);
            }

            // Chưa có bản ghi hiệu lực -> INSERT dòng mới hoàn toàn để giữ nguyên lịch sử các đợt 'Đã thu hồi' trước đó
            bool tungBiThuHoi = _context.PhanCongCongTrinhs
                .Any(pc => pc.MaCt == maCt && pc.MaNd == dto.MaNd && pc.TrangThai == "Đã thu hồi");

            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            var entity = new PhanCongCongTrinh
            {
                MaCt = maCt,
                MaNd = dto.MaNd,
                VaiTroTrongCt = vaiTroMoi,
                NgayThamGia = dto.NgayThamGia ?? DateOnly.FromDateTime(DateTime.Now),
                NgayCap = now,
                TrangThai = "Đang tham gia",
                NguoiPhanCongId = dto.NguoiPhanCongId,
                GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim()
            };

            _context.PhanCongCongTrinhs.Add(entity);
            _context.SaveChanges();

            string loaiThaoTac = tungBiThuHoi ? "CAP_LAI_PHAN_CONG" : "PHAN_CONG_DU_AN";
            return (LayTheoMaPhanCong(entity.MaPhanCong)!, loaiThaoTac, null);
        }

        // Thu hồi bản ghi đang 'Đang tham gia' (chỉ kết thúc hiệu lực + ghi người/thời điểm thu hồi, không xóa dòng lịch sử)
        public PhanCongDuAnDTO? ThuHoiQuyen(ThuHoiQuyenDTO dto)
        {
            string maCt = dto.MaCt.Trim();
            var entity = _context.PhanCongCongTrinhs
                .FirstOrDefault(pc => pc.MaCt == maCt && pc.MaNd == dto.MaNd && pc.TrangThai == "Đang tham gia");
            if (entity == null) return null;

            entity.TrangThai = "Đã thu hồi";
            entity.NgayThuHoi = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            entity.NguoiThuHoiId = dto.NguoiThucHienId;
            if (!string.IsNullOrWhiteSpace(dto.LyDo))
                entity.GhiChu = dto.LyDo.Trim();

            _context.SaveChanges();
            return LayTheoMaPhanCong(entity.MaPhanCong);
        }

        private static PhanCongDuAnDTO MapToDTO(PhanCongCongTrinh pc)
        {
            return new PhanCongDuAnDTO
            {
                MaPhanCong = pc.MaPhanCong,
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
                NgayCap = pc.NgayCap,
                TrangThai = pc.TrangThai,
                NgayThuHoi = pc.NgayThuHoi,
                NguoiPhanCongId = pc.NguoiPhanCongId,
                TenNguoiPhanCong = pc.NguoiPhanCong?.HoTen,
                NguoiThuHoiId = pc.NguoiThuHoiId,
                TenNguoiThuHoi = pc.NguoiThuHoi?.HoTen,
                GhiChu = pc.GhiChu
            };
        }
    }
}
