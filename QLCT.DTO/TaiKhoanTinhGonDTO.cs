namespace QLCT.DTO
{
    /// <summary>
    /// DTO khởi tạo tài khoản tinh gọn theo Mục 2.2 (Giám đốc tạo Manager/Nhân viên; Manager tạo Nhân viên đúng phòng mình).
    /// Chọn phòng ban qua Combobox (MaPhongBan), tự tạo kèm hồ sơ tự khai ở trạng thái 'Nháp' và gửi Email thông báo.
    /// </summary>
    public class TaoTaiKhoanTinhGonDTO
    {
        public string HoTen { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? MatKhau { get; set; }
        /// <summary>"Manager" hoặc "NhanVien" (Manager chỉ được tạo "NhanVien")</summary>
        public string VaiTro { get; set; } = "NhanVien";
        /// <summary>Chọn phòng ban qua Combobox (PDT, PTC, PVT, PKT, PNS...)</summary>
        public int? MaPhongBan { get; set; }
        public string? ChucDanh { get; set; }
        public bool GuiEmailThongBao { get; set; } = true;
        /// <summary>True: xuất file .eml cục bộ vào TestMailbox để kiểm thử khi chưa cấu hình Gmail SMTP thật</summary>
        public bool DungHopThuGiaLap { get; set; } = false;
    }
}
