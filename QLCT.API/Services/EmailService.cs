using System.Net;
using System.Net.Mail;
using System.Text;
using Microsoft.Extensions.Options;
using QLCT.DAO.Entities;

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
            string? chucDanh = null);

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
            DateOnly? ngayHoanThanhDuKien = null);
    }

    public class EmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ProjectQlcongTrinhLtcsdlContext _context;
        private readonly ILogger<EmailService> _logger;

        public EmailService(
            IOptions<EmailSettings> options,
            ProjectQlcongTrinhLtcsdlContext context,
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
            string? chucDanh = null)
        {
            string tieuDe = $"[QLCT] Thông tin tài khoản đăng nhập hệ thống - {hoTen}";
            string loginUrl = $"{_settings.WebAppUrl.TrimEnd('/')}/Account/Login";
            string tomTat = $"Cấp tài khoản '{tenDangNhap}' (Vai trò: {tenVaiTro}) cho {hoTen}.";

            string htmlBody = BuildAccountEmailHtml(
                hoTen, tenDangNhap, matKhau, tenVaiTro, tenPhongBan, chucDanh, loginUrl);

            return await SendAndLogAsync(
                nguoiNhanId: nguoiNhanId,
                emailNhan: emailNhan,
                loaiEmail: "CAP_TAI_KHOAN",
                tieuDe: tieuDe,
                noiDungTomTat: tomTat,
                htmlBody: htmlBody);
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
            DateOnly? ngayHoanThanhDuKien = null)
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
                htmlBody: htmlBody);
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
            string htmlBody)
        {
            bool thanhCong = false;
            string trangThaiGui = "Thất bại";
            string? loiChiTiet = null;

            if (string.IsNullOrWhiteSpace(emailNhan))
            {
                loiChiTiet = "Địa chỉ email người nhận đang để trống.";
                await SaveEmailLogSafeAsync(nguoiNhanId, "(trống)", loaiEmail, tieuDe, noiDungTomTat, trangThaiGui, loiChiTiet);
                return (false, loiChiTiet);
            }

            if (IsPlaceholderSmtpConfig())
            {
                loiChiTiet = "Chưa cấu hình tài khoản SMTP thật trong appsettings.json (đang dùng giá trị mẫu).";
                _logger.LogWarning("Bỏ qua gửi SMTP thật tới {Email}: {Reason}", emailNhan, loiChiTiet);
                await SaveEmailLogSafeAsync(nguoiNhanId, emailNhan.Trim(), loaiEmail, tieuDe, noiDungTomTat, trangThaiGui, loiChiTiet);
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

            await SaveEmailLogSafeAsync(nguoiNhanId, emailNhan.Trim(), loaiEmail, tieuDe, noiDungTomTat, trangThaiGui, loiChiTiet);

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
            string trangThaiGui,
            string? loiChiTiet)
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
                    TrangThaiGui = trangThaiGui,
                    LoiChiTiet = loiChiTiet,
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
