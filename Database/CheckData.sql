SELECT ma_nd, ten_dang_nhap, trang_thai FROM nguoi_dung ORDER BY ma_nd;

SELECT ten_dang_nhap, ma_vai_tro, left(mat_khau, 28) AS hash
FROM nguoi_dung WHERE ten_dang_nhap = 'manager_demo';

SELECT ma_phong_ban, ma_code, ten_phong_ban FROM phong_ban ORDER BY ma_phong_ban;

SELECT nd.ma_nd, hs.ma_nhan_vien, nd.ten_dang_nhap, hs.ho_ten, left(nd.mat_khau, 20)
FROM nguoi_dung nd JOIN ho_so_nhan_su hs ON nd.ma_nd = hs.ma_nd
WHERE nd.ten_dang_nhap = 'ks_demo01';

SELECT ma_ct, ten_cong_trinh, trang_thai, muc_tieu FROM cong_trinh WHERE ma_ct = 'CT_WEB_DEMO';
SELECT ma_ct, ma_nd, vai_tro_trong_ct, trang_thai FROM phan_cong_cong_trinh WHERE ma_ct = 'CT_WEB_DEMO';

SELECT * FROM fn_thong_ke_cong_trinh('CT_WEB_DEMO');

SELECT ma_ct, trang_thai FROM cong_trinh WHERE ma_ct = 'CT_WEB_DEMO';
SELECT * FROM fn_thong_ke_cong_trinh('CT_WEB_DEMO');

SELECT ma_ct, ma_nd, trang_thai, ngay_thu_hoi FROM phan_cong_cong_trinh WHERE ma_ct = 'CT_WEB_DEMO';
SELECT ten_dang_nhap, trang_thai FROM nguoi_dung WHERE ten_dang_nhap = 'ks_demo01';

SELECT hanh_dong, doi_tuong, mo_ta, thoi_gian FROM nhat_ky_he_thong ORDER BY ma_nhat_ky_ht DESC LIMIT 10;
SELECT email_nhan, loai_email, trang_thai_gui FROM lich_su_email ORDER BY ma_email DESC LIMIT 5;

BEGIN;
DELETE FROM lich_su_email WHERE email_nhan LIKE '%@demo.qlct.vn' OR tieu_de LIKE '%_DEMO%';
DELETE FROM nhat_ky_he_thong WHERE mo_ta LIKE '%_demo%' OR mo_ta LIKE '%_DEMO%' OR doi_tuong LIKE '%_DEMO%';
DELETE FROM cong_trinh WHERE ma_ct IN ('CT_WEB_DEMO', 'CT_E2E_DEMO');
DELETE FROM phan_cong_cong_trinh WHERE ma_nd IN (
    SELECT ma_nd FROM nguoi_dung WHERE ten_dang_nhap IN ('manager_demo', 'ks_demo01')
);
UPDATE cong_trinh SET nguoi_tao_id = NULL WHERE nguoi_tao_id IN (
    SELECT ma_nd FROM nguoi_dung WHERE ten_dang_nhap IN ('manager_demo', 'ks_demo01')
);
UPDATE nguoi_dung SET nguoi_tao_id = NULL WHERE nguoi_tao_id IN (
    SELECT ma_nd FROM nguoi_dung WHERE ten_dang_nhap IN ('manager_demo', 'ks_demo01')
);
DELETE FROM nguoi_dung WHERE ten_dang_nhap IN ('manager_demo', 'ks_demo01');
DELETE FROM phong_ban WHERE ma_code IN ('PQA_DEMO', 'PB_DEMO');
UPDATE nguoi_dung SET trang_thai = 'Hoạt động'
    WHERE ten_dang_nhap IN ('admin', 'chihuy01', 'vattu01', 'manager_hr', 'ks_minh');
UPDATE nguoi_dung SET trang_thai = 'Tạm khóa'
    WHERE ten_dang_nhap = 'kysu01';
COMMIT;
