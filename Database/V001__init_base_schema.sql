-- =======================================================
-- V001 — KHỞI TẠO LƯỢC ĐỒ GỐC (CHỈ CHẠY TRÊN DATABASE TRẮNG MỚI TẠO)
-- Lưu ý: Nếu database STN_QLCongTrinh đã tồn tại các bảng (kiểm tra
--        SELECT * FROM schema_migrations), KHÔNG chạy lại file này!
-- =======================================================
-- 1. Bảng vai trò (VaiTro)
-- =======================================================
Create Table vai_tro (
    ma_vai_tro Serial Primary Key,
    ten_vai_tro Varchar(50) Not Null Unique
);

-- =======================================================
-- 2. Bảng người dùng (NguoiDung)
-- =======================================================
Create Table nguoi_dung (
    ma_nd Serial Primary Key,
    ho_ten Varchar(100) Not Null,
    ten_dang_nhap Varchar(50) Not Null Unique,
    mat_khau Varchar(255) Not Null,
    email Varchar(100) Unique,
    ma_vai_tro Int Not Null References vai_tro(ma_vai_tro)
);

-- =======================================================
-- 3. Bảng công trình (CongTrinh)
-- =======================================================
Create Table cong_trinh (
    ma_ct Varchar(20) Primary Key,
    ten_cong_trinh Varchar(200) Not Null,
    chu_dau_tu Varchar(150) Not Null,
    dia_diem Varchar(255),
    gia_tri_hop_dong Numeric(18, 2) Not Null Check (gia_tri_hop_dong > 0),
    ngay_khoi_cong Date Not Null,
    ngay_hoan_thanh_du_kien Date Not Null,
    trang_thai Varchar(50) Not Null Default 'Đang triển khai',
    Constraint chk_ngay_thi_cong Check (ngay_hoan_thanh_du_kien > ngay_khoi_cong)
);

-- =======================================================
-- 4. Bảng phân công công trình (PhanCongCongTrinh)
-- =======================================================
Create Table phan_cong_cong_trinh (
    ma_ct Varchar(20) Not Null References cong_trinh(ma_ct) On Delete Cascade,
    ma_nd Int Not Null References nguoi_dung(ma_nd),
    vai_tro_trong_ct Varchar(100) Not Null,
    ngay_tham_gia Date Not Null Default Current_Date,
    Primary Key (ma_ct, ma_nd)
);

-- =======================================================
-- 5. Bảng nhật ký thi công (NhatKyThiCong)
-- =======================================================
Create Table nhat_ky_thi_cong (
    ma_nhat_ky Serial Primary Key,
    ma_ct Varchar(20) Not Null References cong_trinh(ma_ct) On Delete Cascade,
    nguoi_ghi_id Int Not Null References nguoi_dung(ma_nd),
    ngay_ghi Date Not Null Default Current_Date,
    thoi_tiet Varchar(50),
    so_luong_nhan_cong Int Not Null Check (so_luong_nhan_cong >= 0),
    noi_dung_cong_viec Text Not Null,
    su_co Text,
    ty_le_hoan_thanh Numeric(5, 2) Not Null Check (ty_le_hoan_thanh >= 0 And ty_le_hoan_thanh <= 100)
);

-- =======================================================
-- 6. Bảng phiếu yêu cầu vật tư (PhieuYeuCauVatTu)
-- =======================================================
Create Table phieu_yeu_cau_vat_tu (
    ma_phieu Serial Primary Key,
    ma_ct Varchar(20) Not Null References cong_trinh(ma_ct) On Delete Cascade,
    nguoi_yeu_cau_id Int Not Null References nguoi_dung(ma_nd),
    ngay_lap Timestamp Not Null Default Current_Timestamp,
    trang_thai_duyet Varchar(30) Not Null Default 'Chờ duyệt'
        Check (trang_thai_duyet In ('Chờ duyệt', 'Đã duyệt', 'Từ chối')),
    ghi_chu Text
);

-- =======================================================
-- 7. Bảng chi tiết yêu cầu vật tư (ChiTietYeuCauVatTu)
-- =======================================================
Create Table chi_tiet_yeu_cau_vat_tu (
    ma_chi_tiet Serial Primary Key,
    ma_phieu Int Not Null References phieu_yeu_cau_vat_tu(ma_phieu) On Delete Cascade,
    ten_vat_tu Varchar(150) Not Null,
    don_vi_tinh Varchar(30) Not Null,
    so_luong_yeu_cau Numeric(10, 2) Not Null Check (so_luong_yeu_cau > 0)
);
-- 1. Thêm 3 vai trò chính
Insert Into vai_tro (ten_vai_tro) Values
('Admin'),
('PhongThiCong'),
('PhongVatTu');

-- 2. Thêm tài khoản người dùng mẫu
Insert Into nguoi_dung (ho_ten, ten_dang_nhap, mat_khau, email, ma_vai_tro) Values
('Nguyễn Văn An', 'admin', '123456', 'admin@congty.vn', 1),
('Trần Minh Tuấn', 'kysu01', '123456', 'kysu01@congty.vn', 2),
('Lê Hoàng Nam', 'chihuy01', '123456', 'chihuy01@congty.vn', 2),
('Phạm Thị Lan', 'vattu01', '123456', 'vattu01@congty.vn', 3);

-- 3. Thêm 2 hồ sơ công trình mẫu
Insert Into cong_trinh (ma_ct, ten_cong_trinh, chu_dau_tu, dia_diem, gia_tri_hop_dong, ngay_khoi_cong, ngay_hoan_thanh_du_kien) Values
('CT01', 'Chung cư Nam Sài Gòn', 'Công ty BĐS Phú Mỹ', 'Quận 7, TP.HCM', 15000000000.00, '2026-01-10', '2026-12-30'),
('CT02', 'Nhà xưởng KCN Hiệp Phước', 'Tập đoàn Tân Tạo', 'Nhà Bè, TP.HCM', 8500000000.00, '2026-03-01', '2026-10-15');

-- 4. Phân công Ban chỉ huy công trường
Insert Into phan_cong_cong_trinh (ma_ct, ma_nd, vai_tro_trong_ct, ngay_tham_gia) Values
('CT01', 3, 'Chỉ huy trưởng', '2026-01-10'),
('CT01', 2, 'Kỹ sư hiện trường', '2026-01-12'),
('CT02', 2, 'Kỹ sư hiện trường', '2026-03-01');

-- 5. Thêm nhật ký thi công mẫu
Insert Into nhat_ky_thi_cong (ma_ct, nguoi_ghi_id, ngay_ghi, thoi_tiet, so_luong_nhan_cong, noi_dung_cong_viec, su_co, ty_le_hoan_thanh) Values
('CT01', 2, '2026-02-15', 'Nắng ráo', 25, 'Đổ bê tông móng khu A', Null, 20.00),
('CT01', 2, '2026-04-20', 'Mưa nhẹ', 30, 'Thi công cốt thép sàn tầng 1', 'Tạm dừng 1 giờ do mưa', 45.50),
('CT02', 2, '2026-04-10', 'Nắng nóng', 18, 'San lấp mặt bằng và ép cọc', Null, 30.00);

-- 6. Thêm phiếu yêu cầu vật tư mẫu
Insert Into phieu_yeu_cau_vat_tu (ma_ct, nguoi_yeu_cau_id, trang_thai_duyet, ghi_chu) Values
('CT01', 3, 'Đã duyệt', 'Vật tư phục vụ đổ sàn tầng 1'),
('CT01', 2, 'Chờ duyệt', 'Bổ sung vật tư xây tường tầng 1');

-- 7. Thêm chi tiết vật tư cho 2 phiếu trên
Insert Into chi_tiet_yeu_cau_vat_tu (ma_phieu, ten_vat_tu, don_vi_tinh, so_luong_yeu_cau) Values
(1, 'Xi măng Hà Tiên PCB40', 'Bao', 200),
(1, 'Thép cuộn phi 10 Hòa Phát', 'Kg', 1500),
(2, 'Gạch ống Tuynel', 'Viên', 5000),
(2, 'Cát xây tô', 'm3', 25);
-- Trigger cập nhật trạng thái Công trình
-- Bước 1: Tạo hàm xử lý cho Trigger
Create Or Replace Function fn_cap_nhat_trang_thai_ct()
Returns Trigger As $$
Begin
    If New.ty_le_hoan_thanh = 100 Then
        Update cong_trinh
        Set trang_thai = 'Hoàn thành'
        Where ma_ct = New.ma_ct;
    End If;
    Return New;
End;
$$ Language plpgsql;

-- Bước 2: Gắn Trigger vào bảng nhat_ky_thi_cong
Create Trigger trg_nhat_ky_hoan_thanh
After Insert Or Update Of ty_le_hoan_thanh
On nhat_ky_thi_cong
For Each Row
Execute Function fn_cap_nhat_trang_thai_ct();


Insert Into nhat_ky_thi_cong (ma_ct, nguoi_ghi_id, ngay_ghi, thoi_tiet, so_luong_nhan_cong, noi_dung_cong_viec, ty_le_hoan_thanh)
Values ('CT02', 2, Current_Date, 'Nắng ráo', 20, 'Hoàn thiện nghiệm thu toàn bộ nhà xưởng', 100.00);
--Test
Select ma_ct, ten_cong_trinh, trang_thai From cong_trinh Where ma_ct = 'CT02';

--Function thống kê theo mã công trình
Create Or Replace Function fn_thong_ke_cong_trinh(p_ma_ct Varchar)
Returns Table (
    ma_ct Varchar,
    ten_cong_trinh Varchar,
    trang_thai Varchar,
    tong_so_nhat_ky Bigint,
    tien_do_hien_tai Numeric,
    tong_phieu_vat_tu Bigint,
    so_phieu_da_duyet Bigint
) As $$
Begin
    Return Query
    Select
        ct.ma_ct,
        ct.ten_cong_trinh,
        ct.trang_thai,
        (Select Count(*) From nhat_ky_thi_cong nk Where nk.ma_ct = ct.ma_ct),
        Coalesce((Select Max(nk.ty_le_hoan_thanh) From nhat_ky_thi_cong nk Where nk.ma_ct = ct.ma_ct), 0),
        (Select Count(*) From phieu_yeu_cau_vat_tu p Where p.ma_ct = ct.ma_ct),
        (Select Count(*) From phieu_yeu_cau_vat_tu p Where p.ma_ct = ct.ma_ct And p.trang_thai_duyet = 'Đã duyệt')
    From cong_trinh ct
    Where ct.ma_ct = p_ma_ct;
End;
$$ Language plpgsql;

--Test
Select * From fn_thong_ke_cong_trinh('CT01');


-- =======================================================
-- === GIAI DOAN 1: MO RONG QUAN LY NGUOI DUNG & DU AN ===
-- =======================================================
Begin;

-- 1. Tạo bảng Phòng ban (phong_ban)
Create Table If Not Exists phong_ban (
    ma_phong_ban Serial Primary Key,
    ma_code Varchar(20) Not Null Unique,
    ten_phong_ban Varchar(100) Not Null Unique,
    mo_ta Text,
    trang_thai Varchar(30) Not Null Default 'Hoạt động'
        Check (trang_thai In ('Hoạt động', 'Ngưng hoạt động')),
    ngay_tao Timestamp Not Null Default Current_Timestamp
);

-- 2. Bổ sung cột mở rộng cho bảng vai_tro và nguoi_dung (hỗ trợ quản lý trạng thái, khóa/thu hồi tài khoản)
Alter Table vai_tro
    Add Column If Not Exists mo_ta Varchar(255);

Alter Table nguoi_dung
    Add Column If Not Exists trang_thai Varchar(30) Not Null Default 'Hoạt động'
        Check (trang_thai In ('Hoạt động', 'Tạm khóa', 'Đã thu hồi')),
    Add Column If Not Exists ngay_tao Timestamp Not Null Default Current_Timestamp,
    Add Column If Not Exists nguoi_tao_id Int References nguoi_dung(ma_nd),
    Add Column If Not Exists lan_dang_nhap_cuoi Timestamp;

-- 3. Tạo bảng Hồ sơ nhân sự chi tiết (ho_so_nhan_su) - quan hệ 1-1 với nguoi_dung
Create Table If Not Exists ho_so_nhan_su (
    ma_hs Serial Primary Key,
    ma_nd Int Not Null Unique References nguoi_dung(ma_nd) On Delete Cascade,
    ma_nhan_vien Varchar(20) Not Null Unique,
    ho_ten Varchar(100) Not Null,
    ngay_sinh Date,
    gioi_tinh Varchar(10)
        Check (gioi_tinh In ('Nam', 'Nữ', 'Khác')),
    so_cccd Varchar(20) Unique,
    so_dien_thoai Varchar(20),
    email_ca_nhan Varchar(100),
    dia_chi Varchar(255),
    ma_phong_ban Int References phong_ban(ma_phong_ban),
    cap_bac Varchar(30) Not Null Default 'Nhân viên'
        Check (cap_bac In ('Ban Giám đốc', 'Trưởng phòng', 'Phó phòng', 'Nhân viên')),
    chuc_danh Varchar(100) Not Null Default 'Nhân viên',
    trinh_do_chuyen_mon Varchar(150),
    ngay_vao_lam Date Default Current_Date,
    trang_thai Varchar(30) Not Null Default 'Đang làm việc'
        Check (trang_thai In ('Đang làm việc', 'Tạm nghỉ', 'Đã nghỉ việc')),
    ghi_chu Text,
    ngay_cap_nhat Timestamp Not Null Default Current_Timestamp
);

-- 4. Bổ sung các cột mới cho bảng Công trình (cong_trinh)
Alter Table cong_trinh
    Add Column If Not Exists ngay_khoi_tao Date Not Null Default Current_Date,
    Add Column If Not Exists thoi_gian_thuc_hien Varchar(100),
    Add Column If Not Exists muc_tieu Text,
    Add Column If Not Exists tom_luoc Text,
    Add Column If Not Exists nguoi_tao_id Int References nguoi_dung(ma_nd);

-- 5. Nâng cấp bảng Phân công công trình (phan_cong_cong_trinh) hỗ trợ thu hồi & truy vết
Alter Table phan_cong_cong_trinh
    Add Column If Not Exists trang_thai Varchar(30) Not Null Default 'Đang tham gia'
        Check (trang_thai In ('Đang tham gia', 'Đã thu hồi')),
    Add Column If Not Exists ngay_thu_hoi Timestamp,
    Add Column If Not Exists nguoi_phan_cong_id Int References nguoi_dung(ma_nd),
    Add Column If Not Exists ghi_chu Text;

-- 6. Tạo bảng Nhật ký hệ thống (nhat_ky_he_thong) - truy vết cấp/thu hồi quyền & thao tác quản trị
Create Table If Not Exists nhat_ky_he_thong (
    ma_nhat_ky_ht Serial Primary Key,
    nguoi_thuc_hien_id Int References nguoi_dung(ma_nd),
    hanh_dong Varchar(100) Not Null,
    doi_tuong Varchar(50) Not Null,
    doi_tuong_id Varchar(50),
    mo_ta Text,
    du_lieu_cu Text,
    du_lieu_moi Text,
    thoi_gian Timestamp Not Null Default Current_Timestamp
);

-- 7. Tạo bảng Lịch sử gửi email (lich_su_email) - theo dõi SMTP cấp tài khoản & phân công dự án
Create Table If Not Exists lich_su_email (
    ma_email Serial Primary Key,
    nguoi_nhan_id Int References nguoi_dung(ma_nd),
    email_nhan Varchar(150) Not Null,
    loai_email Varchar(50) Not Null
        Check (loai_email In ('CAP_TAI_KHOAN', 'PHAN_CONG_DU_AN', 'THU_HOI_QUYEN', 'KHAC')),
    tieu_de Varchar(255) Not Null,
    noi_dung_tom_tat Text,
    trang_thai_gui Varchar(30) Not Null Default 'Thành công'
        Check (trang_thai_gui In ('Thành công', 'Thất bại', 'Đang chờ')),
    loi_chi_tiet Text,
    thoi_gian_gui Timestamp Not Null Default Current_Timestamp
);

-- Index hỗ trợ truy vấn nhanh
Create Index If Not Exists idx_ho_so_nhan_su_phong_ban On ho_so_nhan_su(ma_phong_ban);
Create Index If Not Exists idx_phan_cong_nd_trang_thai On phan_cong_cong_trinh(ma_nd, trang_thai);
Create Index If Not Exists idx_nhat_ky_he_thong_thoi_gian On nhat_ky_he_thong(thoi_gian Desc);
Create Index If Not Exists idx_lich_su_email_nguoi_nhan On lich_su_email(nguoi_nhan_id, thoi_gian_gui Desc);

-- 8. Seed dữ liệu phòng ban cơ bản
Insert Into phong_ban (ma_code, ten_phong_ban, mo_ta) Values
    ('BGD', 'Ban Giám đốc', 'Điều hành chung và phê duyệt cấp cao'),
    ('PNS', 'Phòng Nhân sự', 'Quản lý hồ sơ nhân sự, tuyển dụng và điều động'),
    ('PTC', 'Phòng Thi công', 'Tổ chức triển khai thi công và Ban chỉ huy công trường'),
    ('PVT', 'Phòng Vật tư', 'Quản lý cung ứng, kiểm duyệt vật tư và thiết bị'),
    ('PDT', 'Phòng Đấu thầu', 'Tìm kiếm gói thầu và lập hồ sơ dự thầu'),
    ('PKT', 'Phòng Kế toán', 'Quản lý tài chính, công nợ, thanh quyết toán')
On Conflict (ma_code) Do Nothing;

-- 9. Seed thêm vai trò Manager (và User) đồng thời cập nhật mô tả cho các vai trò cũ
Insert Into vai_tro (ten_vai_tro, mo_ta) Values
    ('Manager', 'Quản lý nhân sự, khởi tạo dự án và phân công thành viên vào dự án'),
    ('User', 'Nhân viên / thành viên tham gia dự án theo phân công')
On Conflict (ten_vai_tro) Do Nothing;

Update vai_tro Set mo_ta = 'Quản trị hệ thống, quản lý tài khoản và phân quyền Manager'
Where ten_vai_tro = 'Admin' And mo_ta Is Null;

Update vai_tro Set mo_ta = 'Phòng Thi công / Ban chỉ huy / Kỹ sư hiện trường'
Where ten_vai_tro = 'PhongThiCong' And mo_ta Is Null;

Update vai_tro Set mo_ta = 'Phòng Vật tư - tiếp nhận và phê duyệt phiếu yêu cầu vật tư'
Where ten_vai_tro = 'PhongVatTu' And mo_ta Is Null;

-- 10. Khởi tạo sẵn tài khoản mẫu cho vai trò Manager và User (mật khẩu băm PBKDF2-SHA256)
--     manager_hr / Manager@123 | ks_minh / User@123
Insert Into nguoi_dung (ho_ten, ten_dang_nhap, mat_khau, email, ma_vai_tro, trang_thai)
Select 'Nguyễn Thị Hương', 'manager_hr',
       'PBKDF2$100000$yMTd/lIb2JpMse0lFyvCOw==$j6tgT1KcavImKoc9N/uCMApqHuSIRHR5JWupPGosUkA=',
       'huong.hr@congty.vn', vt.ma_vai_tro, 'Hoạt động'
From vai_tro vt Where vt.ten_vai_tro = 'Manager'
On Conflict (ten_dang_nhap) Do Nothing;

Insert Into nguoi_dung (ho_ten, ten_dang_nhap, mat_khau, email, ma_vai_tro, trang_thai)
Select 'Phạm Quang Minh', 'ks_minh',
       'PBKDF2$100000$vGx+gflzPZ1/fXZXEc13Xw==$OTza3oos7aLIKqXuPp7cFaKSWlAWqyACktcGvnxc0r0=',
       'minh.ks@congty.vn', vt.ma_vai_tro, 'Hoạt động'
From vai_tro vt Where vt.ten_vai_tro = 'User'
On Conflict (ten_dang_nhap) Do Nothing;

-- 11. Khởi tạo sẵn hồ sơ nhân sự cho các tài khoản mẫu (admin, kysu01, chihuy01, vattu01, manager_hr, ks_minh)
Insert Into ho_so_nhan_su (
    ma_nd, ma_nhan_vien, ho_ten, gioi_tinh, so_dien_thoai, email_ca_nhan,
    ma_phong_ban, cap_bac, chuc_danh, trinh_do_chuyen_mon, trang_thai
)
Select
    nd.ma_nd,
    seed.ma_nhan_vien,
    nd.ho_ten,
    seed.gioi_tinh,
    seed.so_dien_thoai,
    nd.email,
    pb.ma_phong_ban,
    seed.cap_bac,
    seed.chuc_danh,
    seed.trinh_do,
    'Đang làm việc'
From nguoi_dung nd
Join (
    Values
        ('admin',      'NV001', 'Nam', '0901000001', 'BGD', 'Ban Giám đốc', 'Quản trị hệ thống',           'Kỹ sư CNTT'),
        ('kysu01',     'NV002', 'Nam', '0901000002', 'PTC', 'Nhân viên',    'Kỹ sư hiện trường',           'Kỹ sư Xây dựng'),
        ('chihuy01',   'NV003', 'Nam', '0901000003', 'PTC', 'Trưởng phòng', 'Chỉ huy trưởng công trường',  'Kỹ sư Xây dựng'),
        ('vattu01',    'NV004', 'Nữ',  '0901000004', 'PVT', 'Nhân viên',    'Chuyên viên quản lý vật tư',  'Cử nhân Kinh tế xây dựng'),
        ('manager_hr', 'NV005', 'Nữ',  '0901000005', 'PNS', 'Trưởng phòng', 'Trưởng phòng Nhân sự',        'Cử nhân Quản trị Nhân lực'),
        ('ks_minh',    'NV006', 'Nam', '0901000006', 'PTC', 'Nhân viên',    'Kỹ sư giám sát hiện trường',  'Kỹ sư Xây dựng Dân dụng')
) As seed(ten_dang_nhap, ma_nhan_vien, gioi_tinh, so_dien_thoai, pb_code, cap_bac, chuc_danh, trinh_do)
    On nd.ten_dang_nhap = seed.ten_dang_nhap
Left Join phong_ban pb On pb.ma_code = seed.pb_code
On Conflict (ma_nd) Do Nothing;

Commit;


