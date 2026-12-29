-- ============================================================================
-- STN ĐỢT 1 — MIGRATION NHÓM B (AC-07, AC-08, LỊCH SỬ PHÂN CÔNG NHIỀU DÒNG)
-- Chạy an toàn nhiều lần (Idempotent), không làm mất dữ liệu hiện có.
-- Hướng dẫn: Chạy trên database STN_QLCongTrinh sau stn_ThamQuyen_migration.sql.
-- ============================================================================

BEGIN;

-- 1. B1 (AC-07): Quản lý phiên bản phiên đăng nhập (Security Stamp / Session Version)
--    Khi Admin khóa, thu hồi hoặc đổi vai trò tài khoản -> tăng phien_ban_phien lên +1
--    -> Mọi phiên đang mở trên Web/API bị đá văng tức thì ở request tiếp theo.
ALTER TABLE nguoi_dung
    ADD COLUMN IF NOT EXISTS phien_ban_phien INT NOT NULL DEFAULT 1;

-- 2. B3 (Mục 4 & AC-04, AC-06): Đổi khóa chính phan_cong_cong_trinh sang ma_phan_cong SERIAL
--    để lưu đủ lịch sử nhiều đợt cấp/thu hồi trên cùng 1 dự án, không ghi đè bản ghi cũ.
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM information_schema.columns
        WHERE table_name = 'phan_cong_cong_trinh'
          AND column_name = 'ma_phan_cong'
    ) THEN
        ALTER TABLE phan_cong_cong_trinh
            DROP CONSTRAINT IF EXISTS phan_cong_cong_trinh_pkey;

        ALTER TABLE phan_cong_cong_trinh
            ADD COLUMN ma_phan_cong SERIAL PRIMARY KEY;
    END IF;
END $$;

ALTER TABLE phan_cong_cong_trinh
    ADD COLUMN IF NOT EXISTS ngay_cap TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ADD COLUMN IF NOT EXISTS nguoi_thu_hoi_id INT REFERENCES nguoi_dung(ma_nd) ON DELETE SET NULL;

-- Partial Unique Index: Mỗi (ma_ct, ma_nd) chỉ có TỐI ĐA 1 bản ghi đang ở trạng thái 'Đang tham gia' (AC-04),
-- nhưng cho phép lưu vô hạn bản ghi lịch sử ở trạng thái 'Đã thu hồi'!
CREATE UNIQUE INDEX IF NOT EXISTS uq_phan_cong_dang_tham_gia
    ON phan_cong_cong_trinh (ma_ct, ma_nd)
    WHERE trang_thai = 'Đang tham gia';

CREATE INDEX IF NOT EXISTS idx_phan_cong_ct_trang_thai
    ON phan_cong_cong_trinh (ma_ct, trang_thai);

-- 3. B2 (AC-08): Hỗ trợ theo dõi & Gửi lại (Retry) email lỗi trên cùng bản ghi nghiệp vụ
ALTER TABLE lich_su_email
    ADD COLUMN IF NOT EXISTS ma_phan_cong INT REFERENCES phan_cong_cong_trinh(ma_phan_cong) ON DELETE SET NULL,
    ADD COLUMN IF NOT EXISTS ma_ct VARCHAR(20),
    ADD COLUMN IF NOT EXISTS noi_dung_html TEXT,
    ADD COLUMN IF NOT EXISTS so_lan_gui INT NOT NULL DEFAULT 1,
    ADD COLUMN IF NOT EXISTS lan_thu_lai_cuoi TIMESTAMP,
    ADD COLUMN IF NOT EXISTS nguoi_thu_lai_id INT REFERENCES nguoi_dung(ma_nd) ON DELETE SET NULL;

CREATE INDEX IF NOT EXISTS idx_lich_su_email_phan_cong
    ON lich_su_email (ma_phan_cong);

COMMIT;

-- Kiểm tra nhanh sau khi chạy migration Nhóm B:
SELECT column_name, data_type, is_nullable
FROM information_schema.columns
WHERE (table_name = 'nguoi_dung' AND column_name = 'phien_ban_phien')
   OR (table_name = 'phan_cong_cong_trinh' AND column_name IN ('ma_phan_cong', 'ngay_cap', 'nguoi_thu_hoi_id'))
   OR (table_name = 'lich_su_email' AND column_name IN ('ma_phan_cong', 'ma_ct', 'so_lan_gui', 'lan_thu_lai_cuoi'))
ORDER BY table_name, column_name;
