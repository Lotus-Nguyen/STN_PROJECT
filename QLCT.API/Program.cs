using Microsoft.EntityFrameworkCore;
using Npgsql;
using QLCT.DAO.Entities;
using QLCT.DAO;
using QLCT.BUS;
using QLCT.API.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Bật CORS để Frontend của BA (React / Vue / Next.js / HTML) gọi API mượt mà không bị trình duyệt chặn
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontendBA", policy =>
    {
        policy
            .SetIsOriginAllowed(_ => true)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Dòng kết nối PostgreSQL (hỗ trợ cả định dạng chuẩn Host=... và URI postgresql://... của Neon/Render)
static string ChuanHoaChuoiKetNoi(string? raw)
{
    if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
    string trimmed = raw.Trim();
    if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        return trimmed;
    }

    var uri = new Uri(trimmed);
    var userInfo = uri.UserInfo.Split(':', 2);
    var csb = new NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Database = uri.AbsolutePath.TrimStart('/'),
        Username = Uri.UnescapeDataString(userInfo[0]),
        Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
        SslMode = SslMode.Require
    };

    return csb.ConnectionString;
}

var defaultConn = ChuanHoaChuoiKetNoi(builder.Configuration.GetConnectionString("DefaultConnection"));
builder.Services.AddDbContext<ProjectQlcongTrinhLtcsdlContext>(options =>
    options.UseNpgsql(defaultConn));

// Cấu hình SMTP & đăng ký EmailService
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<IEmailService>(sp => sp.GetRequiredService<EmailService>());

// Đăng ký các lớp DAO và BUS (Dependency Injection)
builder.Services.AddScoped<NhatKyHeThongDAO>();
builder.Services.AddScoped<NhatKyHeThongBUS>();
builder.Services.AddScoped<PhongBanDAO>();
builder.Services.AddScoped<PhongBanBUS>();
builder.Services.AddScoped<NguoiDungDAO>();
builder.Services.AddScoped<NguoiDungBUS>();
builder.Services.AddScoped<NhanSuDAO>();
builder.Services.AddScoped<NhanSuBUS>();
builder.Services.AddScoped<CongTrinhDAO>();
builder.Services.AddScoped<CongTrinhBUS>();
builder.Services.AddScoped<PhanCongDAO>();
builder.Services.AddScoped<PhanCongBUS>();
builder.Services.AddScoped<NhatKyDAO>();
builder.Services.AddScoped<NhatKyBUS>();
builder.Services.AddScoped<VatTuDAO>();
builder.Services.AddScoped<VatTuBUS>();

var app = builder.Build();

// Bắt lỗi kết nối/xác thực PostgreSQL trả JSON tiếng Việt rõ ràng thay vì lỗi 500 khó hiểu
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex) when (ex is PostgresException || ex is NpgsqlException || ex.InnerException is PostgresException || ex.InnerException is NpgsqlException)
    {
        var pgEx = ex as PostgresException ?? ex.InnerException as PostgresException;
        string msg = pgEx?.SqlState switch
        {
            "28P01" => "Sai mật khẩu kết nối PostgreSQL! Vui lòng mở file QLCT.API/appsettings.json và sửa Password=... trong DefaultConnection khớp với mật khẩu PostgreSQL trên máy bạn.",
            "3D000" => "Chưa tìm thấy cơ sở dữ liệu 'STN_QLCongTrinh' trên PostgreSQL. Vui lòng tạo database và chạy script khởi tạo trong thư mục Database.",
            _ => $"Không kết nối được tới máy chủ PostgreSQL ({pgEx?.MessageText ?? ex.Message}). Vui lòng kiểm tra dịch vụ PostgreSQL và chuỗi kết nối DefaultConnection."
        };

        app.Logger.LogError(ex, "Lỗi kết nối PostgreSQL: {Message}", msg);
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsJsonAsync(new { message = msg });
        }
    }
});

// Configure the HTTP request pipeline.
bool enableSwagger = app.Environment.IsDevelopment() ||
    builder.Configuration.GetValue<bool>("EnableSwagger");
if (enableSwagger)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Render/Docker reverse proxy đã xử lý HTTPS ở tầng ngoài
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RENDER")))
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowFrontendBA");

// B1 (AC-07): Middleware kiểm tra trạng thái & phiên bản phiên trên mọi API request có gắn X-User-Id
// Giúp cả QLCT.Web lẫn Frontend của BA bị từ chối tức thì (401 Unauthorized) ngay khi Admin thu hồi/khóa tài khoản.
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? string.Empty;
    bool boQua = path.StartsWith("/health", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("/api/NguoiDung/login", StringComparison.OrdinalIgnoreCase)
        || path.Contains("/kiem-tra-phien", StringComparison.OrdinalIgnoreCase);

    if (!boQua &&
        context.Request.Headers.TryGetValue("X-User-Id", out var uidValues) &&
        int.TryParse(uidValues.FirstOrDefault(), out int userId) &&
        userId > 0)
    {
        int? phienBan = null;
        if (context.Request.Headers.TryGetValue("X-Session-Version", out var verValues) &&
            int.TryParse(verValues.FirstOrDefault(), out int ver))
        {
            phienBan = ver;
        }

        var ndDao = context.RequestServices.GetRequiredService<NguoiDungDAO>();
        var check = ndDao.KiemTraPhien(userId, phienBan);
        if (!check.HopLe)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/json; charset=utf-8";
            await context.Response.WriteAsJsonAsync(new
            {
                message = check.ThongBao,
                maLoi = "SESSION_REVOKED",
                trangThai = check.TrangThai
            });
            return;
        }
    }

    await next();
});

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "QLCT.API" }));

app.UseAuthorization();

app.MapControllers();

app.Run();
