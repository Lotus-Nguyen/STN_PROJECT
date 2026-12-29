using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using QLCT.API.Helpers;
using QLCT.DAO.Entities;
using QLCT.DAO.Logging;
using QLCT.DTO;

namespace QLCT.API.Middleware
{
    /// <summary>
    /// Phần 4: Global Exception Handling Middleware tập trung cho toàn bộ QLCT.API.
    /// Tự động bắt mọi exception (PostgreSQL/Npgsql -> 503, lỗi hệ thống -> 500),
    /// ghi đồng thời vào bảng chỉ đọc 'system_error_log' (Append-Only DB) và tệp rolling 'Logs/error-yyyy-MM-dd.log',
    /// sau đó trả về chuẩn JSON ApiResponseDTO mà không làm lộ stack trace ra ngoài client.
    /// </summary>
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex) when (ex is PostgresException || ex is NpgsqlException || ex.InnerException is PostgresException || ex.InnerException is NpgsqlException)
            {
                var pgEx = ex as PostgresException ?? ex.InnerException as PostgresException;
                string msg = pgEx?.SqlState switch
                {
                    "28P01" => "Sai mật khẩu kết nối PostgreSQL! Vui lòng kiểm tra Password trong QLCT.API/appsettings.json.",
                    "3D000" => "Chưa tìm thấy cơ sở dữ liệu 'STN_QLCongTrinh' trên PostgreSQL.",
                    _ => $"Lỗi cơ sở dữ liệu PostgreSQL: {pgEx?.MessageText ?? ex.Message}"
                };

                _logger.LogError(ex, "Lỗi PostgreSQL tại {Method} {Path}: {Message}", context.Request.Method, context.Request.Path, msg);

                long? dbLogId = await GhiLoiVaoDatabaseAsync(context, ex, "Critical", StatusCodes.Status503ServiceUnavailable);
                GhiLoiRaFile(context, ex, "Critical", StatusCodes.Status503ServiceUnavailable, dbLogId);

                await TraVeLoiJsonAsync(
                    context,
                    StatusCodes.Status503ServiceUnavailable,
                    msg,
                    "DATABASE_ERROR",
                    dbLogId);
            }
            catch (Exception ex)
            {
                await HandleUnhandledExceptionAsync(context, ex, _logger);
            }
        }

        /// <summary>
        /// Xử lý ngoại lệ tập trung: ghi đồng thời vào bảng system_error_log (DB) + tệp Logs/error-yyyy-MM-dd.log
        /// và trả HTTP 500 JSON chuẩn hóa. Được gọi từ catch của Middleware (hoặc trực tiếp khi chạy mô phỏng dưới Visual Studio Debugger).
        /// </summary>
        public static async Task HandleUnhandledExceptionAsync(HttpContext context, Exception ex, ILogger? logger = null)
        {
            string mucDo = XacDinhMucDoLoi(ex);
            logger?.LogError(ex, "Ngoại lệ chưa xử lý ({MucDo}) tại {Method} {Path}", mucDo, context.Request.Method, context.Request.Path);

            long? dbLogId = await GhiLoiVaoDatabaseAsync(context, ex, mucDo, StatusCodes.Status500InternalServerError);
            GhiLoiRaFile(context, ex, mucDo, StatusCodes.Status500InternalServerError, dbLogId);

            await TraVeLoiJsonAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "Đã xảy ra lỗi hệ thống ngoài ý muốn. Sự cố đã được tự động ghi nhận vào nhật ký lỗi.",
                "INTERNAL_SERVER_ERROR",
                dbLogId);
        }

        private static string XacDinhMucDoLoi(Exception ex)
        {
            if (ex is OutOfMemoryException || ex is StackOverflowException)
                return "Critical";
            if (ex is TimeoutException || ex is OperationCanceledException)
                return "Warning";
            return "Error";
        }

        private static async Task<long?> GhiLoiVaoDatabaseAsync(HttpContext context, Exception ex, string mucDo, int statusCode)
        {
            try
            {
                using var scope = context.RequestServices.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ProjectQlcongTrinhSTNContext>();
                int uid = context.User?.GetUserId() ?? 0;

                var entry = new SystemErrorLog
                {
                    MucDo = mucDo,
                    NguonLoi = ex.Source ?? ex.GetType().Name,
                    DuongDanApi = $"{context.Request.Method} {context.Request.Path.Value}",
                    MaTrangThai = statusCode,
                    ThongDiepLoi = ex.Message,
                    StackTrace = ex.StackTrace,
                    NguoiDungId = uid > 0 ? uid : null,
                    IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                    ThoiGian = DateTime.SpecifyKind(DateTime.Now, DateTimeKind.Unspecified)
                };

                db.SystemErrorLogs.Add(entry);
                await db.SaveChangesAsync();
                return entry.MaLoi;
            }
            catch
            {
                // Không để lỗi DB che mất quá trình ghi file .log và trả response chuẩn
                return null;
            }
        }

        private static void GhiLoiRaFile(HttpContext context, Exception ex, string mucDo, int statusCode, long? dbLogId)
        {
            int uid = context.User?.GetUserId() ?? 0;
            RollingFileLogService.WriteError(
                mucDo: mucDo,
                statusCode: statusCode,
                httpMethod: context.Request.Method,
                path: context.Request.Path.Value ?? "/",
                userId: uid > 0 ? uid : null,
                ipAddress: context.Connection.RemoteIpAddress?.ToString(),
                traceId: context.TraceIdentifier,
                ex: ex,
                dbErrorLogId: dbLogId);
        }

        private static async Task TraVeLoiJsonAsync(
            HttpContext context,
            int statusCode,
            string message,
            string errorCode,
            long? dbLogId)
        {
            if (context.Response.HasStarted) return;

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json; charset=utf-8";

            var payload = ApiResponseDTO<object?>.Fail(
                message: message,
                errorCode: errorCode,
                meta: new
                {
                    traceId = context.TraceIdentifier,
                    maLoi = dbLogId,
                    thoiGian = DateTime.Now
                });

            await context.Response.WriteAsJsonAsync(payload);
        }
    }
}
