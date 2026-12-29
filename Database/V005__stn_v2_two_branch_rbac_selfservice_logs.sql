-- ============================================================================
-- V005 — NÂNG CẤP STN V2 (MỤC 1.1 PLAN HIỆN TẠI)
--   1. Quản lý lịch sử phiên bản migration (bảng schema_migrations)
--   2. Chuẩn hóa danh mục vai trò theo 2 nhánh độc lập:
--        - Nhánh Kỹ thuật (KyThuat):  SystemAdmin (ma_vai_tro = 1)
--        - Nhánh Nghiệp vụ (NghiepVu): Manager (4), NhanVien (5), GiamDoc (6)
--      + Cờ bảo vệ tài khoản cố định (nguoi_dung.la_tai_khoan_co_dinh)
--      + Trigger PostgreSQL chặn xóa/khóa/thu hồi/hạ vai trò tài khoản cố định
--   3. Mở rộng ho_so_nhan_su cho luồng tự khai (Nháp -> Chờ duyệt -> Chính thức / Từ chối)
--      + ly_do_tu_choi, duong_dan_cv, nguoi_duyet_id, ngay_duyet
--   4. Tạo bảng system_error_log (append-only, có Trigger chặn UPDATE/DELETE)
--   5. Tạo bảng password_reset_token (Quên mật khẩu qua Email có hạn & trạng thái sử dụng)
-- Chạy an toàn nhiều lần (Idempotent), không làm mất dữ liệu hiện có.
-- Hướng dẫn: Chạy trên database STN_QLCongTrinh sau V004.
-- ============================================================================

BEGIN;

-- ============================================================================
-- 0. BẢNG THEO DÕI PHIÊN BẢN MIGRATION (schema_migrations)
-- ============================================================================
CREATE TABLE IF NOT EXISTS schema_migrations (
    version         VARCHAR(20) PRIMARY KEY,
    script_name     VARCHAR(150) NOT NULL,
    description     VARCHAR(255) NOT NULL,
    applied_at      TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

INSERT INTO schema_migrations (version, script_name, description) VALUES
    ('V001', 'V001__init_base_schema.sql', 'Khởi tạo 8 bảng gốc, Trigger tiến độ 100%, Function thống kê và dữ liệu nền'),
    ('V002', 'V002__phase1_user_hr_audit.sql', 'Mở rộng Phòng ban, Hồ sơ nhân sự, Trạng thái TK, Audit Log và Lịch sử Email'),
    ('V003', 'V003__stn_dot1_authority_scope.sql', 'STN Đợt 1 (Nhóm A): Tách hồ sơ/tài khoản (ma_nd nullable) và phạm vi quản lý dự án'),
    ('V004', 'V004__stn_dot1_session_retry_history.sql', 'STN Đợt 1 (Nhóm B): phien_ban_phien (AC-07), lịch sử phân công nhiều dòng và Retry Email (AC-08)')
ON CONFLICT (version) DO NOTHING;

-- ============================================================================
-- 1. CHUẨN HÓA DANH MỤC VAI TRÒ 2 NHÁNH ĐỘC LẬP & CỜ BẢO VỆ TÀI KHOẢN CỐ ĐỊNH
-- ============================================================================

-- 1a. Thêm cột nhánh quyền vào vai_tro ('KyThuat' | 'NghiepVu')
ALTER TABLE vai_tro
    ADD COLUMN IF NOT EXISTS nhanh_quyen VARCHAR(20) NOT NULL DEFAULT 'NghiepVu';

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conrelid = 'vai_tro'::regclass AND conname = 'chk_vai_tro_nhanh_quyen'
    ) THEN
        ALTER TABLE vai_tro
            ADD CONSTRAINT chk_vai_tro_nhanh_quyen CHECK (nhanh_quyen IN ('KyThuat', 'NghiepVu'));
    END IF;
END $$;

-- 1b. Chuẩn hóa tên & mô tả 4 vai trò lõi của mô hình 2 nhánh độc lập
--     - Giữ ma_vai_tro = 1 cho SystemAdmin (Nhánh Kỹ thuật)
--     - Giữ ma_vai_tro = 4 cho Manager (Nhánh Nghiệp vụ)
--     - Giữ ma_vai_tro = 5 cho NhanVien (Nhánh Nghiệp vụ)
--     - Tạo ma_vai_tro = 6 cho GiamDoc (Nhánh Nghiệp vụ — quản lý cao nhất công ty)
UPDATE vai_tro
SET ten_vai_tro = 'SystemAdmin',
    nhanh_quyen = 'KyThuat',
    mo_ta = 'Quản trị kỹ thuật hệ thống — đứng ngoài sơ đồ tổ chức, chỉ khởi tạo Giám đốc và xem Log kỹ thuật'
WHERE ma_vai_tro = 1;

UPDATE vai_tro
SET ten_vai_tro = 'Manager',
    nhanh_quyen = 'NghiepVu',
    mo_ta = 'Trưởng phòng / Manager — quản lý nhân sự, duyệt hồ sơ và nghiệp vụ trong phạm vi phòng ban'
WHERE ma_vai_tro = 4;

UPDATE vai_tro
SET ten_vai_tro = 'NhanVien',
    nhanh_quyen = 'NghiepVu',
    mo_ta = 'Nhân viên nội bộ thuộc 5 phòng ban — thao tác theo phòng ban và gói thầu/công trình được giao'
WHERE ma_vai_tro = 5;

INSERT INTO vai_tro (ma_vai_tro, ten_vai_tro, nhanh_quyen, mo_ta)
VALUES (
    6,
    'GiamDoc',
    'NghiepVu',
    'Giám đốc công ty — quản lý nghiệp vụ cao nhất, tài khoản cố định không thể bị SystemAdmin thu hồi'
)
ON CONFLICT (ma_vai_tro) DO UPDATE
SET ten_vai_tro = EXCLUDED.ten_vai_tro,
    nhanh_quyen = EXCLUDED.nhanh_quyen,
    mo_ta = EXCLUDED.mo_ta;

-- 1c. Chuyển các tài khoản cũ đang mang vai trò phòng ban (2 = PhongThiCong, 3 = PhongVatTu) về NhanVien (5)
--     (Phòng ban thực tế của họ vẫn giữ nguyên trong ho_so_nhan_su.ma_phong_ban: PTC=3, PVT=4)
UPDATE nguoi_dung
SET ma_vai_tro = 5
WHERE ma_vai_tro IN (2, 3)
   OR ma_vai_tro IN (SELECT ma_vai_tro FROM vai_tro WHERE ten_vai_tro IN ('PhongThiCong', 'PhongVatTu', 'User'));

-- Xóa các vai trò cũ không còn sử dụng nếu đã hết tài khoản tham chiếu
DELETE FROM vai_tro
WHERE (ma_vai_tro IN (2, 3) OR ten_vai_tro IN ('PhongThiCong', 'PhongVatTu', 'User'))
  AND NOT EXISTS (SELECT 1 FROM nguoi_dung nd WHERE nd.ma_vai_tro = vai_tro.ma_vai_tro);

-- Đồng bộ sequence vai_tro_ma_vai_tro_seq tránh đụng ID khi insert sau này
SELECT setval(pg_get_serial_sequence('vai_tro', 'ma_vai_tro'), COALESCE((SELECT MAX(ma_vai_tro) FROM vai_tro), 6), true);

-- 1d. Bổ sung cờ bảo vệ tài khoản cố định (dành cho Giám đốc khởi tạo ban đầu) trên nguoi_dung
ALTER TABLE nguoi_dung
    ADD COLUMN IF NOT EXISTS la_tai_khoan_co_dinh BOOLEAN NOT NULL DEFAULT FALSE;

-- Chỉ cho phép tối đa 1 tài khoản cố định trên mỗi vai trò (đảm bảo duy nhất 1 Giám đốc khởi tạo cố định)
CREATE UNIQUE INDEX IF NOT EXISTS uq_nguoi_dung_tai_khoan_co_dinh_vai_tro
    ON nguoi_dung (ma_vai_tro)
    WHERE la_tai_khoan_co_dinh = TRUE;

-- 1e. Trigger PostgreSQL bảo vệ tuyệt đối tài khoản cố định (GiamDoc):
--     Chặn mọi lệnh DELETE, khóa/thu hồi trạng thái, đổi vai trò hoặc gỡ cờ bảo vệ
CREATE OR REPLACE FUNCTION fn_bao_ve_tai_khoan_co_dinh()
RETURNS TRIGGER AS $$
BEGIN
    IF TG_OP = 'DELETE' THEN
        IF OLD.la_tai_khoan_co_dinh = TRUE THEN
            RAISE EXCEPTION 'Không thể xóa tài khoản cố định (%) khỏi hệ thống.', OLD.ten_dang_nhap
                USING ERRCODE = 'P0001';
        END IF;
        RETURN OLD;
    END IF;

    IF TG_OP = 'UPDATE' AND OLD.la_tai_khoan_co_dinh = TRUE THEN
        IF NEW.la_tai_khoan_co_dinh = FALSE THEN
            RAISE EXCEPTION 'Không thể gỡ cờ bảo vệ của tài khoản cố định (%).', OLD.ten_dang_nhap
                USING ERRCODE = 'P0001';
        END IF;
        IF NEW.trang_thai <> 'Hoạt động' THEN
            RAISE EXCEPTION 'Không thể khóa hoặc thu hồi tài khoản cố định (%).', OLD.ten_dang_nhap
                USING ERRCODE = 'P0001';
        END IF;
        IF NEW.ma_vai_tro <> OLD.ma_vai_tro THEN
            RAISE EXCEPTION 'Không thể thay đổi hoặc hạ vai trò của tài khoản cố định (%).', OLD.ten_dang_nhap
                USING ERRCODE = 'P0001';
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_bao_ve_tai_khoan_co_dinh ON nguoi_dung;
CREATE TRIGGER trg_bao_ve_tai_khoan_co_dinh
    BEFORE UPDATE OR DELETE ON nguoi_dung
    FOR EACH ROW
    EXECUTE FUNCTION fn_bao_ve_tai_khoan_co_dinh();

-- ============================================================================
-- 2. MỞ RỘNG BẢNG ho_so_nhan_su CHO LUỒNG TỰ KHAI (Nháp -> Chờ duyệt -> Chính thức / Từ chối)
-- ============================================================================
ALTER TABLE ho_so_nhan_su
    ADD COLUMN IF NOT EXISTS trang_thai_duyet VARCHAR(30) NOT NULL DEFAULT 'Nháp',
    ADD COLUMN IF NOT EXISTS ly_do_tu_choi    TEXT,
    ADD COLUMN IF NOT EXISTS duong_dan_cv     VARCHAR(500),
    ADD COLUMN IF NOT EXISTS nguoi_duyet_id   INT REFERENCES nguoi_dung(ma_nd) ON DELETE SET NULL,
    ADD COLUMN IF NOT EXISTS ngay_duyet       TIMESTAMP;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conrelid = 'ho_so_nhan_su'::regclass AND conname = 'chk_ho_so_trang_thai_duyet'
    ) THEN
        ALTER TABLE ho_so_nhan_su
            ADD CONSTRAINT chk_ho_so_trang_thai_duyet
            CHECK (trang_thai_duyet IN ('Nháp', 'Chờ duyệt', 'Chính thức', 'Từ chối'));
    END IF;
END $$;

-- Dữ liệu nhân sự hiện có từ trước khi nâng cấp V005 được đánh dấu 'Chính thức' để không bị khóa màn hình trống
UPDATE ho_so_nhan_su
SET trang_thai_duyet = 'Chính thức',
    ngay_duyet = COALESCE(ngay_duyet, CURRENT_TIMESTAMP)
WHERE trang_thai_duyet = 'Nháp'
  AND ma_nd IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM schema_migrations WHERE version = 'V005');

CREATE INDEX IF NOT EXISTS idx_ho_so_nhan_su_trang_thai_duyet
    ON ho_so_nhan_su (trang_thai_duyet);

-- ============================================================================
-- 3. TẠO BẢNG system_error_log (CHỈ GHI/ĐỌC - APPEND-ONLY CHO SystemAdmin)
-- ============================================================================
CREATE TABLE IF NOT EXISTS system_error_log (
    ma_loi          BIGSERIAL PRIMARY KEY,
    muc_do          VARCHAR(20) NOT NULL DEFAULT 'Error'
                        CHECK (muc_do IN ('Warning', 'Error', 'Critical')),
    nguon_loi       VARCHAR(200),
    duong_dan_api   VARCHAR(300),
    ma_trang_thai   INT,
    thong_diep_loi  TEXT NOT NULL,
    stack_trace     TEXT,
    nguoi_dung_id   INT REFERENCES nguoi_dung(ma_nd) ON DELETE SET NULL,
    ip_address      VARCHAR(64),
    thoi_gian       TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE INDEX IF NOT EXISTS idx_system_error_log_thoi_gian
    ON system_error_log (thoi_gian DESC);

CREATE INDEX IF NOT EXISTS idx_system_error_log_muc_do
    ON system_error_log (muc_do);

-- Trigger bảo vệ append-only: cấm UPDATE hoặc DELETE trên system_error_log
CREATE OR REPLACE FUNCTION fn_chong_sua_xoa_error_log()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'Bảng system_error_log chỉ hỗ trợ ghi mới và đọc (append-only), không cho phép %.', TG_OP
        USING ERRCODE = 'P0001';
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_system_error_log_append_only ON system_error_log;
CREATE TRIGGER trg_system_error_log_append_only
    BEFORE UPDATE OR DELETE ON system_error_log
    FOR EACH ROW
    EXECUTE FUNCTION fn_chong_sua_xoa_error_log();

-- ============================================================================
-- 4. TẠO BẢNG password_reset_token (QUÊN MẬT KHẨU QUA EMAIL)
-- ============================================================================
CREATE TABLE IF NOT EXISTS password_reset_token (
    ma_token        BIGSERIAL PRIMARY KEY,
    ma_nd           INT NOT NULL REFERENCES nguoi_dung(ma_nd) ON DELETE CASCADE,
    token_hash      VARCHAR(255) NOT NULL UNIQUE,
    email_nhan      VARCHAR(150) NOT NULL,
    ngay_tao        TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ngay_het_han    TIMESTAMP NOT NULL,
    da_su_dung      BOOLEAN NOT NULL DEFAULT FALSE,
    ngay_su_dung    TIMESTAMP,
    ip_yeu_cau      VARCHAR(64),
    CONSTRAINT chk_reset_token_han_hop_le CHECK (ngay_het_han > ngay_tao),
    CONSTRAINT chk_reset_token_ngay_su_dung CHECK (da_su_dung = FALSE OR ngay_su_dung IS NOT NULL)
);

CREATE INDEX IF NOT EXISTS idx_password_reset_token_ma_nd
    ON password_reset_token (ma_nd, da_su_dung, ngay_het_han);

-- Mở rộng loại email hợp lệ trên lich_su_email để hỗ trợ QUEN_MAT_KHAU & DUYET_HO_SO
ALTER TABLE lich_su_email
    DROP CONSTRAINT IF EXISTS lich_su_email_loai_email_check;

ALTER TABLE lich_su_email
    ADD CONSTRAINT lich_su_email_loai_email_check
    CHECK (loai_email IN ('CAP_TAI_KHOAN', 'PHAN_CONG_DU_AN', 'THU_HOI_QUYEN', 'QUEN_MAT_KHAU', 'DUYET_HO_SO', 'KHAC'));

-- Ghi nhận phiên bản V005 đã áp dụng thành công
INSERT INTO schema_migrations (version, script_name, description)
VALUES ('V005', 'V005__stn_v2_two_branch_rbac_selfservice_logs.sql', 'STN V2 Mục 1.1: Vai trò 2 nhánh, bảo vệ Giám đốc cố định, hồ sơ tự khai, system_error_log & password_reset_token')
ON CONFLICT (version) DO NOTHING;

COMMIT;

-- ============================================================================
-- KIỂM TRA NHANH SAU KHI CHẠY V005
-- ============================================================================
SELECT version, script_name, applied_at FROM schema_migrations ORDER BY version;
SELECT ma_vai_tro, ten_vai_tro, nhanh_quyen, mo_ta FROM vai_tro ORDER BY ma_vai_tro;
SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' ORDER BY table_name;
