using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QLCT.DAO.Entities;
using QLCT.DTO;

namespace QLCT.API.Services
{
    public interface IEmailService
    {
        Task<(bool ThanhCong, string ThongBao)> GuiEmailCapTaiKhoanAsync(
            int? nguoiNhanId,
            string hoTen,
            string emailNhan,
            string tenDangNhap,
            string matKhau,
            string tenVaiTro,
            string? tenPhongBan = null,
            string? chucDanh = null,
            bool dungHopThuGiaLap = false);

        Task<(bool ThanhCong, string ThongBao)> GuiEmailPhanCongDuAnAsync(
            int? nguoiNhanId,
            string hoTen,
            string emailNhan,
            string maCt,
            string tenCongTrinh,
            string vaiTroTrongCt,
            string? thoiGianThucHien = null,
            string? mucTieu = null,
            string? tomLuoc = null,
            DateOnly? ngayKhoiCong = null,
            DateOnly? ngayHoanThanhDuKien = null,
            int? maPhanCong = null);

        Task<(bool ThanhCong, string ThongBao, LichSuEmailDTO? DuLieu)> GuiLaiEmailAsync(
            int maEmail,
            int? nguoiThucHienId = null,
            bool dungHopThuGiaLap = false);

        Task<(bool ThanhCong, string ThongBao, string? DuongDanFileEml)> GuiEmailQuenMatKhauAsync(
            int nguoiNhanId,
            string hoTen,
            string tenDangNhap,
            string emailNhan,
            string resetToken,
            DateTime ngayHetHan,
            bool dungHopThuGiaLap = false);

        Task<(bool ThanhCong, string ThongBao)> GuiEmailKetQuaDuyetHoSoAsync(
            int? nguoiNhanId,
            string hoTen,
            string emailNhan,
            bool daPheDuyet,
            string? lyDoTuChoi = null,
            bool dungHopThuGiaLap = false);
    }

    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ProjectQlcongTrinhSTNContext _context;
        private readonly ILogger<EmailService> _logger;

        public EmailService(
            IOptions<EmailSettings> options,
            ProjectQlcongTrinhSTNContext context,
            ILogger<EmailService> logger)
        {
            _settings = options.Value;
            _context = context;
            _logger = logger;
        }

        // ============================================================
        // MẪU 1: Gửi thông tin tài khoản đăng nhập cho nhân sự mới
        // ============================================================
        public async Task<(bool ThanhCong, string ThongBao)> GuiEmailCapTaiKhoanAsync(
            int? nguoiNhanId,
            string hoTen,
            string emailNhan,
            string tenDangNhap,
            string matKhau,
            string tenVaiTro,
            string? tenPhongBan = null,
            string? chucDanh = null,
            bool dungHopThuGiaLap = false)
        {
            string tieuDe = $"[QLCT] Thông tin tài khoản đăng nhập hệ thống - {hoTen}";
            string loginUrl = $"{_settings.WebAppUrl.TrimEnd('/')}/Account/Login";
            string tomTat = $"Cấp tài khoản '{tenDangNhap}' (Vai trò: {tenVaiTro}, Phòng ban: {tenPhongBan ?? "Ban Giám đốc"}) cho {hoTen}.";

            string htmlBody = BuildAccountEmailHtml(
                hoTen, tenDangNhap, matKhau, tenVaiTro, tenPhongBan, chucDanh, loginUrl);

            if (dungHopThuGiaLap)
            {
                return await SaveToTestMailboxAndLogAsync(
                    nguoiNhanId: nguoiNhanId,
                    emailNhan: emailNhan,
                    loaiEmail: "CAP_TAI_KHOAN",
                    tieuDe: tieuDe,
                    noiDungTomTat: tomTat,
                    htmlBody: htmlBody,
                    filePrefix: $"account_{tenDangNhap}");
            }

            return await SendAndLogAsync(
                nguoiNhanId: nguoiNhanId,
                emailNhan: emailNhan,
                loaiEmail: "CAP_TAI_KHOAN",
                tieuDe: tieuDe,
                noiDungTomTat: tomTat,
                htmlBody: htmlBody);
        }

        private async Task<(bool ThanhCong, string ThongBao)> SaveToTestMailboxAndLogAsync(
            int? nguoiNhanId,
            string emailNhan,
            string loaiEmail,
            string tieuDe,
            string noiDungTomTat,
            string htmlBody,
            string filePrefix)
        {
            bool thanhCong = false;
            string? loiChiTiet = null;
            string thongBao;

            try
            {
                string pickupDir = Path.Combine(AppContext.BaseDirectory, "TestMailbox");
                Directory.CreateDirectory(pickupDir);
                string fileName = $"{filePrefix}_{DateTime.Now:yyyyMMdd_HHmmss}.eml";
                string filePath = Path.Combine(pickupDir, fileName);

                string eml = $"From: {_settings.SenderName} <{_settings.SenderEmail}>\r\n"
                           + $"To: {emailNhan.Trim()}\r\n"
                           + $"Subject: {tieuDe}\r\n"
                           + $"MIME-Version: 1.0\r\n"
                           + $"Content-Type: text/html; charset=utf-8\r\n\r\n"
                           + htmlBody;

                await File.WriteAllTextAsync(filePath, eml, Encoding.UTF8);
                thanhCong = true;
                thongBao = $"Đã xuất email thông báo tài khoản vào hộp thư kiểm thử cục bộ ({fileName}).";
            }
            catch (Exception ex)
            {
                thanhCong = false;
                loiChiTiet = ex.Message;
                thongBao = $"Lỗi xuất hộp thư kiểm thử: {ex.Message}";
            }

            _context.LichSuEmails.Add(new LichSuEmail
            {
                NguoiNhanId = nguoiNhanId,
                EmailNhan = emailNhan.Trim(),
                LoaiEmail = loaiEmail,
                TieuDe = tieuDe,
                NoiDungTomTat = noiDungTomTat,
                TrangThaiGui = thanhCong ? "Thành công" : "Thất bại",
                LoiChiTiet = loiChiTiet,
                ThoiGianGui = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified),
                SoLanGui = 1,
                NoiDungHtml = null
            });
            await _context.SaveChangesAsync();

            return (thanhCong, thongBao);
        }

        // ============================================================
        // MẪU 2: Gửi thông báo độc lập khi phân công nhân sự vào dự án
        // ============================================================
        public async Task<(bool ThanhCong, string ThongBao)> GuiEmailPhanCongDuAnAsync(
            int? nguoiNhanId,
            string hoTen,
            string emailNhan,
            string maCt,
            string tenCongTrinh,
            string vaiTroTrongCt,
            string? thoiGianThucHien = null,
            string? mucTieu = null,
            string? tomLuoc = null,
            DateOnly? ngayKhoiCong = null,
            DateOnly? ngayHoanThanhDuKien = null,
            int? maPhanCong = null)
        {
            string tieuDe = $"[QLCT] Thông báo phân công tham gia dự án [{maCt}] {tenCongTrinh}";
            string portalUrl = _settings.WebAppUrl.TrimEnd('/');
            string tomTat = $"Phân công {hoTen} vào dự án {maCt} ({tenCongTrinh}) với vai trò '{vaiTroTrongCt}'.";

            string htmlBody = BuildAssignmentEmailHtml(
                hoTen, maCt, tenCongTrinh, vaiTroTrongCt,
                thoiGianThucHien, mucTieu, tomLuoc,
                ngayKhoiCong, ngayHoanThanhDuKien, portalUrl);

            return await SendAndLogAsync(
                nguoiNhanId: nguoiNhanId,
                emailNhan: emailNhan,
                loaiEmail: "PHAN_CONG_DU_AN",
                tieuDe: tieuDe,
                noiDungTomTat: tomTat,
                htmlBody: htmlBody,
                maPhanCong: maPhanCong,
                maCt: maCt);
        }

        // ============================================================
        // MẪU 3 (Mục 2.1): Gửi email Quên mật khẩu chứa token đặt lại (KHÔNG gửi/lưu mật khẩu rõ)
        // ============================================================
        public async Task<(bool ThanhCong, string ThongBao, string? DuongDanFileEml)> GuiEmailQuenMatKhauAsync(
            int nguoiNhanId,
            string hoTen,
            string tenDangNhap,
            string emailNhan,
            string resetToken,
            DateTime ngayHetHan,
            bool dungHopThuGiaLap = false)
        {
            string tieuDe = "[QLCT] Yêu cầu đặt lại mật khẩu tài khoản";
            string resetUrl = $"{_settings.WebAppUrl.TrimEnd('/')}/Account/ResetPassword?token={Uri.EscapeDataString(resetToken)}";
            string tomTat = $"Gửi liên kết đặt lại mật khẩu cho tài khoản '{tenDangNhap}' (hết hạn lúc {ngayHetHan:dd/MM/yyyy HH:mm}).";
            string htmlBody = BuildResetPasswordEmailHtml(hoTen, tenDangNhap, resetUrl, resetToken, ngayHetHan);

            bool thanhCong = false;
            string? loiChiTiet = null;
            string ketQuaMsg;
            string? duongDanEml = null;

            if (dungHopThuGiaLap)
            {
                try
                {
                    string pickupDir = Path.Combine(AppContext.BaseDirectory, "TestMailbox");
                    Directory.CreateDirectory(pickupDir);
                    string fileName = $"reset_password_{nguoiNhanId}_{DateTime.Now:yyyyMMdd_HHmmss}.eml";
                    duongDanEml = Path.Combine(pickupDir, fileName);

                    string eml = $"From: {_settings.SenderName} <{_settings.SenderEmail}>\r\n"
                               + $"To: {emailNhan.Trim()}\r\n"
                               + $"Subject: {tieuDe}\r\n"
                               + $"MIME-Version: 1.0\r\n"
                               + $"Content-Type: text/html; charset=utf-8\r\n\r\n"
                               + htmlBody;

                    await File.WriteAllTextAsync(duongDanEml, eml, Encoding.UTF8);
                    thanhCong = true;
                    ketQuaMsg = $"Đã xuất email đặt lại mật khẩu vào hộp thư kiểm thử cục bộ ({fileName}).";
                }
                catch (Exception ex)
                {
                    thanhCong = false;
                    loiChiTiet = $"Lỗi xuất hộp thư kiểm thử: {ex.Message}";
                    ketQuaMsg = loiChiTiet;
                }
            }
            else if (IsPlaceholderSmtpConfig())
            {
                thanhCong = false;
                loiChiTiet = "Chưa cấu hình tài khoản SMTP thật trong appsettings.json (SenderEmail / SenderPassword đang là giá trị mẫu).";
                ketQuaMsg = "Đã tạo token đặt lại mật khẩu nhưng chưa gửi được SMTP do appsettings.json chưa cấu hình mật khẩu ứng dụng Gmail (có thể bật hộp thư kiểm thử cục bộ để test).";
            }
            else
            {
                try
                {
                    using var message = new MailMessage
                    {
                        From = new MailAddress(_settings.SenderEmail, _settings.SenderName, Encoding.UTF8),
                        Subject = tieuDe,
                        SubjectEncoding = Encoding.UTF8,
                        Body = htmlBody,
                        BodyEncoding = Encoding.UTF8,
                        IsBodyHtml = true
                    };
                    message.To.Add(new MailAddress(emailNhan.Trim()));

                    using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
                    {
                        EnableSsl = _settings.EnableSsl,
                        DeliveryMethod = SmtpDeliveryMethod.Network,
                        UseDefaultCredentials = false,
                        Credentials = new NetworkCredential(_settings.SenderEmail, _settings.SenderPassword),
                        Timeout = 10000
                    };

                    await client.SendMailAsync(message);
                    thanhCong = true;
                    ketQuaMsg = $"Đã gửi email đặt lại mật khẩu tới '{emailNhan}' thành công.";
                }
                catch (Exception ex)
                {
                    thanhCong = false;
                    loiChiTiet = ex.Message;
                    ketQuaMsg = $"Gửi email đặt lại mật khẩu thất bại: {ex.Message}";
                    _logger.LogError(ex, "Lỗi gửi email QUEN_MAT_KHAU tới {Email}", emailNhan);
                }
            }

            // Ghi lịch sử email — KHÔNG lưu raw resetToken vào noi_dung_html trong DB để đảm bảo an toàn
            _context.LichSuEmails.Add(new LichSuEmail
            {
                NguoiNhanId = nguoiNhanId,
                EmailNhan = emailNhan.Trim(),
                LoaiEmail = "QUEN_MAT_KHAU",
                TieuDe = tieuDe,
                NoiDungTomTat = tomTat,
                TrangThaiGui = thanhCong ? "Thành công" : "Thất bại",
                LoiChiTiet = loiChiTiet,
                ThoiGianGui = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified),
                SoLanGui = 1,
                NoiDungHtml = null
            });
            await _context.SaveChangesAsync();

            return (thanhCong, ketQuaMsg, duongDanEml);
        }

        private static string BuildResetPasswordEmailHtml(
            string hoTen,
            string tenDangNhap,
            string resetUrl,
            string resetToken,
            DateTime ngayHetHan)
        {
            return $@"<!DOCTYPE html>
<html lang=""vi""><head><meta charset=""utf-8"" /></head>
<body style=""font-family:'Segoe UI',Arial,sans-serif;background:#f4f6f9;padding:24px;color:#1e293b;"">
  <div style=""max-width:600px;margin:0 auto;background:#ffffff;border-radius:10px;overflow:hidden;border:1px solid #e2e8f0;"">
    <div style=""background:#0f172a;color:#ffffff;padding:20px 24px;"">
      <h2 style=""margin:0;font-size:18px;"">Đặt lại mật khẩu — Hệ thống Quản lý Công trình STN</h2>
    </div>
    <div style=""padding:24px;"">
      <p>Xin chào <strong>{WebUtility.HtmlEncode(hoTen)}</strong> (<code>{WebUtility.HtmlEncode(tenDangNhap)}</code>),</p>
      <p>Hệ thống vừa nhận được yêu cầu đặt lại mật khẩu cho tài khoản của bạn. Vì lý do bảo mật (mật khẩu lưu dạng băm một chiều <strong>PBKDF2</strong>), bạn vui lòng bấm nút bên dưới để đặt mật khẩu mới:</p>
      <p style=""margin:20px 0;"">
        <a href=""{WebUtility.HtmlEncode(resetUrl)}"" style=""display:inline-block;background:#2563eb;color:#ffffff;padding:12px 22px;text-decoration:none;border-radius:6px;font-weight:bold;"">Đặt lại mật khẩu ngay</a>
      </p>
      <p style=""font-size:13px;color:#475569;"">Hoặc sao chép mã xác thực (chỉ dùng 1 lần, hết hạn lúc <strong>{ngayHetHan:dd/MM/yyyy HH:mm}</strong>):</p>
      <div style=""background:#f1f5f9;padding:10px 14px;border-radius:6px;font-family:Consolas,monospace;word-break:break-all;font-size:13px;"">{WebUtility.HtmlEncode(resetToken)}</div>
      <p style=""font-size:12px;color:#64748b;margin-top:20px;"">Nếu bạn không yêu cầu đặt lại mật khẩu, hãy bỏ qua email này. Mật khẩu hiện tại của bạn vẫn được giữ nguyên an toàn.</p>
    </div>
  </div>
</body></html>";
        }

        // ============================================================
        // MẪU 4 (Phần 3): Gửi email thông báo kết quả phê duyệt / từ chối hồ sơ tự khai (DUYET_HO_SO)
        // ============================================================
        public async Task<(bool ThanhCong, string ThongBao)> GuiEmailKetQuaDuyetHoSoAsync(
            int? nguoiNhanId,
            string hoTen,
            string emailNhan,
            bool daPheDuyet,
            string? lyDoTuChoi = null,
            bool dungHopThuGiaLap = false)
        {
            string trangThaiText = daPheDuyet ? "ĐÃ ĐƯỢC PHÊ DUYỆT (Chính thức)" : "BỊ TỪ CHỐI — CẦN CHỈNH SỬA LẠI";
            string tieuDe = $"[QLCT] Kết quả duyệt hồ sơ nhân sự: {trangThaiText}";
            string portalUrl = $"{_settings.WebAppUrl.TrimEnd('/')}/HoSoCuaToi";
            string tomTat = daPheDuyet
                ? $"Hồ sơ nhân sự của {hoTen} đã được phê duyệt sang trạng thái Chính thức."
                : $"Hồ sơ nhân sự của {hoTen} bị từ chối. Lý do: {lyDoTuChoi}";

            string accentColor = daPheDuyet ? "#059669" : "#DC2626";
            string lyDoHtml = !daPheDuyet && !string.IsNullOrWhiteSpace(lyDoTuChoi)
                ? $"<div style=\"background:#FEF2F2;border-left:4px solid #DC2626;padding:12px 16px;margin:16px 0;\"><strong>Lý do từ chối:</strong><br/>{WebUtility.HtmlEncode(lyDoTuChoi)}</div>"
                : string.Empty;

            string htmlBody = $@"<!DOCTYPE html>
<html lang=""vi""><head><meta charset=""utf-8"" /></head>
<body style=""font-family:'Segoe UI',Arial,sans-serif;background:#f4f6f9;padding:24px;color:#1e293b;"">
  <div style=""max-width:600px;margin:0 auto;background:#ffffff;border-radius:10px;overflow:hidden;border:1px solid #e2e8f0;"">
    <div style=""background:{accentColor};color:#ffffff;padding:20px 24px;"">
      <h2 style=""margin:0;font-size:18px;"">Thông báo Kết quả Duyệt Hồ sơ Nhân sự</h2>
    </div>
    <div style=""padding:24px;"">
      <p>Xin chào <strong>{WebUtility.HtmlEncode(hoTen)}</strong>,</p>
      <p>Hồ sơ tự khai của bạn hiện có kết quả: <strong style=""color:{accentColor};"">{WebUtility.HtmlEncode(trangThaiText)}</strong>.</p>
      {lyDoHtml}
      <p style=""margin:20px 0;"">
        <a href=""{WebUtility.HtmlEncode(portalUrl)}"" style=""display:inline-block;background:#0f172a;color:#ffffff;padding:10px 20px;text-decoration:none;border-radius:6px;font-weight:bold;"">Mở trang Hồ sơ cá nhân</a>
      </p>
    </div>
  </div>
</body></html>";

            if (dungHopThuGiaLap)
            {
                return await SaveToTestMailboxAndLogAsync(
                    nguoiNhanId: nguoiNhanId,
                    emailNhan: emailNhan,
                    loaiEmail: "DUYET_HO_SO",
                    tieuDe: tieuDe,
                    noiDungTomTat: tomTat,
                    htmlBody: htmlBody,
                    filePrefix: daPheDuyet ? "duyet_hoso_ok" : "duyet_hoso_reject");
            }

            return await SendAndLogAsync(
                nguoiNhanId: nguoiNhanId,
                emailNhan: emailNhan,
                loaiEmail: "DUYET_HO_SO",
                tieuDe: tieuDe,
                noiDungTomTat: tomTat,
                htmlBody: htmlBody);
        }

        // ============================================================
        // B2 (AC-08): Gửi lại (Retry) email lỗi trên ĐÚNG bản ghi nghiệp vụ
        // Không tạo phân công trùng, không tạo bản ghi email trùng
        // ============================================================
        public async Task<(bool ThanhCong, string ThongBao, LichSuEmailDTO? DuLieu)> GuiLaiEmailAsync(
            int maEmail,
            int? nguoiThucHienId = null,
            bool dungHopThuGiaLap = false)
        {
            var log = await _context.LichSuEmails
                .Include(e => e.NguoiNhan)
                .Include(e => e.NguoiThuLai)
                .FirstOrDefaultAsync(e => e.MaEmail == maEmail);

            if (log == null)
                return (false, $"Không tìm thấy bản ghi lịch sử email có mã ID = {maEmail}.", null);

            if (string.IsNullOrWhiteSpace(log.EmailNhan) || log.EmailNhan == "(trống)")
                return (false, "Bản ghi email không có địa chỉ email người nhận hợp lệ để gửi lại.", null);

            string htmlBody = !string.IsNullOrWhiteSpace(log.NoiDungHtml)
                ? log.NoiDungHtml
                : $"<html><body style=\"font-family:Segoe UI,Arial,sans-serif;\"><h3>{WebUtility.HtmlEncode(log.TieuDe)}</h3><p>{WebUtility.HtmlEncode(log.NoiDungTomTat ?? string.Empty)}</p></body></html>";

            var now = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified);
            log.SoLanGui += 1;
            log.LanThuLaiCuoi = now;
            log.NguoiThuLaiId = nguoiThucHienId;

            bool thanhCong = false;
            string ketQuaMsg;

            if (dungHopThuGiaLap)
            {
                try
                {
                    string mailDropDir = Path.Combine(AppContext.BaseDirectory, "MailDrop");
                    Directory.CreateDirectory(mailDropDir);

                    string senderAddr = IsPlaceholderSmtpConfig() ? "noreply@saotrungnam.vn" : _settings.SenderEmail;
                    using var message = new MailMessage
                    {
                        From = new MailAddress(senderAddr, _settings.SenderName, Encoding.UTF8),
                        Subject = log.TieuDe,
                        SubjectEncoding = Encoding.UTF8,
                        Body = htmlBody,
                        BodyEncoding = Encoding.UTF8,
                        IsBodyHtml = true
                    };
                    message.To.Add(new MailAddress(log.EmailNhan.Trim()));

                    using var client = new SmtpClient
                    {
                        DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                        PickupDirectoryLocation = mailDropDir
                    };
                    await client.SendMailAsync(message);

                    thanhCong = true;
                    log.TrangThaiGui = "Thành công";
                    log.LoiChiTiet = $"[Hộp thư kiểm thử AC-08] Đã gửi lại thành công trên cùng bản ghi #Email{log.MaEmail}"
                        + (log.MaPhanCong.HasValue ? $" / #PC{log.MaPhanCong}" : "")
                        + $" (lần gửi #{log.SoLanGui}, file .eml lưu tại MailDrop).";
                    ketQuaMsg = $"Đã gửi lại email #{log.MaEmail} tới '{log.EmailNhan}' thành công (lần gửi #{log.SoLanGui}, giữ nguyên bản ghi nghiệp vụ — AC-08).";
                }
                catch (Exception ex)
                {
                    thanhCong = false;
                    log.TrangThaiGui = "Thất bại";
                    log.LoiChiTiet = $"Lỗi xuất hộp thư kiểm thử (lần #{log.SoLanGui}): {ex.Message}";
                    ketQuaMsg = $"Gửi lại email #{log.MaEmail} thất bại: {ex.Message}";
                }
            }
            else if (IsPlaceholderSmtpConfig())
            {
                thanhCong = false;
                log.TrangThaiGui = "Thất bại";
                log.LoiChiTiet = $"Chưa cấu hình tài khoản SMTP thật trong appsettings.json (đã thử gửi lại lần #{log.SoLanGui}).";
                ketQuaMsg = $"Gửi lại email #{log.MaEmail} qua SMTP chưa thành công vì appsettings.json đang dùng cấu hình mẫu (đã tăng số lần gửi lên #{log.SoLanGui}). Bạn có thể cấu hình Gmail App Password hoặc dùng chế độ Hộp thư kiểm thử AC-08.";
            }
            else
            {
                try
                {
                    using var message = new MailMessage
                    {
                        From = new MailAddress(_settings.SenderEmail, _settings.SenderName, Encoding.UTF8),
                        Subject = log.TieuDe,
                        SubjectEncoding = Encoding.UTF8,
                        Body = htmlBody,
                        BodyEncoding = Encoding.UTF8,
                        IsBodyHtml = true
                    };
                    message.To.Add(new MailAddress(log.EmailNhan.Trim()));

                    using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
                    {
                        EnableSsl = _settings.EnableSsl,
                        DeliveryMethod = SmtpDeliveryMethod.Network,
                        UseDefaultCredentials = false,
                        Credentials = new NetworkCredential(_settings.SenderEmail, _settings.SenderPassword),
                        Timeout = 10000
                    };

                    await client.SendMailAsync(message);
                    thanhCong = true;
                    log.TrangThaiGui = "Thành công";
                    log.LoiChiTiet = null;
                    ketQuaMsg = $"Đã gửi lại email #{log.MaEmail} qua SMTP tới '{log.EmailNhan}' thành công (lần gửi #{log.SoLanGui}).";
                }
                catch (Exception ex)
                {
                    thanhCong = false;
                    log.TrangThaiGui = "Thất bại";
                    log.LoiChiTiet = $"[Lần #{log.SoLanGui}] {ex.Message}";
                    ketQuaMsg = $"Gửi lại email #{log.MaEmail} thất bại: {ex.Message}";
                }
            }

            // Ghi nhật ký hệ thống truy vết hành động gửi lại (AC-08)
            _context.NhatKyHeThongs.Add(new NhatKyHeThong
            {
                NguoiThucHienId = nguoiThucHienId,
                HanhDong = "GUI_LAI_EMAIL",
                DoiTuong = "lich_su_email",
                DoiTuongId = log.MaEmail.ToString(),
                MoTa = $"Gửi lại email #{log.MaEmail} ({log.LoaiEmail}) tới '{log.EmailNhan}' — Kết quả: {log.TrangThaiGui} (lần #{log.SoLanGui}).",
                DuLieuCu = $"SoLanGui={log.SoLanGui - 1}",
                DuLieuMoi = $"SoLanGui={log.SoLanGui}, TrangThai={log.TrangThaiGui}" + (log.MaPhanCong.HasValue ? $", MaPhanCong={log.MaPhanCong}" : ""),
                ThoiGian = now
            });

            await _context.SaveChangesAsync();

            var refreshed = await _context.LichSuEmails
                .Include(e => e.NguoiNhan)
                .Include(e => e.NguoiThuLai)
                .FirstAsync(e => e.MaEmail == maEmail);

            var dto = new LichSuEmailDTO
            {
                MaEmail = refreshed.MaEmail,
                NguoiNhanId = refreshed.NguoiNhanId,
                TenNguoiNhan = refreshed.NguoiNhan?.HoTen,
                EmailNhan = refreshed.EmailNhan,
                LoaiEmail = refreshed.LoaiEmail,
                TieuDe = refreshed.TieuDe,
                NoiDungTomTat = refreshed.NoiDungTomTat,
                TrangThaiGui = refreshed.TrangThaiGui,
                LoiChiTiet = refreshed.LoiChiTiet,
                ThoiGianGui = refreshed.ThoiGianGui,
                MaPhanCong = refreshed.MaPhanCong,
                MaCt = refreshed.MaCt,
                SoLanGui = refreshed.SoLanGui,
                LanThuLaiCuoi = refreshed.LanThuLaiCuoi,
                NguoiThuLaiId = refreshed.NguoiThuLaiId,
                TenNguoiThuLai = refreshed.NguoiThuLai?.HoTen
            };

            return (thanhCong, ketQuaMsg, dto);
        }

        // ============================================================
        // Gửi SMTP an toàn & lưu log vào bảng lich_su_email
        // ============================================================
        private async Task<(bool ThanhCong, string ThongBao)> SendAndLogAsync(
            int? nguoiNhanId,
            string emailNhan,
            string loaiEmail,
            string tieuDe,
            string noiDungTomTat,
            string htmlBody,
            int? maPhanCong = null,
            string? maCt = null)
        {
            bool thanhCong = false;
            string trangThaiGui = "Thất bại";
            string? loiChiTiet = null;

            if (string.IsNullOrWhiteSpace(emailNhan))
            {
                loiChiTiet = "Địa chỉ email người nhận đang để trống.";
                await SaveEmailLogSafeAsync(nguoiNhanId, "(trống)", loaiEmail, tieuDe, noiDungTomTat, htmlBody, trangThaiGui, loiChiTiet, maPhanCong, maCt);
                return (false, loiChiTiet);
            }

            if (IsPlaceholderSmtpConfig())
            {
                loiChiTiet = "Chưa cấu hình tài khoản SMTP thật trong appsettings.json (đang dùng giá trị mẫu).";
                _logger.LogWarning("Bỏ qua gửi SMTP thật tới {Email}: {Reason}", emailNhan, loiChiTiet);
                await SaveEmailLogSafeAsync(nguoiNhanId, emailNhan.Trim(), loaiEmail, tieuDe, noiDungTomTat, htmlBody, trangThaiGui, loiChiTiet, maPhanCong, maCt);
                return (false, loiChiTiet);
            }

            try
            {
                using var message = new MailMessage
                {
                    From = new MailAddress(_settings.SenderEmail, _settings.SenderName, Encoding.UTF8),
                    Subject = tieuDe,
                    SubjectEncoding = Encoding.UTF8,
                    Body = htmlBody,
                    BodyEncoding = Encoding.UTF8,
                    IsBodyHtml = true
                };
                message.To.Add(new MailAddress(emailNhan.Trim()));

                using var client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
                {
                    EnableSsl = _settings.EnableSsl,
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(_settings.SenderEmail, _settings.SenderPassword),
                    Timeout = 10000
                };

                await client.SendMailAsync(message);
                thanhCong = true;
                trangThaiGui = "Thành công";
            }
            catch (Exception ex)
            {
                thanhCong = false;
                trangThaiGui = "Thất bại";
                loiChiTiet = ex.Message;
                _logger.LogWarning(ex, "Gửi email tới {Email} thất bại (không làm gián đoạn API).", emailNhan);
            }

            await SaveEmailLogSafeAsync(nguoiNhanId, emailNhan.Trim(), loaiEmail, tieuDe, noiDungTomTat, htmlBody, trangThaiGui, loiChiTiet, maPhanCong, maCt);

            return thanhCong
                ? (true, "Đã gửi email thông báo thành công.")
                : (false, $"Không gửi được email: {loiChiTiet}");
        }

        private bool IsPlaceholderSmtpConfig()
        {
            return string.IsNullOrWhiteSpace(_settings.SmtpHost)
                || string.IsNullOrWhiteSpace(_settings.SenderEmail)
                || string.IsNullOrWhiteSpace(_settings.SenderPassword)
                || _settings.SenderEmail.Contains("your-email@", StringComparison.OrdinalIgnoreCase)
                || _settings.SenderPassword.Contains("YOUR_APP_PASSWORD", StringComparison.OrdinalIgnoreCase);
        }

        private async Task SaveEmailLogSafeAsync(
            int? nguoiNhanId,
            string emailNhan,
            string loaiEmail,
            string tieuDe,
            string noiDungTomTat,
            string htmlBody,
            string trangThaiGui,
            string? loiChiTiet,
            int? maPhanCong = null,
            string? maCt = null)
        {
            try
            {
                var log = new LichSuEmail
                {
                    NguoiNhanId = nguoiNhanId,
                    EmailNhan = emailNhan.Length > 150 ? emailNhan[..150] : emailNhan,
                    LoaiEmail = loaiEmail,
                    TieuDe = tieuDe.Length > 255 ? tieuDe[..255] : tieuDe,
                    NoiDungTomTat = noiDungTomTat,
                    NoiDungHtml = htmlBody,
                    TrangThaiGui = trangThaiGui,
                    LoiChiTiet = loiChiTiet,
                    MaPhanCong = maPhanCong,
                    MaCt = maCt,
                    SoLanGui = 1,
                    ThoiGianGui = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified)
                };

                _context.LichSuEmails.Add(log);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Không thể ghi lịch sử email vào bảng lich_su_email.");
            }
        }

        // ============================================================
        // HTML Templates tiếng Việt chuyên nghiệp
        // ============================================================
        private static string BuildAccountEmailHtml(
            string hoTen,
            string tenDangNhap,
            string matKhau,
            string tenVaiTro,
            string? tenPhongBan,
            string? chucDanh,
            string loginUrl)
        {
            string eHoTen = WebUtility.HtmlEncode(hoTen);
            string eUser = WebUtility.HtmlEncode(tenDangNhap);
            string ePass = WebUtility.HtmlEncode(matKhau);
            string eRole = WebUtility.HtmlEncode(tenVaiTro);
            string eDept = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(tenPhongBan) ? "Chưa cập nhật" : tenPhongBan);
            string eTitle = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(chucDanh) ? "Nhân viên" : chucDanh);
            string eUrl = WebUtility.HtmlEncode(loginUrl);

            return $@"<!DOCTYPE html>
<html lang=""vi"">
<head>
  <meta charset=""UTF-8"" />
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
</head>
<body style=""margin:0;padding:0;background-color:#f3f5f9;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;color:#1e293b;"">
  <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""padding:32px 16px;"">
    <tr>
      <td align=""center"">
        <table role=""presentation"" width=""600"" cellspacing=""0"" cellpadding=""0"" style=""max-width:600px;background:#ffffff;border-radius:12px;overflow:hidden;box-shadow:0 4px 20px rgba(15,41,66,0.08);"">
          <tr>
            <td style=""background:linear-gradient(135deg,#0f2942 0%,#1d4e89 100%);padding:28px 32px;color:#ffffff;"">
              <div style=""font-size:12px;letter-spacing:1.2px;text-transform:uppercase;opacity:0.85;"">HỆ THỐNG QUẢN LÝ CÔNG TRÌNH NỘI BỘ</div>
              <h1 style=""margin:8px 0 0;font-size:22px;font-weight:700;"">Chào mừng bạn đến với QLCT</h1>
            </td>
          </tr>
          <tr>
            <td style=""padding:28px 32px;"">
              <p style=""margin:0 0 14px;font-size:15px;line-height:1.6;"">Xin chào <strong>{eHoTen}</strong>,</p>
              <p style=""margin:0 0 20px;font-size:15px;line-height:1.6;color:#475569;"">
                Tài khoản truy cập <strong>Hệ thống Quản lý Công trình (QLCT)</strong> của bạn đã được khởi tạo. Dưới đây là thông tin đăng nhập của bạn:
              </p>

              <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""background:#f8fafc;border:1px solid #e2e8f0;border-radius:10px;padding:18px 20px;margin-bottom:22px;"">
                <tr>
                  <td style=""padding:6px 0;font-size:14px;color:#64748b;width:155px;"">Tên đăng nhập:</td>
                  <td style=""padding:6px 0;font-size:15px;font-weight:700;color:#0f2942;"">{eUser}</td>
                </tr>
                <tr>
                  <td style=""padding:6px 0;font-size:14px;color:#64748b;"">Mật khẩu:</td>
                  <td style=""padding:6px 0;font-size:15px;font-weight:700;color:#b45309;font-family:Consolas,monospace;"">{ePass}</td>
                </tr>
                <tr>
                  <td style=""padding:6px 0;font-size:14px;color:#64748b;"">Phòng ban:</td>
                  <td style=""padding:6px 0;font-size:14px;color:#1e293b;"">{eDept}</td>
                </tr>
                <tr>
                  <td style=""padding:6px 0;font-size:14px;color:#64748b;"">Chức danh / Vai trò:</td>
                  <td style=""padding:6px 0;font-size:14px;color:#1e293b;"">{eTitle} &bull; <strong>{eRole}</strong></td>
                </tr>
                <tr>
                  <td style=""padding:6px 0;font-size:14px;color:#64748b;"">Đường dẫn hệ thống:</td>
                  <td style=""padding:6px 0;font-size:14px;""><a href=""{eUrl}"" style=""color:#1d4e89;text-decoration:none;"">{eUrl}</a></td>
                </tr>
              </table>

              <div style=""text-align:center;margin:24px 0;"">
                <a href=""{eUrl}"" style=""display:inline-block;background:#1d4e89;color:#ffffff;font-weight:600;font-size:14px;text-decoration:none;padding:12px 28px;border-radius:8px;"">
                  Đăng nhập vào hệ thống
                </a>
              </div>

              <div style=""background:#fffbeb;border-left:4px solid #d97706;padding:12px 16px;border-radius:6px;font-size:13px;line-height:1.5;color:#92400e;"">
                <strong>Lưu ý bảo mật:</strong> Vui lòng không chia sẻ thông tin đăng nhập cho người khác và liên hệ Phòng Nhân sự / Quản trị hệ thống nếu có sai sót thông tin.
              </div>
            </td>
          </tr>
          <tr>
            <td style=""background:#f8fafc;padding:16px 32px;border-top:1px solid #e2e8f0;font-size:12px;color:#64748b;text-align:center;"">
              Email được gửi tự động từ Hệ thống Quản lý Công trình (QLCT). Vui lòng không trả lời trực tiếp email này.
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>";
        }

        private static string BuildAssignmentEmailHtml(
            string hoTen,
            string maCt,
            string tenCongTrinh,
            string vaiTroTrongCt,
            string? thoiGianThucHien,
            string? mucTieu,
            string? tomLuoc,
            DateOnly? ngayKhoiCong,
            DateOnly? ngayHoanThanhDuKien,
            string portalUrl)
        {
            string eHoTen = WebUtility.HtmlEncode(hoTen);
            string eMaCt = WebUtility.HtmlEncode(maCt);
            string eTenCt = WebUtility.HtmlEncode(tenCongTrinh);
            string eVaiTro = WebUtility.HtmlEncode(vaiTroTrongCt);

            string thoiGianHienThi = !string.IsNullOrWhiteSpace(thoiGianThucHien)
                ? thoiGianThucHien
                : (ngayKhoiCong.HasValue && ngayHoanThanhDuKien.HasValue
                    ? $"{ngayKhoiCong:dd/MM/yyyy} – {ngayHoanThanhDuKien:dd/MM/yyyy}"
                    : "Theo kế hoạch dự án");

            string eThoiGian = WebUtility.HtmlEncode(thoiGianHienThi);
            string eMucTieu = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(mucTieu) ? "Đảm bảo tiến độ, chất lượng và an toàn thi công." : mucTieu);
            string eTomLuoc = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(tomLuoc) ? "Xem chi tiết trên màn hình dự án sau khi đăng nhập." : tomLuoc);
            string eUrl = WebUtility.HtmlEncode(portalUrl);

            return $@"<!DOCTYPE html>
<html lang=""vi"">
<head>
  <meta charset=""UTF-8"" />
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />
</head>
<body style=""margin:0;padding:0;background-color:#f3f5f9;font-family:'Segoe UI',Roboto,Helvetica,Arial,sans-serif;color:#1e293b;"">
  <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""padding:32px 16px;"">
    <tr>
      <td align=""center"">
        <table role=""presentation"" width=""600"" cellspacing=""0"" cellpadding=""0"" style=""max-width:600px;background:#ffffff;border-radius:12px;overflow:hidden;box-shadow:0 4px 20px rgba(15,41,66,0.08);"">
          <tr>
            <td style=""background:linear-gradient(135deg,#0b3b2e 0%,#0f766e 100%);padding:28px 32px;color:#ffffff;"">
              <div style=""font-size:12px;letter-spacing:1.2px;text-transform:uppercase;opacity:0.85;"">THÔNG BÁO PHÂN CÔNG DỰ ÁN</div>
              <h1 style=""margin:8px 0 0;font-size:21px;font-weight:700;"">[{eMaCt}] {eTenCt}</h1>
            </td>
          </tr>
          <tr>
            <td style=""padding:28px 32px;"">
              <p style=""margin:0 0 14px;font-size:15px;line-height:1.6;"">Xin chào <strong>{eHoTen}</strong>,</p>
              <p style=""margin:0 0 20px;font-size:15px;line-height:1.6;color:#475569;"">
                Bạn vừa được phân công tham gia dự án trên <strong>Hệ thống Quản lý Công trình (QLCT)</strong> với thông tin chi tiết như sau:
              </p>

              <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""background:#f8fafc;border:1px solid #e2e8f0;border-radius:10px;padding:18px 20px;margin-bottom:22px;"">
                <tr>
                  <td style=""padding:7px 0;font-size:14px;color:#64748b;width:165px;vertical-align:top;"">Mã dự án:</td>
                  <td style=""padding:7px 0;font-size:15px;font-weight:700;color:#0f2942;"">{eMaCt}</td>
                </tr>
                <tr>
                  <td style=""padding:7px 0;font-size:14px;color:#64748b;vertical-align:top;"">Tên dự án:</td>
                  <td style=""padding:7px 0;font-size:15px;font-weight:600;color:#0f2942;"">{eTenCt}</td>
                </tr>
                <tr>
                  <td style=""padding:7px 0;font-size:14px;color:#64748b;vertical-align:top;"">Vai trò được giao:</td>
                  <td style=""padding:7px 0;"">
                    <span style=""display:inline-block;background:#ccfbf1;color:#115e59;font-weight:700;font-size:13px;padding:4px 12px;border-radius:999px;"">{eVaiTro}</span>
                  </td>
                </tr>
                <tr>
                  <td style=""padding:7px 0;font-size:14px;color:#64748b;vertical-align:top;"">Thời gian thực hiện:</td>
                  <td style=""padding:7px 0;font-size:14px;color:#1e293b;"">{eThoiGian}</td>
                </tr>
                <tr>
                  <td style=""padding:7px 0;font-size:14px;color:#64748b;vertical-align:top;"">Mục tiêu dự án:</td>
                  <td style=""padding:7px 0;font-size:14px;line-height:1.5;color:#1e293b;"">{eMucTieu}</td>
                </tr>
                <tr>
                  <td style=""padding:7px 0;font-size:14px;color:#64748b;vertical-align:top;"">Tóm lược:</td>
                  <td style=""padding:7px 0;font-size:14px;line-height:1.5;color:#475569;"">{eTomLuoc}</td>
                </tr>
              </table>

              <div style=""text-align:center;margin:24px 0 8px;"">
                <a href=""{eUrl}"" style=""display:inline-block;background:#0f766e;color:#ffffff;font-weight:600;font-size:14px;text-decoration:none;padding:12px 28px;border-radius:8px;"">
                  Truy cập không gian dự án
                </a>
              </div>
            </td>
          </tr>
          <tr>
            <td style=""background:#f8fafc;padding:16px 32px;border-top:1px solid #e2e8f0;font-size:12px;color:#64748b;text-align:center;"">
              Email được gửi tự động từ Hệ thống Quản lý Công trình (QLCT). Bạn chỉ thấy dự án này khi quyền phân công đang ở trạng thái Đang tham gia.
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>";
        }
    }
}
