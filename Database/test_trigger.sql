BEGIN;
SELECT ma_ct, trang_thai AS trang_thai_truoc FROM cong_trinh WHERE ma_ct = 'CT01';
INSERT INTO nhat_ky_thi_cong (ma_ct, nguoi_ghi_id, ngay_ghi, thoi_tiet, so_luong_nhan_cong, noi_dung_cong_viec, ty_le_hoan_thanh)
VALUES ('CT01', 2, CURRENT_DATE, 'Nang rao', 10, 'Test trigger 100% (se rollback)', 100.00);
SELECT ma_ct, trang_thai AS trang_thai_sau_trigger FROM cong_trinh WHERE ma_ct = 'CT01';
ROLLBACK;
SELECT ma_ct, trang_thai AS trang_thai_sau_rollback FROM cong_trinh WHERE ma_ct = 'CT01';