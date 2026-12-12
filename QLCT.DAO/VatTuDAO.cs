using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using QLCT.DAO.Entities;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class VatTuDAO
    {
        private readonly ProjectQlcongTrinhLtcsdlContext _context;

        public VatTuDAO(ProjectQlcongTrinhLtcsdlContext context)
        {
            _context = context;
        }

        // 1. Lấy danh sách phiếu yêu cầu vật tư (hỗ trợ lọc theo mã công trình và trạng thái duyệt)
        public List<PhieuVatTuDTO> LayDanhSachPhieu(string? maCt = null, string? trangThai = null)
        {
            var query = from p in _context.PhieuYeuCauVatTus
                        join nd in _context.NguoiDungs on p.NguoiYeuCauId equals nd.MaNd
                        select new { Phieu = p, TenNguoiYeuCau = nd.HoTen };

            if (!string.IsNullOrWhiteSpace(maCt))
            {
                string ctFilter = maCt.Trim();
                query = query.Where(x => x.Phieu.MaCt == ctFilter);
            }

            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                string ttFilter = trangThai.Trim();
                query = query.Where(x => x.Phieu.TrangThaiDuyet == ttFilter);
            }

            var dsPhieu = query
                .OrderByDescending(x => x.Phieu.NgayLap)
                .ThenByDescending(x => x.Phieu.MaPhieu)
                .Select(x => new PhieuVatTuDTO
                {
                    MaPhieu = x.Phieu.MaPhieu,
                    MaCt = x.Phieu.MaCt,
                    NguoiYeuCauId = x.Phieu.NguoiYeuCauId,
                    TenNguoiYeuCau = x.TenNguoiYeuCau,
                    NgayLap = x.Phieu.NgayLap,
                    TrangThaiDuyet = x.Phieu.TrangThaiDuyet,
                    GhiChu = x.Phieu.GhiChu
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
            var phieu = (from p in _context.PhieuYeuCauVatTus
                         join nd in _context.NguoiDungs on p.NguoiYeuCauId equals nd.MaNd
                         where p.MaPhieu == maPhieu
                         select new PhieuVatTuDTO
                         {
                             MaPhieu = p.MaPhieu,
                             MaCt = p.MaCt,
                             NguoiYeuCauId = p.NguoiYeuCauId,
                             TenNguoiYeuCau = nd.HoTen,
                             NgayLap = p.NgayLap,
                             TrangThaiDuyet = p.TrangThaiDuyet,
                             GhiChu = p.GhiChu
                         }).FirstOrDefault();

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

        public (int MaVaiTro, string TrangThai)? LayThongTinNguoiDung(int maNd)
        {
            var nd = _context.NguoiDungs
                .Where(x => x.MaNd == maNd)
                .Select(x => new { x.MaVaiTro, x.TrangThai })
                .FirstOrDefault();

            return nd == null ? null : (nd.MaVaiTro, nd.TrangThai);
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

        // 4. Duyệt hoặc từ chối phiếu vật tư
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
