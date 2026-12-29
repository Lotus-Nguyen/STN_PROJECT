-- ============================================================================
-- MIGRATION V006: PHẦN 5 — CHUỖI NGHIỆP VỤ LÕI 5 PHÒNG BAN (MỨC KHUNG)
-- Database áp dụng: STN_QLCongTrinh (idempotent — chạy lại an toàn)
-- Nội dung:
--   1. Tạo bảng ho_so_dau_thau (Phòng Đấu thầu quản lý gói thầu & đóng gói chuyển sang Thi công)
--   2. Bổ sung cong_trinh.ma_goi_thau để truy vết nguồn gốc công trình từ gói thầu trúng thầu
--   3. Mở rộng phieu_yeu_cau_vat_tu hỗ trợ luồng duyệt 2 cấp nối tiếp:
--        Thi công lập ('Chờ duyệt') -> Phòng Vật tư duyệt ('Chờ Kế toán duyệt') -> Phòng Kế toán duyệt tài chính ('Đã duyệt')
--   4. Ghi nhận lịch sử Migration V006 vào schema_migrations
-- ============================================================================

BEGIN;

-- 1. Bảng Hồ sơ đấu thầu (Mức khung — chưa đi sâu chi tiết sheet BOQ/Excel chờ khảo sát STN)
CREATE TABLE IF NOT EXISTS ho_so_dau_thau (
    ma_goi_thau              VARCHAR(30) PRIMARY KEY,
    ten_goi_thau             VARCHAR(250) NOT NULL,
    chu_dau_tu               VARCHAR(150) NOT NULL,
    dia_diem                 VARCHAR(255),
    gia_du_thau              NUMERIC(18,2) NOT NULL CHECK (gia_du_thau > 0),
    ngay_mo_thau             DATE NOT NULL DEFAULT CURRENT_DATE,
    ngay_nop_ho_so           DATE,
    ngay_khoi_cong_du_kien   DATE,
    ngay_hoan_thanh_du_kien  DATE,
    thoi_gian_thuc_hien      VARCHAR(100),
    muc_tieu                 TEXT,
    tom_luoc                 TEXT,
    trang_thai               VARCHAR(40) NOT NULL DEFAULT 'Đang chuẩn bị'
                             CHECK (trang_thai IN ('Đang chuẩn bị', 'Đã nộp thầu', 'Trúng thầu', 'Trượt thầu', 'Đã chuyển thi công')),
    nguoi_tao_id             INT REFERENCES nguoi_dung(ma_nd) ON DELETE SET NULL,
    ngay_tao                 TIMESTAMP WITHOUT TIME ZONE NOT NULL DEFAULT CURRENT_TIMESTAMP,
    nguoi_dong_goi_id        INT REFERENCES nguoi_dung(ma_nd) ON DELETE SET NULL,
    ngay_dong_goi            TIMESTAMP WITHOUT TIME ZONE,
    ma_ct_chuyen_giao        VARCHAR(20) REFERENCES cong_trinh(ma_ct) ON DELETE SET NULL,
    ghi_chu                  TEXT
);

CREATE INDEX IF NOT EXISTS idx_ho_so_dau_thau_trang_thai
    ON ho_so_dau_thau (trang_thai);

-- 2. Liên kết ngược từ cong_trinh về gói thầu trúng thầu (nếu khởi tạo từ đóng gói đấu thầu)
ALTER TABLE cong_trinh
    ADD COLUMN IF NOT EXISTS ma_goi_thau VARCHAR(30) REFERENCES ho_so_dau_thau(ma_goi_thau) ON DELETE SET NULL;

CREATE INDEX IF NOT EXISTS idx_cong_trinh_ma_goi_thau
    ON cong_trinh (ma_goi_thau);

-- 3. Mở rộng bảng phieu_yeu_cau_vat_tu cho quy trình duyệt 2 cấp (PVT -> PKT)
ALTER TABLE phieu_yeu_cau_vat_tu
    DROP CONSTRAINT IF EXISTS phieu_yeu_cau_vat_tu_trang_thai_duyet_check;

ALTER TABLE phieu_yeu_cau_vat_tu
    ADD CONSTRAINT phieu_yeu_cau_vat_tu_trang_thai_duyet_check
    CHECK (trang_thai_duyet IN ('Chờ duyệt', 'Chờ Kế toán duyệt', 'Đã duyệt', 'Từ chối'));

ALTER TABLE phieu_yeu_cau_vat_tu
    ADD COLUMN IF NOT EXISTS nguoi_duyet_vt_id INT REFERENCES nguoi_dung(ma_nd) ON DELETE SET NULL,
    ADD COLUMN IF NOT EXISTS ngay_duyet_vt     TIMESTAMP WITHOUT TIME ZONE,
    ADD COLUMN IF NOT EXISTS nguoi_duyet_kt_id INT REFERENCES nguoi_dung(ma_nd) ON DELETE SET NULL,
    ADD COLUMN IF NOT EXISTS ngay_duyet_kt     TIMESTAMP WITHOUT TIME ZONE;

CREATE INDEX IF NOT EXISTS idx_phieu_vat_tu_trang_thai
    ON phieu_yeu_cau_vat_tu (trang_thai_duyet);

-- 4. Dữ liệu mẫu khung cho Phòng Đấu thầu (2 gói thầu mẫu để sẵn sàng demo)
INSERT INTO ho_so_dau_thau (
    ma_goi_thau, ten_goi_thau, chu_dau_tu, dia_diem, gia_du_thau,
    ngay_mo_thau, ngay_nop_ho_so, ngay_khoi_cong_du_kien, ngay_hoan_thanh_du_kien,
    thoi_gian_thuc_hien, muc_tieu, tom_luoc, trang_thai, ghi_chu
)
VALUES
    (
        'GT2026-01',
        'Gói thầu Thi công Kết cấu & Hoàn thiện Nhà xưởng Khu B',
        'Công ty CP Đầu tư Khu Công Nghiệp Nam Sài Gòn',
        'KCN Hiệp Phước, Nhà Bè, TP.HCM',
        12500000000.00,
        CURRENT_DATE - INTERVAL '15 days',
        CURRENT_DATE - INTERVAL '7 days',
        CURRENT_DATE + INTERVAL '10 days',
        CURRENT_DATE + INTERVAL '190 days',
        '6 tháng',
        'Hoàn thiện kết cấu thép, nền bê tông và hệ thống MEP cơ bản đúng tiến độ bàn giao.',
        'Gói thầu đã có quyết định trúng thầu, sẵn sàng đóng gói bàn giao sang Phòng Thi công.',
        'Trúng thầu',
        'Sẵn sàng đóng gói hoàn tất đấu thầu để chuyển thành Hồ sơ công trình.'
    ),
    (
        'GT2026-02',
        'Gói thầu Cải tạo Hạ tầng Văn phòng Điều hành Quận 7',
        'Ban Quản lý Dự án Khu Nam',
        'Quận 7, TP.HCM',
        4800000000.00,
        CURRENT_DATE - INTERVAL '3 days',
        CURRENT_DATE + INTERVAL '12 days',
        CURRENT_DATE + INTERVAL '30 days',
        CURRENT_DATE + INTERVAL '150 days',
        '4 tháng',
        'Cải tạo mặt bằng nội thất, hệ thống điện nhẹ và phòng họp trung tâm.',
        'Phòng Đấu thầu đang lập hồ sơ dự thầu và tổng hợp báo giá.',
        'Đang chuẩn bị',
        'Hồ sơ mẫu đang chuẩn bị dự thầu.'
    )
ON CONFLICT (ma_goi_thau) DO NOTHING;

-- 5. Ghi nhận Migration V006
INSERT INTO schema_migrations (version, script_name, description)
VALUES (
    'V006',
    'V006__stn_v2_chuoi_nghiep_vu_5_phong_ban.sql',
    'Phần 5: Bảng ho_so_dau_thau (đóng gói chuyển sang Thi công), liên kết cong_trinh.ma_goi_thau và luồng duyệt vật tư 2 bước (PVT -> PKT)'
)
ON CONFLICT (version) DO UPDATE
SET script_name = EXCLUDED.script_name,
    description = EXCLUDED.description,
    applied_at  = CURRENT_TIMESTAMP;

COMMIT;







