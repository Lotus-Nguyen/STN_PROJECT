using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class VatTuDAO
    {
        private readonly ProjectQlcongTrinhSTNContext _context;

        public VatTuDAO(ProjectQlcongTrinhSTNContext context)
        {
            _context = context;
        }

        // 1. Lấy danh sách phiếu yêu cầu vật tư (hỗ trợ lọc theo mã công trình và trạng thái duyệt)
        public List<PhieuVatTuDTO> LayDanhSachPhieu(string? maCt = null, string? trangThai = null)
        {
            var query = _context.PhieuYeuCauVatTus
                .Include(p => p.MaCtNavigation)
                .Include(p => p.NguoiYeuCau)
                .Include(p => p.NguoiDuyetVt)
                .Include(p => p.NguoiDuyetKt)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(maCt))
            {
                string ctFilter = maCt.Trim();
                query = query.Where(p => p.MaCt == ctFilter);
            }

            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                string ttFilter = trangThai.Trim();
                query = query.Where(p => p.TrangThaiDuyet == ttFilter);
            }

            var dsPhieu = query
                .OrderByDescending(p => p.NgayLap)
                .ThenByDescending(p => p.MaPhieu)
                .Select(p => new PhieuVatTuDTO
                {
                    MaPhieu = p.MaPhieu,
                    MaCt = p.MaCt,
                    TenCongTrinh = p.MaCtNavigation != null ? p.MaCtNavigation.TenCongTrinh : null,
                    NguoiYeuCauId = p.NguoiYeuCauId,
                    TenNguoiYeuCau = p.NguoiYeuCau != null ? p.NguoiYeuCau.HoTen : null,
                    NgayLap = p.NgayLap,
                    TrangThaiDuyet = p.TrangThaiDuyet,
                    GhiChu = p.GhiChu,
                    NguoiDuyetVtId = p.NguoiDuyetVtId,
                    TenNguoiDuyetVt = p.NguoiDuyetVt != null ? p.NguoiDuyetVt.HoTen : null,
                    NgayDuyetVt = p.NgayDuyetVt,
                    NguoiDuyetKtId = p.NguoiDuyetKtId,
                    TenNguoiDuyetKt = p.NguoiDuyetKt != null ? p.NguoiDuyetKt.HoTen : null,
                    NgayDuyetKt = p.NgayDuyetKt
                })
                .ToList();

            // Lấy kèm danh sách chi tiết vật tư cho từng phiếu
            var maPhieuList = dsPhieu.Select(p => p.MaPhieu).ToList();
            var dsChiTiet = _context.ChiTietYeuCauVatTus
                .Where(ct => maPhieuList.Contains(ct.MaPhieu))
                .ToList();

            foreach (var phieu in dsPhieu)
            {
                phieu.ChiTietVatTus = dsChiTiet
                    .Where(ct => ct.MaPhieu == phieu.MaPhieu)
                    .Select(ct => new ChiTietVatTuDTO
                    {
                        MaChiTiet = ct.MaChiTiet,
                        TenVatTu = ct.TenVatTu,
                        DonViTinh = ct.DonViTinh,
                        SoLuongYeuCau = ct.SoLuongYeuCau
                    })
                    .ToList();
            }

            return dsPhieu;
        }

        // 2. Lấy chi tiết 1 phiếu theo mã phiếu
        public PhieuVatTuDTO? LayChiTietPhieu(int maPhieu)
        {
            var phieu = _context.PhieuYeuCauVatTus
                .Include(p => p.MaCtNavigation)
                .Include(p => p.NguoiYeuCau)
                .Include(p => p.NguoiDuyetVt)
                .Include(p => p.NguoiDuyetKt)
                .Where(p => p.MaPhieu == maPhieu)
                .Select(p => new PhieuVatTuDTO
                {
                    MaPhieu = p.MaPhieu,
                    MaCt = p.MaCt,
                    TenCongTrinh = p.MaCtNavigation != null ? p.MaCtNavigation.TenCongTrinh : null,
                    NguoiYeuCauId = p.NguoiYeuCauId,
                    TenNguoiYeuCau = p.NguoiYeuCau != null ? p.NguoiYeuCau.HoTen : null,
                    NgayLap = p.NgayLap,
                    TrangThaiDuyet = p.TrangThaiDuyet,
                    GhiChu = p.GhiChu,
                    NguoiDuyetVtId = p.NguoiDuyetVtId,
                    TenNguoiDuyetVt = p.NguoiDuyetVt != null ? p.NguoiDuyetVt.HoTen : null,
                    NgayDuyetVt = p.NgayDuyetVt,
                    NguoiDuyetKtId = p.NguoiDuyetKtId,
                    TenNguoiDuyetKt = p.NguoiDuyetKt != null ? p.NguoiDuyetKt.HoTen : null,
                    NgayDuyetKt = p.NgayDuyetKt
                })
                .FirstOrDefault();

            if (phieu == null) return null;

            phieu.ChiTietVatTus = _context.ChiTietYeuCauVatTus
                .Where(ct => ct.MaPhieu == maPhieu)
                .Select(ct => new ChiTietVatTuDTO
                {
                    MaChiTiet = ct.MaChiTiet,
                    TenVatTu = ct.TenVatTu,
                    DonViTinh = ct.DonViTinh,
                    SoLuongYeuCau = ct.SoLuongYeuCau
                })
                .ToList();

            return phieu;
        }

        public bool KiemTraTonTaiCongTrinh(string maCt)
        {
            return _context.CongTrinhs.Any(ct => ct.MaCt == maCt);
        }

        public bool KiemTraTonTaiNguoiDung(int maNd)
        {
            return _context.NguoiDungs.Any(nd => nd.MaNd == maNd);
        }

        public (int MaVaiTro, string TrangThai, string? MaCodePhongBan)? LayThongTinNguoiDung(int maNd)
        {
            var nd = _context.NguoiDungs
                .Where(x => x.MaNd == maNd)
                .Select(x => new
                {
                    x.MaVaiTro,
                    x.TrangThai,
                    MaCodePhongBan = x.HoSoNhanSu != null && x.HoSoNhanSu.MaPhongBanNavigation != null
                        ? x.HoSoNhanSu.MaPhongBanNavigation.MaCode
                        : null
                })
                .FirstOrDefault();

            return nd == null ? null : (nd.MaVaiTro, nd.TrangThai, nd.MaCodePhongBan);
        }

        public bool KiemTraDaPhanCong(string maCt, int maNd)
        {
            return _context.PhanCongCongTrinhs.Any(pc =>
                pc.MaCt == maCt && pc.MaNd == maNd && pc.TrangThai == "Đang tham gia");
        }

        public string? LayTrangThaiPhieu(int maPhieu)
        {
            return _context.PhieuYeuCauVatTus
                .Where(p => p.MaPhieu == maPhieu)
                .Select(p => p.TrangThaiDuyet)
                .FirstOrDefault();
        }

        // 3. Tạo phiếu yêu cầu mới kèm danh sách chi tiết vật tư (dùng Transaction)
        public int TaoPhieuVatTu(TaoPhieuVatTuDTO dto)
        {
            using var transaction = _context.Database.BeginTransaction();
            try
            {
                var phieu = new PhieuYeuCauVatTu
                {
                    MaCt = dto.MaCt,
                    NguoiYeuCauId = dto.NguoiYeuCauId,
                    // PostgreSQL kiểu Timestamp (without time zone) yêu cầu DateTimeKind.Unspecified
                    NgayLap = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified),
                    TrangThaiDuyet = "Chờ duyệt",
                    GhiChu = dto.GhiChu
                };

                _context.PhieuYeuCauVatTus.Add(phieu);
                _context.SaveChanges(); // Lưu phiếu trước để PostgreSQL sinh ra MaPhieu tự tăng

                foreach (var item in dto.ChiTietVatTus)
                {
                    var chiTiet = new ChiTietYeuCauVatTu
                    {
                        MaPhieu = phieu.MaPhieu,
                        TenVatTu = item.TenVatTu.Trim(),
                        DonViTinh = item.DonViTinh.Trim(),
                        SoLuongYeuCau = item.SoLuongYeuCau
                    };
                    _context.ChiTietYeuCauVatTus.Add(chiTiet);
                }

                _context.SaveChanges();
                transaction.Commit(); // Thành công hết mới xác nhận ghi vào DB

                return phieu.MaPhieu;
            }
            catch
            {
                transaction.Rollback(); // Có lỗi thì hủy toàn bộ
                throw;
            }
        }

        // 4. Duyệt hoặc từ chối phiếu vật tư (tương thích ngược)
        public bool DuyetPhieuVatTu(int maPhieu, DuyetPhieuVatTuDTO dto)
        {
            var phieu = _context.PhieuYeuCauVatTus.Find(maPhieu);
            if (phieu == null) return false;

            phieu.TrangThaiDuyet = dto.TrangThaiDuyet;
            if (!string.IsNullOrWhiteSpace(dto.GhiChu))
            {
                phieu.GhiChu = dto.GhiChu;
            }

            _context.SaveChanges();
            return true;
        }

        // 4b. Phần 5 — Bước 1: Phòng Vật tư (PVT) duyệt chuyên môn -> 'Chờ Kế toán duyệt' (hoặc 'Từ chối')
        public PhieuVatTuDTO? CapNhatDuyetVatTu(int maPhieu, int nguoiDuyetId, string trangThaiMoi, string? ghiChu)
        {
            var phieu = _context.PhieuYeuCauVatTus.Find(maPhieu);
            if (phieu == null) return null;

            phieu.TrangThaiDuyet = trangThaiMoi;
            phieu.NguoiDuyetVtId = nguoiDuyetId;
            phieu.NgayDuyetVt = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            if (!string.IsNullOrWhiteSpace(ghiChu))
            {
                phieu.GhiChu = string.IsNullOrWhiteSpace(phieu.GhiChu)
                    ? $"[PVT]: {ghiChu.Trim()}"
                    : $"{phieu.GhiChu} | [PVT]: {ghiChu.Trim()}";
            }

            _context.SaveChanges();
            return LayChiTietPhieu(maPhieu);
        }

        // 4c. Phần 5 — Bước 2: Phòng Kế toán (PKT) duyệt tài chính -> 'Đã duyệt' (hoặc 'Từ chối')
        public PhieuVatTuDTO? CapNhatDuyetTaiChinh(int maPhieu, int nguoiDuyetId, string trangThaiMoi, string? ghiChu)
        {
            var phieu = _context.PhieuYeuCauVatTus.Find(maPhieu);
            if (phieu == null) return null;

            phieu.TrangThaiDuyet = trangThaiMoi;
            phieu.NguoiDuyetKtId = nguoiDuyetId;
            phieu.NgayDuyetKt = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            if (!string.IsNullOrWhiteSpace(ghiChu))
            {
                phieu.GhiChu = string.IsNullOrWhiteSpace(phieu.GhiChu)
                    ? $"[PKT]: {ghiChu.Trim()}"
                    : $"{phieu.GhiChu} | [PKT]: {ghiChu.Trim()}";
            }

            _context.SaveChanges();
            return LayChiTietPhieu(maPhieu);
        }

        // 5. Xóa phiếu vật tư (ON DELETE CASCADE trong PostgreSQL sẽ tự xóa luôn chi tiết đi kèm)
        public bool XoaPhieuVatTu(int maPhieu)
        {
            var phieu = _context.PhieuYeuCauVatTus.Find(maPhieu);
            if (phieu == null) return false;

            _context.PhieuYeuCauVatTus.Remove(phieu);
            _context.SaveChanges();
            return true;
        }
    }
}
