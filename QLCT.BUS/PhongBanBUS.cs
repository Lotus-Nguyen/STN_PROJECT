using System.Collections.Generic;
using QLCT.DAO;
using QLCT.DTO;

namespace QLCT.BUS
{
    public class PhongBanBUS
    {
        private readonly PhongBanDAO _dao;
        private readonly NhatKyHeThongDAO _nhatKyDao;

        private static readonly HashSet<string> TrangThaiHopLe = new()
        {
            "Hoạt động",
            "Ngưng hoạt động"
        };

        public PhongBanBUS(PhongBanDAO dao, NhatKyHeThongDAO nhatKyDao)
        {
            _dao = dao;
            _nhatKyDao = nhatKyDao;
        }

        public List<PhongBanDTO> LayDanhSach()
        {
            return _dao.LayDanhSach();
        }

        public PhongBanDTO? LayTheoId(int id)
        {
            return _dao.LayTheoId(id);
        }

        public (bool ThanhCong, string ThongBao, PhongBanDTO? DuLieu) ThemPhongBan(PhongBanDTO dto, int? nguoiThucHienId = null)
        {
            if (string.IsNullOrWhiteSpace(dto.MaCode) || string.IsNullOrWhiteSpace(dto.TenPhongBan))
                return (false, "Mã phòng ban và tên phòng ban không được để trống.", null);

            if (dto.MaCode.Trim().Length > 20)
                return (false, "Mã phòng ban không được vượt quá 20 ký tự.", null);

            if (!string.IsNullOrWhiteSpace(dto.TrangThai) && !TrangThaiHopLe.Contains(dto.TrangThai.Trim()))
                return (false, "Trạng thái phòng ban chỉ nhận 'Hoạt động' hoặc 'Ngưng hoạt động'.", null);

            if (_dao.KiemTraTrungMaCode(dto.MaCode))
                return (false, $"Mã phòng ban '{dto.MaCode.Trim().ToUpper()}' đã tồn tại.", null);

            if (_dao.KiemTraTrungTen(dto.TenPhongBan))
                return (false, $"Tên phòng ban '{dto.TenPhongBan.Trim()}' đã tồn tại.", null);

            var ketQua = _dao.ThemPhongBan(dto);
            _nhatKyDao.GhiNhatKy(
                nguoiThucHienId,
                "TAO_PHONG_BAN",
                "phong_ban",
                ketQua.MaPhongBan.ToString(),
                $"Tạo phòng ban '{ketQua.TenPhongBan}' ({ketQua.MaCode}).");

            return (true, "Thêm phòng ban thành công.", ketQua);
        }

        public (bool ThanhCong, string ThongBao, PhongBanDTO? DuLieu) CapNhatPhongBan(int id, PhongBanDTO dto, int? nguoiThucHienId = null)
        {
            if (string.IsNullOrWhiteSpace(dto.MaCode) || string.IsNullOrWhiteSpace(dto.TenPhongBan))
                return (false, "Mã phòng ban và tên phòng ban không được để trống.", null);

            if (!string.IsNullOrWhiteSpace(dto.TrangThai) && !TrangThaiHopLe.Contains(dto.TrangThai.Trim()))
                return (false, "Trạng thái phòng ban chỉ nhận 'Hoạt động' hoặc 'Ngưng hoạt động'.", null);

            var cu = _dao.LayTheoId(id);
            if (cu == null)
                return (false, $"Không tìm thấy phòng ban có mã ID = {id}.", null);

            if (_dao.KiemTraTrungMaCode(dto.MaCode, id))
                return (false, $"Mã phòng ban '{dto.MaCode.Trim().ToUpper()}' đã được sử dụng.", null);

            if (_dao.KiemTraTrungTen(dto.TenPhongBan, id))
                return (false, $"Tên phòng ban '{dto.TenPhongBan.Trim()}' đã được sử dụng.", null);

            var ketQua = _dao.CapNhatPhongBan(id, dto);
            _nhatKyDao.GhiNhatKy(
                nguoiThucHienId,
                "CAP_NHAT_PHONG_BAN",
                "phong_ban",
                id.ToString(),
                $"Cập nhật phòng ban '{ketQua!.TenPhongBan}' ({ketQua.MaCode}).",
                $"{cu.MaCode} - {cu.TenPhongBan} ({cu.TrangThai})",
                $"{ketQua.MaCode} - {ketQua.TenPhongBan} ({ketQua.TrangThai})");

            return (true, "Cập nhật phòng ban thành công.", ketQua);
        }

        public (bool ThanhCong, string ThongBao) XoaPhongBan(int id, int? nguoiThucHienId = null)
        {
            var cu = _dao.LayTheoId(id);
            if (cu == null)
                return (false, $"Không tìm thấy phòng ban có mã ID = {id}.");

            int soNhanSu = _dao.DemSoNhanSu(id);
            if (soNhanSu > 0)
                return (false, $"Không thể xóa phòng ban '{cu.TenPhongBan}' vì đang có {soNhanSu} nhân sự trực thuộc.");

            _dao.XoaPhongBan(id);
            _nhatKyDao.GhiNhatKy(
                nguoiThucHienId,
                "XOA_PHONG_BAN",
                "phong_ban",
                id.ToString(),
                $"Xóa phòng ban '{cu.TenPhongBan}' ({cu.MaCode}).");

            return (true, "Xóa phòng ban thành công.");
        }
    }
}
