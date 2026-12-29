using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class CongTrinhDAO
    {
        private readonly ProjectQlcongTrinhSTNContext _context;

        public CongTrinhDAO(ProjectQlcongTrinhSTNContext context)
        {
            _context = context;
        }

        // 1. Lấy danh sách công trình (có hỗ trợ tìm kiếm theo mã, tên hoặc chủ đầu tư)
        public List<CongTrinhDTO> LayDanhSach(string? tuKhoa = null)
        {
            var query = _context.CongTrinhs
                .Include(ct => ct.NguoiQuanLy)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = tuKhoa.Trim().ToLower();
                query = query.Where(ct =>
                    ct.MaCt.ToLower().Contains(kw) ||
                    ct.TenCongTrinh.ToLower().Contains(kw) ||
                    ct.ChuDauTu.ToLower().Contains(kw));
            }

            return query
                .OrderBy(ct => ct.MaCt)
                .Select(ct => new CongTrinhDTO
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
                    TenNguoiQuanLy = ct.NguoiQuanLy != null ? ct.NguoiQuanLy.HoTen : null,
                    MaGoiThau = ct.MaGoiThau
                })
                .ToList();
        }

        // 2. Lấy chi tiết 1 công trình theo mã
        public CongTrinhDTO? LayTheoMa(string maCt)
        {
            return _context.CongTrinhs
                .Include(ct => ct.NguoiQuanLy)
                .Where(ct => ct.MaCt == maCt)
                .Select(ct => new CongTrinhDTO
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
                    TenNguoiQuanLy = ct.NguoiQuanLy != null ? ct.NguoiQuanLy.HoTen : null,
                    MaGoiThau = ct.MaGoiThau
                })
                .FirstOrDefault();
        }

        public bool KiemTraTonTaiCongTrinh(string maCt)
        {
            return _context.CongTrinhs.Any(ct => ct.MaCt == maCt);
        }

        // 3. Thêm mới hồ sơ công trình (tương thích luồng cũ + lưu các trường mới)
        public void ThemCongTrinh(CongTrinhDTO dto)
        {
            var entity = new CongTrinh
            {
                MaCt = dto.MaCt,
                TenCongTrinh = dto.TenCongTrinh,
                ChuDauTu = dto.ChuDauTu,
                DiaDiem = dto.DiaDiem,
                GiaTriHopDong = dto.GiaTriHopDong,
                NgayKhoiCong = dto.NgayKhoiCong,
                NgayHoanThanhDuKien = dto.NgayHoanThanhDuKien,
                TrangThai = string.IsNullOrWhiteSpace(dto.TrangThai) ? "Đang triển khai" : dto.TrangThai,
                NgayKhoiTao = dto.NgayKhoiTao ?? DateOnly.FromDateTime(DateTime.Now),
                ThoiGianThucHien = dto.ThoiGianThucHien,
                MucTieu = dto.MucTieu,
                TomLuoc = dto.TomLuoc,
                NguoiTaoId = dto.NguoiTaoId,
                NguoiQuanLyId = dto.NguoiQuanLyId
            };

            _context.CongTrinhs.Add(entity);
            _context.SaveChanges();
        }

        // 3b. Admin khởi tạo dự án mới theo KhoiTaoDuAnDTO (FR-04)
        public CongTrinhDTO KhoiTaoDuAn(KhoiTaoDuAnDTO dto)
        {
            var ngayKhoiTao = dto.NgayKhoiTao ?? DateOnly.FromDateTime(DateTime.Now);
            var entity = new CongTrinh
            {
                MaCt = dto.MaCt.Trim().ToUpper(),
                TenCongTrinh = dto.TenCongTrinh.Trim(),
                ChuDauTu = string.IsNullOrWhiteSpace(dto.ChuDauTu) ? "Nội bộ công ty" : dto.ChuDauTu.Trim(),
                DiaDiem = string.IsNullOrWhiteSpace(dto.DiaDiem) ? null : dto.DiaDiem.Trim(),
                GiaTriHopDong = dto.GiaTriHopDong,
                NgayKhoiTao = ngayKhoiTao,
                NgayKhoiCong = dto.NgayKhoiCong,
                NgayHoanThanhDuKien = dto.NgayHoanThanhDuKien,
                ThoiGianThucHien = string.IsNullOrWhiteSpace(dto.ThoiGianThucHien)
                    ? $"{dto.NgayHoanThanhDuKien.DayNumber - dto.NgayKhoiCong.DayNumber} ngày"
                    : dto.ThoiGianThucHien.Trim(),
                MucTieu = string.IsNullOrWhiteSpace(dto.MucTieu) ? null : dto.MucTieu.Trim(),
                TomLuoc = string.IsNullOrWhiteSpace(dto.TomLuoc) ? null : dto.TomLuoc.Trim(),
                TrangThai = string.IsNullOrWhiteSpace(dto.TrangThai) ? "Đang triển khai" : dto.TrangThai.Trim(),
                NguoiTaoId = dto.NguoiTaoId,
                NguoiQuanLyId = dto.NguoiQuanLyId
            };

            _context.CongTrinhs.Add(entity);
            _context.SaveChanges();

            return LayTheoMa(entity.MaCt)!;
        }

        // 4. Cập nhật hồ sơ công trình (hỗ trợ cả các trường dự án mới & Manager phụ trách)
        public bool CapNhatCongTrinh(string maCt, CongTrinhDTO dto)
        {
            var entity = _context.CongTrinhs.Find(maCt);
            if (entity == null) return false;

            entity.TenCongTrinh = dto.TenCongTrinh;
            entity.ChuDauTu = dto.ChuDauTu;
            entity.DiaDiem = dto.DiaDiem;
            entity.GiaTriHopDong = dto.GiaTriHopDong;
            entity.NgayKhoiCong = dto.NgayKhoiCong;
            entity.NgayHoanThanhDuKien = dto.NgayHoanThanhDuKien;
            if (!string.IsNullOrWhiteSpace(dto.TrangThai))
                entity.TrangThai = dto.TrangThai.Trim();
            if (dto.NgayKhoiTao.HasValue)
                entity.NgayKhoiTao = dto.NgayKhoiTao.Value;
            if (dto.ThoiGianThucHien != null)
                entity.ThoiGianThucHien = dto.ThoiGianThucHien;
            if (dto.MucTieu != null)
                entity.MucTieu = dto.MucTieu;
            if (dto.TomLuoc != null)
                entity.TomLuoc = dto.TomLuoc;
            entity.NguoiQuanLyId = dto.NguoiQuanLyId;

            _context.SaveChanges();
            return true;
        }

        // 5. Xóa công trình
        public bool XoaCongTrinh(string maCt)
        {
            var entity = _context.CongTrinhs.Find(maCt);
            if (entity == null) return false;

            _context.CongTrinhs.Remove(entity);
            _context.SaveChanges();
            return true;
        }

        // 6. Lấy danh sách Ban chỉ huy đang tham gia của một công trình
        public List<PhanCongDTO> LayBanChiHuy(string maCt)
        {
            return _context.PhanCongCongTrinhs
                .Include(pc => pc.MaNdNavigation)
                .Where(pc => pc.MaCt == maCt && pc.TrangThai == "Đang tham gia")
                .Select(pc => new PhanCongDTO
                {
                    MaCt = pc.MaCt,
                    MaNd = pc.MaNd,
                    HoTen = pc.MaNdNavigation.HoTen,
                    VaiTroTrongCt = pc.VaiTroTrongCt,
                    NgayThamGia = pc.NgayThamGia,
                    TrangThai = pc.TrangThai,
                    GhiChu = pc.GhiChu
                })
                .ToList();
        }

        public bool KiemTraTonTaiNguoiDung(int maNd)
        {
            return _context.NguoiDungs.Any(nd => nd.MaNd == maNd);
        }

        public string? LayTrangThaiNguoiDung(int maNd)
        {
            return _context.NguoiDungs
                .Where(nd => nd.MaNd == maNd)
                .Select(nd => nd.TrangThai)
                .FirstOrDefault();
        }

        public bool KiemTraDaPhanCong(string maCt, int maNd)
        {
            return _context.PhanCongCongTrinhs.Any(pc => pc.MaCt == maCt && pc.MaNd == maNd && pc.TrangThai == "Đang tham gia");
        }

        // 7. Phân công nhân sự vào công trình (tương thích luồng cũ + hỗ trợ khóa chính ma_phan_cong nhiều dòng)
        public void ThemPhanCong(PhanCongDTO dto)
        {
            var existing = _context.PhanCongCongTrinhs
                .FirstOrDefault(pc => pc.MaCt == dto.MaCt && pc.MaNd == dto.MaNd && pc.TrangThai == "Đang tham gia");
            if (existing != null)
            {
                existing.VaiTroTrongCt = dto.VaiTroTrongCt;
                existing.NgayThamGia = dto.NgayThamGia == default ? DateOnly.FromDateTime(DateTime.Now) : dto.NgayThamGia;
                existing.GhiChu = dto.GhiChu;
            }
            else
            {
                var entity = new PhanCongCongTrinh
                {
                    MaCt = dto.MaCt,
                    MaNd = dto.MaNd,
                    VaiTroTrongCt = dto.VaiTroTrongCt,
                    NgayThamGia = dto.NgayThamGia == default ? DateOnly.FromDateTime(DateTime.Now) : dto.NgayThamGia,
                    NgayCap = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified),
                    TrangThai = "Đang tham gia",
                    GhiChu = dto.GhiChu
                };
                _context.PhanCongCongTrinhs.Add(entity);
            }

            _context.SaveChanges();
        }

        // 8. Gọi Function fn_thong_ke_cong_trinh trong PostgreSQL
        public ThongKeCongTrinhDTO? LayThongKeCongTrinh(string maCt)
        {
            string sql = @"
                SELECT
                    ma_ct AS ""MaCt"",
                    ten_cong_trinh AS ""TenCongTrinh"",
                    trang_thai AS ""TrangThai"",
                    tong_so_nhat_ky AS ""TongSoNhatKy"",
                    tien_do_hien_tai AS ""TienDoHienTai"",
                    tong_phieu_vat_tu AS ""TongPhieuVatTu"",
                    so_phieu_da_duyet AS ""SoPhieuDaDuyet""
                FROM fn_thong_ke_cong_trinh({0})";

            return _context.Database
                .SqlQueryRaw<ThongKeCongTrinhDTO>(sql, maCt)
                .AsEnumerable()
                .FirstOrDefault();
        }

        // 9. Lấy danh sách dự án của User (CHỈ lấy dự án đang ở trạng thái 'Đang tham gia')
        public List<DuAnCuaToiDTO> LayDuAnCuaToi(int maNd)
        {
            var phanCongs = _context.PhanCongCongTrinhs
                .Include(pc => pc.MaCtNavigation)
                .Where(pc => pc.MaNd == maNd && pc.TrangThai == "Đang tham gia")
                .OrderByDescending(pc => pc.NgayThamGia)
                .ToList();

            if (phanCongs.Count == 0)
                return new List<DuAnCuaToiDTO>();

            var dsMaCt = phanCongs.Select(pc => pc.MaCt).Distinct().ToList();

            // Nạp danh sách thành viên đang tham gia cho toàn bộ dự án trong 1 query
            var thanhViens = _context.PhanCongCongTrinhs
                .Include(pc => pc.MaNdNavigation)
                    .ThenInclude(nd => nd.HoSoNhanSu)
                        .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .Include(pc => pc.NguoiPhanCong)
                .Where(pc => dsMaCt.Contains(pc.MaCt) && pc.TrangThai == "Đang tham gia")
                .ToList()
                .GroupBy(pc => pc.MaCt)
                .ToDictionary(g => g.Key, g => g.Select(pc => new PhanCongDuAnDTO
                {
                    MaCt = pc.MaCt,
                    MaNd = pc.MaNd,
                    HoTen = pc.MaNdNavigation.HoTen,
                    Email = pc.MaNdNavigation.Email,
                    TenPhongBan = pc.MaNdNavigation.HoSoNhanSu?.MaPhongBanNavigation?.TenPhongBan,
                    CapBac = pc.MaNdNavigation.HoSoNhanSu?.CapBac,
                    ChucDanh = pc.MaNdNavigation.HoSoNhanSu?.ChucDanh,
                    VaiTroTrongCt = pc.VaiTroTrongCt,
                    NgayThamGia = pc.NgayThamGia,
                    TrangThai = pc.TrangThai,
                    NguoiPhanCongId = pc.NguoiPhanCongId,
                    TenNguoiPhanCong = pc.NguoiPhanCong?.HoTen,
                    GhiChu = pc.GhiChu
                }).ToList());

            var ketQua = new List<DuAnCuaToiDTO>();
            foreach (var pc in phanCongs)
            {
                var ct = pc.MaCtNavigation;
                var thongKe = LayThongKeCongTrinh(ct.MaCt);

                ketQua.Add(new DuAnCuaToiDTO
                {
                    MaCt = ct.MaCt,
                    TenCongTrinh = ct.TenCongTrinh,
                    ChuDauTu = ct.ChuDauTu,
                    DiaDiem = ct.DiaDiem,
                    GiaTriHopDong = ct.GiaTriHopDong,
                    NgayKhoiTao = ct.NgayKhoiTao,
                    NgayKhoiCong = ct.NgayKhoiCong,
                    NgayHoanThanhDuKien = ct.NgayHoanThanhDuKien,
                    ThoiGianThucHien = ct.ThoiGianThucHien,
                    MucTieu = ct.MucTieu,
                    TomLuoc = ct.TomLuoc,
                    TrangThai = ct.TrangThai,
                    VaiTroTrongCt = pc.VaiTroTrongCt,
                    NgayThamGia = pc.NgayThamGia,
                    TrangThaiPhanCong = pc.TrangThai,
                    TienDoHienTai = thongKe?.TienDoHienTai ?? 0,
                    TongSoNhatKy = thongKe?.TongSoNhatKy ?? 0,
                    TongPhieuVatTu = thongKe?.TongPhieuVatTu ?? 0,
                    SoPhieuDaDuyet = thongKe?.SoPhieuDaDuyet ?? 0,
                    DanhSachThanhVien = thanhViens.TryGetValue(ct.MaCt, out var tv) ? tv : new List<PhanCongDuAnDTO>()
                });
            }

            return ketQua;
        }
    }
}
