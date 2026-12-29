-- ============================================================================
-- STN ĐỢT 1 — MIGRATION NHÓM A (THẨM QUYỀN & PHẠM VI THEO ĐẶC TẢ BA)
-- Chạy an toàn nhiều lần (Idempotent), không làm mất dữ liệu hiện có.
-- Hướng dẫn: Mở pgAdmin 4 -> kết nối DB STN_QLCongTrinh -> chạy file này.
-- ============================================================================

BEGIN;

-- 1. FR-03 & FR-02: Cho phép ho_so_nhan_su tồn tại trước khi Admin cấp tài khoản đăng nhập (ma_nd có thể NULL)
--    Lưu ý: Ràng buộc UNIQUE(ma_nd) trong PostgreSQL vẫn cho phép nhiều dòng NULL,
--    đồng thời đảm bảo khi đã cấp tài khoản (ma_nd IS NOT NULL) thì vẫn là quan hệ 1-1 chặt chẽ.
ALTER TABLE ho_so_nhan_su
    ALTER COLUMN ma_nd DROP NOT NULL;

-- 2. FR-04, FR-05 & AC-05: Bổ sung cột nguoi_quan_ly_id trên cong_trinh
--    Admin chỉ định Manager phụ trách dự án khi khởi tạo/cập nhật dự án -> xác định phạm vi phân công của Manager.
ALTER TABLE cong_trinh
    ADD COLUMN IF NOT EXISTS nguoi_quan_ly_id INT REFERENCES nguoi_dung(ma_nd) ON DELETE SET NULL;

CREATE INDEX IF NOT EXISTS idx_cong_trinh_nguoi_quan_ly
    ON cong_trinh(nguoi_quan_ly_id);

-- 3. Khởi tạo dữ liệu phạm vi mẫu để kiểm thử ngay AC-05:
--    - Gán CT01 cho tài khoản manager_hr quản lý (trong phạm vi của Manager)
--    - Để trống CT02 (nguoi_quan_ly_id IS NULL -> chỉ Admin quản lý, ngoài phạm vi của Manager)
UPDATE cong_trinh
SET nguoi_quan_ly_id = (SELECT ma_nd FROM nguoi_dung WHERE ten_dang_nhap = 'manager_hr' LIMIT 1)
WHERE ma_ct = 'CT01' AND nguoi_quan_ly_id IS NULL;

COMMIT;

-- Kiểm tra nhanh sau khi chạy migration:
SELECT ma_ct, ten_cong_trinh, nguoi_quan_ly_id FROM cong_trinh ORDER BY ma_ct;
SELECT column_name, is_nullable FROM information_schema.columns
WHERE table_name = 'ho_so_nhan_su' AND column_name = 'ma_nd';
