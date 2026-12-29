using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QLCT.DAO.Entities;
using QLCT.DAO.Security;
using QLCT.DTO;

namespace QLCT.DAO
{
    public class NguoiDungDAO
    {
        private readonly ProjectQlcongTrinhSTNContext _context;

        public NguoiDungDAO(ProjectQlcongTrinhSTNContext context)
        {
            _context = context;
        }

        // 1. Kiểm tra đăng nhập (PBKDF2 + tương thích 4 tài khoản test cũ + chặn tài khoản bị khóa/thu hồi)
        public (NguoiDungResponseDTO? User, string? LyDoTuChoi) KiemTraDangNhap(string tenDangNhap, string matKhau)
        {
            var entity = _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .Include(nd => nd.HoSoNhanSu)
                    .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .FirstOrDefault(nd => nd.TenDangNhap == tenDangNhap);

            if (entity == null || !PasswordSecurity.VerifyPassword(matKhau, entity.MatKhau))
                return (null, "Sai tên đăng nhập hoặc mật khẩu.");

            if (string.Equals(entity.TrangThai, "Tạm khóa", StringComparison.OrdinalIgnoreCase))
                return (null, "Tài khoản đã bị tạm khóa. Vui lòng liên hệ Quản trị hệ thống.");

            if (string.Equals(entity.TrangThai, "Đã thu hồi", StringComparison.OrdinalIgnoreCase))
                return (null, "Tài khoản đã bị thu hồi quyền truy cập.");

            entity.LanDangNhapCuoi = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            _context.SaveChanges();

            return (MapToResponse(entity), null);
        }

        // Giữ nguyên chữ ký hàm cũ để tương thích ngược
        public NguoiDungResponseDTO? DangNhap(string tenDangNhap, string matKhau)
        {
            var (user, _) = KiemTraDangNhap(tenDangNhap, matKhau);
            return user;
        }

        // 2b. Lấy danh sách tài khoản Nhánh Nghiệp vụ (ẩn SystemAdmin, hỗ trợ lọc theo phạm vi phòng ban Data Scope)
        public List<NguoiDungResponseDTO> LayDanhSachNghiepVu(int? maPhongBanFilter = null)
        {
            var query = _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .Include(nd => nd.HoSoNhanSu)
                    .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .Where(nd => nd.MaVaiTro != 1 && (nd.MaVaiTroNavigation == null || nd.MaVaiTroNavigation.TenVaiTro != "SystemAdmin"));

            if (maPhongBanFilter.HasValue && maPhongBanFilter.Value > 0)
            {
                int pb = maPhongBanFilter.Value;
                query = query.Where(nd => nd.HoSoNhanSu != null && nd.HoSoNhanSu.MaPhongBan == pb);
            }

            return query
                .OrderBy(nd => nd.MaNd)
                .AsEnumerable()
                .Select(MapToResponse)
                .ToList();
        }

        // 2. Lấy danh sách toàn bộ tài khoản (ẩn mật khẩu)
        public List<NguoiDungResponseDTO> LayDanhSach()
        {
            return _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .Include(nd => nd.HoSoNhanSu)
                    .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .OrderBy(nd => nd.MaNd)
                .AsEnumerable()
                .Select(MapToResponse)
                .ToList();
        }

        public NguoiDungResponseDTO? LayTheoId(int maNd)
        {
            var entity = _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .Include(nd => nd.HoSoNhanSu)
                    .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .FirstOrDefault(nd => nd.MaNd == maNd);

            return entity == null ? null : MapToResponse(entity);
        }

        // 3. Kiểm tra trùng tên đăng nhập, email và vai trò
        public bool KiemTraTonTaiTenDangNhap(string tenDangNhap)
        {
            return _context.NguoiDungs.Any(nd => nd.TenDangNhap == tenDangNhap);
        }

        public bool KiemTraTonTaiEmail(string email)
        {
            string e = email.Trim().ToLower();
            return _context.NguoiDungs.Any(nd => nd.Email != null && nd.Email.ToLower() == e);
        }

        // B4: Tra cứu tài khoản theo Email để đối chiếu hồ sơ hiện có (Mục 4 đặc tả BA)
        public NguoiDungResponseDTO? LayTheoEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return null;
            string e = email.Trim().ToLower();
            var entity = _context.NguoiDungs
                .Include(nd => nd.MaVaiTroNavigation)
                .Include(nd => nd.HoSoNhanSu)
                    .ThenInclude(hs => hs!.MaPhongBanNavigation)
                .FirstOrDefault(nd => nd.Email != null && nd.Email.ToLower() == e);

            return entity == null ? null : MapToResponse(entity);
        }

        // B1 (AC-07): Kiểm tra trực tiếp trong DB xem phiên đang mở có còn hiệu lực hay đã bị thu hồi / khóa / đổi vai trò
        public KiemTraPhienResponseDTO KiemTraPhien(int maNd, int? phienBan = null)
        {
            var nd = _context.NguoiDungs
                .Include(u => u.MaVaiTroNavigation)
                .FirstOrDefault(u => u.MaNd == maNd);

            if (nd == null)
            {
                return new KiemTraPhienResponseDTO
                {
                    HopLe = false,
                    ThongBao = "Phiên đăng nhập đã chấm dứt: Tài khoản không còn tồn tại trong hệ thống."
                };
            }

            if (string.Equals(nd.TrangThai, "Đã thu hồi", StringComparison.OrdinalIgnoreCase))
            {
                return new KiemTraPhienResponseDTO
                {
                    HopLe = false,
                    ThongBao = "Phiên đăng nhập đã bị thu hồi ngay lập tức do tài khoản đã bị Admin thu hồi quyền truy cập (AC-07).",
                    TrangThai = nd.TrangThai,
                    MaVaiTro = nd.MaVaiTro,
                    TenVaiTro = nd.MaVaiTroNavigation?.TenVaiTro,
                    PhienBanPhien = nd.PhienBanPhien
                };
            }

            if (string.Equals(nd.TrangThai, "Tạm khóa", StringComparison.OrdinalIgnoreCase))
            {
                return new KiemTraPhienResponseDTO
                {
                    HopLe = false,
                    ThongBao = "Phiên đăng nhập đã bị chấm dứt do tài khoản vừa bị tạm khóa. Vui lòng liên hệ Quản trị hệ thống.",
                    TrangThai = nd.TrangThai,
                    MaVaiTro = nd.MaVaiTro,
                    TenVaiTro = nd.MaVaiTroNavigation?.TenVaiTro,
                    PhienBanPhien = nd.PhienBanPhien
                };
            }

            if (phienBan.HasValue && nd.PhienBanPhien != phienBan.Value)
            {
                return new KiemTraPhienResponseDTO
                {
                    HopLe = false,
                    ThongBao = "Phiên đăng nhập đã hết hiệu lực do vai trò hệ thống hoặc trạng thái tài khoản vừa được thay đổi. Vui lòng đăng nhập lại.",
                    TrangThai = nd.TrangThai,
                    MaVaiTro = nd.MaVaiTro,
                    TenVaiTro = nd.MaVaiTroNavigation?.TenVaiTro,
                    PhienBanPhien = nd.PhienBanPhien
                };
            }

            return new KiemTraPhienResponseDTO
            {
                HopLe = true,
                ThongBao = "Phiên đăng nhập hợp lệ.",
                TrangThai = nd.TrangThai,
                MaVaiTro = nd.MaVaiTro,
                TenVaiTro = nd.MaVaiTroNavigation?.TenVaiTro,
                PhienBanPhien = nd.PhienBanPhien
            };
        }

        public bool KiemTraTonTaiVaiTro(int maVaiTro)
        {
            return _context.VaiTros.Any(vt => vt.MaVaiTro == maVaiTro);
        }

        public int? LayMaVaiTroTheoTen(string tenVaiTro)
        {
            return _context.VaiTros
                .Where(vt => vt.TenVaiTro.ToLower() == tenVaiTro.Trim().ToLower())
                .Select(vt => (int?)vt.MaVaiTro)
                .FirstOrDefault();
        }

        public string? LayTenVaiTro(int maVaiTro)
        {
            return _context.VaiTros
                .Where(vt => vt.MaVaiTro == maVaiTro)
                .Select(vt => vt.TenVaiTro)
                .FirstOrDefault();
        }

        // Kiểm tra người thực hiện có phải Giám đốc đang hoạt động không (Nhánh Nghiệp vụ cao nhất — Mục 2.2)
        public bool LaGiamDoc(int? maNd)
        {
            if (!maNd.HasValue || maNd.Value <= 0) return false;
            var nd = _context.NguoiDungs
                .Include(u => u.MaVaiTroNavigation)
                .FirstOrDefault(u => u.MaNd == maNd.Value);

            return nd != null
                && nd.TrangThai == "Hoạt động"
                && (nd.MaVaiTro == 6
                    || string.Equals(nd.MaVaiTroNavigation?.TenVaiTro, "GiamDoc", StringComparison.OrdinalIgnoreCase));
        }

        // Thẩm quyền quản trị nghiệp vụ cao nhất: Giám đốc (tách hoàn toàn khỏi SystemAdmin nhánh kỹ thuật)
        public bool LaQuanTriNghiepVuCaoNhat(int? maNd)
        {
            return LaGiamDoc(maNd);
        }

        // Kiểm tra người thực hiện có phải Admin đang hoạt động không (giữ tương thích cho nhánh kỹ thuật)
        public bool LaAdmin(int? maNd)
        {
            if (!maNd.HasValue || maNd.Value <= 0) return false;
            var nd = _context.NguoiDungs
                .Include(u => u.MaVaiTroNavigation)
                .FirstOrDefault(u => u.MaNd == maNd.Value);

            return nd != null
                && nd.TrangThai == "Hoạt động"
                && (nd.MaVaiTro == 1
                    || string.Equals(nd.MaVaiTroNavigation?.TenVaiTro, "SystemAdmin", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(nd.MaVaiTroNavigation?.TenVaiTro, "Admin", StringComparison.OrdinalIgnoreCase));
        }

        // FR-02: Admin tạo tài khoản đăng nhập gắn vào Hồ sơ nhân sự đã tồn tại (ma_nd đang NULL)
        public NguoiDungResponseDTO? CapTaiKhoanTuHoSo(CapTaiKhoanTuHoSoDTO dto, string plainPassword)
        {
            using var tx = _context.Database.BeginTransaction();
            var hs = _context.HoSoNhanSus.FirstOrDefault(x => x.MaHs == dto.MaHs);
            if (hs == null || hs.MaNd.HasValue)
                return null;

            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            var nd = new NguoiDung
            {
                HoTen = hs.HoTen,
                TenDangNhap = dto.TenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(plainPassword),
                Email = dto.Email.Trim(),
                MaVaiTro = dto.MaVaiTro,
                TrangThai = "Hoạt động",
                NgayTao = now,
                NguoiTaoId = dto.NguoiThucHienId
            };

            _context.NguoiDungs.Add(nd);
            _context.SaveChanges();

            hs.MaNd = nd.MaNd;
            if (string.IsNullOrWhiteSpace(hs.EmailCaNhan))
                hs.EmailCaNhan = dto.Email.Trim();
            hs.NgayCapNhat = now;

            _context.SaveChanges();
            tx.Commit();

            return LayTheoId(nd.MaNd);
        }

        // 4. Thêm tài khoản mới (giữ luồng cũ, băm mật khẩu PBKDF2-SHA256)
        public NguoiDungResponseDTO ThemNguoiDung(TaoNguoiDungDTO dto)
        {
            var entity = new NguoiDung
            {
                HoTen = dto.HoTen.Trim(),
                TenDangNhap = dto.TenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(dto.MatKhau),
                Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
                MaVaiTro = dto.MaVaiTro,
                TrangThai = "Hoạt động",
                NgayTao = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified)
            };

            _context.NguoiDungs.Add(entity);
            _context.SaveChanges();

            return LayTheoId(entity.MaNd)!;
        }

        // 5b. Mục 2.2: Khởi tạo tài khoản tinh gọn (Giám đốc tạo Manager/NhanVien; Manager tạo NhanVien đúng phòng mình)
        // Tự sinh hồ sơ tự khai ở trạng thái 'Nháp' để nhân sự tự điền lý lịch & upload CV ở Phần 3
        public NguoiDungResponseDTO TaoTaiKhoanTinhGon(TaoTaiKhoanTinhGonDTO dto, int maVaiTro, string plainPassword, int nguoiTaoId)
        {
            using var tx = _context.Database.BeginTransaction();
            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            var nd = new NguoiDung
            {
                HoTen = dto.HoTen.Trim(),
                TenDangNhap = dto.TenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(plainPassword),
                Email = dto.Email.Trim(),
                MaVaiTro = maVaiTro,
                TrangThai = "Hoạt động",
                NgayTao = now,
                NguoiTaoId = nguoiTaoId,
                PhienBanPhien = 1,
                LaTaiKhoanCoDinh = false
            };

            _context.NguoiDungs.Add(nd);
            _context.SaveChanges();

            bool laManager = maVaiTro == 4;
            string maNv = SinhMaNhanVienTuDong();
            var hs = new HoSoNhanSu
            {
                MaNd = nd.MaNd,
                MaNhanVien = maNv,
                HoTen = dto.HoTen.Trim(),
                EmailCaNhan = dto.Email.Trim(),
                MaPhongBan = dto.MaPhongBan,
                CapBac = laManager ? "Trưởng phòng" : "Nhân viên",
                ChucDanh = string.IsNullOrWhiteSpace(dto.ChucDanh)
                    ? (laManager ? "Trưởng phòng" : "Nhân viên")
                    : dto.ChucDanh.Trim(),
                NgayVaoLam = DateOnly.FromDateTime(DateTime.Now),
                TrangThai = "Đang làm việc",
                TrangThaiDuyet = "Nháp", // Vòng đời tự khai: Nháp -> Chờ duyệt -> Chính thức
                NgayCapNhat = now
            };

            _context.HoSoNhanSus.Add(hs);
            _context.SaveChanges();
            tx.Commit();

            return LayTheoId(nd.MaNd)!;
        }

        // 5. Admin tạo tài khoản Manager (kèm hồ sơ nhân sự tương ứng trong 1 transaction)
        public NguoiDungResponseDTO TaoTaiKhoanManager(TaoTaiKhoanManagerDTO dto, int maVaiTroManager, string plainPassword)
        {
            using var tx = _context.Database.BeginTransaction();
            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            var nd = new NguoiDung
            {
                HoTen = dto.HoTen.Trim(),
                TenDangNhap = dto.TenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(plainPassword),
                Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
                MaVaiTro = maVaiTroManager,
                TrangThai = "Hoạt động",
                NgayTao = now,
                NguoiTaoId = dto.NguoiThucHienId
            };

            _context.NguoiDungs.Add(nd);
            _context.SaveChanges();

            // Tự động khởi tạo hồ sơ nhân sự đi kèm cho Manager
            string maNv = string.IsNullOrWhiteSpace(dto.MaNhanVien)
                ? SinhMaNhanVienTuDong()
                : dto.MaNhanVien.Trim().ToUpper();

            var hs = new HoSoNhanSu
            {
                MaNd = nd.MaNd,
                MaNhanVien = maNv,
                HoTen = dto.HoTen.Trim(),
                SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim(),
                EmailCaNhan = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
                MaPhongBan = dto.MaPhongBan,
                CapBac = string.IsNullOrWhiteSpace(dto.CapBac) ? "Trưởng phòng" : dto.CapBac.Trim(),
                ChucDanh = string.IsNullOrWhiteSpace(dto.ChucDanh) ? "Trưởng phòng Nhân sự" : dto.ChucDanh.Trim(),
                NgayVaoLam = DateOnly.FromDateTime(DateTime.Now),
                TrangThai = "Đang làm việc",
                NgayCapNhat = now
            };

            _context.HoSoNhanSus.Add(hs);
            _context.SaveChanges();
            tx.Commit();

            return LayTheoId(nd.MaNd)!;
        }

        // 6. Đổi vai trò cho tài khoản (cấp hoặc thu hồi quyền Manager) -> tăng PhienBanPhien để áp quyền tức thì
        public NguoiDungResponseDTO? CapNhatVaiTro(int maNd, int maVaiTroMoi)
        {
            var entity = _context.NguoiDungs.Find(maNd);
            if (entity == null) return null;

            entity.MaVaiTro = maVaiTroMoi;
            entity.PhienBanPhien += 1;
            _context.SaveChanges();

            return LayTheoId(maNd);
        }

        // 7. Khóa / Mở khóa / Thu hồi trạng thái tài khoản -> tăng PhienBanPhien để đá văng phiên đang mở (AC-07)
        public NguoiDungResponseDTO? CapNhatTrangThai(int maNd, string trangThaiMoi)
        {
            var entity = _context.NguoiDungs
                .Include(nd => nd.HoSoNhanSu)
                .FirstOrDefault(nd => nd.MaNd == maNd);

            if (entity == null) return null;

            entity.TrangThai = trangThaiMoi;
            entity.PhienBanPhien += 1;

            // Đồng bộ trạng thái hồ sơ nếu thu hồi hoặc kích hoạt lại
            if (entity.HoSoNhanSu != null)
            {
                if (trangThaiMoi == "Đã thu hồi")
                    entity.HoSoNhanSu.TrangThai = "Đã nghỉ việc";
                else if (trangThaiMoi == "Hoạt động" && entity.HoSoNhanSu.TrangThai == "Đã nghỉ việc")
                    entity.HoSoNhanSu.TrangThai = "Đang làm việc";

                entity.HoSoNhanSu.NgayCapNhat = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            }

            _context.SaveChanges();
            return LayTheoId(maNd);
        }

        // Phần 4: Tăng phiên bản phiên khi đăng xuất để thu hồi ngay JWT hiện tại
        public bool TangPhienBanPhien(int maNd)
        {
            var entity = _context.NguoiDungs.Find(maNd);
            if (entity == null) return false;

            entity.PhienBanPhien += 1;
            _context.SaveChanges();
            return true;
        }

        public int? LayMaPhongBanTheoCode(string maCode)
        {
            string code = maCode.Trim().ToUpper();
            return _context.PhongBans
                .Where(pb => pb.MaCode.ToUpper() == code && pb.TrangThai == "Hoạt động")
                .Select(pb => (int?)pb.MaPhongBan)
                .FirstOrDefault();
        }

        // Kiểm tra phòng ban đã có Trưởng phòng đang hoạt động hay chưa (quy định mỗi phòng ban chỉ có duy nhất 1 Trưởng phòng)
        public bool DaCoTruongPhongHoatDong(int maPhongBan)
        {
            return (from nd in _context.NguoiDungs
                    join hs in _context.HoSoNhanSus on nd.MaNd equals hs.MaNd
                    where hs.MaPhongBan == maPhongBan
                       && nd.MaVaiTro == 4
                       && nd.TrangThai == "Hoạt động"
                    select nd.MaNd).Any();
        }

        // Phần 3 (V3) — Bước 1: Giám đốc tạo tài khoản Trưởng phòng Tổ chức – Hành chính – Nhân sự (PTCHC)
        public NguoiDungResponseDTO TaoTruongPhongToChucHanhChinh(
            TaoTruongPhongTchcDTO dto,
            int maPhongBanPtchc,
            int maVaiTroTruongPhong,
            string plainPassword,
            int giamDocId)
        {
            using var tx = _context.Database.BeginTransaction();
            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);

            var nd = new NguoiDung
            {
                HoTen = dto.HoTen.Trim(),
                TenDangNhap = dto.TenDangNhap.Trim(),
                MatKhau = PasswordSecurity.HashPassword(plainPassword),
                Email = dto.Email.Trim(),
                MaVaiTro = maVaiTroTruongPhong,
                TrangThai = "Hoạt động",
                NgayTao = now,
                NguoiTaoId = giamDocId,
                PhienBanPhien = 1,
                LaTaiKhoanCoDinh = false
            };

            _context.NguoiDungs.Add(nd);
            _context.SaveChanges();

            string chucDanh = string.IsNullOrWhiteSpace(dto.ChucDanh)
                ? "Trưởng phòng Tổ chức – Hành chính"
                : dto.ChucDanh.Trim();

            var hs = new HoSoNhanSu
            {
                MaNd = nd.MaNd,
                MaNhanVien = SinhMaNhanVienTuDong(),
                HoTen = dto.HoTen.Trim(),
                SoDienThoai = string.IsNullOrWhiteSpace(dto.SoDienThoai) ? null : dto.SoDienThoai.Trim(),
                EmailCaNhan = dto.Email.Trim(),
                MaPhongBan = maPhongBanPtchc,
                CapBac = "Trưởng phòng",
                ChucDanh = chucDanh,
                ViTriViecLam = chucDanh,
                VaiTroDeXuat = maVaiTroTruongPhong,
                NguoiLapId = giamDocId,
                NguoiDuyetId = giamDocId,
                NgayDuyet = now,
                NgayVaoLam = DateOnly.FromDateTime(DateTime.Now),
                TrangThai = "Đang làm việc",
                TrangThaiDuyet = "Chính thức",
                NgayCapNhat = now
            };

            _context.HoSoNhanSus.Add(hs);
            _context.SaveChanges();
            tx.Commit();

            return LayTheoId(nd.MaNd)!;
        }

        // 8. Xóa tài khoản theo mã
        public bool XoaNguoiDung(int maNd)
        {
            var nd = _context.NguoiDungs.Find(maNd);
            if (nd == null) return false;

            _context.NguoiDungs.Remove(nd);
            _context.SaveChanges();
            return true;
        }

        public bool KiemTraTrungMaNhanVien(string maNhanVien)
        {
            string code = maNhanVien.Trim().ToUpper();
            return _context.HoSoNhanSus.Any(hs => hs.MaNhanVien.ToUpper() == code);
        }

        private string SinhMaNhanVienTuDong()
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

        private static NguoiDungResponseDTO MapToResponse(NguoiDung nd)
        {
            return new NguoiDungResponseDTO
            {
                MaNd = nd.MaNd,
                HoTen = nd.HoTen,
                TenDangNhap = nd.TenDangNhap,
                Email = nd.Email,
                MaVaiTro = nd.MaVaiTro,
                TenVaiTro = nd.MaVaiTroNavigation?.TenVaiTro ?? string.Empty,
                NhanhQuyen = nd.MaVaiTroNavigation?.NhanhQuyen ?? "NghiepVu",
                TrangThai = nd.TrangThai,
                LaTaiKhoanCoDinh = nd.LaTaiKhoanCoDinh,
                MaPhongBan = nd.HoSoNhanSu?.MaPhongBan,
                MaCodePhongBan = nd.HoSoNhanSu?.MaPhongBanNavigation?.MaCode,
                TenPhongBan = nd.HoSoNhanSu?.MaPhongBanNavigation?.TenPhongBan,
                CapBac = nd.HoSoNhanSu?.CapBac,
                ChucDanh = nd.HoSoNhanSu?.ChucDanh,
                LanDangNhapCuoi = nd.LanDangNhapCuoi,
                PhienBanPhien = nd.PhienBanPhien
            };
        }
    }
}
