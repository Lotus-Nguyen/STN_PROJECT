using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using QLCT.DAO.Entities;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class NhatKyDAO
    {
        private readonly ProjectQlcongTrinhLtcsdlContext _context;

        public NhatKyDAO(ProjectQlcongTrinhLtcsdlContext context)
        {
            _context = context;
        }

        // 1. Lấy danh sách nhật ký theo mã công trình (sắp xếp ngày mới nhất lên đầu)
        public List<NhatKyThiCongDTO> LayTheoCongTrinh(string maCt)
        {
            return (from nk in _context.NhatKyThiCongs
                    join nd in _context.NguoiDungs on nk.NguoiGhiId equals nd.MaNd
                    where nk.MaCt == maCt
                    orderby nk.NgayGhi descending, nk.MaNhatKy descending
                    select new NhatKyThiCongDTO
                    {
                        MaNhatKy = nk.MaNhatKy,
                        MaCt = nk.MaCt,
                        NguoiGhiId = nk.NguoiGhiId,
                        TenNguoiGhi = nd.HoTen,
                        NgayGhi = nk.NgayGhi,
                        ThoiTiet = nk.ThoiTiet,
                        SoLuongNhanCong = nk.SoLuongNhanCong,
                        NoiDungCongViec = nk.NoiDungCongViec,
                        SuCo = nk.SuCo,
                        TyLeHoanThanh = nk.TyLeHoanThanh
                    }).ToList();
        }

        public bool KiemTraTonTaiCongTrinh(string maCt)
        {
            return _context.CongTrinhs.Any(ct => ct.MaCt == maCt);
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

        // Kiểm tra nhân sự đang có quyền tham gia công trình hay không
        public bool KiemTraDaPhanCong(string maCt, int maNd)
        {
            return _context.PhanCongCongTrinhs.Any(pc =>
                pc.MaCt == maCt && pc.MaNd == maNd && pc.TrangThai == "Đang tham gia");
        }

        // 2. Thêm mới nhật ký (Nếu TyLeHoanThanh = 100, Trigger PostgreSQL sẽ tự động đổi trạng thái công trình)
        public int ThemNhatKy(TaoNhatKyDTO dto)
        {
            var entity = new NhatKyThiCong
            {
                MaCt = dto.MaCt,
                NguoiGhiId = dto.NguoiGhiId,
                NgayGhi = dto.NgayGhi == default ? DateOnly.FromDateTime(DateTime.Now) : dto.NgayGhi,
                ThoiTiet = dto.ThoiTiet,
                SoLuongNhanCong = dto.SoLuongNhanCong,
                NoiDungCongViec = dto.NoiDungCongViec,
                SuCo = dto.SuCo,
                TyLeHoanThanh = dto.TyLeHoanThanh
            };

            _context.NhatKyThiCongs.Add(entity);
            _context.SaveChanges();
            return entity.MaNhatKy;
        }

        // 3. Cập nhật nhật ký thi công
        public bool CapNhatNhatKy(int maNhatKy, TaoNhatKyDTO dto)
        {
            var entity = _context.NhatKyThiCongs.Find(maNhatKy);
            if (entity == null) return false;

            entity.NgayGhi = dto.NgayGhi == default ? entity.NgayGhi : dto.NgayGhi;
            entity.ThoiTiet = dto.ThoiTiet;
            entity.SoLuongNhanCong = dto.SoLuongNhanCong;
            entity.NoiDungCongViec = dto.NoiDungCongViec;
            entity.SuCo = dto.SuCo;
            entity.TyLeHoanThanh = dto.TyLeHoanThanh;

            _context.SaveChanges();
            return true;
        }

        // 4. Xóa nhật ký thi công
        public bool XoaNhatKy(int maNhatKy)
        {
            var entity = _context.NhatKyThiCongs.Find(maNhatKy);
            if (entity == null) return false;

            _context.NhatKyThiCongs.Remove(entity);
            _context.SaveChanges();
            return true;
        }
    }
}
