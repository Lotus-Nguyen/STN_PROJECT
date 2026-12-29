using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace QLCT.DAO.Entities;

public partial class ProjectQlcongTrinhSTNContext : DbContext
{
    public ProjectQlcongTrinhSTNContext()
    {
    }

    public ProjectQlcongTrinhSTNContext(DbContextOptions<ProjectQlcongTrinhSTNContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ChiTietYeuCauVatTu> ChiTietYeuCauVatTus { get; set; }

    public virtual DbSet<CongTrinh> CongTrinhs { get; set; }

    public virtual DbSet<HoSoDauThau> HoSoDauThaus { get; set; }

    public virtual DbSet<HoSoNhanSu> HoSoNhanSus { get; set; }

    public virtual DbSet<LichSuEmail> LichSuEmails { get; set; }

    public virtual DbSet<NguoiDung> NguoiDungs { get; set; }

    public virtual DbSet<NhatKyHeThong> NhatKyHeThongs { get; set; }

    public virtual DbSet<NhatKyThiCong> NhatKyThiCongs { get; set; }

    public virtual DbSet<PhanCongCongTrinh> PhanCongCongTrinhs { get; set; }

    public virtual DbSet<PhieuYeuCauVatTu> PhieuYeuCauVatTus { get; set; }

    public virtual DbSet<PhongBan> PhongBans { get; set; }

    public virtual DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

    public virtual DbSet<SchemaMigration> SchemaMigrations { get; set; }

    public virtual DbSet<SystemErrorLog> SystemErrorLogs { get; set; }

    public virtual DbSet<VaiTro> VaiTros { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Chuỗi kết nối được nạp qua Dependency Injection (QLCT.API/Program.cs -> ConnectionStrings:DefaultConnection)
        // Không hardcode mật khẩu CSDL trong mã nguồn để an toàn khi đẩy lên GitHub và triển khai Host.
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ChiTietYeuCauVatTu>(entity =>
        {
            entity.HasKey(e => e.MaChiTiet).HasName("chi_tiet_yeu_cau_vat_tu_pkey");

            entity.ToTable("chi_tiet_yeu_cau_vat_tu");

            entity.Property(e => e.MaChiTiet).HasColumnName("ma_chi_tiet");
            entity.Property(e => e.DonViTinh)
                .HasMaxLength(30)
                .HasColumnName("don_vi_tinh");
            entity.Property(e => e.MaPhieu).HasColumnName("ma_phieu");
            entity.Property(e => e.SoLuongYeuCau)
                .HasPrecision(10, 2)
                .HasColumnName("so_luong_yeu_cau");
            entity.Property(e => e.TenVatTu)
                .HasMaxLength(150)
                .HasColumnName("ten_vat_tu");

            entity.HasOne(d => d.MaPhieuNavigation).WithMany(p => p.ChiTietYeuCauVatTus)
                .HasForeignKey(d => d.MaPhieu)
                .HasConstraintName("chi_tiet_yeu_cau_vat_tu_ma_phieu_fkey");
        });

        modelBuilder.Entity<CongTrinh>(entity =>
        {
            entity.HasKey(e => e.MaCt).HasName("cong_trinh_pkey");

            entity.ToTable("cong_trinh");

            entity.Property(e => e.MaCt)
                .HasMaxLength(20)
                .HasColumnName("ma_ct");
            entity.Property(e => e.ChuDauTu)
                .HasMaxLength(150)
                .HasColumnName("chu_dau_tu");
            entity.Property(e => e.DiaDiem)
                .HasMaxLength(255)
                .HasColumnName("dia_diem");
            entity.Property(e => e.GiaTriHopDong)
                .HasPrecision(18, 2)
                .HasColumnName("gia_tri_hop_dong");
            entity.Property(e => e.MucTieu).HasColumnName("muc_tieu");
            entity.Property(e => e.NgayHoanThanhDuKien).HasColumnName("ngay_hoan_thanh_du_kien");
            entity.Property(e => e.NgayKhoiCong).HasColumnName("ngay_khoi_cong");
            entity.Property(e => e.NgayKhoiTao)
                .HasDefaultValueSql("CURRENT_DATE")
                .HasColumnName("ngay_khoi_tao");
            entity.Property(e => e.NguoiTaoId).HasColumnName("nguoi_tao_id");
            entity.Property(e => e.NguoiQuanLyId).HasColumnName("nguoi_quan_ly_id");
            entity.Property(e => e.MaGoiThau)
                .HasMaxLength(30)
                .HasColumnName("ma_goi_thau");
            entity.Property(e => e.TenCongTrinh)
                .HasMaxLength(200)
                .HasColumnName("ten_cong_trinh");
            entity.Property(e => e.ThoiGianThucHien)
                .HasMaxLength(100)
                .HasColumnName("thoi_gian_thuc_hien");
            entity.Property(e => e.TomLuoc).HasColumnName("tom_luoc");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(50)
                .HasDefaultValueSql("'Đang triển khai'::character varying")
                .HasColumnName("trang_thai");

            entity.HasOne(d => d.NguoiTao).WithMany(p => p.CongTrinhs)
                .HasForeignKey(d => d.NguoiTaoId)
                .HasConstraintName("cong_trinh_nguoi_tao_id_fkey");

            entity.HasOne(d => d.NguoiQuanLy).WithMany(p => p.CongTrinhQuanLys)
                .HasForeignKey(d => d.NguoiQuanLyId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("cong_trinh_nguoi_quan_ly_id_fkey");

            entity.HasOne(d => d.MaGoiThauNavigation).WithMany()
                .HasForeignKey(d => d.MaGoiThau)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("cong_trinh_ma_goi_thau_fkey");
        });

        modelBuilder.Entity<HoSoDauThau>(entity =>
        {
            entity.HasKey(e => e.MaGoiThau).HasName("ho_so_dau_thau_pkey");

            entity.ToTable("ho_so_dau_thau");

            entity.HasIndex(e => e.TrangThai, "idx_ho_so_dau_thau_trang_thai");

            entity.Property(e => e.MaGoiThau).HasMaxLength(30).HasColumnName("ma_goi_thau");
            entity.Property(e => e.TenGoiThau).HasMaxLength(250).HasColumnName("ten_goi_thau");
            entity.Property(e => e.ChuDauTu).HasMaxLength(150).HasColumnName("chu_dau_tu");
            entity.Property(e => e.DiaDiem).HasMaxLength(255).HasColumnName("dia_diem");
            entity.Property(e => e.GiaDuThau).HasPrecision(18, 2).HasColumnName("gia_du_thau");
            entity.Property(e => e.NgayMoThau).HasDefaultValueSql("CURRENT_DATE").HasColumnName("ngay_mo_thau");
            entity.Property(e => e.NgayNopHoSo).HasColumnName("ngay_nop_ho_so");
            entity.Property(e => e.NgayKhoiCongDuKien).HasColumnName("ngay_khoi_cong_du_kien");
            entity.Property(e => e.NgayHoanThanhDuKien).HasColumnName("ngay_hoan_thanh_du_kien");
            entity.Property(e => e.ThoiGianThucHien).HasMaxLength(100).HasColumnName("thoi_gian_thuc_hien");
            entity.Property(e => e.MucTieu).HasColumnName("muc_tieu");
            entity.Property(e => e.TomLuoc).HasColumnName("tom_luoc");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(40)
                .HasDefaultValueSql("'Đang chuẩn bị'::character varying")
                .HasColumnName("trang_thai");
            entity.Property(e => e.NguoiTaoId).HasColumnName("nguoi_tao_id");
            entity.Property(e => e.NgayTao)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_tao");
            entity.Property(e => e.NguoiDongGoiId).HasColumnName("nguoi_dong_goi_id");
            entity.Property(e => e.NgayDongGoi)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_dong_goi");
            entity.Property(e => e.MaCtChuyenGiao).HasMaxLength(20).HasColumnName("ma_ct_chuyen_giao");
            entity.Property(e => e.GhiChu).HasColumnName("ghi_chu");

            entity.HasOne(d => d.NguoiTao).WithMany()
                .HasForeignKey(d => d.NguoiTaoId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("ho_so_dau_thau_nguoi_tao_id_fkey");

            entity.HasOne(d => d.NguoiDongGoi).WithMany()
                .HasForeignKey(d => d.NguoiDongGoiId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("ho_so_dau_thau_nguoi_dong_goi_id_fkey");

            entity.HasOne(d => d.MaCtChuyenGiaoNavigation).WithMany()
                .HasForeignKey(d => d.MaCtChuyenGiao)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("ho_so_dau_thau_ma_ct_chuyen_giao_fkey");
        });

        modelBuilder.Entity<HoSoNhanSu>(entity =>
        {
            entity.HasKey(e => e.MaHs).HasName("ho_so_nhan_su_pkey");

            entity.ToTable("ho_so_nhan_su");

            entity.HasIndex(e => e.MaNd, "ho_so_nhan_su_ma_nd_key").IsUnique();

            entity.HasIndex(e => e.MaNhanVien, "ho_so_nhan_su_ma_nhan_vien_key").IsUnique();

            entity.HasIndex(e => e.SoCccd, "ho_so_nhan_su_so_cccd_key").IsUnique();

            entity.HasIndex(e => e.MaPhongBan, "idx_ho_so_nhan_su_phong_ban");

            entity.Property(e => e.MaHs).HasColumnName("ma_hs");
            entity.Property(e => e.CapBac)
                .HasMaxLength(30)
                .HasDefaultValueSql("'Nhân viên'::character varying")
                .HasColumnName("cap_bac");
            entity.Property(e => e.ChucDanh)
                .HasMaxLength(100)
                .HasDefaultValueSql("'Nhân viên'::character varying")
                .HasColumnName("chuc_danh");
            entity.Property(e => e.DiaChi)
                .HasMaxLength(255)
                .HasColumnName("dia_chi");
            entity.Property(e => e.EmailCaNhan)
                .HasMaxLength(100)
                .HasColumnName("email_ca_nhan");
            entity.Property(e => e.GhiChu).HasColumnName("ghi_chu");
            entity.Property(e => e.GioiTinh)
                .HasMaxLength(10)
                .HasColumnName("gioi_tinh");
            entity.Property(e => e.HoTen)
                .HasMaxLength(100)
                .HasColumnName("ho_ten");
            entity.Property(e => e.MaNd).HasColumnName("ma_nd");
            entity.Property(e => e.MaNhanVien)
                .HasMaxLength(20)
                .HasColumnName("ma_nhan_vien");
            entity.Property(e => e.MaPhongBan).HasColumnName("ma_phong_ban");
            entity.Property(e => e.NgayCapNhat)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_cap_nhat");
            entity.Property(e => e.NgaySinh).HasColumnName("ngay_sinh");
            entity.Property(e => e.NgayVaoLam)
                .HasDefaultValueSql("CURRENT_DATE")
                .HasColumnName("ngay_vao_lam");
            entity.Property(e => e.SoCccd)
                .HasMaxLength(20)
                .HasColumnName("so_cccd");
            entity.Property(e => e.SoDienThoai)
                .HasMaxLength(20)
                .HasColumnName("so_dien_thoai");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValueSql("'Đang làm việc'::character varying")
                .HasColumnName("trang_thai");
            entity.Property(e => e.TrinhDoChuyenMon)
                .HasMaxLength(150)
                .HasColumnName("trinh_do_chuyen_mon");
            entity.Property(e => e.TrangThaiDuyet)
                .HasMaxLength(30)
                .HasDefaultValueSql("'Nháp'::character varying")
                .HasColumnName("trang_thai_duyet");
            entity.Property(e => e.LyDoTuChoi).HasColumnName("ly_do_tu_choi");
            entity.Property(e => e.DuongDanCv)
                .HasMaxLength(500)
                .HasColumnName("duong_dan_cv");
            entity.Property(e => e.NguoiDuyetId).HasColumnName("nguoi_duyet_id");
            entity.Property(e => e.NgayDuyet)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_duyet");
            entity.Property(e => e.NguoiLapId).HasColumnName("nguoi_lap_id");
            entity.Property(e => e.ViTriViecLam)
                .HasMaxLength(150)
                .HasColumnName("vi_tri_viec_lam");
            entity.Property(e => e.VaiTroDeXuat).HasColumnName("vai_tro_de_xuat");

            entity.HasIndex(e => e.TrangThaiDuyet, "idx_ho_so_nhan_su_trang_thai_duyet");
            entity.HasIndex(e => e.NguoiLapId, "idx_ho_so_nhan_su_nguoi_lap");
            entity.HasIndex(e => e.VaiTroDeXuat, "idx_ho_so_nhan_su_vai_tro_de_xuat");

            entity.HasOne(d => d.MaNdNavigation).WithOne(p => p.HoSoNhanSu)
                .HasForeignKey<HoSoNhanSu>(d => d.MaNd)
                .IsRequired(false)
                .HasConstraintName("ho_so_nhan_su_ma_nd_fkey");

            entity.HasOne(d => d.NguoiDuyet).WithMany(p => p.HoSoNhanSuNguoiDuyets)
                .HasForeignKey(d => d.NguoiDuyetId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("ho_so_nhan_su_nguoi_duyet_id_fkey");

            entity.HasOne(d => d.NguoiLap).WithMany()
                .HasForeignKey(d => d.NguoiLapId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("ho_so_nhan_su_nguoi_lap_id_fkey");

            entity.HasOne(d => d.VaiTroDeXuatNavigation).WithMany()
                .HasForeignKey(d => d.VaiTroDeXuat)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("ho_so_nhan_su_vai_tro_de_xuat_fkey");

            entity.HasOne(d => d.MaPhongBanNavigation).WithMany(p => p.HoSoNhanSus)
                .HasForeignKey(d => d.MaPhongBan)
                .HasConstraintName("ho_so_nhan_su_ma_phong_ban_fkey");
        });

        modelBuilder.Entity<LichSuEmail>(entity =>
        {
            entity.HasKey(e => e.MaEmail).HasName("lich_su_email_pkey");

            entity.ToTable("lich_su_email");

            entity.HasIndex(e => new { e.NguoiNhanId, e.ThoiGianGui }, "idx_lich_su_email_nguoi_nhan").IsDescending(false, true);

            entity.Property(e => e.MaEmail).HasColumnName("ma_email");
            entity.Property(e => e.EmailNhan)
                .HasMaxLength(150)
                .HasColumnName("email_nhan");
            entity.Property(e => e.LoaiEmail)
                .HasMaxLength(50)
                .HasColumnName("loai_email");
            entity.Property(e => e.LoiChiTiet).HasColumnName("loi_chi_tiet");
            entity.Property(e => e.NguoiNhanId).HasColumnName("nguoi_nhan_id");
            entity.Property(e => e.NoiDungTomTat).HasColumnName("noi_dung_tom_tat");
            entity.Property(e => e.ThoiGianGui)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("thoi_gian_gui");
            entity.Property(e => e.TieuDe)
                .HasMaxLength(255)
                .HasColumnName("tieu_de");
            entity.Property(e => e.TrangThaiGui)
                .HasMaxLength(30)
                .HasDefaultValueSql("'Thành công'::character varying")
                .HasColumnName("trang_thai_gui");
            entity.Property(e => e.MaPhanCong).HasColumnName("ma_phan_cong");
            entity.Property(e => e.MaCt)
                .HasMaxLength(20)
                .HasColumnName("ma_ct");
            entity.Property(e => e.NoiDungHtml).HasColumnName("noi_dung_html");
            entity.Property(e => e.SoLanGui)
                .HasDefaultValue(1)
                .HasColumnName("so_lan_gui");
            entity.Property(e => e.LanThuLaiCuoi)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("lan_thu_lai_cuoi");
            entity.Property(e => e.NguoiThuLaiId).HasColumnName("nguoi_thu_lai_id");

            entity.HasOne(d => d.NguoiNhan).WithMany(p => p.LichSuEmails)
                .HasForeignKey(d => d.NguoiNhanId)
                .HasConstraintName("lich_su_email_nguoi_nhan_id_fkey");

            entity.HasOne(d => d.MaPhanCongNavigation).WithMany(p => p.LichSuEmails)
                .HasForeignKey(d => d.MaPhanCong)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("lich_su_email_ma_phan_cong_fkey");

            entity.HasOne(d => d.NguoiThuLai).WithMany(p => p.LichSuEmailNguoiThuLais)
                .HasForeignKey(d => d.NguoiThuLaiId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("lich_su_email_nguoi_thu_lai_id_fkey");
        });

        modelBuilder.Entity<NguoiDung>(entity =>
        {
            entity.HasKey(e => e.MaNd).HasName("nguoi_dung_pkey");

            entity.ToTable("nguoi_dung");

            entity.HasIndex(e => e.Email, "nguoi_dung_email_key").IsUnique();

            entity.HasIndex(e => e.TenDangNhap, "nguoi_dung_ten_dang_nhap_key").IsUnique();

            entity.Property(e => e.MaNd).HasColumnName("ma_nd");
            entity.Property(e => e.Email)
                .HasMaxLength(100)
                .HasColumnName("email");
            entity.Property(e => e.HoTen)
                .HasMaxLength(100)
                .HasColumnName("ho_ten");
            entity.Property(e => e.LanDangNhapCuoi)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("lan_dang_nhap_cuoi");
            entity.Property(e => e.MaVaiTro).HasColumnName("ma_vai_tro");
            entity.Property(e => e.MatKhau)
                .HasMaxLength(255)
                .HasColumnName("mat_khau");
            entity.Property(e => e.NgayTao)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_tao");
            entity.Property(e => e.NguoiTaoId).HasColumnName("nguoi_tao_id");
            entity.Property(e => e.TenDangNhap)
                .HasMaxLength(50)
                .HasColumnName("ten_dang_nhap");
            entity.Property(e => e.TrangThai)

                .HasMaxLength(30)
                .HasDefaultValueSql("'Hoạt động'::character varying")
                .HasColumnName("trang_thai");
            entity.Property(e => e.PhienBanPhien)
                .HasDefaultValue(1)
                .HasColumnName("phien_ban_phien");
            entity.Property(e => e.LaTaiKhoanCoDinh)
                .HasDefaultValue(false)
                .HasColumnName("la_tai_khoan_co_dinh");

            entity.HasOne(d => d.MaVaiTroNavigation).WithMany(p => p.NguoiDungs)
                .HasForeignKey(d => d.MaVaiTro)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("nguoi_dung_ma_vai_tro_fkey");

            entity.HasOne(d => d.NguoiTao).WithMany(p => p.InverseNguoiTao)
                .HasForeignKey(d => d.NguoiTaoId)
                .HasConstraintName("nguoi_dung_nguoi_tao_id_fkey");
        });

        modelBuilder.Entity<NhatKyHeThong>(entity =>
        {
            entity.HasKey(e => e.MaNhatKyHt).HasName("nhat_ky_he_thong_pkey");

            entity.ToTable("nhat_ky_he_thong");

            entity.HasIndex(e => e.ThoiGian, "idx_nhat_ky_he_thong_thoi_gian").IsDescending();

            entity.Property(e => e.MaNhatKyHt).HasColumnName("ma_nhat_ky_ht");
            entity.Property(e => e.DoiTuong)
                .HasMaxLength(50)
                .HasColumnName("doi_tuong");
            entity.Property(e => e.DoiTuongId)
                .HasMaxLength(50)
                .HasColumnName("doi_tuong_id");
            entity.Property(e => e.DuLieuCu).HasColumnName("du_lieu_cu");
            entity.Property(e => e.DuLieuMoi).HasColumnName("du_lieu_moi");
            entity.Property(e => e.HanhDong)
                .HasMaxLength(100)
                .HasColumnName("hanh_dong");
            entity.Property(e => e.MoTa).HasColumnName("mo_ta");
            entity.Property(e => e.NguoiThucHienId).HasColumnName("nguoi_thuc_hien_id");
            entity.Property(e => e.ThoiGian)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("thoi_gian");

            entity.HasOne(d => d.NguoiThucHien).WithMany(p => p.NhatKyHeThongs)
                .HasForeignKey(d => d.NguoiThucHienId)
                .HasConstraintName("nhat_ky_he_thong_nguoi_thuc_hien_id_fkey");
        });

        modelBuilder.Entity<NhatKyThiCong>(entity =>
        {
            entity.HasKey(e => e.MaNhatKy).HasName("nhat_ky_thi_cong_pkey");

            entity.ToTable("nhat_ky_thi_cong");

            entity.Property(e => e.MaNhatKy).HasColumnName("ma_nhat_ky");
            entity.Property(e => e.MaCt)
                .HasMaxLength(20)
                .HasColumnName("ma_ct");
            entity.Property(e => e.NgayGhi)
                .HasDefaultValueSql("CURRENT_DATE")
                .HasColumnName("ngay_ghi");
            entity.Property(e => e.NguoiGhiId).HasColumnName("nguoi_ghi_id");
            entity.Property(e => e.NoiDungCongViec).HasColumnName("noi_dung_cong_viec");
            entity.Property(e => e.SoLuongNhanCong).HasColumnName("so_luong_nhan_cong");
            entity.Property(e => e.SuCo).HasColumnName("su_co");
            entity.Property(e => e.ThoiTiet)
                .HasMaxLength(50)
                .HasColumnName("thoi_tiet");
            entity.Property(e => e.TyLeHoanThanh)
                .HasPrecision(5, 2)
                .HasColumnName("ty_le_hoan_thanh");

            entity.HasOne(d => d.MaCtNavigation).WithMany(p => p.NhatKyThiCongs)
                .HasForeignKey(d => d.MaCt)
                .HasConstraintName("nhat_ky_thi_cong_ma_ct_fkey");

            entity.HasOne(d => d.NguoiGhi).WithMany(p => p.NhatKyThiCongs)
                .HasForeignKey(d => d.NguoiGhiId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("nhat_ky_thi_cong_nguoi_ghi_id_fkey");
        });

        modelBuilder.Entity<PhanCongCongTrinh>(entity =>
        {
            entity.HasKey(e => e.MaPhanCong).HasName("phan_cong_cong_trinh_pkey");

            entity.ToTable("phan_cong_cong_trinh");

            entity.HasIndex(e => new { e.MaNd, e.TrangThai }, "idx_phan_cong_nd_trang_thai");

            entity.HasIndex(e => new { e.MaCt, e.MaNd }, "uq_phan_cong_dang_tham_gia")
                .IsUnique()
                .HasFilter("(trang_thai = 'Đang tham gia'::text)");

            entity.Property(e => e.MaPhanCong).HasColumnName("ma_phan_cong");
            entity.Property(e => e.MaCt)
                .HasMaxLength(20)
                .HasColumnName("ma_ct");
            entity.Property(e => e.MaNd).HasColumnName("ma_nd");
            entity.Property(e => e.GhiChu).HasColumnName("ghi_chu");
            entity.Property(e => e.NgayThamGia)
                .HasDefaultValueSql("CURRENT_DATE")
                .HasColumnName("ngay_tham_gia");
            entity.Property(e => e.NgayCap)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_cap");
            entity.Property(e => e.NgayThuHoi)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_thu_hoi");
            entity.Property(e => e.NguoiPhanCongId).HasColumnName("nguoi_phan_cong_id");
            entity.Property(e => e.NguoiThuHoiId).HasColumnName("nguoi_thu_hoi_id");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValueSql("'Đang tham gia'::character varying")
                .HasColumnName("trang_thai");
            entity.Property(e => e.VaiTroTrongCt)
                .HasMaxLength(100)
                .HasColumnName("vai_tro_trong_ct");

            entity.HasOne(d => d.MaCtNavigation).WithMany(p => p.PhanCongCongTrinhs)
                .HasForeignKey(d => d.MaCt)
                .HasConstraintName("phan_cong_cong_trinh_ma_ct_fkey");

            entity.HasOne(d => d.MaNdNavigation).WithMany(p => p.PhanCongCongTrinhMaNdNavigations)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("phan_cong_cong_trinh_ma_nd_fkey");

            entity.HasOne(d => d.NguoiPhanCong).WithMany(p => p.PhanCongCongTrinhNguoiPhanCongs)
                .HasForeignKey(d => d.NguoiPhanCongId)
                .HasConstraintName("phan_cong_cong_trinh_nguoi_phan_cong_id_fkey");

            entity.HasOne(d => d.NguoiThuHoi).WithMany(p => p.PhanCongCongTrinhNguoiThuHois)
                .HasForeignKey(d => d.NguoiThuHoiId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("phan_cong_cong_trinh_nguoi_thu_hoi_id_fkey");
        });

        modelBuilder.Entity<PhieuYeuCauVatTu>(entity =>
        {
            entity.HasKey(e => e.MaPhieu).HasName("phieu_yeu_cau_vat_tu_pkey");

            entity.ToTable("phieu_yeu_cau_vat_tu");

            entity.Property(e => e.MaPhieu).HasColumnName("ma_phieu");
            entity.Property(e => e.GhiChu).HasColumnName("ghi_chu");
            entity.Property(e => e.MaCt)
                .HasMaxLength(20)
                .HasColumnName("ma_ct");
            entity.Property(e => e.NgayLap)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_lap");
            entity.Property(e => e.NguoiYeuCauId).HasColumnName("nguoi_yeu_cau_id");
            entity.Property(e => e.TrangThaiDuyet)
                .HasMaxLength(30)
                .HasDefaultValueSql("'Chờ duyệt'::character varying")
                .HasColumnName("trang_thai_duyet");
            entity.Property(e => e.NguoiDuyetVtId).HasColumnName("nguoi_duyet_vt_id");
            entity.Property(e => e.NgayDuyetVt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_duyet_vt");
            entity.Property(e => e.NguoiDuyetKtId).HasColumnName("nguoi_duyet_kt_id");
            entity.Property(e => e.NgayDuyetKt)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_duyet_kt");

            entity.HasOne(d => d.MaCtNavigation).WithMany(p => p.PhieuYeuCauVatTus)
                .HasForeignKey(d => d.MaCt)
                .HasConstraintName("phieu_yeu_cau_vat_tu_ma_ct_fkey");

            entity.HasOne(d => d.NguoiYeuCau).WithMany(p => p.PhieuYeuCauVatTus)
                .HasForeignKey(d => d.NguoiYeuCauId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("phieu_yeu_cau_vat_tu_nguoi_yeu_cau_id_fkey");

            entity.HasOne(d => d.NguoiDuyetVt).WithMany()
                .HasForeignKey(d => d.NguoiDuyetVtId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("phieu_yeu_cau_vat_tu_nguoi_duyet_vt_id_fkey");

            entity.HasOne(d => d.NguoiDuyetKt).WithMany()
                .HasForeignKey(d => d.NguoiDuyetKtId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("phieu_yeu_cau_vat_tu_nguoi_duyet_kt_id_fkey");
        });

        modelBuilder.Entity<PhongBan>(entity =>
        {
            entity.HasKey(e => e.MaPhongBan).HasName("phong_ban_pkey");

            entity.ToTable("phong_ban");

            entity.HasIndex(e => e.MaCode, "phong_ban_ma_code_key").IsUnique();

            entity.HasIndex(e => e.TenPhongBan, "phong_ban_ten_phong_ban_key").IsUnique();

            entity.Property(e => e.MaPhongBan).HasColumnName("ma_phong_ban");
            entity.Property(e => e.MaCode)
                .HasMaxLength(20)
                .HasColumnName("ma_code");
            entity.Property(e => e.MoTa).HasColumnName("mo_ta");
            entity.Property(e => e.NgayTao)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_tao");
            entity.Property(e => e.TenPhongBan)
                .HasMaxLength(100)
                .HasColumnName("ten_phong_ban");
            entity.Property(e => e.TrangThai)
                .HasMaxLength(30)
                .HasDefaultValueSql("'Hoạt động'::character varying")
                .HasColumnName("trang_thai");
        });

        modelBuilder.Entity<VaiTro>(entity =>
        {
            entity.HasKey(e => e.MaVaiTro).HasName("vai_tro_pkey");

            entity.ToTable("vai_tro");

            entity.HasIndex(e => e.TenVaiTro, "vai_tro_ten_vai_tro_key").IsUnique();

            entity.Property(e => e.MaVaiTro).HasColumnName("ma_vai_tro");
            entity.Property(e => e.MoTa)
                .HasMaxLength(255)
                .HasColumnName("mo_ta");
            entity.Property(e => e.TenVaiTro)
                .HasMaxLength(50)
                .HasColumnName("ten_vai_tro");
            entity.Property(e => e.TenHienThi)
                .HasMaxLength(100)
                .HasColumnName("ten_hien_thi");
            entity.Property(e => e.NhanhQuyen)
                .HasMaxLength(20)
                .HasDefaultValueSql("'NghiepVu'::character varying")
                .HasColumnName("nhanh_quyen");
        });

        modelBuilder.Entity<SchemaMigration>(entity =>
        {
            entity.HasKey(e => e.Version).HasName("schema_migrations_pkey");

            entity.ToTable("schema_migrations");

            entity.Property(e => e.Version)
                .HasMaxLength(20)
                .HasColumnName("version");
            entity.Property(e => e.ScriptName)
                .HasMaxLength(150)
                .HasColumnName("script_name");
            entity.Property(e => e.Description)
                .HasMaxLength(255)
                .HasColumnName("description");
            entity.Property(e => e.AppliedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("applied_at");
        });

        modelBuilder.Entity<SystemErrorLog>(entity =>
        {
            entity.HasKey(e => e.MaLoi).HasName("system_error_log_pkey");

            entity.ToTable("system_error_log");

            entity.HasIndex(e => e.ThoiGian, "idx_system_error_log_thoi_gian").IsDescending();
            entity.HasIndex(e => e.MucDo, "idx_system_error_log_muc_do");

            entity.Property(e => e.MaLoi).HasColumnName("ma_loi");
            entity.Property(e => e.MucDo)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Error'::character varying")
                .HasColumnName("muc_do");
            entity.Property(e => e.NguonLoi)
                .HasMaxLength(200)
                .HasColumnName("nguon_loi");
            entity.Property(e => e.DuongDanApi)
                .HasMaxLength(300)
                .HasColumnName("duong_dan_api");
            entity.Property(e => e.MaTrangThai).HasColumnName("ma_trang_thai");
            entity.Property(e => e.ThongDiepLoi).HasColumnName("thong_diep_loi");
            entity.Property(e => e.StackTrace).HasColumnName("stack_trace");
            entity.Property(e => e.NguoiDungId).HasColumnName("nguoi_dung_id");
            entity.Property(e => e.IpAddress)
                .HasMaxLength(64)
                .HasColumnName("ip_address");
            entity.Property(e => e.ThoiGian)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("thoi_gian");

            entity.HasOne(d => d.NguoiDung).WithMany(p => p.SystemErrorLogs)
                .HasForeignKey(d => d.NguoiDungId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("system_error_log_nguoi_dung_id_fkey");
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.HasKey(e => e.MaToken).HasName("password_reset_token_pkey");

            entity.ToTable("password_reset_token");

            entity.HasIndex(e => e.TokenHash, "password_reset_token_token_hash_key").IsUnique();
            entity.HasIndex(e => new { e.MaNd, e.DaSuDung, e.NgayHetHan }, "idx_password_reset_token_ma_nd");

            entity.Property(e => e.MaToken).HasColumnName("ma_token");
            entity.Property(e => e.MaNd).HasColumnName("ma_nd");
            entity.Property(e => e.TokenHash)
                .HasMaxLength(255)
                .HasColumnName("token_hash");
            entity.Property(e => e.EmailNhan)
                .HasMaxLength(150)
                .HasColumnName("email_nhan");
            entity.Property(e => e.NgayTao)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_tao");
            entity.Property(e => e.NgayHetHan)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_het_han");
            entity.Property(e => e.DaSuDung)
                .HasDefaultValue(false)
                .HasColumnName("da_su_dung");
            entity.Property(e => e.NgaySuDung)
                .HasColumnType("timestamp without time zone")
                .HasColumnName("ngay_su_dung");
            entity.Property(e => e.IpYeuCau)
                .HasMaxLength(64)
                .HasColumnName("ip_yeu_cau");

            entity.HasOne(d => d.MaNdNavigation).WithMany(p => p.PasswordResetTokens)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("password_reset_token_ma_nd_fkey");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
