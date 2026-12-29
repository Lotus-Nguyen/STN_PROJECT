using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using QLCT.DAO;
using QLCT.DTO;

namespace QLCT.BUS
{
    public class DauThauBUS
    {
        private readonly DauThauDAO _dao;
        private readonly NhatKyHeThongDAO _nhatKyDao;

        private static readonly HashSet<string> TrangThaiHopLe = new()
        {
            "Đang chuẩn bị", "Đã nộp thầu", "Trúng thầu", "Trượt thầu"
        };

        public DauThauBUS(DauThauDAO dao, NhatKyHeThongDAO nhatKyDao)
        {
            _dao = dao;
            _nhatKyDao = nhatKyDao;
        }

        public List<HoSoDauThauDTO> LayDanhSach(string? trangThai = null, string? tuKhoa = null)
        {
            return _dao.LayDanhSach(trangThai, tuKhoa);
        }

        public HoSoDauThauDTO? LayTheoMa(string maGoiThau)
        {
            if (string.IsNullOrWhiteSpace(maGoiThau)) return null;
            return _dao.LayTheoMa(maGoiThau);
        }

        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, Dictionary<string, string[]>? FieldErrors, HoSoDauThauDTO? DuLieu)
            ThemMoi(TaoHoSoDauThauDTO dto, int nguoiTaoId)
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(dto.MaGoiThau) || dto.MaGoiThau.Trim().Length > 30)
                errors["maGoiThau"] = new[] { "Mã gói thầu không được để trống và tối đa 30 ký tự." };
            if (string.IsNullOrWhiteSpace(dto.TenGoiThau))
                errors["tenGoiThau"] = new[] { "Tên gói thầu không được để trống." };
            if (string.IsNullOrWhiteSpace(dto.ChuDauTu))
                errors["chuDauTu"] = new[] { "Chủ đầu tư không được để trống." };
            if (dto.GiaDuThau <= 0)
                errors["giaDuThau"] = new[] { "Giá dự thầu phải lớn hơn 0." };

            string tt = string.IsNullOrWhiteSpace(dto.TrangThai) ? "Đang chuẩn bị" : dto.TrangThai.Trim();
            if (!TrangThaiHopLe.Contains(tt))
                errors["trangThai"] = new[] { "Trạng thái khởi tạo chỉ chấp nhận: Đang chuẩn bị, Đã nộp thầu, Trúng thầu hoặc Trượt thầu." };

            if (dto.NgayKhoiCongDuKien.HasValue && dto.NgayHoanThanhDuKien.HasValue &&
                dto.NgayHoanThanhDuKien.Value <= dto.NgayKhoiCongDuKien.Value)
            {
                errors["ngayHoanThanhDuKien"] = new[] { "Ngày hoàn thành dự kiến phải sau ngày khởi công dự kiến." };
            }

            if (errors.Count > 0)
                return (false, 400, "VALIDATION_ERROR", "Thông tin hồ sơ đấu thầu chưa hợp lệ.", errors, null);

            string maChuan = dto.MaGoiThau.Trim().ToUpper();
            if (_dao.KiemTraTonTaiGoiThau(maChuan))
                return (false, 409, "DUPLICATE_BID_CODE", $"Mã gói thầu '{maChuan}' đã tồn tại trong hệ thống.", null, null);

            dto.TrangThai = tt;
            var created = _dao.ThemMoi(dto, nguoiTaoId);

            _nhatKyDao.GhiNhatKy(
                nguoiTaoId,
                "TAO_HO_SO_DAU_THAU",
                "ho_so_dau_thau",
                created.MaGoiThau,
                $"Tạo hồ sơ đấu thầu '{created.MaGoiThau}' — {created.TenGoiThau} (Trạng thái: {created.TrangThai}, Giá dự thầu: {created.GiaDuThau:N0}).");

            return (true, 200, null, $"Tạo hồ sơ đấu thầu '{created.MaGoiThau}' thành công.", null, created);
        }

        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, Dictionary<string, string[]>? FieldErrors, HoSoDauThauDTO? DuLieu)
            CapNhat(string maGoiThau, CapNhatHoSoDauThauDTO dto, int nguoiSuaId)
        {
            var hienTai = _dao.LayTheoMa(maGoiThau);
            if (hienTai == null)
                return (false, 404, "BID_NOT_FOUND", $"Không tìm thấy hồ sơ đấu thầu '{maGoiThau}'.", null, null);

            if (string.Equals(hienTai.TrangThai, "Đã chuyển thi công", StringComparison.OrdinalIgnoreCase))
            {
                return (false, 400, "BID_ALREADY_PACKAGED",
                    $"Hồ sơ đấu thầu '{hienTai.MaGoiThau}' đã được đóng gói chuyển sang công trình '{hienTai.MaCtChuyenGiao}', không thể chỉnh sửa.",
                    null, null);
            }

            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(dto.TenGoiThau))
                errors["tenGoiThau"] = new[] { "Tên gói thầu không được để trống." };
            if (string.IsNullOrWhiteSpace(dto.ChuDauTu))
                errors["chuDauTu"] = new[] { "Chủ đầu tư không được để trống." };
            if (dto.GiaDuThau <= 0)
                errors["giaDuThau"] = new[] { "Giá dự thầu phải lớn hơn 0." };
            if (string.IsNullOrWhiteSpace(dto.TrangThai) || !TrangThaiHopLe.Contains(dto.TrangThai.Trim()))
                errors["trangThai"] = new[] { "Trạng thái gói thầu chỉ chấp nhận: Đang chuẩn bị, Đã nộp thầu, Trúng thầu hoặc Trượt thầu." };

            if (dto.NgayKhoiCongDuKien.HasValue && dto.NgayHoanThanhDuKien.HasValue &&
                dto.NgayHoanThanhDuKien.Value <= dto.NgayKhoiCongDuKien.Value)
            {
                errors["ngayHoanThanhDuKien"] = new[] { "Ngày hoàn thành dự kiến phải sau ngày khởi công dự kiến." };
            }

            if (errors.Count > 0)
                return (false, 400, "VALIDATION_ERROR", "Dữ liệu cập nhật hồ sơ đấu thầu chưa hợp lệ.", errors, null);

            string ttCu = hienTai.TrangThai;
            var updated = _dao.CapNhat(hienTai.MaGoiThau, dto)!;

            _nhatKyDao.GhiNhatKy(
                nguoiSuaId,
                "CAP_NHAT_HO_SO_DAU_THAU",
                "ho_so_dau_thau",
                updated.MaGoiThau,
                $"Cập nhật hồ sơ đấu thầu '{updated.MaGoiThau}' ({updated.TenGoiThau}).",
                $"TrangThai={ttCu}",
                $"TrangThai={updated.TrangThai}");

            return (true, 200, null, $"Cập nhật hồ sơ đấu thầu '{updated.MaGoiThau}' thành công.", null, updated);
        }

        /// <summary>
        /// Phần 5 (Phòng Đấu thầu): Đóng gói hoàn tất đấu thầu khi Trúng thầu -> chuyển sang Hồ sơ Thi công (cong_trinh).
        /// </summary>
        public (bool ThanhCong, int HttpStatus, string? ErrorCode, string ThongBao, HoSoDauThauDTO? HoSoDauThau, CongTrinhDTO? CongTrinhMoi)
            DongGoiChuyenThiCong(string maGoiThau, DongGoiDauThauDTO? dto, int nguoiDongGoiId)
        {
            var hienTai = _dao.LayTheoMa(maGoiThau);
            if (hienTai == null)
                return (false, 404, "BID_NOT_FOUND", $"Không tìm thấy hồ sơ đấu thầu '{maGoiThau}'.", null, null);

            if (string.Equals(hienTai.TrangThai, "Đã chuyển thi công", StringComparison.OrdinalIgnoreCase))
            {
                return (false, 409, "BID_ALREADY_PACKAGED",
                    $"Gói thầu '{hienTai.MaGoiThau}' đã được đóng gói chuyển giao sang công trình '{hienTai.MaCtChuyenGiao}' trước đó.",
                    hienTai, null);
            }

            if (!string.Equals(hienTai.TrangThai, "Trúng thầu", StringComparison.OrdinalIgnoreCase))
            {
                return (false, 400, "BID_NOT_WON",
                    $"Chỉ được đóng gói chuyển sang Thi công khi gói thầu đang ở trạng thái 'Trúng thầu' (hiện tại: '{hienTai.TrangThai}').",
                    null, null);
            }

            string maCt = string.IsNullOrWhiteSpace(dto?.MaCt)
                ? SinhMaCongTrinhTuGoiThau(hienTai.MaGoiThau)
                : dto!.MaCt!.Trim().ToUpper();

            if (maCt.Length > 20)
                return (false, 400, "VALIDATION_ERROR", "Mã công trình chuyển giao tối đa 20 ký tự.", null, null);

            if (_dao.KiemTraTonTaiCongTrinh(maCt))
                return (false, 409, "DUPLICATE_PROJECT_CODE", $"Mã công trình '{maCt}' đã tồn tại. Vui lòng nhập mã công trình khác khi đóng gói.", null, null);

            var ngayKc = dto?.NgayKhoiCong ?? hienTai.NgayKhoiCongDuKien ?? DateOnly.FromDateTime(DateTime.Today.AddDays(7));
            var ngayHt = dto?.NgayHoanThanhDuKien ?? hienTai.NgayHoanThanhDuKien ?? ngayKc.AddMonths(6);
            if (ngayHt <= ngayKc)
                return (false, 400, "VALIDATION_ERROR", "Ngày hoàn thành dự kiến phải lớn hơn ngày khởi công.", null, null);

            var (dtUpdated, ctCreated) = _dao.DongGoiChuyenThiCong(
                hienTai.MaGoiThau,
                maCt,
                ngayKc,
                ngayHt,
                dto?.NguoiQuanLyId,
                nguoiDongGoiId,
                dto?.GhiChu);

            _nhatKyDao.GhiNhatKy(
                nguoiDongGoiId,
                "DONG_GOI_DAU_THAU",
                "ho_so_dau_thau",
                dtUpdated.MaGoiThau,
                $"Đóng gói hoàn tất gói thầu trúng thầu '{dtUpdated.MaGoiThau}' và bàn giao sang Hồ sơ thi công '{ctCreated.MaCt}' ({ctCreated.TenCongTrinh}).",
                "TrangThai=Trúng thầu",
                $"TrangThai=Đã chuyển thi công, MaCt={ctCreated.MaCt}");

            return (true, 200, null,
                $"Đóng gói hoàn tất gói thầu '{dtUpdated.MaGoiThau}' thành công! Đã tạo Hồ sơ thi công '{ctCreated.MaCt}' sẵn sàng cho Phòng Thi công triển khai.",
                dtUpdated,
                ctCreated);
        }

        private static string SinhMaCongTrinhTuGoiThau(string maGoiThau)
        {
            string digits = Regex.Replace(maGoiThau, @"[^A-Z0-9]", "");
            string candidate = $"CT_{digits}";
            return candidate.Length <= 20 ? candidate : candidate[..20];
        }
    }
}
