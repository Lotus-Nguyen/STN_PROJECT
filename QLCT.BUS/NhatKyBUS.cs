using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using QLCT.DAO;
using QLCT.DTO;

namespace QLCT.BUS
{
    public class NhatKyBUS
    {
        private readonly NhatKyDAO _dao;

        public NhatKyBUS(NhatKyDAO dao)
        {
            _dao = dao;
        }

        public List<NhatKyThiCongDTO> LayTheoCongTrinh(string maCt)
        {
            return _dao.LayTheoCongTrinh(maCt);
        }

        public (bool ThanhCong, string ThongBao, int? MaNhatKy) ThemNhatKy(TaoNhatKyDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.MaCt))
                return (false, "Mã công trình không được để trống.", null);

            if (string.IsNullOrWhiteSpace(dto.NoiDungCongViec))
                return (false, "Nội dung công việc không được để trống.", null);

            if (dto.SoLuongNhanCong < 0)
                return (false, "Số lượng nhân công không được là số âm.", null);

            if (dto.TyLeHoanThanh < 0 || dto.TyLeHoanThanh > 100)
                return (false, "Tỷ lệ hoàn thành phải nằm trong khoảng từ 0 đến 100 (%).", null);

            if (!_dao.KiemTraTonTaiCongTrinh(dto.MaCt))
                return (false, $"Công trình '{dto.MaCt}' không tồn tại.", null);

            var trangThaiNd = _dao.LayTrangThaiNguoiDung(dto.NguoiGhiId);
            if (trangThaiNd == null)
                return (false, $"Người dùng có mã '{dto.NguoiGhiId}' không tồn tại.", null);

            if (trangThaiNd != "Hoạt động")
                return (false, $"Tài khoản mã '{dto.NguoiGhiId}' đang ở trạng thái '{trangThaiNd}', không thể ghi nhật ký thi công.", null);

            // Ràng buộc nghiệp vụ tại tầng BUS: chỉ nhân sự đã được phân công mới được ghi nhật ký
            if (!_dao.KiemTraDaPhanCong(dto.MaCt, dto.NguoiGhiId))
                return (false, $"Nhân sự mã '{dto.NguoiGhiId}' chưa được phân công vào công trình '{dto.MaCt}'.", null);

            int maMoi = _dao.ThemNhatKy(dto);

            string thongBao = dto.TyLeHoanThanh == 100
                ? "Ghi nhật ký thành công. Công trình đã đạt 100% và tự động chuyển trạng thái Hoàn thành."
                : "Ghi nhật ký thi công thành công.";

            return (true, thongBao, maMoi);
        }

        public (bool ThanhCong, string ThongBao) CapNhatNhatKy(int maNhatKy, TaoNhatKyDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.NoiDungCongViec))
                return (false, "Nội dung công việc không được để trống.");

            if (dto.SoLuongNhanCong < 0)
                return (false, "Số lượng nhân công không được là số âm.");

            if (dto.TyLeHoanThanh < 0 || dto.TyLeHoanThanh > 100)
                return (false, "Tỷ lệ hoàn thành phải nằm trong khoảng từ 0 đến 100 (%).");

            bool ok = _dao.CapNhatNhatKy(maNhatKy, dto);
            if (!ok) return (false, $"Không tìm thấy nhật ký có mã '{maNhatKy}'.");

            string thongBao = dto.TyLeHoanThanh == 100
                ? "Cập nhật nhật ký thành công. Công trình đã đạt 100% và tự động chuyển trạng thái Hoàn thành."
                : "Cập nhật nhật ký thi công thành công.";

            return (true, thongBao);
        }

        public (bool ThanhCong, string ThongBao) XoaNhatKy(int maNhatKy)
        {
            bool ok = _dao.XoaNhatKy(maNhatKy);
            if (!ok) return (false, $"Không tìm thấy nhật ký có mã '{maNhatKy}'.");

            return (true, "Xóa nhật ký thi công thành công.");
        }
    }
}
