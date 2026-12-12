namespace QLCT.API.Services
{
    public class EmailSettings
    {
        public string SmtpHost { get; set; } = "smtp.gmail.com";
        public int SmtpPort { get; set; } = 587;
        public string SenderName { get; set; } = "Hệ thống Quản lý Công trình (QLCT)";
        public string SenderEmail { get; set; } = string.Empty;
        public string SenderPassword { get; set; } = string.Empty;

        public bool EnableSsl { get; set; } = true;
        public string WebAppUrl { get; set; } = "http://localhost:5104";
    }
}
