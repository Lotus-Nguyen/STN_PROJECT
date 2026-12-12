using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using QLCT.DAO;
using QLCT.DTO;

namespace QLCT.BUS
{
    public class VatTuBUS
    {
        private readonly VatTuDAO _dao;

        public VatTuBUS(VatTuDAO dao)
        {
            _dao = dao;
        }

        public List<PhieuVatTuDTO> LayDanhSachPhieu(string? maCt = null, string? trangThai = null)
        {
            return _dao.LayDanhSachPhieu(maCt, trangThai);
        }

        public PhieuVatTuDTO? LayChiTietPhieu(int maPhieu)
        {
            return _dao.LayChiTietPhieu(maPhieu);
        }

        public (bool ThanhCong, string ThongBao, int? MaPhieu) TaoPhieuVatTu(TaoPhieuVatTuDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.MaCt))
                return (false, "Mã công trình không được để trống.", null);

            if (!_dao.KiemTraTonTaiCongTrinh(dto.MaCt))
                return (false, $"Công trình '{dto.MaCt}' không tồn tại.", null);

            var ndInfo = _dao.LayThongTinNguoiDung(dto.NguoiYeuCauId);
            if (ndInfo == null)
                return (false, $"Người yêu cầu có mã '{dto.NguoiYeuCauId}' không tồn tại.", null);

            if (ndInfo.Value.TrangThai != "Hoạt động")
                return (false, $"Tài khoản mã '{dto.NguoiYeuCauId}' đang ở trạng thái '{ndInfo.Value.TrangThai}', không thể lập phiếu vật tư.", null);

            if (ndInfo.Value.MaVaiTro == 3)
                return (false, "Phòng Vật tư chịu trách nhiệm phê duyệt, không tự lập phiếu yêu cầu vật tư.", null);

            // Nhân sự thường / Phòng Thi công bắt buộc phải đang tham gia công trình mới được lập phiếu vật tư
            if (ndInfo.Value.MaVaiTro != 1 && ndInfo.Value.MaVaiTro != 4 && !_dao.KiemTraDaPhanCong(dto.MaCt, dto.NguoiYeuCauId))
                return (false, $"Nhân sự mã '{dto.NguoiYeuCauId}' chưa được phân công vào công trình '{dto.MaCt}' nên không thể lập phiếu vật tư.", null);

            if (dto.ChiTietVatTus == null || dto.ChiTietVatTus.Count == 0)
                return (false, "Phiếu yêu cầu phải có ít nhất 1 dòng vật tư.", null);

            foreach (var item in dto.ChiTietVatTus)
            {
                if (string.IsNullOrWhiteSpace(item.TenVatTu) || string.IsNullOrWhiteSpace(item.DonViTinh))
                    return (false, "Tên vật tư và đơn vị tính không được để trống.", null);

                if (item.SoLuongYeuCau <= 0)
                    return (false, $"Số lượng yêu cầu của vật tư '{item.TenVatTu}' phải lớn hơn 0.", null);
            }

            int maPhieuMoi = _dao.TaoPhieuVatTu(dto);
            return (true, "Tạo phiếu yêu cầu vật tư thành công.", maPhieuMoi);
        }

        public (bool ThanhCong, string ThongBao) DuyetPhieuVatTu(int maPhieu, DuyetPhieuVatTuDTO dto)
        {
            if (dto.TrangThaiDuyet != "Đã duyệt" && dto.TrangThaiDuyet != "Từ chối")
                return (false, "Trạng thái duyệt chỉ chấp nhận 'Đã duyệt' hoặc 'Từ chối'.");

            var trangThaiHienTai = _dao.LayTrangThaiPhieu(maPhieu);
            if (trangThaiHienTai == null)
                return (false, $"Không tìm thấy phiếu vật tư có mã '{maPhieu}'.");

            if (trangThaiHienTai != "Chờ duyệt")
                return (false, $"Phiếu này đang ở trạng thái '{trangThaiHienTai}', không thể duyệt lại.");

            _dao.DuyetPhieuVatTu(maPhieu, dto);
            return (true, $"Cập nhật trạng thái phiếu thành '{dto.TrangThaiDuyet}' thành công.");
        }

        public (bool ThanhCong, string ThongBao) XoaPhieuVatTu(int maPhieu)
        {
            var trangThaiHienTai = _dao.LayTrangThaiPhieu(maPhieu);
            if (trangThaiHienTai == null)
                return (false, $"Không tìm thấy phiếu vật tư có mã '{maPhieu}'.");

            if (trangThaiHienTai != "Chờ duyệt")
                return (false, "Chỉ được phép xóa các phiếu đang ở trạng thái 'Chờ duyệt'.");

            _dao.XoaPhieuVatTu(maPhieu);
            return (true, "Xóa phiếu yêu cầu vật tư thành công.");
        }
    }
}
