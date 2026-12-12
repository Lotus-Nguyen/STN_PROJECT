BEGIN;

-- TC-DB-01 & TC-DB-02: Kiem tra bang, seed phong_ban, vai_tro, ho_so_nhan_su
DO $$
DECLARE
    v_table_count INT;
    v_pb_count INT;
    v_vt_manager INT;
    v_hs_count INT;
BEGIN
    SELECT COUNT(*) INTO v_table_count
    FROM information_schema.tables
    WHERE table_schema = 'public' AND table_type = 'BASE TABLE';
    IF v_table_count <> 11 THEN
        RAISE EXCEPTION 'FAIL TC-DB-01: Expected 11 tables, got %', v_table_count;
    END IF;

    SELECT COUNT(*) INTO v_pb_count FROM phong_ban;
    SELECT COUNT(*) INTO v_vt_manager FROM vai_tro WHERE ten_vai_tro = 'Manager';
    SELECT COUNT(*) INTO v_hs_count FROM ho_so_nhan_su;
    IF v_pb_count < 6 OR v_vt_manager <> 1 OR v_hs_count < 4 THEN
        RAISE EXCEPTION 'FAIL TC-DB-02: Seed mismatch (pb=%, manager=%, hs=%)', v_pb_count, v_vt_manager, v_hs_count;
    END IF;
    RAISE NOTICE 'PASS TC-DB-01 & TC-DB-02: 11 tables, % phong_ban, Manager role exists, % ho_so_nhan_su', v_pb_count, v_hs_count;
END $$;

-- TC-DB-03: Kiem tra rang buoc CHECK & UNIQUE (Negative tests)
DO $$
BEGIN
    -- 3a. Sai cap_bac trong ho_so_nhan_su
    BEGIN
        INSERT INTO ho_so_nhan_su (ma_nd, ma_nhan_vien, ho_ten, cap_bac)
        VALUES (1, 'NV999', 'Test Sai Cap Bac', 'Tong Giam Doc');
        RAISE EXCEPTION 'FAIL TC-DB-03a: Expected check_violation on cap_bac';
    EXCEPTION WHEN check_violation OR unique_violation THEN
        RAISE NOTICE 'PASS TC-DB-03a: Constraint blocked invalid cap_bac/duplicate ma_nd';
    END;

    -- 3b. Sai trang_thai trong nguoi_dung
    BEGIN
        UPDATE nguoi_dung SET trang_thai = 'TrangThaiAo' WHERE ten_dang_nhap = 'kysu01';
        RAISE EXCEPTION 'FAIL TC-DB-03b: Expected check_violation on nguoi_dung.trang_thai';
    EXCEPTION WHEN check_violation THEN
        RAISE NOTICE 'PASS TC-DB-03b: Constraint blocked invalid nguoi_dung.trang_thai';
    END;
END $$;

-- TC-DB-04: Luong khoi tao du an, phan cong & thu hoi quyen
INSERT INTO cong_trinh (
    ma_ct, ten_cong_trinh, chu_dau_tu, dia_diem, gia_tri_hop_dong,
    ngay_khoi_cong, ngay_hoan_thanh_du_kien, ngay_khoi_tao,
    thoi_gian_thuc_hien, muc_tieu, tom_luoc, nguoi_tao_id
) VALUES (
    'CT_TEST', 'Du an Test Giai Doan 1', 'Chu dau tu Test', 'TP.HCM', 5000000000,
    '2026-04-01', '2026-12-31', CURRENT_DATE,
    '9 thang', 'Hoan thanh dung tien do', 'Tom luoc du an test', 1
);

INSERT INTO phan_cong_cong_trinh (ma_ct, ma_nd, vai_tro_trong_ct, nguoi_phan_cong_id, ghi_chu)
VALUES ('CT_TEST', 2, 'Ky su hien truong', 1, 'Phan cong test');

UPDATE phan_cong_cong_trinh
SET trang_thai = 'Đã thu hồi', ngay_thu_hoi = CURRENT_TIMESTAMP
WHERE ma_ct = 'CT_TEST' AND ma_nd = 2;

DO $$
DECLARE v_active INT;
BEGIN
    SELECT COUNT(*) INTO v_active
    FROM phan_cong_cong_trinh
    WHERE ma_ct = 'CT_TEST' AND ma_nd = 2 AND trang_thai = 'Đang tham gia';
    IF v_active <> 0 THEN
        RAISE EXCEPTION 'FAIL TC-DB-04: Revoked user still active';
    END IF;
    RAISE NOTICE 'PASS TC-DB-04: Project init, assign & revoke status verified';
END $$;

-- TC-DB-05: Kiem tra nhat_ky_he_thong & lich_su_email
INSERT INTO nhat_ky_he_thong (nguoi_thuc_hien_id, hanh_dong, doi_tuong, doi_tuong_id, mo_ta)
VALUES (1, 'CAP_QUYEN_MANAGER', 'nguoi_dung', '3', 'Test cap quyen Manager');

INSERT INTO lich_su_email (nguoi_nhan_id, email_nhan, loai_email, tieu_de, trang_thai_gui)
VALUES (2, 'kysu01@congty.vn', 'PHAN_CONG_DU_AN', 'Thong bao phan cong CT_TEST', 'Thành công');

DO $$
BEGIN
    BEGIN
        INSERT INTO lich_su_email (nguoi_nhan_id, email_nhan, loai_email, tieu_de)
        VALUES (2, 'kysu01@congty.vn', 'LOAI_SAI', 'Test');
        RAISE EXCEPTION 'FAIL TC-DB-05: Expected check_violation on loai_email';
    EXCEPTION WHEN check_violation THEN
        RAISE NOTICE 'PASS TC-DB-05: nhat_ky_he_thong & lich_su_email verified';
    END;
END $$;

-- TC-DB-06: Regression Function & Trigger cu
DO $$
DECLARE
    v_tt VARCHAR(50);
    v_tk_count INT;
BEGIN
    SELECT COUNT(*) INTO v_tk_count FROM fn_thong_ke_cong_trinh('CT01');
    IF v_tk_count <> 1 THEN
        RAISE EXCEPTION 'FAIL TC-DB-06a: fn_thong_ke_cong_trinh failed';
    END IF;

    INSERT INTO nhat_ky_thi_cong (ma_ct, nguoi_ghi_id, ngay_ghi, thoi_tiet, so_luong_nhan_cong, noi_dung_cong_viec, ty_le_hoan_thanh)
    VALUES ('CT_TEST', 2, CURRENT_DATE, 'Nang', 15, 'Hoan thanh 100%', 100.00);

    SELECT trang_thai INTO v_tt FROM cong_trinh WHERE ma_ct = 'CT_TEST';
    IF v_tt <> 'Hoàn thành' THEN
        RAISE EXCEPTION 'FAIL TC-DB-06b: Trigger failed, trang_thai = %', v_tt;
    END IF;
    RAISE NOTICE 'PASS TC-DB-06: fn_thong_ke_cong_trinh & trg_nhat_ky_hoan_thanh verified';
END $$;

ROLLBACK;