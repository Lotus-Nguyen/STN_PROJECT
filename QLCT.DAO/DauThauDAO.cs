using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class DauThauDAO
    {
        private readonly ProjectQlcongTrinhSTNContext _context;

        public DauThauDAO(ProjectQlcongTrinhSTNContext context)
        {
            _context = context;
        }

        public List<HoSoDauThauDTO> LayDanhSach(string? trangThai = null, string? tuKhoa = null)
        {
            var query = _context.HoSoDauThaus
                .Include(dt => dt.NguoiTao)
                .Include(dt => dt.NguoiDongGoi)
                .Include(dt => dt.MaCtChuyenGiaoNavigation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                string tt = trangThai.Trim();
                query = query.Where(dt => dt.TrangThai == tt);
            }

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = tuKhoa.Trim().ToLower();
                query = query.Where(dt =>
                    dt.MaGoiThau.ToLower().Contains(kw) ||
                    dt.TenGoiThau.ToLower().Contains(kw) ||
                    dt.ChuDauTu.ToLower().Contains(kw) ||
                    (dt.MaCtChuyenGiao != null && dt.MaCtChuyenGiao.ToLower().Contains(kw)));
            }

            return query
                .OrderByDescending(dt => dt.NgayTao)
                .ThenBy(dt => dt.MaGoiThau)
                .AsEnumerable()
                .Select(MapToDTO)
                .ToList();
        }

        public HoSoDauThauDTO? LayTheoMa(string maGoiThau)
        {
            string code = maGoiThau.Trim().ToUpper();
            var entity = _context.HoSoDauThaus
                .Include(dt => dt.NguoiTao)
                .Include(dt => dt.NguoiDongGoi)
                .Include(dt => dt.MaCtChuyenGiaoNavigation)
                .FirstOrDefault(dt => dt.MaGoiThau.ToUpper() == code);

            return entity == null ? null : MapToDTO(entity);
        }

        public bool KiemTraTonTaiGoiThau(string maGoiThau)
        {
            string code = maGoiThau.Trim().ToUpper();
            return _context.HoSoDauThaus.Any(dt => dt.MaGoiThau.ToUpper() == code);
        }

        public bool KiemTraTonTaiCongTrinh(string maCt)
        {
            string code = maCt.Trim().ToUpper();
            return _context.CongTrinhs.Any(ct => ct.MaCt.ToUpper() == code);
        }

        public HoSoDauThauDTO ThemMoi(TaoHoSoDauThauDTO dto, int nguoiTaoId)
        {
            var entity = new HoSoDauThau
            {
                MaGoiThau = dto.MaGoiThau.Trim().ToUpper(),
                TenGoiThau = dto.TenGoiThau.Trim(),
                ChuDauTu = dto.ChuDauTu.Trim(),
                DiaDiem = string.IsNullOrWhiteSpace(dto.DiaDiem) ? null : dto.DiaDiem.Trim(),
                GiaDuThau = dto.GiaDuThau,
                NgayMoThau = dto.NgayMoThau,
                NgayNopHoSo = dto.NgayNopHoSo,
                NgayKhoiCongDuKien = dto.NgayKhoiCongDuKien,
                NgayHoanThanhDuKien = dto.NgayHoanThanhDuKien,
                ThoiGianThucHien = string.IsNullOrWhiteSpace(dto.ThoiGianThucHien) ? null : dto.ThoiGianThucHien.Trim(),
                MucTieu = string.IsNullOrWhiteSpace(dto.MucTieu) ? null : dto.MucTieu.Trim(),
                TomLuoc = string.IsNullOrWhiteSpace(dto.TomLuoc) ? null : dto.TomLuoc.Trim(),
                TrangThai = string.IsNullOrWhiteSpace(dto.TrangThai) ? "Đang chuẩn bị" : dto.TrangThai.Trim(),
                NguoiTaoId = nguoiTaoId,
                NgayTao = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified),
                GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim()
            };

            _context.HoSoDauThaus.Add(entity);
            _context.SaveChanges();
            return LayTheoMa(entity.MaGoiThau)!;
        }

        public HoSoDauThauDTO? CapNhat(string maGoiThau, CapNhatHoSoDauThauDTO dto)
        {
            string code = maGoiThau.Trim().ToUpper();
            var entity = _context.HoSoDauThaus.FirstOrDefault(dt => dt.MaGoiThau.ToUpper() == code);
            if (entity == null) return null;

            entity.TenGoiThau = dto.TenGoiThau.Trim();
            entity.ChuDauTu = dto.ChuDauTu.Trim();
            entity.DiaDiem = string.IsNullOrWhiteSpace(dto.DiaDiem) ? null : dto.DiaDiem.Trim();
            entity.GiaDuThau = dto.GiaDuThau;
            entity.NgayMoThau = dto.NgayMoThau;
            entity.NgayNopHoSo = dto.NgayNopHoSo;
            entity.NgayKhoiCongDuKien = dto.NgayKhoiCongDuKien;
            entity.NgayHoanThanhDuKien = dto.NgayHoanThanhDuKien;
            entity.ThoiGianThucHien = string.IsNullOrWhiteSpace(dto.ThoiGianThucHien) ? null : dto.ThoiGianThucHien.Trim();
            entity.MucTieu = string.IsNullOrWhiteSpace(dto.MucTieu) ? null : dto.MucTieu.Trim();
            entity.TomLuoc = string.IsNullOrWhiteSpace(dto.TomLuoc) ? null : dto.TomLuoc.Trim();
            entity.TrangThai = dto.TrangThai.Trim();
            entity.GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim();

            _context.SaveChanges();
            return LayTheoMa(entity.MaGoiThau);
        }

        /// <summary>
        /// Phần 5: Transaction đóng gói hoàn tất đấu thầu (Trúng thầu -> Đã chuyển thi công)
        /// và tự động khởi tạo Hồ sơ Công trình (cong_trinh) liên kết ngược về ma_goi_thau.
        /// </summary>
        public (HoSoDauThauDTO HoSoDauThau, CongTrinhDTO CongTrinhMoi) DongGoiChuyenThiCong(
            string maGoiThau,
            string maCtMoi,
            DateOnly ngayKhoiCong,
            DateOnly ngayHoanThanhDuKien,
            int? nguoiQuanLyId,
            int nguoiDongGoiId,
            string? ghiChu)
        {
            using var transaction = _context.Database.BeginTransaction();
            try
            {
                string code = maGoiThau.Trim().ToUpper();
                var dt = _context.HoSoDauThaus.First(x => x.MaGoiThau.ToUpper() == code);
                var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

                var ct = new CongTrinh
                {
                    MaCt = maCtMoi,
                    TenCongTrinh = dt.TenGoiThau.Length > 200 ? dt.TenGoiThau[..200] : dt.TenGoiThau,
                    ChuDauTu = dt.ChuDauTu,
                    DiaDiem = dt.DiaDiem,
                    GiaTriHopDong = dt.GiaDuThau,
                    NgayKhoiTao = DateOnly.FromDateTime(DateTime.Today),
                    NgayKhoiCong = ngayKhoiCong,
                    NgayHoanThanhDuKien = ngayHoanThanhDuKien,
                    ThoiGianThucHien = dt.ThoiGianThucHien ?? $"{Math.Max(1, (ngayHoanThanhDuKien.DayNumber - ngayKhoiCong.DayNumber) / 30)} tháng",
                    MucTieu = dt.MucTieu,
                    TomLuoc = string.IsNullOrWhiteSpace(dt.TomLuoc)
                        ? $"Chuyển giao từ hồ sơ đấu thầu trúng thầu {dt.MaGoiThau}."
                        : dt.TomLuoc,
                    TrangThai = "Đang triển khai",
                    NguoiTaoId = nguoiDongGoiId,
                    NguoiQuanLyId = nguoiQuanLyId,
                    MaGoiThau = dt.MaGoiThau
                };

                _context.CongTrinhs.Add(ct);
                _context.SaveChanges();

                dt.TrangThai = "Đã chuyển thi công";
                dt.MaCtChuyenGiao = ct.MaCt;
                dt.NguoiDongGoiId = nguoiDongGoiId;
                dt.NgayDongGoi = now;
                if (!string.IsNullOrWhiteSpace(ghiChu))
                {
                    dt.GhiChu = string.IsNullOrWhiteSpace(dt.GhiChu)
                        ? ghiChu.Trim()
                        : $"{dt.GhiChu} | Đóng gói: {ghiChu.Trim()}";
                }

                _context.SaveChanges();
                transaction.Commit();

                var dtDto = LayTheoMa(dt.MaGoiThau)!;
                var ctDto = new CongTrinhDTO
                {
                    MaCt = ct.MaCt,
                    TenCongTrinh = ct.TenCongTrinh,
                    ChuDauTu = ct.ChuDauTu,
                    DiaDiem = ct.DiaDiem,
                    GiaTriHopDong = ct.GiaTriHopDong,
                    NgayKhoiCong = ct.NgayKhoiCong,
                    NgayHoanThanhDuKien = ct.NgayHoanThanhDuKien,
                    TrangThai = ct.TrangThai,
                    NgayKhoiTao = ct.NgayKhoiTao,
                    ThoiGianThucHien = ct.ThoiGianThucHien,
                    MucTieu = ct.MucTieu,
                    TomLuoc = ct.TomLuoc,
                    NguoiTaoId = ct.NguoiTaoId,
                    NguoiQuanLyId = ct.NguoiQuanLyId,
                    MaGoiThau = ct.MaGoiThau
                };

                return (dtDto, ctDto);
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private static HoSoDauThauDTO MapToDTO(HoSoDauThau dt)
        {
            return new HoSoDauThauDTO
            {
                MaGoiThau = dt.MaGoiThau,
                TenGoiThau = dt.TenGoiThau,
                ChuDauTu = dt.ChuDauTu,
                DiaDiem = dt.DiaDiem,
                GiaDuThau = dt.GiaDuThau,
                NgayMoThau = dt.NgayMoThau,
                NgayNopHoSo = dt.NgayNopHoSo,
                NgayKhoiCongDuKien = dt.NgayKhoiCongDuKien,
                NgayHoanThanhDuKien = dt.NgayHoanThanhDuKien,
                ThoiGianThucHien = dt.ThoiGianThucHien,
                MucTieu = dt.MucTieu,
                TomLuoc = dt.TomLuoc,
                TrangThai = dt.TrangThai,
                NguoiTaoId = dt.NguoiTaoId,
                TenNguoiTao = dt.NguoiTao?.HoTen,
                NgayTao = dt.NgayTao,
                NguoiDongGoiId = dt.NguoiDongGoiId,
                TenNguoiDongGoi = dt.NguoiDongGoi?.HoTen,
                NgayDongGoi = dt.NgayDongGoi,
                MaCtChuyenGiao = dt.MaCtChuyenGiao,
                TenCongTrinhChuyenGiao = dt.MaCtChuyenGiaoNavigation?.TenCongTrinh,
                GhiChu = dt.GhiChu
            };
        }
    }
}
