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
        private readonly NhatKyHeThongDAO _nhatKyDao;

        public VatTuBUS(VatTuDAO dao, NhatKyHeThongDAO nhatKyDao)
        {
            _dao = dao;
            _nhatKyDao = nhatKyDao;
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

            if (string.Equals(ndInfo.Value.MaCodePhongBan, "PVT", StringComparison.OrdinalIgnoreCase)
                && ndInfo.Value.MaVaiTro == 5)
                return (false, "Nhân sự Phòng Vật tư (PVT) chịu trách nhiệm phê duyệt, không tự lập phiếu yêu cầu vật tư.", null);

            // Nhân viên thường bắt buộc phải đang tham gia công trình mới được lập phiếu vật tư
            bool laCapQuanLy = ndInfo.Value.MaVaiTro == 1 || ndInfo.Value.MaVaiTro == 4 || ndInfo.Value.MaVaiTro == 6;
            if (!laCapQuanLy && !_dao.KiemTraDaPhanCong(dto.MaCt, dto.NguoiYeuCauId))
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
            _nhatKyDao.GhiNhatKy(
                dto.NguoiYeuCauId,
                "TAO_PHIEU_VAT_TU",
                "phieu_yeu_cau_vat_tu",
                maPhieuMoi.ToString(),
                $"Lập phiếu đề xuất vật tư #{maPhieuMoi} cho công trình '{dto.MaCt}' ({dto.ChiTietVatTus.Count} dòng vật tư), chuyển chờ Phòng Vật tư duyệt.");

            return (true, $"Tạo phiếu đề xuất vật tư #{maPhieuMoi} thành công (đang chờ Phòng Vật tư kiểm tra & duyệt).", maPhieuMoi);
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

        /// <summary>
        /// Phần 5: Quy trình phê duyệt 2 bước nối tiếp:
        ///   - Bước 1 (Phòng Vật tư - PVT): 'Chờ duyệt' -> 'Chờ Kế toán duyệt' (hoặc 'Từ chối')
        ///   - Bước 2 (Phòng Kế toán - PKT): 'Chờ Kế toán duyệt' -> 'Đã duyệt' (hoặc 'Từ chối')
        ///   - Giám đốc: có quyền xử lý ở cả Bước 1 lẫn Bước 2.
        /// </summary>
        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, PhieuVatTuDTO? DuLieu)
            DuyetPhieuTheoCap(int maPhieu, int nguoiDuyetId, string callerRole, string callerMaCodePb, DuyetPhieuVatTuDTO dto)
        {
            bool dongY = string.Equals(dto.TrangThaiDuyet?.Trim(), "Đã duyệt", StringComparison.OrdinalIgnoreCase)
                      || string.Equals(dto.TrangThaiDuyet?.Trim(), "Chờ Kế toán duyệt", StringComparison.OrdinalIgnoreCase);
            bool tuChoi = string.Equals(dto.TrangThaiDuyet?.Trim(), "Từ chối", StringComparison.OrdinalIgnoreCase);

            if (!dongY && !tuChoi)
                return (false, 400, "VALIDATION_ERROR", "Thao tác duyệt chỉ chấp nhận 'Đã duyệt' hoặc 'Từ chối'.", null);

            var hienTai = _dao.LayChiTietPhieu(maPhieu);
            if (hienTai == null)
                return (false, 404, "NOT_FOUND", $"Không tìm thấy phiếu vật tư có mã '{maPhieu}'.", null);

            bool laGiamDoc = string.Equals(callerRole, "GiamDoc", StringComparison.OrdinalIgnoreCase);
            bool laPvt = string.Equals(callerMaCodePb, "PVT", StringComparison.OrdinalIgnoreCase);
            bool laPkt = string.Equals(callerMaCodePb, "PKT", StringComparison.OrdinalIgnoreCase);

            if (!laGiamDoc && !laPvt && !laPkt)
                return (false, 403, "DEPARTMENT_SCOPE_FORBIDDEN", "Chỉ Giám đốc, Phòng Vật tư (PVT) hoặc Phòng Kế toán (PKT) mới có quyền phê duyệt phiếu vật tư.", null);

            // Bước 1: Phiếu đang 'Chờ duyệt' -> Phòng Vật tư (hoặc Giám đốc) kiểm tra & chuyển tiếp sang Phòng Kế toán
            if (hienTai.TrangThaiDuyet == "Chờ duyệt")
            {
                if (laPkt && !laGiamDoc)
                {
                    return (false, 400, "INVALID_WORKFLOW_STATE",
                        $"Phiếu #{maPhieu} đang ở trạng thái 'Chờ duyệt' (chưa qua Phòng Vật tư kiểm tra chuyên môn). Phòng Kế toán chỉ phê duyệt tài chính sau khi Phòng Vật tư đã duyệt chuyển tiếp.",
                        null);
                }

                string trangThaiMoi = tuChoi ? "Từ chối" : "Chờ Kế toán duyệt";
                var updated = _dao.CapNhatDuyetVatTu(maPhieu, nguoiDuyetId, trangThaiMoi, dto.GhiChu);

                _nhatKyDao.GhiNhatKy(
                    nguoiDuyetId,
                    tuChoi ? "TU_CHOI_PHIEU_VAT_TU" : "DUYET_VAT_TU_CHUYEN_KE_TOAN",
                    "phieu_yeu_cau_vat_tu",
                    maPhieu.ToString(),
                    tuChoi
                        ? $"Phòng Vật tư / Ban quản lý từ chối phiếu vật tư #{maPhieu} (CT {hienTai.MaCt}). Ghi chú: {dto.GhiChu}"
                        : $"Phòng Vật tư duyệt chuyên môn phiếu #{maPhieu} (CT {hienTai.MaCt}) và chuyển tiếp sang Phòng Kế toán phê duyệt tài chính.",
                    "TrangThai=Chờ duyệt",
                    $"TrangThai={trangThaiMoi}");

                string msg = tuChoi
                    ? $"Đã từ chối phiếu vật tư #{maPhieu}."
                    : $"Phòng Vật tư đã phê duyệt phiếu #{maPhieu} và chuyển tiếp sang Phòng Kế toán chờ duyệt tài chính ('Chờ Kế toán duyệt').";

                return (true, 200, null, msg, updated);
            }

            // Bước 2: Phiếu đang 'Chờ Kế toán duyệt' -> Phòng Kế toán (hoặc Giám đốc) phê duyệt tài chính
            if (hienTai.TrangThaiDuyet == "Chờ Kế toán duyệt")
            {
                if (laPvt && !laGiamDoc)
                {
                    return (false, 403, "INVALID_APPROVAL_STAGE",
                        $"Phiếu #{maPhieu} đã được Phòng Vật tư duyệt và chuyển sang Phòng Kế toán. Phòng Vật tư không thể tự phê duyệt tài chính.",
                        null);
                }

                string trangThaiMoi = tuChoi ? "Từ chối" : "Đã duyệt";
                var updated = _dao.CapNhatDuyetTaiChinh(maPhieu, nguoiDuyetId, trangThaiMoi, dto.GhiChu);

                _nhatKyDao.GhiNhatKy(
                    nguoiDuyetId,
                    tuChoi ? "TU_CHOI_TAI_CHINH_VAT_TU" : "DUYET_TAI_CHINH_VAT_TU",
                    "phieu_yeu_cau_vat_tu",
                    maPhieu.ToString(),
                    tuChoi
                        ? $"Phòng Kế toán từ chối tài chính phiếu vật tư #{maPhieu} (CT {hienTai.MaCt}). Ghi chú: {dto.GhiChu}"
                        : $"Phòng Kế toán phê duyệt tài chính phiếu vật tư #{maPhieu} (CT {hienTai.MaCt}) — Thi công được phép mua hàng.",
                    "TrangThai=Chờ Kế toán duyệt",
                    $"TrangThai={trangThaiMoi}");

                string msg = tuChoi
                    ? $"Phòng Kế toán đã từ chối tài chính phiếu vật tư #{maPhieu}."
                    : $"Phòng Kế toán đã phê duyệt tài chính phiếu #{maPhieu} ('Đã duyệt') — Phòng Thi công có thể tiến hành mua hàng.";

                return (true, 200, null, msg, updated);
            }

            return (false, 400, "INVALID_WORKFLOW_STATE", $"Phiếu #{maPhieu} đang ở trạng thái '{hienTai.TrangThaiDuyet}', không thể tiếp tục phê duyệt.", null);
        }

        public (bool ThanhCong, string ThongBao) XoaPhieuVatTu(int maPhieu)
        {
            var trangThaiHienTai = _dao.LayTrangThaiPhieu(maPhieu);
            if (trangThaiHienTai == null)
                return (false, $"Không tìm thấy phiếu vật tư có mã '{maPhieu}'.");

            if (trangThaiHienTai != "Chờ duyệt")
                return (false, "Chỉ được phép xóa các phiếu đang ở trạng thái 'Chờ duyệt' (chưa qua bước duyệt Vật tư / Kế toán).");

            _dao.XoaPhieuVatTu(maPhieu);
            return (true, "Xóa phiếu yêu cầu vật tư thành công.");
        }
    }
}
