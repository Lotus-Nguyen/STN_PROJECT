using System;
using System.Collections.Generic;
using QLCT.DAO;
using QLCT.DTO;

namespace QLCT.BUS
{
    public class CongTrinhBUS
    {
        private readonly CongTrinhDAO _dao;
        private readonly NhatKyHeThongDAO _nhatKyDao;
        private readonly NguoiDungDAO _nguoiDungDao;

        public CongTrinhBUS(CongTrinhDAO dao, NhatKyHeThongDAO nhatKyDao, NguoiDungDAO nguoiDungDao)
        {
            _dao = dao;
            _nhatKyDao = nhatKyDao;
            _nguoiDungDao = nguoiDungDao;
        }

        public List<CongTrinhDTO> LayDanhSach(string? tuKhoa = null)
        {
            return _dao.LayDanhSach(tuKhoa);
        }

        public CongTrinhDTO? LayTheoMa(string maCt)
        {
            return _dao.LayTheoMa(maCt);
        }

        public (bool ThanhCong, string ThongBao) ThemCongTrinh(CongTrinhDTO dto)
        {
            if (dto.NguoiTaoId.HasValue && !_nguoiDungDao.LaQuanTriNghiepVuCaoNhat(dto.NguoiTaoId))
                return (false, "Chỉ Giám đốc mới có thẩm quyền tạo công trình/dự án mới.");

            if (string.IsNullOrWhiteSpace(dto.MaCt) || string.IsNullOrWhiteSpace(dto.TenCongTrinh))
                return (false, "Mã công trình và tên công trình không được để trống.");

            if (dto.GiaTriHopDong <= 0)
                return (false, "Giá trị hợp đồng phải lớn hơn 0.");

            if (dto.NgayHoanThanhDuKien <= dto.NgayKhoiCong)
                return (false, "Ngày hoàn thành dự kiến phải sau ngày khởi công.");

            var loiManager = KiemTraManagerPhuTrach(dto.NguoiQuanLyId);
            if (loiManager != null)
                return (false, loiManager);

            dto.MaCt = dto.MaCt.Trim().ToUpper();
            if (_dao.KiemTraTonTaiCongTrinh(dto.MaCt))
                return (false, $"Mã công trình '{dto.MaCt}' đã tồn tại.");

            _dao.ThemCongTrinh(dto);
            return (true, "Thêm hồ sơ công trình thành công.");
        }

        // FR-04 / AC-03: Chỉ Admin khởi tạo dự án mới (và tùy chọn gán Manager phụ trách phạm vi)
        public (bool ThanhCong, string ThongBao, CongTrinhDTO? DuLieu) KhoiTaoDuAn(KhoiTaoDuAnDTO dto)
        {
            if (!dto.NguoiTaoId.HasValue || !_nguoiDungDao.LaQuanTriNghiepVuCaoNhat(dto.NguoiTaoId))
                return (false, "Chỉ Giám đốc mới có quyền khởi tạo dự án mới.", null);

            if (string.IsNullOrWhiteSpace(dto.MaCt) || string.IsNullOrWhiteSpace(dto.TenCongTrinh))
                return (false, "Mã dự án và tên dự án không được để trống.", null);

            if (dto.MaCt.Trim().Length > 20)
                return (false, "Mã dự án không được vượt quá 20 ký tự.", null);

            // Tự động gán ngày mặc định hợp lệ nếu caller chỉ nhập ngày khởi tạo
            var ngayKhoiTao = dto.NgayKhoiTao ?? DateOnly.FromDateTime(DateTime.Now);
            dto.NgayKhoiTao = ngayKhoiTao;
            if (dto.NgayKhoiCong == default)
                dto.NgayKhoiCong = ngayKhoiTao;
            if (dto.NgayHoanThanhDuKien == default)
                dto.NgayHoanThanhDuKien = dto.NgayKhoiCong.AddMonths(6);

            if (dto.NgayHoanThanhDuKien <= dto.NgayKhoiCong)
                return (false, "Ngày hoàn thành dự kiến phải sau ngày khởi công.", null);

            if (dto.GiaTriHopDong <= 0)
                return (false, "Giá trị hợp đồng phải lớn hơn 0.", null);

            var loiManager = KiemTraManagerPhuTrach(dto.NguoiQuanLyId);
            if (loiManager != null)
                return (false, loiManager, null);

            dto.MaCt = dto.MaCt.Trim().ToUpper();
            if (_dao.KiemTraTonTaiCongTrinh(dto.MaCt))
                return (false, $"Mã dự án '{dto.MaCt}' đã tồn tại (AC-03).", null);

            var ketQua = _dao.KhoiTaoDuAn(dto);

            _nhatKyDao.GhiNhatKy(
                dto.NguoiTaoId,
                "KHOI_TAO_DU_AN",
                "cong_trinh",
                ketQua.MaCt,
                $"Admin khởi tạo dự án [{ketQua.MaCt}] {ketQua.TenCongTrinh}.",
                null,
                $"ThoiGian={ketQua.ThoiGianThucHien}, TrangThai={ketQua.TrangThai}, ManagerPhuTrach={ketQua.TenNguoiQuanLy ?? "Chỉ Admin"}");

            return (true, "Khởi tạo dự án thành công.", ketQua);
        }

        public (bool ThanhCong, string ThongBao) CapNhatCongTrinh(string maCt, CongTrinhDTO dto)
        {
            if (dto.GiaTriHopDong <= 0)
                return (false, "Giá trị hợp đồng phải lớn hơn 0.");

            if (dto.NgayHoanThanhDuKien <= dto.NgayKhoiCong)
                return (false, "Ngày hoàn thành dự kiến phải sau ngày khởi công.");

            var loiManager = KiemTraManagerPhuTrach(dto.NguoiQuanLyId);
            if (loiManager != null)
                return (false, loiManager);

            bool ok = _dao.CapNhatCongTrinh(maCt, dto);
            if (!ok) return (false, $"Không tìm thấy công trình có mã '{maCt}'.");

            return (true, "Cập nhật công trình thành công.");
        }

        private string? KiemTraManagerPhuTrach(int? nguoiQuanLyId)
        {
            if (!nguoiQuanLyId.HasValue || nguoiQuanLyId.Value <= 0)
                return null;

            var mgr = _nguoiDungDao.LayTheoId(nguoiQuanLyId.Value);
            if (mgr == null)
                return $"Không tìm thấy tài khoản Manager phụ trách có mã ID = {nguoiQuanLyId.Value}.";

            if (mgr.TrangThai != "Hoạt động")
                return $"Tài khoản phụ trách '{mgr.HoTen}' đang ở trạng thái '{mgr.TrangThai}', không thể giao quản lý dự án.";

            if (!string.Equals(mgr.TenVaiTro, "Manager", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(mgr.TenVaiTro, "GiamDoc", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(mgr.TenVaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(mgr.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return $"Tài khoản '{mgr.HoTen}' có vai trò '{mgr.TenVaiTro}', chỉ có thể giao phạm vi quản lý dự án cho tài khoản Manager, Giám đốc hoặc SystemAdmin.";
            }

            return null;
        }

        public (bool ThanhCong, string ThongBao) XoaCongTrinh(string maCt)
        {
            bool ok = _dao.XoaCongTrinh(maCt);
            if (!ok) return (false, $"Không tìm thấy công trình có mã '{maCt}'.");

            return (true, "Xóa công trình thành công.");
        }

        public List<PhanCongDTO> LayBanChiHuy(string maCt)
        {
            return _dao.LayBanChiHuy(maCt);
        }

        public (bool ThanhCong, string ThongBao) ThemPhanCong(PhanCongDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.VaiTroTrongCt))
                return (false, "Vui lòng nhập vai trò của nhân sự trong công trình (VD: Chỉ huy trưởng, Kỹ sư hiện trường).");

            if (!_dao.KiemTraTonTaiCongTrinh(dto.MaCt))
                return (false, $"Công trình '{dto.MaCt}' không tồn tại.");

            var trangThaiNd = _dao.LayTrangThaiNguoiDung(dto.MaNd);
            if (trangThaiNd == null)
                return (false, $"Nhân sự có mã '{dto.MaNd}' không tồn tại.");

            if (trangThaiNd != "Hoạt động")

                return (false, $"Không thể phân công nhân sự có mã '{dto.MaNd}' vì tài khoản đang ở trạng thái '{trangThaiNd}'.");

            if (_dao.KiemTraDaPhanCong(dto.MaCt, dto.MaNd))
                return (false, "Nhân sự này đã được phân công vào công trình này rồi.");

            _dao.ThemPhanCong(dto);
            return (true, "Phân công nhân sự thành công.");
        }

        public (bool ThanhCong, string ThongBao, ThongKeCongTrinhDTO? DuLieu) LayThongKeCongTrinh(string maCt)
        {
            var data = _dao.LayThongKeCongTrinh(maCt);
            if (data == null)
                return (false, $"Không tìm thấy dữ liệu thống kê cho công trình '{maCt}'.", null);

            return (true, "Lấy thống kê thành công.", data);
        }

        // User: Chỉ trả về danh sách dự án đang được phân công ('Đang tham gia')
        public (bool ThanhCong, string ThongBao, List<DuAnCuaToiDTO> DuLieu) LayDuAnCuaToi(int maNd)
        {
            if (!_dao.KiemTraTonTaiNguoiDung(maNd))
                return (false, $"Không tìm thấy tài khoản có mã '{maNd}'.", new List<DuAnCuaToiDTO>());

            var data = _dao.LayDuAnCuaToi(maNd);
            return (true, "Lấy danh sách dự án được phân công thành công.", data);
        }
    }
}
