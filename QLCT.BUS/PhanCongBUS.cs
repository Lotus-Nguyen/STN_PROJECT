using System;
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

        public (bool ThanhCong, string ThongBao, PhanCongDuAnDTO? DuLieu, CongTrinhDTO? CongTrinh, bool KhongThayDoiTrungLap) PhanCongNhanSu(PhanCongDuAnDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.MaCt))
                return (false, "Mã công trình/dự án không được để trống.", null, null, false);

            if (dto.MaNd <= 0)
                return (false, "Mã nhân sự không hợp lệ.", null, null, false);

            if (string.IsNullOrWhiteSpace(dto.VaiTroTrongCt))
                return (false, "Vui lòng nhập vai trò của nhân sự trong dự án.", null, null, false);

            var congTrinh = _congTrinhDao.LayTheoMa(dto.MaCt.Trim());
            if (congTrinh == null)
                return (false, $"Công trình/dự án '{dto.MaCt.Trim()}' không tồn tại.", null, null, false);

            var nguoiDung = _nguoiDungDao.LayTheoId(dto.MaNd);
            if (nguoiDung == null)
                return (false, $"Nhân sự có mã tài khoản '{dto.MaNd}' không tồn tại.", null, null, false);

            if (nguoiDung.TrangThai != "Hoạt động")
                return (false, $"Không thể phân công nhân sự '{nguoiDung.HoTen}' vì tài khoản đang ở trạng thái '{nguoiDung.TrangThai}'.", null, null, false);

            // FR-05 & AC-05: Kiểm tra thẩm quyền người thực hiện + Phạm vi quản lý của Manager + Phân cấp Admin > Manager
            if (!dto.NguoiPhanCongId.HasValue || dto.NguoiPhanCongId.Value <= 0)
                return (false, "Thiếu thông tin người thực hiện phân công (NguoiPhanCongId).", null, null, false);

            var nguoiThucHien = _nguoiDungDao.LayTheoId(dto.NguoiPhanCongId.Value);
            if (nguoiThucHien == null || nguoiThucHien.TrangThai != "Hoạt động")
                return (false, "Tài khoản người thực hiện phân công không hợp lệ hoặc đã bị khóa.", null, null, false);

            bool callerLaGiamDoc = _nguoiDungDao.LaQuanTriNghiepVuCaoNhat(nguoiThucHien.MaNd);
            bool callerLaManager = string.Equals(nguoiThucHien.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase);

            if (!callerLaGiamDoc && !callerLaManager)
                return (false, "Chỉ Giám đốc hoặc Manager phụ trách mới có quyền phân công nhân sự vào dự án (FR-05).", null, null, false);

            if (!callerLaGiamDoc)
            {
                if (!congTrinh.NguoiQuanLyId.HasValue || congTrinh.NguoiQuanLyId.Value != nguoiThucHien.MaNd)
                    return (false, $"Dự án [{congTrinh.MaCt}] nằm ngoài phạm vi quản lý được giao cho bạn (AC-05). Chỉ Giám đốc hoặc Manager phụ trách dự án này mới được phân công.", null, null, false);

                if (string.Equals(nguoiDung.TenVaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(nguoiDung.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(nguoiDung.TenVaiTro, "GiamDoc", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(nguoiDung.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase))
                {
                    return (false, "Manager chỉ được phân công nhân sự cấp dưới (NhanVien), không được gán quyền dự án cho tài khoản SystemAdmin, Giám đốc hoặc Manager.", null, null, false);
                }

                var phanCongHienTai = _dao.LayChiTiet(congTrinh.MaCt, dto.MaNd);
                if (phanCongHienTai != null &&
                    phanCongHienTai.TrangThai == "Đang tham gia" &&
                    phanCongHienTai.NguoiPhanCongId.HasValue &&
                    (_nguoiDungDao.LaQuanTriNghiepVuCaoNhat(phanCongHienTai.NguoiPhanCongId) || _nguoiDungDao.LaAdmin(phanCongHienTai.NguoiPhanCongId)))
                {
                    return (false, "Không thể ghi đè: Nhân sự này đang tham gia dự án theo phân công trực tiếp của Giám đốc / cấp trên (Giám đốc > Manager).", null, null, false);
                }
            }

            var (ketQua, loaiThaoTac, vaiTroCu) = _dao.PhanCongHoacCapLai(dto);

            // AC-04: Gửi lặp cùng (dự án + nhân sự + vai trò) đang có hiệu lực -> không tạo trùng, không gửi email trùng
            if (loaiThaoTac == "KHONG_DOI_TRUNG_LAP")
            {
                return (
                    true,
                    $"Nhân sự '{nguoiDung.HoTen}' đã đang tham gia dự án '{congTrinh.TenCongTrinh}' với đúng vai trò '{ketQua.VaiTroTrongCt}' (không tạo bản ghi trùng — AC-04).",
                    ketQua,
                    congTrinh,
                    true);
            }

            string moTa = loaiThaoTac switch
            {
                "CAP_LAI_PHAN_CONG" => $"Cấp lại quyền (đợt mới #PC{ketQua.MaPhanCong}) tham gia dự án [{congTrinh.MaCt}] cho '{nguoiDung.HoTen}' với vai trò '{ketQua.VaiTroTrongCt}'.",
                "CAP_NHAT_PHAN_CONG" => $"Cập nhật vai trò của '{nguoiDung.HoTen}' tại dự án [{congTrinh.MaCt}] (#PC{ketQua.MaPhanCong}) thành '{ketQua.VaiTroTrongCt}'.",
                _ => $"Phân công '{nguoiDung.HoTen}' tham gia dự án [{congTrinh.MaCt}] (#PC{ketQua.MaPhanCong}) với vai trò '{ketQua.VaiTroTrongCt}'."
            };

            _nhatKyDao.GhiNhatKy(
                dto.NguoiPhanCongId,
                loaiThaoTac,
                "phan_cong_cong_trinh",
                $"{congTrinh.MaCt}:{nguoiDung.MaNd}:#{ketQua.MaPhanCong}",
                moTa,
                vaiTroCu,
                $"MaPhanCong={ketQua.MaPhanCong}, VaiTro={ketQua.VaiTroTrongCt}, TrangThai=Đang tham gia");

            string thongBao = loaiThaoTac switch
            {
                "CAP_LAI_PHAN_CONG" => $"Đã cấp lại quyền (đợt mới #{ketQua.MaPhanCong}) tham gia dự án '{congTrinh.TenCongTrinh}' cho '{nguoiDung.HoTen}' (vẫn giữ nguyên lịch sử các đợt trước).",
                "CAP_NHAT_PHAN_CONG" => $"Đã cập nhật vai trò của '{nguoiDung.HoTen}' trong dự án '{congTrinh.TenCongTrinh}'.",
                _ => $"Đã phân công '{nguoiDung.HoTen}' vào dự án '{congTrinh.TenCongTrinh}' thành công."
            };

            return (true, thongBao, ketQua, congTrinh, false);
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

            // FR-08 & AC-05: Kiểm tra thẩm quyền + Phạm vi dự án + Phân cấp Admin > Manager
            if (!dto.NguoiThucHienId.HasValue || dto.NguoiThucHienId.Value <= 0)
                return (false, "Thiếu thông tin người thực hiện thu hồi quyền (NguoiThucHienId).", null);

            var nguoiThucHien = _nguoiDungDao.LayTheoId(dto.NguoiThucHienId.Value);
            if (nguoiThucHien == null || nguoiThucHien.TrangThai != "Hoạt động")
                return (false, "Tài khoản người thực hiện thu hồi không hợp lệ hoặc đã bị khóa.", null);

            bool callerLaGiamDoc = _nguoiDungDao.LaQuanTriNghiepVuCaoNhat(nguoiThucHien.MaNd);
            bool callerLaManager = string.Equals(nguoiThucHien.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase);

            if (!callerLaGiamDoc && !callerLaManager)
                return (false, "Chỉ Giám đốc hoặc Manager phụ trách mới có quyền thu hồi phân công dự án (FR-08).", null);

            if (!callerLaGiamDoc)
            {
                var congTrinh = _congTrinhDao.LayTheoMa(dto.MaCt.Trim());
                if (congTrinh == null || !congTrinh.NguoiQuanLyId.HasValue || congTrinh.NguoiQuanLyId.Value != nguoiThucHien.MaNd)
                    return (false, $"Dự án [{dto.MaCt.Trim()}] nằm ngoài phạm vi quản lý được giao cho bạn (AC-05). Không thể thu hồi quyền nhân sự ở dự án này.", null);

                if (hienTai.NguoiPhanCongId.HasValue && (_nguoiDungDao.LaQuanTriNghiepVuCaoNhat(hienTai.NguoiPhanCongId) || _nguoiDungDao.LaAdmin(hienTai.NguoiPhanCongId)))
                    return (false, "Không thể thu hồi: Quyền tham gia dự án này do Giám đốc / cấp trên trực tiếp cấp (phân cấp Giám đốc > Manager).", null);
            }

            var ketQua = _dao.ThuHoiQuyen(dto);

            _nhatKyDao.GhiNhatKy(
                dto.NguoiThucHienId,
                "THU_HOI_PHAN_CONG",
                "phan_cong_cong_trinh",
                $"{dto.MaCt.Trim()}:{dto.MaNd}:#{ketQua?.MaPhanCong ?? hienTai.MaPhanCong}",
                $"Thu hồi quyền tham gia dự án [{dto.MaCt.Trim()}] (#PC{ketQua?.MaPhanCong ?? hienTai.MaPhanCong}) của '{hienTai.HoTen}'."
                    + (string.IsNullOrWhiteSpace(dto.LyDo) ? "" : $" Lý do: {dto.LyDo.Trim()}"),
                $"VaiTro={hienTai.VaiTroTrongCt}, TrangThai=Đang tham gia",
                "TrangThai=Đã thu hồi");

            return (true, $"Đã thu hồi quyền của '{hienTai.HoTen}' tại dự án '{hienTai.TenCongTrinh}'.", ketQua);
        }
    }
}
