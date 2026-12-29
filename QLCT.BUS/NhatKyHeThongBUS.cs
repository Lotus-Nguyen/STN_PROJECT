using System;
using System.Collections.Generic;
using QLCT.DAO;
using QLCT.DTO;

namespace QLCT.BUS
{
    public class NhatKyHeThongBUS
    {
        private readonly NhatKyHeThongDAO _dao;

        public NhatKyHeThongBUS(NhatKyHeThongDAO dao)
        {
            _dao = dao;
        }

        public void GhiNhatKy(
            int? nguoiThucHienId,
            string hanhDong,
            string doiTuong,
            string? doiTuongId = null,
            string? moTa = null,
            string? duLieuCu = null,
            string? duLieuMoi = null)
        {
            if (string.IsNullOrWhiteSpace(hanhDong) || string.IsNullOrWhiteSpace(doiTuong))
                return;

            _dao.GhiNhatKy(
                nguoiThucHienId,
                hanhDong.Trim().ToUpper(),
                doiTuong.Trim(),
                doiTuongId,
                moTa,
                duLieuCu,
                duLieuMoi);
        }

        public List<NhatKyHeThongDTO> LayDanhSachNhatKy(
            string? hanhDong = null,
            int? nguoiThucHienId = null,
            int soLuong = 100,
            string? tuKhoa = null,
            DateTime? tuNgay = null,
            DateTime? denNgay = null)
        {
            return _dao.LayDanhSachNhatKy(hanhDong, nguoiThucHienId, soLuong, tuKhoa, tuNgay, denNgay);
        }

        public List<LichSuEmailDTO> LayLichSuEmail(
            int? nguoiNhanId = null,
            string? loaiEmail = null,
            int soLuong = 100)
        {
            return _dao.LayLichSuEmail(nguoiNhanId, loaiEmail, soLuong);
        }
    }
}
