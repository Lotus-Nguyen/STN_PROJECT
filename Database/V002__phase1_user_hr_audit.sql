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

-- 9. Seed thêm vai trò Manager (và User nếu chưa lên V005 NhanVien) đồng thời cập nhật mô tả cho các vai trò cũ
Insert Into vai_tro (ten_vai_tro, mo_ta) Values
    ('Manager', 'Quản lý nhân sự, khởi tạo dự án và phân công thành viên vào dự án')
On Conflict (ten_vai_tro) Do Nothing;

Insert Into vai_tro (ten_vai_tro, mo_ta)
Select 'User', 'Nhân viên / thành viên tham gia dự án theo phân công'
Where Not Exists (Select 1 From vai_tro Where ten_vai_tro In ('User', 'NhanVien'));

Update vai_tro Set mo_ta = 'Quản trị hệ thống, quản lý tài khoản và phân quyền Manager'
Where ten_vai_tro = 'Admin' And mo_ta Is Null;

Update vai_tro Set mo_ta = 'Phòng Thi công / Ban chỉ huy / Kỹ sư hiện trường'
Where ten_vai_tro = 'PhongThiCong' And mo_ta Is Null;

Update vai_tro Set mo_ta = 'Phòng Vật tư - tiếp nhận và phê duyệt phiếu yêu cầu vật tư'
Where ten_vai_tro = 'PhongVatTu' And mo_ta Is Null;

-- 10. Khởi tạo sẵn hồ sơ nhân sự cho 4 tài khoản hiện có (admin, kysu01, chihuy01, vattu01)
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
        ('admin',    'NV001', 'Nam', '0901000001', 'BGD', 'Ban Giám đốc', 'Quản trị hệ thống',           'Kỹ sư CNTT'),
        ('kysu01',   'NV002', 'Nam', '0901000002', 'PTC', 'Nhân viên',    'Kỹ sư hiện trường',           'Kỹ sư Xây dựng'),
        ('chihuy01', 'NV003', 'Nam', '0901000003', 'PTC', 'Trưởng phòng', 'Chỉ huy trưởng công trường',  'Kỹ sư Xây dựng'),
        ('vattu01',  'NV004', 'Nữ',  '0901000004', 'PVT', 'Nhân viên',    'Chuyên viên quản lý vật tư',  'Cử nhân Kinh tế xây dựng')
) As seed(ten_dang_nhap, ma_nhan_vien, gioi_tinh, so_dien_thoai, pb_code, cap_bac, chuc_danh, trinh_do)
    On nd.ten_dang_nhap = seed.ten_dang_nhap
Left Join phong_ban pb On pb.ma_code = seed.pb_code
On Conflict (ma_nd) Do Nothing;

Commit;