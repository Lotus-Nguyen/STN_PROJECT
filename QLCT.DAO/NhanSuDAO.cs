using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DAO.Security;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class NhanSuDAO
    {
        private readonly ProjectQlcongTrinhSTNContext _context;

        public NhanSuDAO(ProjectQlcongTrinhSTNContext context)
        {
            _context = context;
        }

        public List<HoSoNhanSuDTO> LayDanhSach(int? maPhongBan = null, string? trangThai = null, string? tuKhoa = null)
        {
            var query = _context.HoSoNhanSus
                .Include(hs => hs.MaPhongBanNavigation)
                .Include(hs => hs.NguoiDuyet)
                .Include(hs => hs.NguoiLap)
                .Include(hs => hs.VaiTroDeXuatNavigation)
                .Include(hs => hs.MaNdNavigation)
                    .ThenInclude(nd => nd!.MaVaiTroNavigation)
                .AsQueryable();

            if (maPhongBan.HasValue)
            {
                query = query.Where(hs => hs.MaPhongBan == maPhongBan.Value);
            }

            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                string tt = trangThai.Trim();
                if (tt == "Chưa cấp tài khoản")
                {
                    query = query.Where(hs => hs.MaNd == null);
                }
                else
                {
                    query = query.Where(hs =>
                        hs.TrangThai == tt ||
                        (hs.MaNdNavigation != null && hs.MaNdNavigation.TrangThai == tt));
                }
            }

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = tuKhoa.Trim().ToLower();
                query = query.Where(hs =>
                    hs.HoTen.ToLower().Contains(kw) ||
                    hs.MaNhanVien.ToLower().Contains(kw) ||
                    (hs.SoDienThoai != null && hs.SoDienThoai.ToLower().Contains(kw)) ||
                    (hs.EmailCaNhan != null && hs.EmailCaNhan.ToLower().Contains(kw)) ||
                    (hs.MaNdNavigation != null && hs.MaNdNavigation.Email != null && hs.MaNdNavigation.Email.ToLower().Contains(kw)) ||
                    (hs.MaNdNavigation != null && hs.MaNdNavigation.TenDangNhap.ToLower().Contains(kw)));
            }

            return query
                .OrderBy(hs => hs.MaHs)
                .AsEnumerable()
                .Select(MapToDTO)
                .ToList();
        }

        // Lấy danh sách hồ sơ nhân sự do Manager lập nhưng chưa được Admin cấp tài khoản
        public List<HoSoNhanSuDTO> LayDanhSachChuaCoTaiKhoan()
        {
            return _context.HoSoNhanSus
                .Include(hs => hs.MaPhongBanNavigation)
                .Where(hs => hs.MaNd == null && hs.TrangThai != "Đã nghỉ việc")
                .OrderBy(hs => hs.MaHs)
                .AsEnumerable()
                .Select(MapToDTO)
                .ToList();
        }

        public HoSoNhanSuDTO? LayTheoMaHs(int maHs)
        {
            var entity = _context.HoSoNhanSus
                .Include(hs => hs.MaPhongBanNavigation)
                .Include(hs => hs.NguoiDuyet)
                .Include(hs => hs.NguoiLap)
                .Include(hs => hs.VaiTroDeXuatNavigation)
                .Include(hs => hs.MaNdNavigation)
                    .ThenInclude(nd => nd!.MaVaiTroNavigation)
                .FirstOrDefault(hs => hs.MaHs == maHs);

            return entity == null ? null : MapToDTO(entity);
        }

        public HoSoNhanSuDTO? LayTheoMaNd(int maNd)
        {
            var entity = _context.HoSoNhanSus
                .Include(hs => hs.MaPhongBanNavigation)
                .Include(hs => hs.NguoiDuyet)
                .Include(hs => hs.NguoiLap)
                .Include(hs => hs.VaiTroDeXuatNavigation)
                .Include(hs => hs.MaNdNavigation)
                    .ThenInclude(nd => nd!.MaVaiTroNavigation)
                .FirstOrDefault(hs => hs.MaNd == maNd);

            return entity == null ? null : MapToDTO(entity);
        }

        public bool KiemTraTrungMaNhanVien(string maNhanVien, int? boQuaMaHs = null)
        {
            string code = maNhanVien.Trim().ToUpper();
            return _context.HoSoNhanSus.Any(hs =>
                hs.MaNhanVien.ToUpper() == code && (!boQuaMaHs.HasValue || hs.MaHs != boQuaMaHs.Value));
        }

        public bool KiemTraTrungCccd(string soCccd, int? boQuaMaHs = null)
        {
            string cccd = soCccd.Trim();
            return _context.HoSoNhanSus.Any(hs =>
                hs.SoCccd == cccd && (!boQuaMaHs.HasValue || hs.MaHs != boQuaMaHs.Value));
        }

        // B4: Tìm hồ sơ nhân sự trùng Email (ở email cá nhân hoặc email tài khoản gắn kèm) để yêu cầu đối chiếu
        public HoSoNhanSuDTO? TimHoSoTheoEmail(string email, int? boQuaMaHs = null)
        {
            if (string.IsNullOrWhiteSpace(email)) return null;
            string e = email.Trim().ToLower();
            var entity = _context.HoSoNhanSus
                .Include(hs => hs.MaPhongBanNavigation)
                .Include(hs => hs.MaNdNavigation)
                    .ThenInclude(nd => nd!.MaVaiTroNavigation)
                .FirstOrDefault(hs =>
                    (!boQuaMaHs.HasValue || hs.MaHs != boQuaMaHs.Value) &&
                    ((hs.EmailCaNhan != null && hs.EmailCaNhan.ToLower() == e) ||
                     (hs.MaNdNavigation != null && hs.MaNdNavigation.Email != null && hs.MaNdNavigation.Email.ToLower() == e)));

            return entity == null ? null : MapToDTO(entity);
        }

        public string SinhMaNhanVienTuDong()
        {
            int nextNum = _context.HoSoNhanSus.Count() + 1;
            string maNv;
            do
            {
                maNv = $"NV{nextNum:D3}";
                nextNum++;
            } while (_context.HoSoNhanSus.Any(hs => hs.MaNhanVien == maNv));

            return maNv;
        }

        public int? LayMaVaiTroMacDinhUser()
        {
            return _context.VaiTros
                .Where(vt => vt.TenVaiTro == "NhanVien" || vt.TenVaiTro == "User")
                .Select(vt => (int?)vt.MaVaiTro)
                .FirstOrDefault()
                ?? 5;
        }

        // FR-03: Manager chỉ lập hồ sơ lý lịch nhân sự (ma_nd = NULL, chờ Admin cấp tài khoản)
        public HoSoNhanSuDTO LapHoSoChiLyLich(LapHoSoNhanSuDTO dto)
        {
            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            string maNv = string.IsNullOrWhiteSpace(dto.MaNhanVien)
                ? SinhMaNhanVienTuDong()
                : dto.MaNhanVien.Trim().ToUpper();

            var hs = new HoSoNhanSu
            {
                MaNd = null,
                MaNhanVien = maNv,
                HoTen = dto.HoTen.Trim(),
                NgaySinh = dto.NgaySinh,
                GioiTinh = string.IsNullOrWhiteSpace(dto.GioiTinh) ? null : dto.GioiTinh.Trim(),
                SoCccd = string.IsNullOrWhiteSpace(dto.SoCccd) ? null : dto.SoCccd.Trim(),
                SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim(),
                EmailCaNhan = string.IsNullOrWhiteSpace(dto.EmailCaNhan) ? null : dto.EmailCaNhan.Trim(),
                DiaChi = string.IsNullOrWhiteSpace(dto.DiaChi) ? null : dto.DiaChi.Trim(),
                MaPhongBan = dto.MaPhongBan,
                CapBac = string.IsNullOrWhiteSpace(dto.CapBac) ? "Nhân viên" : dto.CapBac.Trim(),
                ChucDanh = string.IsNullOrWhiteSpace(dto.ChucDanh) ? "Nhân viên" : dto.ChucDanh.Trim(),
                TrinhDoChuyenMon = string.IsNullOrWhiteSpace(dto.TrinhDoChuyenMon) ? null : dto.TrinhDoChuyenMon.Trim(),
                NgayVaoLam = dto.NgayVaoLam ?? DateOnly.FromDateTime(DateTime.Now),
                TrangThai = "Đang làm việc",
                GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim(),
                NgayCapNhat = now
            };

            _context.HoSoNhanSus.Add(hs);
            _context.SaveChanges();

            return LayTheoMaHs(hs.MaHs)!;
        }

        // Tạo đồng thời nguoi_dung + ho_so_nhan_su trong 1 Transaction (chỉ Admin)
        public HoSoNhanSuDTO TaoHoSoVaTaiKhoan(TaoHoSoNhanSuDTO dto, string plainPassword)
        {
            using var tx = _context.Database.BeginTransaction();
            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            var nd = new NguoiDung
            {
                HoTen = dto.HoTen.Trim(),
                TenDangNhap = dto.TenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(plainPassword),
                Email = dto.Email.Trim(),
                MaVaiTro = dto.MaVaiTro,
                TrangThai = "Hoạt động",
                NgayTao = now,
                NguoiTaoId = dto.NguoiTaoId
            };

            _context.NguoiDungs.Add(nd);
            _context.SaveChanges();

            string maNv = string.IsNullOrWhiteSpace(dto.MaNhanVien)
                ? SinhMaNhanVienTuDong()
                : dto.MaNhanVien.Trim().ToUpper();

            var hs = new HoSoNhanSu
            {
                MaNd = nd.MaNd,
                MaNhanVien = maNv,
                HoTen = dto.HoTen.Trim(),
                NgaySinh = dto.NgaySinh,
                GioiTinh = string.IsNullOrWhiteSpace(dto.GioiTinh) ? null : dto.GioiTinh.Trim(),
                SoCccd = string.IsNullOrWhiteSpace(dto.SoCccd) ? null : dto.SoCccd.Trim(),
                SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim(),
                EmailCaNhan = string.IsNullOrWhiteSpace(dto.EmailCaNhan) ? dto.Email.Trim() : dto.EmailCaNhan.Trim(),
                DiaChi = string.IsNullOrWhiteSpace(dto.DiaChi) ? null : dto.DiaChi.Trim(),
                MaPhongBan = dto.MaPhongBan,
                CapBac = string.IsNullOrWhiteSpace(dto.CapBac) ? "Nhân viên" : dto.CapBac.Trim(),
                ChucDanh = string.IsNullOrWhiteSpace(dto.ChucDanh) ? "Nhân viên" : dto.ChucDanh.Trim(),
                TrinhDoChuyenMon = string.IsNullOrWhiteSpace(dto.TrinhDoChuyenMon) ? null : dto.TrinhDoChuyenMon.Trim(),
                NgayVaoLam = dto.NgayVaoLam ?? DateOnly.FromDateTime(DateTime.Now),
                TrangThai = "Đang làm việc",
                GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim(),
                NgayCapNhat = now
            };

            _context.HoSoNhanSus.Add(hs);
            _context.SaveChanges();
            tx.Commit();

            return LayTheoMaHs(hs.MaHs)!;
        }

        public HoSoNhanSuDTO? CapNhatHoSo(int maHs, CapNhatHoSoNhanSuDTO dto)
        {
            var hs = _context.HoSoNhanSus
                .Include(x => x.MaNdNavigation)
                .FirstOrDefault(x => x.MaHs == maHs);

            if (hs == null) return null;

            hs.HoTen = dto.HoTen.Trim();
            hs.NgaySinh = dto.NgaySinh;
            hs.GioiTinh = string.IsNullOrWhiteSpace(dto.GioiTinh) ? null : dto.GioiTinh.Trim();
            hs.SoCccd = string.IsNullOrWhiteSpace(dto.SoCccd) ? null : dto.SoCccd.Trim();
            hs.SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim();
            hs.EmailCaNhan = string.IsNullOrWhiteSpace(dto.EmailCaNhan) ? hs.EmailCaNhan : dto.EmailCaNhan.Trim();
            hs.DiaChi = string.IsNullOrWhiteSpace(dto.DiaChi) ? null : dto.DiaChi.Trim();
            hs.MaPhongBan = dto.MaPhongBan;
            hs.CapBac = string.IsNullOrWhiteSpace(dto.CapBac) ? hs.CapBac : dto.CapBac.Trim();
            hs.ChucDanh = string.IsNullOrWhiteSpace(dto.ChucDanh) ? hs.ChucDanh : dto.ChucDanh.Trim();
            hs.TrinhDoChuyenMon = string.IsNullOrWhiteSpace(dto.TrinhDoChuyenMon) ? null : dto.TrinhDoChuyenMon.Trim();
            hs.NgayVaoLam = dto.NgayVaoLam ?? hs.NgayVaoLam;
            if (!string.IsNullOrWhiteSpace(dto.TrangThai))
                hs.TrangThai = dto.TrangThai.Trim();
            hs.GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim();
            hs.NgayCapNhat = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            // Đồng bộ họ tên & vai trò (nếu nhân sự đã có tài khoản) sang nguoi_dung
            if (hs.MaNdNavigation != null)
            {
                hs.MaNdNavigation.HoTen = hs.HoTen;
                if (dto.MaVaiTro.HasValue && dto.MaVaiTro.Value > 0)
                {
                    hs.MaNdNavigation.MaVaiTro = dto.MaVaiTro.Value;
                }
            }

            _context.SaveChanges();
            return LayTheoMaHs(maHs);
        }

        // Thu hồi hoặc khôi phục đồng bộ ở cả nguoi_dung và ho_so_nhan_su
        public HoSoNhanSuDTO? CapNhatTrangThaiDongBo(int maHs, string trangThaiTaiKhoan, string trangThaiHoSo)
        {
            var hs = _context.HoSoNhanSus
                .Include(x => x.MaNdNavigation)
                .FirstOrDefault(x => x.MaHs == maHs);

            if (hs == null) return null;

            hs.TrangThai = trangThaiHoSo;
            hs.NgayCapNhat = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            if (hs.MaNdNavigation != null)
            {
                hs.MaNdNavigation.TrangThai = trangThaiTaiKhoan;
                hs.MaNdNavigation.PhienBanPhien += 1;
            }

            _context.SaveChanges();
            return LayTheoMaHs(maHs);
        }

        // Phần 3: Lọc danh sách hồ sơ theo trạng thái duyệt & phòng ban
        public List<HoSoNhanSuDTO> LayDanhSachTheoTrangThaiDuyet(int? maPhongBan = null, string? trangThaiDuyet = null)
        {
            var query = _context.HoSoNhanSus
                .Include(hs => hs.MaPhongBanNavigation)
                .Include(hs => hs.NguoiDuyet)
                .Include(hs => hs.NguoiLap)
                .Include(hs => hs.VaiTroDeXuatNavigation)
                .Include(hs => hs.MaNdNavigation)
                    .ThenInclude(nd => nd!.MaVaiTroNavigation)
                .Where(hs => hs.MaNdNavigation == null || (hs.MaNdNavigation.MaVaiTro != 1 && hs.MaNdNavigation.MaVaiTroNavigation.TenVaiTro != "SystemAdmin"))
                .AsQueryable();

            if (maPhongBan.HasValue && maPhongBan.Value > 0)
                query = query.Where(hs => hs.MaPhongBan == maPhongBan.Value);

            if (!string.IsNullOrWhiteSpace(trangThaiDuyet))
            {
                string tt = trangThaiDuyet.Trim();
                query = query.Where(hs => hs.TrangThaiDuyet == tt);
            }

            return query
                .OrderByDescending(hs => hs.TrangThaiDuyet == "Chờ Giám đốc duyệt")
                .ThenByDescending(hs => hs.TrangThaiDuyet == "Chờ duyệt")
                .ThenByDescending(hs => hs.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK")
                .ThenByDescending(hs => hs.NgayCapNhat)
                .AsEnumerable()
                .Select(MapToDTO)
                .ToList();
        }

        // Phần 3 (V3): Danh sách hồ sơ thuộc luồng Phòng Tổ chức – Hành chính lập trình Giám đốc duyệt & cấp TK
        public List<HoSoNhanSuDTO> LayDanhSachTrinhDuyetTchc(string? trangThaiDuyet = null)
        {
            var query = _context.HoSoNhanSus
                .Include(hs => hs.MaPhongBanNavigation)
                .Include(hs => hs.NguoiDuyet)
                .Include(hs => hs.NguoiLap)
                .Include(hs => hs.VaiTroDeXuatNavigation)
                .Include(hs => hs.MaNdNavigation)
                    .ThenInclude(nd => nd!.MaVaiTroNavigation)
                .Where(hs =>
                    hs.NguoiLapId != null
                    || hs.MaNd == null
                    || hs.TrangThaiDuyet == "Chờ Giám đốc duyệt"
                    || hs.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK"
                    || hs.TrangThaiDuyet == "Đã cấp tài khoản")
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(trangThaiDuyet))
            {
                string tt = trangThaiDuyet.Trim();
                query = query.Where(hs => hs.TrangThaiDuyet == tt);
            }

            return query
                .OrderByDescending(hs => hs.TrangThaiDuyet == "Đã duyệt - Chờ cấp TK")
                .ThenByDescending(hs => hs.TrangThaiDuyet == "Chờ Giám đốc duyệt")
                .ThenByDescending(hs => hs.TrangThaiDuyet == "Từ chối")
                .ThenByDescending(hs => hs.NgayCapNhat)
                .AsEnumerable()
                .Select(MapToDTO)
                .ToList();
        }

        // Phần 3 (V3) — Bước 2: Trưởng phòng TC–HC lập hồ sơ nhân sự (ma_nd = NULL) theo vị trí việc làm
        public HoSoNhanSuDTO LapHoSoTrinhGiamDoc(LapHoSoTrinhDuyetDTO dto, int nguoiLapId)
        {
            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            string maNv = string.IsNullOrWhiteSpace(dto.MaNhanVien)
                ? SinhMaNhanVienTuDong()
                : dto.MaNhanVien.Trim().ToUpper();

            string capBac = dto.VaiTroDeXuat == 4 ? "Trưởng phòng" : "Nhân viên";
            string chucDanh = string.IsNullOrWhiteSpace(dto.ChucDanh)
                ? dto.ViTriViecLam.Trim()
                : dto.ChucDanh.Trim();

            var hs = new HoSoNhanSu
            {
                MaNd = null,
                MaNhanVien = maNv,
                HoTen = dto.HoTen.Trim(),
                NgaySinh = dto.NgaySinh,
                GioiTinh = string.IsNullOrWhiteSpace(dto.GioiTinh) ? "Nam" : dto.GioiTinh.Trim(),
                SoCccd = string.IsNullOrWhiteSpace(dto.SoCccd) ? null : dto.SoCccd.Trim(),
                SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim(),
                EmailCaNhan = dto.EmailCaNhan.Trim(),
                DiaChi = string.IsNullOrWhiteSpace(dto.DiaChi) ? null : dto.DiaChi.Trim(),
                MaPhongBan = dto.MaPhongBan,
                CapBac = capBac,
                ChucDanh = chucDanh,
                ViTriViecLam = dto.ViTriViecLam.Trim(),
                VaiTroDeXuat = dto.VaiTroDeXuat,
                NguoiLapId = nguoiLapId,
                TrinhDoChuyenMon = string.IsNullOrWhiteSpace(dto.TrinhDoChuyenMon) ? null : dto.TrinhDoChuyenMon.Trim(),
                NgayVaoLam = dto.NgayVaoLam ?? DateOnly.FromDateTime(DateTime.Now),
                TrangThai = "Đang làm việc",
                TrangThaiDuyet = dto.GuiDuyetNgay ? "Chờ Giám đốc duyệt" : "Nháp",
                GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim(),
                NgayCapNhat = now
            };

            _context.HoSoNhanSus.Add(hs);
            _context.SaveChanges();

            return LayTheoMaHs(hs.MaHs)!;
        }

        // Phần 3 (V3) — Bước 2b: Chuyển hồ sơ từ 'Nháp' / 'Từ chối' sang 'Chờ Giám đốc duyệt'
        public HoSoNhanSuDTO? ChuyenTrangThaiTrinhGiamDoc(int maHs)
        {
            var hs = _context.HoSoNhanSus.FirstOrDefault(x => x.MaHs == maHs);
            if (hs == null) return null;

            hs.TrangThaiDuyet = "Chờ Giám đốc duyệt";
            hs.LyDoTuChoi = null;
            hs.NgayCapNhat = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            _context.SaveChanges();
            return LayTheoMaHs(maHs);
        }

        // Phần 3 (V3) — Bước 4: Phòng TC–HC cấp tài khoản & gán vai trò cho hồ sơ đã được Giám đốc duyệt
        public HoSoNhanSuDTO? CapTaiKhoanChoHoSoDaDuyet(
            int maHs,
            string tenDangNhap,
            string email,
            string plainPassword,
            int maVaiTro,
            int nguoiCapId)
        {
            using var tx = _context.Database.BeginTransaction();
            var hs = _context.HoSoNhanSus.FirstOrDefault(x => x.MaHs == maHs);
            if (hs == null || hs.MaNd.HasValue)
                return null;

            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            var nd = new NguoiDung
            {
                HoTen = hs.HoTen,
                TenDangNhap = tenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(plainPassword),
                Email = email.Trim(),
                MaVaiTro = maVaiTro,
                TrangThai = "Hoạt động",
                NgayTao = now,
                NguoiTaoId = nguoiCapId,
                PhienBanPhien = 1,
                LaTaiKhoanCoDinh = false
            };

            _context.NguoiDungs.Add(nd);
            _context.SaveChanges();

            hs.MaNd = nd.MaNd;
            hs.VaiTroDeXuat = maVaiTro;
            hs.CapBac = maVaiTro == 4 ? "Trưởng phòng" : "Nhân viên";
            hs.TrangThaiDuyet = "Đã cấp tài khoản";
            hs.NgayCapNhat = now;
            if (string.IsNullOrWhiteSpace(hs.EmailCaNhan))
                hs.EmailCaNhan = email.Trim();

            _context.SaveChanges();
            tx.Commit();

            return LayTheoMaHs(maHs);
        }

        // Phần 3: User tự khai / cập nhật thông tin cá nhân ở trạng thái 'Nháp' hoặc 'Từ chối'
        public HoSoNhanSuDTO? CapNhatTuKhai(int maHs, TuKhaiHoSoDTO dto)
        {
            var hs = _context.HoSoNhanSus
                .Include(x => x.MaNdNavigation)
                .FirstOrDefault(x => x.MaHs == maHs);

            if (hs == null) return null;

            hs.HoTen = dto.HoTen.Trim();
            hs.NgaySinh = dto.NgaySinh;
            hs.GioiTinh = string.IsNullOrWhiteSpace(dto.GioiTinh) ? null : dto.GioiTinh.Trim();
            hs.SoCccd = string.IsNullOrWhiteSpace(dto.SoCccd) ? null : dto.SoCccd.Trim();
            hs.SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim();
            hs.EmailCaNhan = string.IsNullOrWhiteSpace(dto.EmailCaNhan) ? hs.EmailCaNhan : dto.EmailCaNhan.Trim();
            hs.DiaChi = string.IsNullOrWhiteSpace(dto.DiaChi) ? null : dto.DiaChi.Trim();
            hs.TrinhDoChuyenMon = string.IsNullOrWhiteSpace(dto.TrinhDoChuyenMon) ? null : dto.TrinhDoChuyenMon.Trim();
            hs.GhiChu = string.IsNullOrWhiteSpace(dto.GhiChu) ? null : dto.GhiChu.Trim();
            hs.NgayCapNhat = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            if (hs.MaNdNavigation != null)
                hs.MaNdNavigation.HoTen = hs.HoTen;

            _context.SaveChanges();
            return LayTheoMaHs(maHs);
        }

        // Phần 3: Lưu đường dẫn CV (PDF/DOCX) cho hồ sơ tự khai
        public HoSoNhanSuDTO? CapNhatDuongDanCv(int maHs, string duongDanCv)
        {
            var hs = _context.HoSoNhanSus.FirstOrDefault(x => x.MaHs == maHs);
            if (hs == null) return null;

            hs.DuongDanCv = duongDanCv;
            hs.NgayCapNhat = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            _context.SaveChanges();
            return LayTheoMaHs(maHs);
        }

        // Phần 3: Gửi yêu cầu phê duyệt ('Nháp' / 'Từ chối' -> 'Chờ duyệt')
        public HoSoNhanSuDTO? ChuyenTrangThaiGuiDuyet(int maHs)
        {
            var hs = _context.HoSoNhanSus.FirstOrDefault(x => x.MaHs == maHs);
            if (hs == null) return null;

            hs.TrangThaiDuyet = "Chờ duyệt";
            hs.LyDoTuChoi = null;
            hs.NgayCapNhat = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            _context.SaveChanges();
            return LayTheoMaHs(maHs);
        }

        // Phần 3: Giám đốc / Manager phê duyệt ('Chờ duyệt' -> 'Chính thức' hoặc 'Chờ Giám đốc duyệt' -> 'Đã duyệt - Chờ cấp TK')
        public HoSoNhanSuDTO? PheDuyetHoSo(int maHs, int nguoiDuyetId, string? ghiChu = null, string trangThaiDich = "Chính thức")
        {
            var hs = _context.HoSoNhanSus.FirstOrDefault(x => x.MaHs == maHs);
            if (hs == null) return null;

            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            hs.TrangThaiDuyet = trangThaiDich;
            hs.LyDoTuChoi = null;
            hs.NguoiDuyetId = nguoiDuyetId;
            hs.NgayDuyet = now;
            if (!string.IsNullOrWhiteSpace(ghiChu))
                hs.GhiChu = ghiChu.Trim();
            hs.NgayCapNhat = now;

            _context.SaveChanges();
            return LayTheoMaHs(maHs);
        }

        // Phần 3: Giám đốc / Manager từ chối kèm lý do ('Chờ duyệt' -> 'Từ chối')
        public HoSoNhanSuDTO? TuChoiHoSo(int maHs, int nguoiDuyetId, string lyDoTuChoi)
        {
            var hs = _context.HoSoNhanSus.FirstOrDefault(x => x.MaHs == maHs);
            if (hs == null) return null;

            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            hs.TrangThaiDuyet = "Từ chối";
            hs.LyDoTuChoi = lyDoTuChoi.Trim();
            hs.NguoiDuyetId = nguoiDuyetId;
            hs.NgayDuyet = now;
            hs.NgayCapNhat = now;

            _context.SaveChanges();
            return LayTheoMaHs(maHs);
        }

        // Phần 5 (Phòng Nhân sự - PNS): Theo dõi danh sách & hoạt động của nhân sự đang tham gia công trình
        public List<NhanSuTheoDoiCongTrinhDTO> LayDanhSachTheoDoiCongTrinh(
            int? maPhongBan = null,
            string? maCt = null,
            string? tuKhoa = null,
            bool chiDangThamGia = false)
        {
            var usersQuery = _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .Include(nd => nd.HoSoNhanSu)
                    .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .Where(nd =>
                    nd.TrangThai == "Hoạt động" &&
                    nd.MaVaiTro != 1 &&
                    (nd.MaVaiTroNavigation == null || nd.MaVaiTroNavigation.TenVaiTro != "SystemAdmin"))
                .AsQueryable();

            if (maPhongBan.HasValue && maPhongBan.Value > 0)
            {
                int pb = maPhongBan.Value;
                usersQuery = usersQuery.Where(nd => nd.HoSoNhanSu != null && nd.HoSoNhanSu.MaPhongBan == pb);
            }

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = tuKhoa.Trim().ToLower();
                usersQuery = usersQuery.Where(nd =>
                    nd.HoTen.ToLower().Contains(kw) ||
                    nd.TenDangNhap.ToLower().Contains(kw) ||
                    (nd.HoSoNhanSu != null && nd.HoSoNhanSu.MaNhanVien.ToLower().Contains(kw)));
            }

            var users = usersQuery.OrderBy(nd => nd.HoTen).ToList();
            var userIds = users.Select(u => u.MaNd).ToList();

            var phanCongs = _context.PhanCongCongTrinhs
                .Include(pc => pc.MaCtNavigation)
                .Where(pc => userIds.Contains(pc.MaNd) && pc.TrangThai == "Đang tham gia")
                .ToList();

            var nhatKyCounts = _context.NhatKyThiCongs
                .Where(nk => userIds.Contains(nk.NguoiGhiId))
                .GroupBy(nk => nk.NguoiGhiId)
                .ToDictionary(g => g.Key, g => g.Count());

            var vatTuCounts = _context.PhieuYeuCauVatTus
                .Where(vt => userIds.Contains(vt.NguoiYeuCauId))
                .GroupBy(vt => vt.NguoiYeuCauId)
                .ToDictionary(g => g.Key, g => g.Count());

            string? filterMaCt = string.IsNullOrWhiteSpace(maCt) ? null : maCt.Trim().ToUpper();
            var result = new List<NhanSuTheoDoiCongTrinhDTO>();

            foreach (var u in users)
            {
                var dsCt = phanCongs
                    .Where(pc => pc.MaNd == u.MaNd)
                    .Select(pc => new CongTrinhThamGiaTomTatDTO
                    {
                        MaCt = pc.MaCt,
                        TenCongTrinh = pc.MaCtNavigation?.TenCongTrinh ?? pc.MaCt,
                        VaiTroTrongCt = pc.VaiTroTrongCt,
                        NgayThamGia = pc.NgayThamGia,
                        TrangThaiCongTrinh = pc.MaCtNavigation?.TrangThai ?? "Đang triển khai"
                    })
                    .ToList();

                if (filterMaCt != null && !dsCt.Any(x => x.MaCt.Equals(filterMaCt, StringComparison.OrdinalIgnoreCase)))
                    continue;

                if (chiDangThamGia && dsCt.Count == 0)
                    continue;

                result.Add(new NhanSuTheoDoiCongTrinhDTO
                {
                    MaNd = u.MaNd,
                    MaHs = u.HoSoNhanSu?.MaHs,
                    MaNhanVien = u.HoSoNhanSu?.MaNhanVien ?? $"ND{u.MaNd:D3}",
                    HoTen = u.HoTen,
                    TenDangNhap = u.TenDangNhap,
                    TenVaiTro = u.MaVaiTroNavigation?.TenVaiTro ?? string.Empty,
                    MaCodePhongBan = u.HoSoNhanSu?.MaPhongBanNavigation?.MaCode,
                    TenPhongBan = u.HoSoNhanSu?.MaPhongBanNavigation?.TenPhongBan,
                    ChucDanh = u.HoSoNhanSu?.ChucDanh,
                    TrangThaiDuyet = u.HoSoNhanSu?.TrangThaiDuyet ?? "Chính thức",
                    LanDangNhapCuoi = u.LanDangNhapCuoi,
                    SoCongTrinhDangThamGia = dsCt.Count,
                    SoLuotGhiNhatKy = nhatKyCounts.TryGetValue(u.MaNd, out var nkC) ? nkC : 0,
                    SoPhieuVatTuDaLap = vatTuCounts.TryGetValue(u.MaNd, out var vtC) ? vtC : 0,
                    CongTrinhDangThamGias = dsCt
                });
            }

            return result
                .OrderByDescending(x => x.SoCongTrinhDangThamGia)
                .ThenByDescending(x => x.SoLuotGhiNhatKy)
                .ThenBy(x => x.HoTen)
                .ToList();
        }

        private static HoSoNhanSuDTO MapToDTO(HoSoNhanSu hs)
        {
            return new HoSoNhanSuDTO
            {
                MaHs = hs.MaHs,
                MaNd = hs.MaNd,
                MaNhanVien = hs.MaNhanVien,
                HoTen = hs.HoTen,
                NgaySinh = hs.NgaySinh,
                GioiTinh = hs.GioiTinh,
                SoCccd = hs.SoCccd,
                SoDienThoai = hs.SoDienThoai,
                EmailCaNhan = hs.EmailCaNhan,
                DiaChi = hs.DiaChi,
                MaPhongBan = hs.MaPhongBan,
                MaCodePhongBan = hs.MaPhongBanNavigation?.MaCode,
                TenPhongBan = hs.MaPhongBanNavigation?.TenPhongBan,
                CapBac = hs.CapBac,
                ChucDanh = hs.ChucDanh,
                TrinhDoChuyenMon = hs.TrinhDoChuyenMon,
                NgayVaoLam = hs.NgayVaoLam,
                TrangThai = hs.TrangThai,
                GhiChu = hs.GhiChu,
                NgayCapNhat = hs.NgayCapNhat,
                TrangThaiDuyet = hs.TrangThaiDuyet,
                LyDoTuChoi = hs.LyDoTuChoi,
                DuongDanCv = hs.DuongDanCv,
                NguoiDuyetId = hs.NguoiDuyetId,
                TenNguoiDuyet = hs.NguoiDuyet?.HoTen,
                NgayDuyet = hs.NgayDuyet,
                NguoiLapId = hs.NguoiLapId,
                TenNguoiLap = hs.NguoiLap?.HoTen,
                ViTriViecLam = hs.ViTriViecLam,
                VaiTroDeXuat = hs.VaiTroDeXuat,
                TenVaiTroDeXuat = hs.VaiTroDeXuatNavigation?.TenHienThi ?? hs.VaiTroDeXuatNavigation?.TenVaiTro
                    ?? (hs.VaiTroDeXuat == 4 ? "Trưởng phòng" : hs.VaiTroDeXuat == 5 ? "Nhân viên" : null),
                TenDangNhap = hs.MaNdNavigation?.TenDangNhap ?? string.Empty,
                Email = hs.MaNdNavigation?.Email,
                MaVaiTro = hs.MaNdNavigation?.MaVaiTro ?? 0,
                TenVaiTro = hs.MaNdNavigation?.MaVaiTroNavigation?.TenVaiTro ?? "Chưa cấp",
                TrangThaiTaiKhoan = hs.MaNdNavigation?.TrangThai ?? "Chưa cấp tài khoản",
                LanDangNhapCuoi = hs.MaNdNavigation?.LanDangNhapCuoi
            };
        }
    }
}
