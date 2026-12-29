-- ============================================================================
-- V007 — NÂNG CẤP STN V3 (PHẦN 1 — PLAN HIỆN TẠI THEO GÓP Ý GIẢNG VIÊN)
--   1. Bổ sung Phòng Tổ chức – Hành chính (PTCHC) và chuẩn hóa 6 phòng ban hoạt động:
--        BGD, PTCHC, PDT, PTC, PVT, PKT (dọn phòng ban test thừa PKTH/PQA, ngừng PNS cũ)
--   2. Chuẩn hóa danh mục vai trò (thêm cột ten_hien_thi):
--        - ma_vai_tro = 1: SystemAdmin -> 'Admin hệ thống' (KyThuat)
--        - ma_vai_tro = 6: GiamDoc     -> 'Giám đốc (Manager)' (NghiepVu)
--        - ma_vai_tro = 4: Manager     -> 'Trưởng phòng' (NghiepVu)
--        - ma_vai_tro = 5: NhanVien    -> 'Nhân viên' (NghiepVu)
--   3. Mở rộng ho_so_nhan_su cho luồng Phòng TC–HC lập hồ sơ trình Giám đốc duyệt:
--        - Bảo đảm ma_nd cho phép NULL (lập hồ sơ trước khi cấp tài khoản)
--        - Thêm nguoi_lap_id, vi_tri_viec_lam, vai_tro_de_xuat
--        - Mở rộng CHECK trang_thai_duyet: Nháp -> Chờ Giám đốc duyệt ->
--          Đã duyệt - Chờ cấp TK / Từ chối -> Đã cấp tài khoản -> Chính thức
--   4. Khởi tạo bộ dữ liệu mẫu chuẩn: ĐÚNG 1 Trưởng phòng + 2 Nhân viên cho mỗi
--      phòng ban nghiệp vụ (PTCHC, PDT, PTC, PVT, PKT = 15 tài khoản, mật khẩu Stn@123)
-- Chạy an toàn nhiều lần (Idempotent), không làm mất dữ liệu hiện có.
-- Hướng dẫn: Chạy trên database STN_QLCongTrinh sau V006.
-- ============================================================================

BEGIN;

-- ============================================================================
-- 1. BỔ SUNG PHÒNG TỔ CHỨC – HÀNH CHÍNH (PTCHC) & CHUẨN HÓA DANH SÁCH PHÒNG BAN
-- ============================================================================

-- 1a. Thêm mới hoặc cập nhật Phòng Tổ chức – Hành chính (PTCHC — phòng riêng do Giám đốc bổ sung)
INSERT INTO phong_ban (ma_code, ten_phong_ban, mo_ta, trang_thai)
VALUES (
    'PTCHC',
    'Phòng Tổ chức – Hành chính',
    'Phòng Tổ chức – Hành chính (riêng biệt với Phòng Nhân sự): Trưởng phòng phụ trách hành chính, lập hồ sơ nhân sự (lý lịch) trình Giám đốc duyệt; bộ phận hành chính quản lý cấp email công ty cho các tài khoản',
    'Hoạt động'
)
ON CONFLICT (ma_code) DO UPDATE
SET ten_phong_ban = EXCLUDED.ten_phong_ban,
    mo_ta         = EXCLUDED.mo_ta,
    trang_thai    = 'Hoạt động';

-- 1b. Đảm bảo 6 đơn vị lõi còn lại (bao gồm Phòng Nhân sự PNS có sẵn) đều ở trạng thái 'Hoạt động'
UPDATE phong_ban SET trang_thai = 'Hoạt động'
WHERE ma_code IN ('BGD', 'PNS', 'PDT', 'PTC', 'PVT', 'PKT');

UPDATE phong_ban
SET ten_phong_ban = 'Phòng Nhân sự',
    mo_ta         = 'Phòng Nhân sự (có sẵn): xem trạng thái Giám đốc phê duyệt hồ sơ, tạo tài khoản người dùng, gán vai trò/chức năng theo vị trí việc làm, gửi thông tin cho nhân sự và quản lý danh sách nhân sự công ty',
    trang_thai    = 'Hoạt động'
WHERE ma_code = 'PNS';

-- 1c. Xóa các phòng ban test thừa (PKTH, PQA, PTEST...) nếu không còn hồ sơ nào tham chiếu
DELETE FROM phong_ban
WHERE ma_code NOT IN ('BGD', 'PTCHC', 'PNS', 'PDT', 'PTC', 'PVT', 'PKT')
  AND NOT EXISTS (SELECT 1 FROM ho_so_nhan_su hs WHERE hs.ma_phong_ban = phong_ban.ma_phong_ban);


-- ============================================================================
-- 2. CHUẨN HÓA DANH MỤC VAI TRÒ & CẤP BẬC HỆ THỐNG (THÊM CỘT ten_hien_thi)
-- ============================================================================

ALTER TABLE vai_tro
    ADD COLUMN IF NOT EXISTS ten_hien_thi VARCHAR(100);

UPDATE vai_tro
SET ten_hien_thi = 'Admin hệ thống',
    nhanh_quyen  = 'KyThuat',
    mo_ta        = 'Quản trị kỹ thuật hệ thống — chỉ giữ Tổng quan, Khởi tạo tài khoản Giám đốc và Xem lại lịch sử Log'
WHERE ma_vai_tro = 1;

UPDATE vai_tro
SET ten_hien_thi = 'Giám đốc (Manager)',
    nhanh_quyen  = 'NghiepVu',
    mo_ta        = 'Giám đốc công ty (Manager) — tài khoản cố định, tạo Trưởng phòng TC-HC, phê duyệt hồ sơ nhân sự và điều hành chung'
WHERE ma_vai_tro = 6;

UPDATE vai_tro
SET ten_hien_thi = 'Trưởng phòng',
    nhanh_quyen  = 'NghiepVu',
    mo_ta        = 'Trưởng phòng theo từng phòng ban — màn hình, menu và thẩm quyền quản lý/phê duyệt riêng biệt với Nhân viên'
WHERE ma_vai_tro = 4;

UPDATE vai_tro
SET ten_hien_thi = 'Nhân viên',
    nhanh_quyen  = 'NghiepVu',
    mo_ta        = 'Nhân viên theo từng phòng ban — màn hình và menu tác nghiệp riêng theo vị trí việc làm, không hiển thị menu dư'
WHERE ma_vai_tro = 5;

UPDATE vai_tro
SET ten_hien_thi = ten_vai_tro
WHERE ten_hien_thi IS NULL;


-- ============================================================================
-- 3. MỞ RỘNG BẢNG ho_so_nhan_su CHO LUỒNG PHÒNG TC–HC LẬP HỒ SƠ TRÌNH GIÁM ĐỐC DUYỆT
-- ============================================================================

-- 3a. Bảo đảm ma_nd cho phép NULL để lập hồ sơ nhân sự (lý lịch) trước khi cấp tài khoản
ALTER TABLE ho_so_nhan_su
    ALTER COLUMN ma_nd DROP NOT NULL;

-- 3b. Bổ sung các cột phục vụ luồng Phòng TC–HC lập hồ sơ -> Giám đốc duyệt -> Cấp tài khoản
ALTER TABLE ho_so_nhan_su
    ADD COLUMN IF NOT EXISTS nguoi_lap_id    INT REFERENCES nguoi_dung(ma_nd) ON DELETE SET NULL,
    ADD COLUMN IF NOT EXISTS vi_tri_viec_lam VARCHAR(150),
    ADD COLUMN IF NOT EXISTS vai_tro_de_xuat INT REFERENCES vai_tro(ma_vai_tro) ON DELETE SET NULL;

-- Đồng bộ giá trị mặc định hợp lý cho hồ sơ cũ chưa có vi_tri_viec_lam / vai_tro_de_xuat
UPDATE ho_so_nhan_su
SET vi_tri_viec_lam = COALESCE(vi_tri_viec_lam, chuc_danh)
WHERE vi_tri_viec_lam IS NULL;

UPDATE ho_so_nhan_su hs
SET vai_tro_de_xuat = COALESCE(
    hs.vai_tro_de_xuat,
    (SELECT nd.ma_vai_tro FROM nguoi_dung nd WHERE nd.ma_nd = hs.ma_nd),
    CASE WHEN hs.cap_bac = 'Trưởng phòng' THEN 4 ELSE 5 END
)
WHERE hs.vai_tro_de_xuat IS NULL;

-- 3c. Mở rộng CHECK constraint trạng thái duyệt hồ sơ (tương thích cả luồng cũ & luồng mới)
ALTER TABLE ho_so_nhan_su
    DROP CONSTRAINT IF EXISTS chk_ho_so_trang_thai_duyet;

ALTER TABLE ho_so_nhan_su
    ADD CONSTRAINT chk_ho_so_trang_thai_duyet
    CHECK (trang_thai_duyet IN (
        'Nháp',
        'Chờ duyệt',
        'Chờ Giám đốc duyệt',
        'Đã duyệt - Chờ cấp TK',
        'Đã cấp tài khoản',
        'Chính thức',
        'Từ chối'
    ));

-- 3d. Bổ sung chỉ mục phục vụ lọc hồ sơ theo người lập & vai trò đề xuất
CREATE INDEX IF NOT EXISTS idx_ho_so_nhan_su_nguoi_lap
    ON ho_so_nhan_su (nguoi_lap_id);

CREATE INDEX IF NOT EXISTS idx_ho_so_nhan_su_vai_tro_de_xuat
    ON ho_so_nhan_su (vai_tro_de_xuat);


-- ============================================================================
-- 4. BỘ DỮ LIỆU MẪU CHUẨN: MỖI PHÒNG BAN CÓ ĐÚNG 1 TRƯỞNG PHÒNG + 2 NHÂN VIÊN
--    • Phòng Tổ chức – Hành chính (PTCHC — phòng riêng): chỉ seed sẵn 2 Nhân viên Hành chính
--      (nv_tchc1, nv_tchc2); tài khoản duy nhất 1 Trưởng phòng Hành chính (tp_tchc) sẽ do
--      Giám đốc trực tiếp tạo ở Bước 1 để không bị dư thành 2 Trưởng phòng.
--    • 5 phòng ban có sẵn (PNS, PDT, PTC, PVT, PKT): mỗi phòng 1 Trưởng phòng + 2 Nhân viên (15 TK).
--    • Tổng cộng seed sẵn = 17 tài khoản (mật khẩu chung: Stn@123).
--      Sau khi Admin tạo 1 giamdoc và Giám đốc tạo 1 tp_tchc -> tròn đủ 20 tài khoản chuẩn.
-- ============================================================================

DO $$
DECLARE
    v_pwd_hash   CONSTANT VARCHAR(255) := 'PBKDF2$100000$U1ROX1YwMDdfU0FMVF8xNg==$bwpa7sgTiygbwWIaDtfGVfi06ELnZZvSiHnBX6YFYts=';
    v_pb_ptchc   INT;
    v_pb_pns     INT;
    v_pb_pdt     INT;
    v_pb_ptc     INT;
    v_pb_pvt     INT;
    v_pb_pkt     INT;
    v_rec        RECORD;
    v_ma_nd      INT;
    v_pb_id      INT;
BEGIN
    SELECT ma_phong_ban INTO v_pb_ptchc FROM phong_ban WHERE ma_code = 'PTCHC';
    SELECT ma_phong_ban INTO v_pb_pns   FROM phong_ban WHERE ma_code = 'PNS';
    SELECT ma_phong_ban INTO v_pb_pdt   FROM phong_ban WHERE ma_code = 'PDT';
    SELECT ma_phong_ban INTO v_pb_ptc   FROM phong_ban WHERE ma_code = 'PTC';
    SELECT ma_phong_ban INTO v_pb_pvt   FROM phong_ban WHERE ma_code = 'PVT';
    SELECT ma_phong_ban INTO v_pb_pkt   FROM phong_ban WHERE ma_code = 'PKT';

    FOR v_rec IN
        SELECT * FROM (VALUES
            -- 1. Phòng Tổ chức – Hành chính (PTCHC): 2 Nhân viên Hành chính (1 Trưởng phòng duy nhất do Giám đốc tạo ở Bước 1)
            ('nv_tchc1',    'Trần Minh Khang',     'nv1.tchc@saotrungnam.vn',    5, 'PTCHC', 'NV-TCHC-02', 'Nhân viên',    'Chuyên viên Hành chính – Cấp Email', 'Nhân viên Hành chính', 'Nam'),
            ('nv_tchc2',    'Lê Thảo Vy',          'nv2.tchc@saotrungnam.vn',    5, 'PTCHC', 'NV-TCHC-03', 'Nhân viên',    'Chuyên viên Văn thư – Hành chính',   'Nhân viên Hành chính', 'Nữ'),

            -- 2. Phòng Nhân sự (PNS — có sẵn riêng biệt): 1 Trưởng phòng + 2 Nhân viên
            ('tp_nhansu',   'Nguyễn Hoàng Nam',    'tp.nhansu@saotrungnam.vn',   4, 'PNS',   'NV-PNS-01',  'Trưởng phòng', 'Trưởng phòng Nhân sự',               'Trưởng phòng Nhân sự', 'Nam'),
            ('nv_nhansu1',  'Phạm Thị Lan Anh',    'nv1.nhansu@saotrungnam.vn',  5, 'PNS',   'NV-PNS-02',  'Nhân viên',    'Chuyên viên Cấp TK & Phân quyền',    'Nhân viên Nhân sự',    'Nữ'),
            ('nv_nhansu2',  'Vũ Quốc Đạt',         'nv2.nhansu@saotrungnam.vn',  5, 'PNS',   'NV-PNS-03',  'Nhân viên',    'Chuyên viên Quản trị Nhân sự',       'Nhân viên Nhân sự',    'Nam'),

            -- 2. Phòng Đấu thầu (PDT): 1 Trưởng phòng + 2 Nhân viên
            ('tp_dauthau',  'Phạm Quốc Bảo',       'tp.dauthau@saotrungnam.vn',  4, 'PDT',   'NV-PDT-01',  'Trưởng phòng', 'Trưởng phòng Đấu thầu',             'Trưởng phòng Đấu thầu', 'Nam'),
            ('nv_dauthau1', 'Võ Thanh Tùng',       'nv1.dauthau@saotrungnam.vn', 5, 'PDT',   'NV-PDT-02',  'Nhân viên',    'Chuyên viên Hồ sơ thầu',            'Nhân viên Đấu thầu', 'Nam'),
            ('nv_dauthau2', 'Đặng Ngọc Hân',       'nv2.dauthau@saotrungnam.vn', 5, 'PDT',   'NV-PDT-03',  'Nhân viên',    'Chuyên viên Dự toán thầu',          'Nhân viên Đấu thầu', 'Nữ'),

            -- 3. Phòng Thi công (PTC): 1 Trưởng phòng + 2 Nhân viên
            ('tp_thicong',  'Hoàng Gia Huy',       'tp.thicong@saotrungnam.vn',  4, 'PTC',   'NV-PTC-01',  'Trưởng phòng', 'Trưởng phòng Thi công',             'Trưởng phòng Thi công', 'Nam'),
            ('nv_thicong1', 'Bùi Đức Anh',         'nv1.thicong@saotrungnam.vn', 5, 'PTC',   'NV-PTC-02',  'Nhân viên',    'Kỹ sư Thi công hiện trường',        'Nhân viên Thi công', 'Nam'),
            ('nv_thicong2', 'Đỗ Nhật Minh',        'nv2.thicong@saotrungnam.vn', 5, 'PTC',   'NV-PTC-03',  'Nhân viên',    'Kỹ sư Giám sát thi công',           'Nhân viên Thi công', 'Nam'),

            -- 4. Phòng Vật tư (PVT): 1 Trưởng phòng + 2 Nhân viên
            ('tp_vattu',    'Ngô Văn Khánh',       'tp.vattu@saotrungnam.vn',    4, 'PVT',   'NV-PVT-01',  'Trưởng phòng', 'Trưởng phòng Vật tư',               'Trưởng phòng Vật tư', 'Nam'),
            ('nv_vattu1',   'Phan Thị Thu Hà',     'nv1.vattu@saotrungnam.vn',   5, 'PVT',   'NV-PVT-02',  'Nhân viên',    'Chuyên viên Tiếp nhận vật tư',      'Nhân viên Vật tư', 'Nữ'),
            ('nv_vattu2',   'Trịnh Công Sơn',      'nv2.vattu@saotrungnam.vn',   5, 'PVT',   'NV-PVT-03',  'Nhân viên',    'Chuyên viên Kho & Cung ứng',        'Nhân viên Vật tư', 'Nam'),

            -- 5. Phòng Kế toán (PKT): 1 Trưởng phòng + 2 Nhân viên
            ('tp_ketoan',   'Đinh Thị Mỹ Linh',    'tp.ketoan@saotrungnam.vn',   4, 'PKT',   'NV-PKT-01',  'Trưởng phòng', 'Trưởng phòng Kế toán',              'Trưởng phòng Kế toán', 'Nữ'),
            ('nv_ketoan1',  'Lý Hoàng Phúc',       'nv1.ketoan@saotrungnam.vn',  5, 'PKT',   'NV-PKT-02',  'Nhân viên',    'Kế toán đối soát công trình',       'Nhân viên Kế toán', 'Nam'),
            ('nv_ketoan2',  'Trương Bảo Ngọc',     'nv2.ketoan@saotrungnam.vn',  5, 'PKT',   'NV-PKT-03',  'Nhân viên',    'Kế toán vật tư & chứng từ',         'Nhân viên Kế toán', 'Nữ')
        ) AS t(ten_dang_nhap, ho_ten, email, ma_vai_tro, ma_pb_code, ma_nv, cap_bac, chuc_danh, vi_tri, gioi_tinh)
    LOOP
        v_pb_id := CASE v_rec.ma_pb_code
            WHEN 'PTCHC' THEN v_pb_ptchc
            WHEN 'PNS'   THEN v_pb_pns
            WHEN 'PDT'   THEN v_pb_pdt
            WHEN 'PTC'   THEN v_pb_ptc
            WHEN 'PVT'   THEN v_pb_pvt
            WHEN 'PKT'   THEN v_pb_pkt
        END;

        INSERT INTO nguoi_dung (ho_ten, ten_dang_nhap, mat_khau, email, ma_vai_tro, trang_thai, phien_ban_phien, la_tai_khoan_co_dinh)
        VALUES (v_rec.ho_ten, v_rec.ten_dang_nhap, v_pwd_hash, v_rec.email, v_rec.ma_vai_tro, 'Hoạt động', 1, FALSE)
        ON CONFLICT (ten_dang_nhap) DO UPDATE
        SET ho_ten          = EXCLUDED.ho_ten,
            mat_khau        = EXCLUDED.mat_khau,
            email           = EXCLUDED.email,
            ma_vai_tro      = EXCLUDED.ma_vai_tro,
            trang_thai      = 'Hoạt động',
            phien_ban_phien = 1
        RETURNING ma_nd INTO v_ma_nd;

        INSERT INTO ho_so_nhan_su (
            ma_nd, ma_nhan_vien, ho_ten, gioi_tinh, email_ca_nhan,
            ma_phong_ban, cap_bac, chuc_danh, vi_tri_viec_lam, vai_tro_de_xuat,
            trang_thai, trang_thai_duyet, ngay_duyet
        )
        VALUES (
            v_ma_nd, v_rec.ma_nv, v_rec.ho_ten, v_rec.gioi_tinh, v_rec.email,
            v_pb_id, v_rec.cap_bac, v_rec.chuc_danh, v_rec.vi_tri, v_rec.ma_vai_tro,
            'Đang làm việc', 'Chính thức', CURRENT_TIMESTAMP
        )
        ON CONFLICT (ma_nhan_vien) DO UPDATE
        SET ma_nd            = EXCLUDED.ma_nd,
            ho_ten           = EXCLUDED.ho_ten,
            gioi_tinh        = EXCLUDED.gioi_tinh,
            email_ca_nhan    = EXCLUDED.email_ca_nhan,
            ma_phong_ban     = EXCLUDED.ma_phong_ban,
            cap_bac          = EXCLUDED.cap_bac,
            chuc_danh        = EXCLUDED.chuc_danh,
            vi_tri_viec_lam  = EXCLUDED.vi_tri_viec_lam,
            vai_tro_de_xuat  = EXCLUDED.vai_tro_de_xuat,
            trang_thai       = 'Đang làm việc',
            trang_thai_duyet = 'Chính thức';
    END LOOP;
END $$;

-- Phân công mẫu 2 Nhân viên Thi công vào CT01 (nếu CT01 tồn tại) để sẵn sàng demo màn hình Thi công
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
-- 5. GHI NHẬN PHIÊN BẢN MIGRATION V007 & ĐỒNG BỘ SEQUENCE
-- ============================================================================

INSERT INTO schema_migrations (version, script_name, description)
VALUES (
    'V007',
    'V007__stn_v3_ptchc_role_separation_seed.sql',
    'STN V3 Phần 1: Bổ sung Phòng Tổ chức - Hành chính (PTCHC), chuẩn hóa vai trò (ten_hien_thi), mở rộng ho_so_nhan_su trình duyệt & dữ liệu mẫu 1 Trưởng phòng + 2 Nhân viên / phòng ban'
)
ON CONFLICT (version) DO UPDATE
SET script_name = EXCLUDED.script_name,
    description = EXCLUDED.description,
    applied_at  = CURRENT_TIMESTAMP;

SELECT setval(pg_get_serial_sequence('phong_ban', 'ma_phong_ban'), COALESCE((SELECT MAX(ma_phong_ban) FROM phong_ban), 1), true);
SELECT setval(pg_get_serial_sequence('nguoi_dung', 'ma_nd'), COALESCE((SELECT MAX(ma_nd) FROM nguoi_dung), 1), true);
SELECT setval(pg_get_serial_sequence('ho_so_nhan_su', 'ma_hs'), COALESCE((SELECT MAX(ma_hs) FROM ho_so_nhan_su), 1), true);

COMMIT;
