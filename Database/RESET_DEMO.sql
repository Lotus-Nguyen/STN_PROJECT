-- ============================================================================
-- FILE RESET DỮ LIỆU DEMO — GIAI ĐOẠN 1–5 & ĐỢT NÂNG CẤP V3 (V001 -> V007)
-- Database áp dụng: STN_QLCongTrinh
-- CẢNH BÁO: CHỈ CHẠY TRÊN DATABASE 'STN_QLCongTrinh' (KHÔNG chạy trên DB môn học
--           Project_QLCongTrinh_LTCSDL!).
-- Cách dùng: Mở file này trong pgAdmin 4 (Query Tool của STN_QLCongTrinh) và
--           bấm F5 để đưa toàn bộ dữ liệu về trạng thái sạch trước khi demo cho thầy.
--           (Hoặc bôi đen từng PHẦN để chỉ reset riêng test case tương ứng.)
-- ============================================================================

BEGIN;

-- ============================================================================
-- PHẦN 1: RESET DỮ LIỆU TEST MỤC 1.1 (DATABASE MIGRATION & RÀNG BUỘC DB)
-- Thuộc Test Case:
--   • TC-01, TC-02 (1.1): Chuẩn hóa 4 vai trò theo 2 nhánh (SystemAdmin, GiamDoc, Manager, NhanVien)
--   • TC-04 (1.1): Trạng thái tự khai hồ sơ (ho_so_nhan_su.trang_thai_duyet)
--   • TC-05 (1.1): Nhật ký lỗi hệ thống chỉ ghi/đọc (system_error_log)
-- ============================================================================

-- 1.1. Xóa các vai trò thừa nếu lỡ chạy nhầm V002 cũ (VD: dòng 'User', 'PhongThiCong', 'PhongVatTu')
DELETE FROM vai_tro
WHERE (ma_vai_tro NOT IN (1, 4, 5, 6) OR ten_vai_tro IN ('User', 'PhongThiCong', 'PhongVatTu'))
  AND NOT EXISTS (SELECT 1 FROM nguoi_dung nd WHERE nd.ma_vai_tro = vai_tro.ma_vai_tro);

-- 1.2. Đưa 10 hồ sơ nhân sự nền về trạng thái 'Chính thức' sạch sẽ (xóa dấu vết test trạng thái duyệt / CV)
UPDATE ho_so_nhan_su
SET trang_thai_duyet = 'Chính thức',
    ly_do_tu_choi    = NULL,
    duong_dan_cv     = NULL,
    nguoi_duyet_id   = NULL,
    ngay_duyet       = NULL
WHERE ma_hs IN (1, 2, 3, 4, 11, 12, 13, 14, 21, 22);

-- 1.3. Xóa sạch dữ liệu test trong bảng system_error_log
--      (Bảng này có Trigger append-only chặn DELETE nên phải tạm tắt rồi bật lại ngay)
ALTER TABLE system_error_log DISABLE TRIGGER trg_system_error_log_append_only;
DELETE FROM system_error_log;
ALTER TABLE system_error_log ENABLE TRIGGER trg_system_error_log_append_only;


-- ============================================================================
-- PHẦN 2: RESET DỮ LIỆU TEST MỤC 1.2 (JWT AUTH, CLAIMS, RBAC, AC-07 & ANTI-SPOOFING)
-- Thuộc Test Case:
--   • TC-1.2-03 & TC-1.2-04: Đăng nhập lấy JWT & GET /api/auth/me
--   • TC-1.2-06 / TC 4 Swagger: Anti-Spoofing phân công dự án (Manager giả mạo nguoiPhanCongId)
--   • TC-1.2-07 (AC-07): Khóa / mở khóa tài khoản chihuy01 để test đá văng JWT cũ tức thì
-- ============================================================================

-- 2.1. Khôi phục trạng thái & phiên bản phiên (phien_ban_phien = 1) cho các tài khoản demo nền
UPDATE nguoi_dung
SET trang_thai      = 'Hoạt động',
    phien_ban_phien = 1
WHERE ten_dang_nhap IN ('admin', 'chihuy01', 'vattu01', 'manager_hr', 'ks_minh', 'manager_sc', 'sec_user01', 'sec_user04');

-- Giữ đúng trạng thái mẫu ban đầu của 2 tài khoản dùng để test khóa/thu hồi
UPDATE nguoi_dung SET trang_thai = 'Tạm khóa',   phien_ban_phien = 1 WHERE ten_dang_nhap = 'kysu01';
UPDATE nguoi_dung SET trang_thai = 'Đã thu hồi', phien_ban_phien = 1 WHERE ten_dang_nhap = 'ks_hung';

-- 2.2. Xóa các bản ghi phân công nháp phát sinh khi test Swagger/API Mục 1.2
DELETE FROM lich_su_email
WHERE ma_phan_cong IN (
    SELECT ma_phan_cong FROM phan_cong_cong_trinh
    WHERE vai_tro_trong_ct ILIKE '%kiểm thử%' OR vai_tro_trong_ct ILIKE '%test%'
);

DELETE FROM phan_cong_cong_trinh
WHERE vai_tro_trong_ct ILIKE '%kiểm thử%' OR vai_tro_trong_ct ILIKE '%test%';

DELETE FROM nhat_ky_thi_cong
WHERE noi_dung_cong_viec ILIKE '%Test TC-1-03%' OR noi_dung_cong_viec ILIKE '%Anti-Spoofing%';

-- 2.3. Xóa các phòng ban test tạm phát sinh khi test Policy 403 / CRUD Phòng ban (nếu có)
DELETE FROM phong_ban
WHERE ma_code ILIKE 'PTEST%'
  AND NOT EXISTS (SELECT 1 FROM ho_so_nhan_su hs WHERE hs.ma_phong_ban = phong_ban.ma_phong_ban);


-- ============================================================================
-- PHẦN 3: RESET DỮ LIỆU TEST MỤC 2.1 — TEST CASE 2 (KHỞI TẠO GIÁM ĐỐC CỐ ĐỊNH)
-- Thuộc Test Case:
--   • TC-2.1-02 / Test Case 2 (Web & Swagger): SystemAdmin khởi tạo tài khoản Giám đốc cố định,
--     kiểm tra băm PBKDF2, kiểm tra chặn tạo trùng (409 Conflict) và đăng nhập Giám đốc.
-- Lưu ý: Sau khi chạy phần này, màn hình "Khởi tạo Giám đốc" sẽ trở về trạng thái
--        CHƯA KHỞI TẠO để bạn demo trực tiếp từ đầu trước mặt thầy.
-- ============================================================================

-- 3.1. Xóa dữ liệu con tham chiếu tới các tài khoản Giám đốc cố định / tài khoản test Giám đốc
DELETE FROM password_reset_token
WHERE ma_nd IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE la_tai_khoan_co_dinh = TRUE
       OR ten_dang_nhap IN ('giamdoc', 'giamdoc_test', 'giamdoc_test21', 'giamdoc_dup', 'giamdoc_api_test')
);

DELETE FROM lich_su_email
WHERE nguoi_nhan_id IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE la_tai_khoan_co_dinh = TRUE
       OR ten_dang_nhap IN ('giamdoc', 'giamdoc_test', 'giamdoc_test21', 'giamdoc_dup', 'giamdoc_api_test')
)
OR email_nhan IN ('giamdoc@saotrungnam.vn', 'gd21@saotrungnam.vn', 'gd_test@stn.vn');

DELETE FROM nhat_ky_he_thong
WHERE nguoi_thuc_hien_id IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE la_tai_khoan_co_dinh = TRUE
       OR ten_dang_nhap IN ('giamdoc', 'giamdoc_test', 'giamdoc_test21', 'giamdoc_dup', 'giamdoc_api_test')
)
OR hanh_dong = 'KHOI_TAO_GIAM_DOC';

-- 3.2. Gỡ tham chiếu nguoi_tao_id (FK tự trỏ) và tạm tắt Trigger bảo vệ tài khoản cố định để xóa Giám đốc đã test, rồi BẬT LẠI NGAY
UPDATE nguoi_dung
SET nguoi_tao_id = NULL
WHERE nguoi_tao_id IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE la_tai_khoan_co_dinh = TRUE
       OR ten_dang_nhap IN ('giamdoc', 'giamdoc_test', 'giamdoc_test21', 'giamdoc_dup', 'giamdoc_api_test')
);

UPDATE cong_trinh
SET nguoi_tao_id = NULL
WHERE nguoi_tao_id IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE la_tai_khoan_co_dinh = TRUE
       OR ten_dang_nhap IN ('giamdoc', 'giamdoc_test', 'giamdoc_test21', 'giamdoc_dup', 'giamdoc_api_test')
);

UPDATE ho_so_nhan_su
SET nguoi_duyet_id = NULL
WHERE nguoi_duyet_id IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE la_tai_khoan_co_dinh = TRUE
       OR ten_dang_nhap IN ('giamdoc', 'giamdoc_test', 'giamdoc_test21', 'giamdoc_dup', 'giamdoc_api_test')
);

ALTER TABLE nguoi_dung DISABLE TRIGGER trg_bao_ve_tai_khoan_co_dinh;

DELETE FROM nguoi_dung
WHERE la_tai_khoan_co_dinh = TRUE
   OR ten_dang_nhap IN ('giamdoc', 'giamdoc_test', 'giamdoc_test21', 'giamdoc_dup', 'giamdoc_api_test');

ALTER TABLE nguoi_dung ENABLE TRIGGER trg_bao_ve_tai_khoan_co_dinh;


-- ============================================================================
-- PHẦN 4: RESET DỮ LIỆU TEST MỤC 2.1 — TEST CASE 3 (QUÊN MẬT KHẨU QUA EMAIL)
-- Thuộc Test Case:
--   • TC-2.1-04 / Test Case 3 (Web & Swagger): Quên mật khẩu qua Email, lưu token SHA-256,
--     đổi mật khẩu băm PBKDF2, chặn dùng lại token lần 2 (RESET_TOKEN_USED), thu hồi JWT cũ.
-- Lưu ý ngoài DB: Nếu muốn hộp thư kiểm thử cục bộ trống sạch, bạn xóa thêm các file .eml trong:
--   C:\Docu\Project_LTCSDL\Backend\QLCT.API\bin\Debug\net8.0\TestMailbox\
-- ============================================================================

-- 4.1. Xóa toàn bộ token đặt lại mật khẩu đã sinh trong quá trình test
DELETE FROM password_reset_token;

-- 4.2. Xóa lịch sử email Quên mật khẩu phát sinh khi test
DELETE FROM lich_su_email
WHERE loai_email = 'QUEN_MAT_KHAU';

-- 4.3. Xóa nhật ký hoạt động của các lần test Quên mật khẩu & test khóa/mở khóa tự động
DELETE FROM nhat_ky_he_thong
WHERE hanh_dong IN ('YEU_CAU_QUEN_MAT_KHAU', 'DAT_LAI_MAT_KHAU_EMAIL')
   OR mo_ta ILIKE '%Test JWT revocation%'
   OR mo_ta ILIKE '%FullTest%';


-- ============================================================================
-- PHẦN 4B: RESET DỮ LIỆU TEST MỤC 2.2 (NHÁNH NGHIỆP VỤ: GIÁM ĐỐC -> MANAGER -> NHÂN VIÊN)
-- Thuộc Test Case:
--   • TC-2.2-01..05: Giám đốc tạo tài khoản tinh gọn (Manager / Nhân viên qua Combobox phòng ban),
--     Manager tạo Nhân viên đúng phòng mình, khởi tạo dự án demo, kiểm thử Data Scope 5 phòng ban.
-- ============================================================================

DELETE FROM lich_su_email
WHERE nguoi_nhan_id IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE ten_dang_nhap IN ('mgr_ketoan', 'nv_dauthau', 'nv_ketoan', 'mgr_pkt_test22', 'nv_pdt_test22', 'nv_pkt_test22')
);

DELETE FROM nhat_ky_he_thong
WHERE hanh_dong = 'TAO_TAI_KHOAN_TINH_GON'
   OR nguoi_thuc_hien_id IN (
       SELECT ma_nd FROM nguoi_dung
       WHERE ten_dang_nhap IN ('mgr_ketoan', 'nv_dauthau', 'nv_ketoan', 'mgr_pkt_test22', 'nv_pdt_test22', 'nv_pkt_test22')
   )
   OR doi_tuong_id IN ('CT_GD22', 'CT_GD_DEMO');

DELETE FROM cong_trinh
WHERE ma_ct IN ('CT_GD22', 'CT_GD_DEMO');

UPDATE nguoi_dung
SET nguoi_tao_id = NULL
WHERE nguoi_tao_id IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE ten_dang_nhap IN ('mgr_ketoan', 'nv_dauthau', 'nv_ketoan', 'mgr_pkt_test22', 'nv_pdt_test22', 'nv_pkt_test22')
);

DELETE FROM nguoi_dung
WHERE ten_dang_nhap IN ('mgr_ketoan', 'nv_dauthau', 'nv_ketoan', 'mgr_pkt_test22', 'nv_pdt_test22', 'nv_pkt_test22');


-- ============================================================================
-- PHẦN 4C: RESET DỮ LIỆU TEST GIAI ĐOẠN 3 (HỒ SƠ TỰ KHAI, UPLOAD CV, PHÊ DUYỆT & MÀN HÌNH TRỐNG)
-- Thuộc Test Case:
--   • TC-3-01: User mới ở trạng thái 'Nháp' thấy Màn hình trống (CHUA_HOAN_TAT_HO_SO) & bị chặn 403 dữ liệu công ty
--   • TC-3-02: Tự khai thông tin cá nhân, kiểm tra Magic Bytes khi upload CV (PDF/DOCX), Gửi duyệt ('Nháp' -> 'Chờ duyệt')
--   • TC-3-03: Data Scope phê duyệt (Manager khác phòng bị chặn 403), tải CV & Từ chối kèm lý do ('Chờ duyệt' -> 'Từ chối')
--   • TC-3-04: User sửa hồ sơ bị từ chối, gửi duyệt lại -> Giám đốc/Manager Phê duyệt ('Chính thức') -> Màn hình trống Case 3 (CHUA_CO_CONG_TRINH)
--   • TC-3-05: Luồng Web QLCT.Web (/HoSoCuaToi, /DuAnCuaToi, /NhanSu/DuyetHoSo)
-- Lưu ý ngoài DB: Nếu muốn dọn sạch tệp CV mẫu đã upload khi demo/test, xóa các file trong:
--   C:\Docu\Project_LTCSDL\Backend\QLCT.API\Uploads\CV\
-- ============================================================================

-- 4C.1. Xóa lịch sử email kết quả phê duyệt/từ chối hồ sơ & email gửi tới tài khoản demo Phần 3
DELETE FROM lich_su_email
WHERE loai_email = 'DUYET_HO_SO'
   OR nguoi_nhan_id IN (
       SELECT ma_nd FROM nguoi_dung
       WHERE ten_dang_nhap IN ('nv_tukhai_demo', 'nv_moi_demo', 'nv_p3_test', 'nv_p3_ptc', 'nv_p3_pdt')
   );

-- 4C.2. Xóa nhật ký hoạt động tự khai / upload CV / gửi duyệt / phê duyệt / từ chối hồ sơ
DELETE FROM nhat_ky_he_thong
WHERE hanh_dong IN ('TU_KHAI_HO_SO', 'UPLOAD_CV_HO_SO', 'GUI_DUYET_HO_SO', 'PHE_DUYET_HO_SO', 'TU_CHOI_HO_SO')
   OR nguoi_thuc_hien_id IN (
       SELECT ma_nd FROM nguoi_dung
       WHERE ten_dang_nhap IN ('nv_tukhai_demo', 'nv_moi_demo', 'nv_p3_test', 'nv_p3_ptc', 'nv_p3_pdt')
   );

-- 4C.3. Xóa hồ sơ nhân sự và tài khoản demo/test phát sinh ở Phần 3
UPDATE ho_so_nhan_su
SET nguoi_duyet_id = NULL
WHERE nguoi_duyet_id IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE ten_dang_nhap IN ('nv_tukhai_demo', 'nv_moi_demo', 'nv_p3_test', 'nv_p3_ptc', 'nv_p3_pdt')
);

DELETE FROM ho_so_nhan_su
WHERE ma_nd IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE ten_dang_nhap IN ('nv_tukhai_demo', 'nv_moi_demo', 'nv_p3_test', 'nv_p3_ptc', 'nv_p3_pdt')
);

UPDATE nguoi_dung
SET nguoi_tao_id = NULL
WHERE nguoi_tao_id IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE ten_dang_nhap IN ('nv_tukhai_demo', 'nv_moi_demo', 'nv_p3_test', 'nv_p3_ptc', 'nv_p3_pdt')
);

DELETE FROM nguoi_dung
WHERE ten_dang_nhap IN ('nv_tukhai_demo', 'nv_moi_demo', 'nv_p3_test', 'nv_p3_ptc', 'nv_p3_pdt');


-- ============================================================================
-- PHẦN 4D: RESET DỮ LIỆU TEST GIAI ĐOẠN 4 (GLOBAL EXCEPTION MIDDLEWARE, ACTIVITY LOG & FILE .LOG)
-- Thuộc Test Case:
--   • TC-4-01: GlobalExceptionMiddleware mô phỏng lỗi 500 -> ghi DB system_error_log + file error-yyyy-MM-dd.log
--   • TC-4-02: Đăng nhập thất bại (DANG_NHAP_THAT_BAI), Đăng nhập (DANG_NHAP), Đăng xuất (DANG_XUAT thu hồi JWT)
--   • TC-4-03: SystemAdmin xem trước & tải file .log trên server (ghi nhận TAI_FILE_LOG)
--   • TC-4-04 & TC-4-05: Phân quyền SystemAdmin-only & luồng Web (/Admin/ErrorLogs, /Admin/NhatKyHeThong, /Admin/LogFiles)
-- Lưu ý ngoài DB: Nếu muốn làm trống thư mục tệp .log rolling theo ngày trước khi demo, xóa các file trong:
--   C:\Docu\Project_LTCSDL\Backend\QLCT.API\Logs\
-- ============================================================================

-- 4D.1. Xóa các bản ghi nhật ký hoạt động phát sinh khi test Phần 4 (đăng xuất, đăng nhập sai, tải file log)
DELETE FROM nhat_ky_he_thong
WHERE hanh_dong IN ('DANG_XUAT', 'DANG_NHAP_THAT_BAI', 'TAI_FILE_LOG')
   OR mo_ta ILIKE '%TestMiddlewareP4%'
   OR mo_ta ILIKE '%Mo phong ngoai le%';

-- 4D.2. Đảm bảo bảng system_error_log trống sạch (tạm tắt trigger append-only rồi bật lại ngay)
ALTER TABLE system_error_log DISABLE TRIGGER trg_system_error_log_append_only;
DELETE FROM system_error_log;
ALTER TABLE system_error_log ENABLE TRIGGER trg_system_error_log_append_only;


-- ============================================================================
-- PHẦN 4E: RESET DỮ LIỆU TEST GIAI ĐOẠN 5 (CHUỖI NGHIỆP VỤ LÕI 5 PHÒNG BAN)
-- Thuộc Test Case:
--   • TC-5-01: Phòng Đấu thầu (PDT) tạo/cập nhật gói thầu & đóng gói chuyển sang Hồ sơ thi công
--   • TC-5-02: Phòng Thi công (PTC) nhận công trình trúng thầu, phân công nhân sự & lập phiếu vật tư
--   • TC-5-03 & TC-5-04: Duyệt vật tư 2 cấp nối tiếp (PVT duyệt -> 'Chờ Kế toán duyệt' -> PKT duyệt tài chính -> 'Đã duyệt')
--   • TC-5-05: Phòng Nhân sự (PNS) theo dõi danh sách & hoạt động nhân sự công trình
-- ============================================================================

-- 4E.1. Gỡ liên kết và xóa các công trình sinh ra từ việc đóng gói đấu thầu demo/test
UPDATE ho_so_dau_thau
SET trang_thai        = 'Trúng thầu',
    ma_ct_chuyen_giao = NULL,
    nguoi_dong_goi_id = NULL,
    ngay_dong_goi     = NULL
WHERE ma_goi_thau = 'GT2026-01';

UPDATE ho_so_dau_thau
SET trang_thai        = 'Đang chuẩn bị',
    ma_ct_chuyen_giao = NULL,
    nguoi_dong_goi_id = NULL,
    ngay_dong_goi     = NULL
WHERE ma_goi_thau = 'GT2026-02';

DELETE FROM cong_trinh
WHERE ma_ct LIKE 'CT_GT%' OR ma_ct LIKE 'CT_DT%';

DELETE FROM ho_so_dau_thau
WHERE ma_goi_thau NOT IN ('GT2026-01', 'GT2026-02');

-- 4E.2. Xóa các phiếu vật tư demo phát sinh ở Phần 5 (giữ nguyên phiếu nền ban đầu)
DELETE FROM phieu_yeu_cau_vat_tu
WHERE ghi_chu ILIKE '%[P5]%' OR ghi_chu ILIKE '%TestP5%' OR ma_ct LIKE 'CT_GT%' OR ma_ct LIKE 'CT_DT%';

-- 4E.3. Xóa nhật ký hoạt động phát sinh ở Phần 5 và tài khoản Manager PDT mẫu nếu có
DELETE FROM lich_su_email
WHERE nguoi_nhan_id IN (SELECT ma_nd FROM nguoi_dung WHERE ten_dang_nhap IN ('mgr_dauthau', 'mgr_pdt_demo'));

DELETE FROM nhat_ky_he_thong
WHERE hanh_dong IN (
    'TAO_HO_SO_DAU_THAU', 'CAP_NHAT_HO_SO_DAU_THAU', 'DONG_GOI_DAU_THAU',
    'TAO_PHIEU_VAT_TU', 'DUYET_VAT_TU_CHUYEN_KE_TOAN', 'TU_CHOI_PHIEU_VAT_TU',
    'DUYET_TAI_CHINH_VAT_TU', 'TU_CHOI_TAI_CHINH_VAT_TU'
)
   OR nguoi_thuc_hien_id IN (SELECT ma_nd FROM nguoi_dung WHERE ten_dang_nhap IN ('mgr_dauthau', 'mgr_pdt_demo'));

DELETE FROM ho_so_nhan_su
WHERE ma_nd IN (SELECT ma_nd FROM nguoi_dung WHERE ten_dang_nhap IN ('mgr_dauthau', 'mgr_pdt_demo'));

UPDATE nguoi_dung
SET nguoi_tao_id = NULL
WHERE nguoi_tao_id IN (SELECT ma_nd FROM nguoi_dung WHERE ten_dang_nhap IN ('mgr_dauthau', 'mgr_pdt_demo'));

DELETE FROM nguoi_dung
WHERE ten_dang_nhap IN ('mgr_dauthau', 'mgr_pdt_demo');


-- ============================================================================
-- PHẦN 4F: RESET DỮ LIỆU TEST ĐỢT NÂNG CẤP V3 — PHẦN 1 (V007: PHÒNG TC–HC & 15 TÀI KHOẢN CHUẨN)
-- Thuộc Test Case:
--   • TC-V3-1.1: Kiểm tra 6 phòng ban hoạt động chuẩn (BGD, PTCHC, PDT, PTC, PVT, PKT)
--   • TC-V3-1.2: Kiểm tra danh mục vai trò (ten_hien_thi: Admin hệ thống, Giám đốc (Manager), Trưởng phòng, Nhân viên)
--   • TC-V3-1.3: Kiểm tra luồng trạng thái hồ sơ trình Giám đốc duyệt (ma_nd nullable, nguoi_lap_id, vi_tri_viec_lam, vai_tro_de_xuat)
--   • TC-V3-1.4: Kiểm tra dữ liệu mẫu chuẩn 1 Trưởng phòng + 2 Nhân viên cho mỗi phòng ban (15 tài khoản, mật khẩu Stn@123)
-- ============================================================================

-- 4F.1. Xóa các hồ sơ trình duyệt, tài khoản Trưởng phòng PTCHC (để Giám đốc tự tạo duy nhất 1 TP TC-HC-NS khi demo) & tài khoản test tạm
DELETE FROM lich_su_email
WHERE nguoi_nhan_id IN (
    SELECT nd.ma_nd FROM nguoi_dung nd
    LEFT JOIN ho_so_nhan_su hs ON hs.ma_nd = nd.ma_nd
    LEFT JOIN phong_ban pb ON pb.ma_phong_ban = hs.ma_phong_ban
    WHERE nd.ten_dang_nhap IN ('tp_tchc', 'tp_tchc_demo', 'nv_kt_moi_demo', 'tp_dt_moi_demo', 'tp_tchc_moi', 'nv_ketoan_moi')
       OR (pb.ma_code = 'PTCHC' AND nd.ma_vai_tro = 4)
);

DELETE FROM nhat_ky_he_thong
WHERE hanh_dong IN (
    'TAO_TRUONG_PHONG_TCHC', 'TCHC_LAP_HO_SO_TRINH_DUYET',
    'TCHC_GUI_GIAM_DOC_DUYET', 'GIAM_DOC_DUYET_HO_SO_TCHC', 'TCHC_CAP_TAI_KHOAN'
)
   OR nguoi_thuc_hien_id IN (
       SELECT nd.ma_nd FROM nguoi_dung nd
       LEFT JOIN ho_so_nhan_su hs ON hs.ma_nd = nd.ma_nd
       LEFT JOIN phong_ban pb ON pb.ma_phong_ban = hs.ma_phong_ban
       WHERE nd.ten_dang_nhap IN ('tp_tchc', 'tp_tchc_demo', 'nv_kt_moi_demo', 'tp_dt_moi_demo', 'tp_tchc_moi', 'nv_ketoan_moi')
          OR (pb.ma_code = 'PTCHC' AND nd.ma_vai_tro = 4)
   );

UPDATE ho_so_nhan_su
SET nguoi_lap_id = NULL
WHERE nguoi_lap_id IN (
    SELECT nd.ma_nd FROM nguoi_dung nd
    LEFT JOIN ho_so_nhan_su hs ON hs.ma_nd = nd.ma_nd
    LEFT JOIN phong_ban pb ON pb.ma_phong_ban = hs.ma_phong_ban
    WHERE nd.ten_dang_nhap IN ('tp_tchc', 'tp_tchc_demo', 'nv_kt_moi_demo', 'tp_dt_moi_demo', 'tp_tchc_moi', 'nv_ketoan_moi')
       OR (pb.ma_code = 'PTCHC' AND nd.ma_vai_tro = 4)
);

DELETE FROM ho_so_nhan_su
WHERE ma_nhan_vien LIKE 'NV-DEMO%'
   OR ma_nhan_vien LIKE 'NV-TEST%'
   OR ma_nhan_vien LIKE 'NV-TCHC-TEST%'
   OR ma_nhan_vien = 'NV-TCHC-01'
   OR ma_nd IS NULL
   OR trang_thai_duyet IN ('Chờ Giám đốc duyệt', 'Đã duyệt - Chờ cấp TK', 'Đã cấp tài khoản')
   OR ma_nd IN (
       SELECT nd.ma_nd FROM nguoi_dung nd
       LEFT JOIN ho_so_nhan_su hs ON hs.ma_nd = nd.ma_nd
       LEFT JOIN phong_ban pb ON pb.ma_phong_ban = hs.ma_phong_ban
       WHERE nd.ten_dang_nhap IN ('tp_tchc', 'tp_tchc_demo', 'nv_kt_moi_demo', 'tp_dt_moi_demo', 'tp_tchc_moi', 'nv_ketoan_moi')
          OR (pb.ma_code = 'PTCHC' AND nd.ma_vai_tro = 4)
   );

UPDATE nguoi_dung
SET nguoi_tao_id = NULL
WHERE nguoi_tao_id IN (
    SELECT ma_nd FROM nguoi_dung
    WHERE ten_dang_nhap IN ('tp_tchc', 'tp_tchc_demo', 'nv_kt_moi_demo', 'tp_dt_moi_demo', 'tp_tchc_moi', 'nv_ketoan_moi')
);

DELETE FROM nguoi_dung
WHERE ten_dang_nhap IN ('tp_tchc', 'tp_tchc_demo', 'nv_kt_moi_demo', 'tp_dt_moi_demo', 'tp_tchc_moi', 'nv_ketoan_moi')
   OR ma_nd IN (
       SELECT nd.ma_nd FROM nguoi_dung nd
       JOIN ho_so_nhan_su hs ON hs.ma_nd = nd.ma_nd
       JOIN phong_ban pb ON pb.ma_phong_ban = hs.ma_phong_ban
       WHERE pb.ma_code = 'PTCHC' AND nd.ma_vai_tro = 4
   );

-- 4F.2. Bảo đảm 7 đơn vị hoạt động chuẩn (PTCHC & PNS là 2 phòng ban RIÊNG BIỆT) và dọn phòng ban test thừa
UPDATE phong_ban
SET ten_phong_ban = 'Phòng Tổ chức – Hành chính',
    mo_ta         = 'Phòng Tổ chức – Hành chính (riêng biệt với Phòng Nhân sự): Trưởng phòng phụ trách hành chính, lập hồ sơ nhân sự (lý lịch) trình Giám đốc duyệt; bộ phận hành chính quản lý cấp email công ty cho các tài khoản',
    trang_thai    = 'Hoạt động'
WHERE ma_code = 'PTCHC';

UPDATE phong_ban
SET ten_phong_ban = 'Phòng Nhân sự',
    mo_ta         = 'Phòng Nhân sự (có sẵn): xem trạng thái Giám đốc phê duyệt hồ sơ, tạo tài khoản người dùng, gán vai trò/chức năng theo vị trí việc làm, gửi thông tin cho nhân sự và quản lý danh sách nhân sự công ty',
    trang_thai    = 'Hoạt động'
WHERE ma_code = 'PNS';

UPDATE phong_ban SET trang_thai = 'Hoạt động'
WHERE ma_code IN ('BGD', 'PDT', 'PTC', 'PVT', 'PKT');

DELETE FROM phong_ban
WHERE ma_code NOT IN ('BGD', 'PTCHC', 'PNS', 'PDT', 'PTC', 'PVT', 'PKT')
  AND NOT EXISTS (SELECT 1 FROM ho_so_nhan_su hs WHERE hs.ma_phong_ban = phong_ban.ma_phong_ban);

-- 4F.3. Khôi phục 17 tài khoản mẫu chuẩn V007 (2 NV PTCHC + 5 phòng [PNS, PDT, PTC, PVT, PKT] x [1 TP + 2 NV]; 1 TP PTCHC do Giám đốc tự tạo)
UPDATE nguoi_dung
SET trang_thai      = 'Hoạt động',
    phien_ban_phien = 1,
    mat_khau        = 'PBKDF2$100000$U1ROX1YwMDdfU0FMVF8xNg==$bwpa7sgTiygbwWIaDtfGVfi06ELnZZvSiHnBX6YFYts='
WHERE ten_dang_nhap IN (
    'nv_tchc1', 'nv_tchc2',
    'tp_nhansu', 'nv_nhansu1', 'nv_nhansu2',
    'tp_dauthau', 'nv_dauthau1', 'nv_dauthau2',
    'tp_thicong', 'nv_thicong1', 'nv_thicong2',
    'tp_vattu', 'nv_vattu1', 'nv_vattu2',
    'tp_ketoan', 'nv_ketoan1', 'nv_ketoan2'
);

UPDATE ho_so_nhan_su
SET trang_thai       = 'Đang làm việc',
    trang_thai_duyet = 'Chính thức',
    ly_do_tu_choi    = NULL
WHERE ma_nhan_vien IN (
    'NV-TCHC-02', 'NV-TCHC-03',
    'NV-PNS-01',  'NV-PNS-02',  'NV-PNS-03',
    'NV-PDT-01',  'NV-PDT-02',  'NV-PDT-03',
    'NV-PTC-01',  'NV-PTC-02',  'NV-PTC-03',
    'NV-PVT-01',  'NV-PVT-02',  'NV-PVT-03',
    'NV-PKT-01',  'NV-PKT-02',  'NV-PKT-03'
);

-- 4F.4. Bảo đảm công trình nền CT01 do Trưởng phòng Thi công mẫu (tp_thicong) phụ trách và 2 Nhân viên Thi công đang được phân công vào CT01
UPDATE cong_trinh
SET nguoi_quan_ly_id = (SELECT ma_nd FROM nguoi_dung WHERE ten_dang_nhap = 'tp_thicong' LIMIT 1)
WHERE ma_ct = 'CT01'
  AND EXISTS (SELECT 1 FROM nguoi_dung WHERE ten_dang_nhap = 'tp_thicong');

INSERT INTO phan_cong_cong_trinh (ma_ct, ma_nd, vai_tro_trong_ct, trang_thai, nguoi_phan_cong_id)
SELECT 'CT01', nd.ma_nd,
       CASE WHEN nd.ten_dang_nhap = 'nv_thicong1' THEN 'Kỹ sư Thi công chính' ELSE 'Kỹ sư Giám sát hiện trường' END,
       'Đang tham gia',
       (SELECT ma_nd FROM nguoi_dung WHERE ten_dang_nhap = 'tp_thicong' LIMIT 1)
FROM nguoi_dung nd
WHERE nd.ten_dang_nhap IN ('nv_thicong1', 'nv_thicong2')
  AND EXISTS (SELECT 1 FROM cong_trinh WHERE ma_ct = 'CT01')
  AND NOT EXISTS (
      SELECT 1 FROM phan_cong_cong_trinh pc
      WHERE pc.ma_ct = 'CT01' AND pc.ma_nd = nd.ma_nd AND pc.trang_thai = 'Đang tham gia'
  );


-- ============================================================================
-- PHẦN 5: ĐỒNG BỘ LẠI BỘ ĐẾM ID (SEQUENCE) & XÁC NHẬN TRẠNG THÁI SẠCH TRƯỚC DEMO
-- ============================================================================

SELECT setval(pg_get_serial_sequence('vai_tro', 'ma_vai_tro'), COALESCE((SELECT MAX(ma_vai_tro) FROM vai_tro), 6), true);
SELECT setval(pg_get_serial_sequence('phong_ban', 'ma_phong_ban'), COALESCE((SELECT MAX(ma_phong_ban) FROM phong_ban), 1), true);
SELECT setval(pg_get_serial_sequence('nguoi_dung', 'ma_nd'), COALESCE((SELECT MAX(ma_nd) FROM nguoi_dung), 1), true);
SELECT setval(pg_get_serial_sequence('ho_so_nhan_su', 'ma_hs'), COALESCE((SELECT MAX(ma_hs) FROM ho_so_nhan_su), 1), true);
SELECT setval(pg_get_serial_sequence('password_reset_token', 'ma_token'), COALESCE((SELECT MAX(ma_token) FROM password_reset_token), 1), false);
SELECT setval(pg_get_serial_sequence('system_error_log', 'ma_loi'), COALESCE((SELECT MAX(ma_loi) FROM system_error_log), 1), false);

COMMIT;

-- ============================================================================
-- BẢNG KIỂM TRA NHANH SAU KHI RESET (Hiển thị ngay ở Data Output của pgAdmin 4)
-- Kỳ vọng:
--   • so_vai_tro_chuan = 4         (1=Admin hệ thống, 4=Trưởng phòng, 5=Nhân viên, 6=Giám đốc (Manager))
--   • so_phong_ban_hoat_dong = 7   (BGD, PTCHC, PNS, PDT, PTC, PVT, PKT — PTCHC & PNS tách riêng!)
--   • so_tai_khoan_chuan_v007 = 17 (2 NV PTCHC + 5 phòng [PNS, PDT, PTC, PVT, PKT] x [1 TP + 2 NV], mật khẩu Stn@123)
--   • so_giam_doc_co_dinh = 0      (sẵn sàng demo SystemAdmin khởi tạo 1 Giám đốc duy nhất)
--   • so_tp_tchc = 0               (sẵn sàng demo Giám đốc khởi tạo 1 Trưởng phòng Tổ chức – Hành chính duy nhất)
--   • so_reset_token = 0
--   • so_error_log = 0
--   • so_ho_so_chua_duyet = 0      (toàn bộ hồ sơ nền & V007 ở trạng thái 'Chính thức')
--   • so_migration = 7             (V001 -> V007)
-- ============================================================================
SELECT
    (SELECT COUNT(*) FROM vai_tro)                                              AS so_vai_tro_chuan,
    (SELECT COUNT(*) FROM phong_ban WHERE trang_thai = 'Hoạt động')             AS so_phong_ban_hoat_dong,
    (SELECT COUNT(*) FROM nguoi_dung WHERE ten_dang_nhap IN (
        'nv_tchc1', 'nv_tchc2',
        'tp_nhansu', 'nv_nhansu1', 'nv_nhansu2',
        'tp_dauthau', 'nv_dauthau1', 'nv_dauthau2',
        'tp_thicong', 'nv_thicong1', 'nv_thicong2',
        'tp_vattu', 'nv_vattu1', 'nv_vattu2',
        'tp_ketoan', 'nv_ketoan1', 'nv_ketoan2'
    ))                                                                          AS so_tai_khoan_chuan_v007,
    (SELECT COUNT(*) FROM nguoi_dung WHERE la_tai_khoan_co_dinh = TRUE)         AS so_giam_doc_co_dinh,
    (SELECT COUNT(*) FROM nguoi_dung nd
        JOIN ho_so_nhan_su hs ON hs.ma_nd = nd.ma_nd
        JOIN phong_ban pb ON pb.ma_phong_ban = hs.ma_phong_ban
        WHERE pb.ma_code = 'PTCHC' AND nd.ma_vai_tro = 4 AND nd.trang_thai = 'Hoạt động') AS so_tp_tchc,
    (SELECT COUNT(*) FROM password_reset_token)                                 AS so_reset_token,
    (SELECT COUNT(*) FROM system_error_log)                                     AS so_error_log,
    (SELECT COUNT(*) FROM ho_so_nhan_su WHERE trang_thai_duyet <> 'Chính thức') AS so_ho_so_chua_duyet,
    (SELECT COUNT(*) FROM schema_migrations)                                    AS so_migration;
