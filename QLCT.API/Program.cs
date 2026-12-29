using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Npgsql;
using QLCT.API.Helpers;
using QLCT.API.Middleware;
using QLCT.API.Services;
using QLCT.BUS;
using QLCT.DAO;
using QLCT.DAO.Entities;
using QLCT.DAO.Logging;
using QLCT.DTO;

var builder = WebApplication.CreateBuilder(args);

// Add Controllers + chuẩn hóa lỗi ModelState validation sang format JSON thống nhất (data, meta, errorCode, message, fieldErrors)
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var fieldErrors = context.ModelState
                .Where(x => x.Value != null && x.Value.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors
                        .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Giá trị không hợp lệ." : e.ErrorMessage)
                        .ToArray());

            var payload = ApiResponseDTO<object?>.Fail(
                message: "Dữ liệu đầu vào không hợp lệ.",
                errorCode: "VALIDATION_ERROR",
                fieldErrors: fieldErrors);

            return new BadRequestObjectResult(payload);
        };
    });

builder.Services.AddEndpointsApiExplorer();

// Cấu hình Swagger hỗ trợ nút Authorize (JWT Bearer Token)
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "STN — QLCT API",
        Version = "v1.2",
        Description = "API Hệ thống Quản lý Công trình STN (JWT Bearer Authentication & Unified JSON Response)"
    });

    var jwtScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Nhập JWT token (chỉ cần dán chuỗi token, hoặc gõ: Bearer {token})",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference
        {
            Id = JwtBearerDefaults.AuthenticationScheme,
            Type = ReferenceType.SecurityScheme
        }
    };

    c.AddSecurityDefinition(jwtScheme.Reference.Id, jwtScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { jwtScheme, Array.Empty<string>() }
    });
});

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

// Cấu hình JWT Settings & Authentication (AddJwtBearer)
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
builder.Services.AddScoped<JwtService>();

var jwtSection = builder.Configuration.GetSection("JwtSettings");
var jwtSecret = jwtSection["SecretKey"];
if (string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
{
    jwtSecret = "STN_QLCT_JWT_FallbackSecretKey_2026_Min32Chars!";
}
var jwtIssuer = jwtSection["Issuer"] ?? "QLCT.API";
var jwtAudience = jwtSection["Audience"] ?? "QLCT.Clients";

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name,
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            // Kiểm tra tức thì trạng thái tài khoản & PhienBanPhien (AC-07) từ Claims trong JWT
            OnTokenValidated = context =>
            {
                var principal = context.Principal;
                if (principal == null)
                {
                    context.Fail("Token không chứa thông tin định danh.");
                    return Task.CompletedTask;
                }

                int userId = principal.GetUserId();
                int? phienBan = principal.GetPhienBanPhien();
                if (userId <= 0)
                {
                    context.Fail("Token không hợp lệ (thiếu UserId).");
                    return Task.CompletedTask;
                }

                var ndDao = context.HttpContext.RequestServices.GetRequiredService<NguoiDungDAO>();
                var check = ndDao.KiemTraPhien(userId, phienBan);
                if (!check.HopLe)
                {
                    context.HttpContext.Items["AuthErrorCode"] = "SESSION_REVOKED";
                    context.HttpContext.Items["AuthErrorMessage"] = check.ThongBao;
                    context.Fail(check.ThongBao);
                }

                return Task.CompletedTask;
            },

            // Chuẩn hóa 401 Unauthorized theo format thống nhất
            OnChallenge = async context =>
            {
                context.HandleResponse();
                if (context.Response.HasStarted) return;

                string errorCode = context.HttpContext.Items["AuthErrorCode"] as string ?? "UNAUTHORIZED";
                string message = context.HttpContext.Items["AuthErrorMessage"] as string
                    ?? (context.AuthenticateFailure is SecurityTokenExpiredException
                        ? "Phiên đăng nhập (JWT) đã hết hạn. Vui lòng đăng nhập lại."
                        : "Bạn chưa đăng nhập hoặc JWT token không hợp lệ.");

                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsJsonAsync(ApiResponseDTO<object?>.Fail(message, errorCode));
            },

            // Chuẩn hóa 403 Forbidden theo format thống nhất
            OnForbidden = async context =>
            {
                if (context.Response.HasStarted) return;

                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json; charset=utf-8";
                await context.Response.WriteAsJsonAsync(ApiResponseDTO<object?>.Fail(
                    "Bạn không có quyền truy cập chức năng này.",
                    "FORBIDDEN"));
            }
        };
    });

// Phân quyền Policy theo mô hình 2 nhánh độc lập (Mục 2.1: chặn tuyệt đối SystemAdmin khỏi Nhánh Nghiệp vụ)
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthPolicies.SystemAdminOnly, policy =>
        policy.RequireRole("SystemAdmin"));

    options.AddPolicy(AuthPolicies.GiamDocOnly, policy =>
        policy.RequireRole("GiamDoc"));

    options.AddPolicy(AuthPolicies.BusinessManager, policy =>
        policy.RequireRole("GiamDoc", "Manager"));

    options.AddPolicy(AuthPolicies.BusinessBranch, policy =>
        policy.RequireRole("GiamDoc", "Manager", "NhanVien"));

    options.AddPolicy(AuthPolicies.AdminOrGiamDoc, policy =>
        policy.RequireRole("SystemAdmin", "GiamDoc"));

    options.AddPolicy(AuthPolicies.AdminOrManager, policy =>
        policy.RequireRole("SystemAdmin", "GiamDoc", "Manager"));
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
builder.Services.AddDbContext<ProjectQlcongTrinhSTNContext>(options =>
    options.UseNpgsql(defaultConn));

// Cấu hình SMTP & đăng ký EmailService
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<IEmailService>(sp => sp.GetRequiredService<EmailService>());

// Đăng ký các lớp DAO và BUS (Dependency Injection)
builder.Services.AddScoped<NhatKyHeThongDAO>();
builder.Services.AddScoped<NhatKyHeThongBUS>();
builder.Services.AddScoped<SystemAdminDAO>();
builder.Services.AddScoped<SystemAdminBUS>();
builder.Services.AddScoped<PasswordResetDAO>();
builder.Services.AddScoped<PasswordResetBUS>();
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
builder.Services.AddScoped<DauThauDAO>();
builder.Services.AddScoped<DauThauBUS>();

var app = builder.Build();

// Phần 4: Khởi tạo thư mục ghi tệp .log rolling theo ngày (Logs/activity-yyyy-MM-dd.log & Logs/error-yyyy-MM-dd.log)
RollingFileLogService.ConfigureRootDirectory(Path.Combine(app.Environment.ContentRootPath, "Logs"));

// Phần 4: Global Exception Handling Middleware tập trung (bắt lỗi PostgreSQL 503 & Exception 500 -> ghi DB system_error_log + file .log)
app.UseMiddleware<GlobalExceptionMiddleware>();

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

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new
{
    status = "ok",
    service = "QLCT.API",
    data = new { status = "ok", service = "QLCT.API" },
    meta = (object?)null,
    errorCode = (string?)null,
    message = "Hệ thống hoạt động bình thường.",
    fieldErrors = (object?)null
})).AllowAnonymous();

app.MapControllers();

app.Run();
