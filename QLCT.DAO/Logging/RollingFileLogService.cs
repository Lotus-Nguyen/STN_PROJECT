using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using QLCT.DTO;

namespace QLCT.DAO.Logging
{
    /// <summary>
    /// Phần 4: Dịch vụ ghi & đọc file .log rolling theo ngày trên server (thread-safe, UTF-8).
    /// Tách rõ 2 luồng log:
    ///   - activity-yyyy-MM-dd.log : Nhật ký hoạt động (đăng nhập, đăng xuất, thao tác quan trọng)
    ///   - error-yyyy-MM-dd.log    : Nhật ký lỗi Backend/API từ GlobalExceptionMiddleware
    /// </summary>
    public static class RollingFileLogService
    {
        private static readonly object WriteLock = new();
        private static readonly Regex SafeLogFileNameRegex = new(@"^[a-zA-Z0-9_\-\.]+\.log$", RegexOptions.Compiled);
        private static readonly Regex DateInNameRegex = new(@"(\d{4}-\d{2}-\d{2})", RegexOptions.Compiled);
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        private static string _logsRootDirectory = Path.Combine(AppContext.BaseDirectory, "Logs");

        public static string LogsRootDirectory => _logsRootDirectory;

        public static void ConfigureRootDirectory(string rootDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory)) return;
            _logsRootDirectory = Path.GetFullPath(rootDirectory);
            Directory.CreateDirectory(_logsRootDirectory);
        }

        public static void WriteActivity(
            int? nguoiThucHienId,
            string hanhDong,
            string doiTuong,
            string? doiTuongId = null,
            string? moTa = null,
            string? duLieuCu = null,
            string? duLieuMoi = null)
        {
            try
            {
                var now = DateTime.Now;
                string fileName = $"activity-{now:yyyy-MM-dd}.log";
                var sb = new StringBuilder();
                sb.Append($"[{now:yyyy-MM-dd HH:mm:ss.fff}] [ACTIVITY] ");
                sb.Append($"[UserId={(nguoiThucHienId.HasValue ? nguoiThucHienId.Value.ToString() : "SYSTEM")}] ");
                sb.Append($"[{SanitizeSingleLine(hanhDong)}] ");
                sb.Append($"[{SanitizeSingleLine(doiTuong)}{(string.IsNullOrWhiteSpace(doiTuongId) ? "" : $"#{SanitizeSingleLine(doiTuongId)}")}] ");
                sb.Append(SanitizeSingleLine(moTa));

                if (!string.IsNullOrWhiteSpace(duLieuCu) || !string.IsNullOrWhiteSpace(duLieuMoi))
                {
                    sb.Append($" | Change: {SanitizeSingleLine(duLieuCu ?? "-")} -> {SanitizeSingleLine(duLieuMoi ?? "-")}");
                }

                AppendLineSafe(fileName, sb.ToString());
            }
            catch
            {
                // Best-effort: lỗi IO file log không được làm sập luồng nghiệp vụ chính
            }
        }

        public static void WriteError(
            string mucDo,
            int statusCode,
            string httpMethod,
            string path,
            int? userId,
            string? ipAddress,
            string traceId,
            Exception ex,
            long? dbErrorLogId = null)
        {
            try
            {
                var now = DateTime.Now;
                string fileName = $"error-{now:yyyy-MM-dd}.log";
                var sb = new StringBuilder();
                sb.AppendLine($"[{now:yyyy-MM-dd HH:mm:ss.fff}] [{mucDo.ToUpperInvariant()}] [HTTP {statusCode}] [{httpMethod} {path}] [UserId={(userId.HasValue && userId.Value > 0 ? userId.Value.ToString() : "ANON")}] [IP={ipAddress ?? "-"}] [TraceId={traceId}] [DbErrorId={(dbErrorLogId.HasValue ? dbErrorLogId.Value.ToString() : "-")}]");
                sb.AppendLine($"  Exception: {ex.GetType().FullName}: {ex.Message}");
                if (ex.InnerException != null)
                {
                    sb.AppendLine($"  InnerException: {ex.InnerException.GetType().FullName}: {ex.InnerException.Message}");
                }
                if (!string.IsNullOrWhiteSpace(ex.StackTrace))
                {
                    foreach (var line in ex.StackTrace.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries).Take(12))
                    {
                        sb.AppendLine($"    {line.TrimEnd()}");
                    }
                }
                sb.AppendLine("--------------------------------------------------------------------------------");

                AppendRawSafe(fileName, sb.ToString());
            }
            catch
            {
                // Best-effort
            }
        }

        public static List<LogFileInfoDTO> ListLogFiles(string? loaiLog = null)
        {
            Directory.CreateDirectory(_logsRootDirectory);
            var files = Directory.GetFiles(_logsRootDirectory, "*.log", SearchOption.TopDirectoryOnly);
            var result = new List<LogFileInfoDTO>();

            foreach (var fullPath in files)
            {
                var fi = new FileInfo(fullPath);
                string loai = DetectLogType(fi.Name);
                if (!string.IsNullOrWhiteSpace(loaiLog) &&
                    !string.Equals(loai, loaiLog.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string ngay = DateInNameRegex.Match(fi.Name) is { Success: true } m
                    ? m.Groups[1].Value
                    : fi.LastWriteTime.ToString("yyyy-MM-dd");

                result.Add(new LogFileInfoDTO
                {
                    TenFile = fi.Name,
                    LoaiLog = loai,
                    NgayLog = ngay,
                    KichThuocBytes = fi.Length,
                    KichThuocHienThi = FormatFileSize(fi.Length),
                    SoDong = CountLinesSafe(fullPath),
                    LanCapNhatCuoi = fi.LastWriteTime
                });
            }

            return result
                .OrderByDescending(x => x.NgayLog)
                .ThenByDescending(x => x.LanCapNhatCuoi)
                .ThenBy(x => x.TenFile)
                .ToList();
        }

        public static string? ResolveSafeLogPath(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return null;
            string cleanName = fileName.Trim();
            if (cleanName.Contains('/') || cleanName.Contains('\\') || cleanName.Contains(".."))
                return null;
            if (!SafeLogFileNameRegex.IsMatch(cleanName))
                return null;

            Directory.CreateDirectory(_logsRootDirectory);
            string allowedRoot = Path.GetFullPath(_logsRootDirectory);
            string fullPath = Path.GetFullPath(Path.Combine(allowedRoot, cleanName));

            if (!fullPath.StartsWith(allowedRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                return null;

            return File.Exists(fullPath) ? fullPath : null;
        }

        public static LogFilePreviewDTO? ReadTail(string fileName, int maxLines = 200)
        {
            string? fullPath = ResolveSafeLogPath(fileName);
            if (fullPath == null) return null;

            if (maxLines <= 0) maxLines = 100;
            if (maxLines > 1000) maxLines = 1000;

            var allLines = new List<string>();
            using (var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(fs, Encoding.UTF8))
            {
                while (!reader.EndOfStream)
                {
                    var line = reader.ReadLine();
                    if (line != null) allLines.Add(line);
                }
            }

            var tail = allLines.Count <= maxLines
                ? allLines
                : allLines.Skip(allLines.Count - maxLines).ToList();

            var fi = new FileInfo(fullPath);
            return new LogFilePreviewDTO
            {
                TenFile = fi.Name,
                LoaiLog = DetectLogType(fi.Name),
                KichThuocBytes = fi.Length,
                TongSoDong = allLines.Count,
                SoDongHienThi = tail.Count,
                NoiDung = string.Join(Environment.NewLine, tail)
            };
        }

        public static byte[]? ReadAllBytesSafe(string fileName)
        {
            string? fullPath = ResolveSafeLogPath(fileName);
            if (fullPath == null) return null;

            using var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var ms = new MemoryStream();
            fs.CopyTo(ms);
            return ms.ToArray();
        }

        private static void AppendLineSafe(string fileName, string line)
        {
            AppendRawSafe(fileName, line + Environment.NewLine);
        }

        private static void AppendRawSafe(string fileName, string content)
        {
            lock (WriteLock)
            {
                Directory.CreateDirectory(_logsRootDirectory);
                string fullPath = Path.Combine(_logsRootDirectory, fileName);
                File.AppendAllText(fullPath, content, Utf8NoBom);
            }
        }

        private static int CountLinesSafe(string fullPath)
        {
            try
            {
                int count = 0;
                using var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new StreamReader(fs, Encoding.UTF8);
                while (reader.ReadLine() != null) count++;
                return count;
            }
            catch
            {
                return 0;
            }
        }

        private static string DetectLogType(string fileName)
        {
            if (fileName.StartsWith("error-", StringComparison.OrdinalIgnoreCase)) return "Error";
            if (fileName.StartsWith("activity-", StringComparison.OrdinalIgnoreCase)) return "Activity";
            return "System";
        }

        private static string SanitizeSingleLine(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "-";
            return value.Replace("\r", " ").Replace("\n", " ").Trim();
        }

        private static string FormatFileSize(long bytes)
        {
            if (bytes < 1024) return $"{bytes} B";
            if (bytes < 1024 * 1024) return $"{bytes / 1024.0:0.##} KB";
            return $"{bytes / (1024.0 * 1024.0):0.##} MB";
        }
    }
}
