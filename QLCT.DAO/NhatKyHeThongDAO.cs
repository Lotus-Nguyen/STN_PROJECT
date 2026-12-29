using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DAO.Logging;
using QLCT.DTO;

namespace QLCT.DAO
{
    /// <summary>
    /// Truy xuất bảng nhat_ky_he_thong và lich_su_email.
    /// Chỉ hỗ trợ INSERT và SELECT (không sửa, không xóa nhật ký truy vết).
    /// </summary>
    public class NhatKyHeThongDAO
    {
        private readonly ProjectQlcongTrinhSTNContext _context;

        public NhatKyHeThongDAO(ProjectQlcongTrinhSTNContext context)
        {
            _context = context;
        }

        // 1. Ghi mới một bản ghi nhật ký hệ thống (chỉ INSERT)
        public void GhiNhatKy(
            int? nguoiThucHienId,
            string hanhDong,
            string doiTuong,
            string? doiTuongId = null,
            string? moTa = null,
            string? duLieuCu = null,
            string? duLieuMoi = null)
        {
            var entity = new NhatKyHeThong
            {
                NguoiThucHienId = nguoiThucHienId,
                HanhDong = hanhDong,
                DoiTuong = doiTuong,
                DoiTuongId = doiTuongId,
                MoTa = moTa,
                DuLieuCu = duLieuCu,
                DuLieuMoi = duLieuMoi,
                ThoiGian = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified)
            };

            _context.NhatKyHeThongs.Add(entity);
            _context.SaveChanges();

            // Phần 4: Ghi đồng thời ra file .log rolling theo ngày trên server (Logs/activity-yyyy-MM-dd.log)
            RollingFileLogService.WriteActivity(
                nguoiThucHienId,
                hanhDong,
                doiTuong,
                doiTuongId,
                moTa,
                duLieuCu,
                duLieuMoi);
        }

        // 2. Truy vấn danh sách nhật ký hệ thống (mới nhất lên đầu, hỗ trợ lọc hành động, người dùng, từ khóa & khoảng ngày)
        public List<NhatKyHeThongDTO> LayDanhSachNhatKy(
            string? hanhDong = null,
            int? nguoiThucHienId = null,
            int soLuong = 100,
            string? tuKhoa = null,
            DateTime? tuNgay = null,
            DateTime? denNgay = null)
        {
            if (soLuong <= 0) soLuong = 100;
            if (soLuong > 500) soLuong = 500;

            var query = _context.NhatKyHeThongs
                .Include(nk => nk.NguoiThucHien)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(hanhDong))
            {
                string hd = hanhDong.Trim().ToLower();
                query = query.Where(nk => nk.HanhDong.ToLower().Contains(hd));
            }

            if (nguoiThucHienId.HasValue)
            {
                query = query.Where(nk => nk.NguoiThucHienId == nguoiThucHienId.Value);
            }

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = tuKhoa.Trim().ToLower();
                query = query.Where(nk =>
                    nk.HanhDong.ToLower().Contains(kw) ||
                    nk.DoiTuong.ToLower().Contains(kw) ||
                    (nk.MoTa != null && nk.MoTa.ToLower().Contains(kw)) ||
                    (nk.NguoiThucHien != null &&
                        (nk.NguoiThucHien.HoTen.ToLower().Contains(kw) || nk.NguoiThucHien.TenDangNhap.ToLower().Contains(kw))));
            }

            if (tuNgay.HasValue)
            {
                var start = DateTime.SpecifyKind(tuNgay.Value.Date, DateTimeKind.Unspecified);
                query = query.Where(nk => nk.ThoiGian >= start);
            }

            if (denNgay.HasValue)
            {
                var endExclusive = DateTime.SpecifyKind(denNgay.Value.Date.AddDays(1), DateTimeKind.Unspecified);
                query = query.Where(nk => nk.ThoiGian < endExclusive);
            }

            return query
                .OrderByDescending(nk => nk.ThoiGian)
                .ThenByDescending(nk => nk.MaNhatKyHt)
                .Take(soLuong)
                .Select(nk => new NhatKyHeThongDTO
                {
                    MaNhatKyHt = nk.MaNhatKyHt,
                    NguoiThucHienId = nk.NguoiThucHienId,
                    TenNguoiThucHien = nk.NguoiThucHien != null ? nk.NguoiThucHien.HoTen : "Hệ thống",
                    HanhDong = nk.HanhDong,
                    DoiTuong = nk.DoiTuong,
                    DoiTuongId = nk.DoiTuongId,
                    MoTa = nk.MoTa,
                    DuLieuCu = nk.DuLieuCu,
                    DuLieuMoi = nk.DuLieuMoi,
                    ThoiGian = nk.ThoiGian
                })
                .ToList();
        }

        // 3. Truy vấn danh sách lịch sử gửi email SMTP (mới nhất lên đầu)
        public List<LichSuEmailDTO> LayLichSuEmail(
            int? nguoiNhanId = null,
            string? loaiEmail = null,
            int soLuong = 100)
        {
            if (soLuong <= 0) soLuong = 100;
            if (soLuong > 500) soLuong = 500;

            var query = _context.LichSuEmails
                .Include(e => e.NguoiNhan)
                .Include(e => e.NguoiThuLai)
                .AsQueryable();

            if (nguoiNhanId.HasValue)
            {
                query = query.Where(e => e.NguoiNhanId == nguoiNhanId.Value);
            }

            if (!string.IsNullOrWhiteSpace(loaiEmail))
            {
                string le = loaiEmail.Trim().ToUpper();
                query = query.Where(e => e.LoaiEmail.ToUpper() == le);
            }

            return query
                .OrderByDescending(e => e.ThoiGianGui)
                .ThenByDescending(e => e.MaEmail)
                .Take(soLuong)
                .Select(e => new LichSuEmailDTO
                {
                    MaEmail = e.MaEmail,
                    NguoiNhanId = e.NguoiNhanId,
                    TenNguoiNhan = e.NguoiNhan != null ? e.NguoiNhan.HoTen : null,
                    EmailNhan = e.EmailNhan,
                    LoaiEmail = e.LoaiEmail,
                    TieuDe = e.TieuDe,
                    NoiDungTomTat = e.NoiDungTomTat,
                    TrangThaiGui = e.TrangThaiGui,
                    LoiChiTiet = e.LoiChiTiet,
                    ThoiGianGui = e.ThoiGianGui,
                    MaPhanCong = e.MaPhanCong,
                    MaCt = e.MaCt,
                    SoLanGui = e.SoLanGui,
                    LanThuLaiCuoi = e.LanThuLaiCuoi,
                    NguoiThuLaiId = e.NguoiThuLaiId,
                    TenNguoiThuLai = e.NguoiThuLai != null ? e.NguoiThuLai.HoTen : null
                })
                .ToList();
        }
    }
}
