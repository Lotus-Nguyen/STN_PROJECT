using System.Collections.Generic;
using QLCT.DAO;
using QLCT.DTO;

namespace QLCT.BUS
{
    public class PhanCongBUS
    {
        private readonly PhanCongDAO _dao;
        private readonly CongTrinhDAO _congTrinhDao;
        private readonly NguoiDungDAO _nguoiDungDao;
        private readonly NhatKyHeThongDAO _nhatKyDao;

        public PhanCongBUS(
            PhanCongDAO dao,
            CongTrinhDAO congTrinhDao,
            NguoiDungDAO nguoiDungDao,
            NhatKyHeThongDAO nhatKyDao)
        {
            _dao = dao;
            _congTrinhDao = congTrinhDao;
            _nguoiDungDao = nguoiDungDao;
            _nhatKyDao = nhatKyDao;
        }

        public List<PhanCongDuAnDTO> LayTheoCongTrinh(string maCt, bool chiDangThamGia = false)
        {
            return _dao.LayTheoCongTrinh(maCt, chiDangThamGia);
        }

        public List<PhanCongDuAnDTO> LayTheoNhanSu(int maNd, bool chiDangThamGia = false)
        {
            return _dao.LayTheoNhanSu(maNd, chiDangThamGia);
        }

        public (bool ThanhCong, string ThongBao, PhanCongDuAnDTO? DuLieu, CongTrinhDTO? CongTrinh) PhanCongNhanSu(PhanCongDuAnDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.MaCt))
                return (false, "Mã công trình/dự án không được để trống.", null, null);

            if (dto.MaNd <= 0)
                return (false, "Mã nhân sự không hợp lệ.", null, null);

            if (string.IsNullOrWhiteSpace(dto.VaiTroTrongCt))
                return (false, "Vui lòng nhập vai trò của nhân sự trong dự án.", null, null);

            var congTrinh = _congTrinhDao.LayTheoMa(dto.MaCt.Trim());
            if (congTrinh == null)
                return (false, $"Công trình/dự án '{dto.MaCt.Trim()}' không tồn tại.", null, null);

            var nguoiDung = _nguoiDungDao.LayTheoId(dto.MaNd);
            if (nguoiDung == null)
                return (false, $"Nhân sự có mã tài khoản '{dto.MaNd}' không tồn tại.", null, null);

            if (nguoiDung.TrangThai != "Hoạt động")
                return (false, $"Không thể phân công nhân sự '{nguoiDung.HoTen}' vì tài khoản đang ở trạng thái '{nguoiDung.TrangThai}'.", null, null);

            var (ketQua, loaiThaoTac, vaiTroCu) = _dao.PhanCongHoacCapLai(dto);

            string moTa = loaiThaoTac switch
            {
                "CAP_LAI_PHAN_CONG" => $"Cấp lại quyền tham gia dự án [{congTrinh.MaCt}] cho '{nguoiDung.HoTen}' với vai trò '{ketQua.VaiTroTrongCt}'.",
                "CAP_NHAT_PHAN_CONG" => $"Cập nhật vai trò của '{nguoiDung.HoTen}' tại dự án [{congTrinh.MaCt}] thành '{ketQua.VaiTroTrongCt}'.",
                _ => $"Phân công '{nguoiDung.HoTen}' tham gia dự án [{congTrinh.MaCt}] với vai trò '{ketQua.VaiTroTrongCt}'."
            };

            _nhatKyDao.GhiNhatKy(
                dto.NguoiPhanCongId,
                loaiThaoTac,
                "phan_cong_cong_trinh",
                $"{congTrinh.MaCt}:{nguoiDung.MaNd}",
                moTa,
                vaiTroCu,
                $"VaiTro={ketQua.VaiTroTrongCt}, TrangThai=Đang tham gia");

            string thongBao = loaiThaoTac switch
            {
                "CAP_LAI_PHAN_CONG" => $"Đã cấp lại quyền tham gia dự án '{congTrinh.TenCongTrinh}' cho '{nguoiDung.HoTen}'.",
                "CAP_NHAT_PHAN_CONG" => $"Đã cập nhật vai trò của '{nguoiDung.HoTen}' trong dự án '{congTrinh.TenCongTrinh}'.",
                _ => $"Đã phân công '{nguoiDung.HoTen}' vào dự án '{congTrinh.TenCongTrinh}' thành công."
            };

            return (true, thongBao, ketQua, congTrinh);
        }

        public (bool ThanhCong, string ThongBao, PhanCongDuAnDTO? DuLieu) ThuHoiQuyen(ThuHoiQuyenDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.MaCt) || dto.MaNd <= 0)
                return (false, "Vui lòng cung cấp đầy đủ mã công trình và mã nhân sự.", null);

            var hienTai = _dao.LayChiTiet(dto.MaCt.Trim(), dto.MaNd);
            if (hienTai == null)
                return (false, $"Nhân sự mã '{dto.MaNd}' chưa từng được phân công vào dự án '{dto.MaCt.Trim()}'.", null);

            if (hienTai.TrangThai == "Đã thu hồi")
                return (false, $"Quyền của '{hienTai.HoTen}' tại dự án '{dto.MaCt.Trim()}' đã được thu hồi trước đó.", null);

            var ketQua = _dao.ThuHoiQuyen(dto);

            _nhatKyDao.GhiNhatKy(
                dto.NguoiThucHienId,
                "THU_HOI_PHAN_CONG",
                "phan_cong_cong_trinh",
                $"{dto.MaCt.Trim()}:{dto.MaNd}",
                $"Thu hồi quyền tham gia dự án [{dto.MaCt.Trim()}] của '{hienTai.HoTen}'."
                    + (string.IsNullOrWhiteSpace(dto.LyDo) ? "" : $" Lý do: {dto.LyDo.Trim()}"),
                $"VaiTro={hienTai.VaiTroTrongCt}, TrangThai=Đang tham gia",
                "TrangThai=Đã thu hồi");

            return (true, $"Đã thu hồi quyền của '{hienTai.HoTen}' tại dự án '{hienTai.TenCongTrinh}'.", ketQua);
        }
    }
}
