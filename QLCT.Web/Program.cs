using Microsoft.AspNetCore.HttpOverrides;
using QLCT.Web.Services;

var builder = WebApplication.CreateBuilder(args);
var renderPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(renderPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{renderPort}");
}
else if (string.IsNullOrWhiteSpace(builder.Configuration["urls"]) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls("http://localhost:5104");
}

// Add services to the container.
builder.Services.AddControllersWithViews();

// Đăng ký HttpClient cho ApiService đọc BaseUrl từ appsettings.json hoặc biến môi trường ApiSettings__BaseUrl
builder.Services.AddHttpClient<ApiService>(client =>
{
    var baseUrl = (builder.Configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5000/").Trim();
    if (!baseUrl.EndsWith('/')) baseUrl += "/";
    client.BaseAddress = new Uri(baseUrl);
    client.Timeout = TimeSpan.FromSeconds(60);
});

// Bật Session để lưu thông tin người dùng đăng nhập và phân quyền trên Web
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("RENDER")))
{
    app.UseHttpsRedirection();
}
app.UseStaticFiles();

app.UseRouting();

// Bắt buộc đặt UseSession() sau UseRouting() và trước MapControllerRoute()
app.UseSession();

// B1 (AC-07): Middleware đá văng tức thì phiên đang mở nếu Admin thu hồi / khóa / đổi vai trò tài khoản
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? string.Empty;
    bool boQua = path.StartsWith("/Account/Login", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("/Account/Logout", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("/Account/ForgotPassword", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("/Account/ResetPassword", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("/css", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("/js", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("/lib", StringComparison.OrdinalIgnoreCase)
        || path.StartsWith("/favicon", StringComparison.OrdinalIgnoreCase);

    if (!boQua)
    {
        var currentUser = SessionHelper.GetUser(context.Session);
        if (currentUser != null && currentUser.MaNd > 0)
        {
            var api = context.RequestServices.GetRequiredService<ApiService>();
            var (daKiemTra, hopLe, lyDo) = await api.KiemTraPhienAsync(currentUser.MaNd, currentUser.PhienBanPhien);
            if (daKiemTra && !hopLe)
            {
                SessionHelper.Clear(context.Session);
                context.Session.Clear();
                await context.Session.CommitAsync();
                string msg = string.IsNullOrWhiteSpace(lyDo)
                    ? "Phiên đăng nhập của bạn đã bị thu hồi. Vui lòng liên hệ Quản trị hệ thống."
                    : lyDo;
                context.Response.Redirect($"/Account/Login?reason={Uri.EscapeDataString(msg)}");
                return;
            }

            // Mục 2.1: Chặn tuyệt đối SystemAdmin mở trực tiếp URL nghiệp vụ công ty trên giao diện Web
            if (SessionHelper.IsAdmin(currentUser))
            {
                bool laDuongDanNghiepVu = path.StartsWith("/NhanSu", StringComparison.OrdinalIgnoreCase)
                    || path.StartsWith("/PhongBan", StringComparison.OrdinalIgnoreCase)
                    || path.StartsWith("/CongTrinh", StringComparison.OrdinalIgnoreCase)
                    || path.StartsWith("/PhanCong", StringComparison.OrdinalIgnoreCase)
                    || path.StartsWith("/NhatKy", StringComparison.OrdinalIgnoreCase)
                    || path.StartsWith("/VatTu", StringComparison.OrdinalIgnoreCase)
                    || path.StartsWith("/DuAnCuaToi", StringComparison.OrdinalIgnoreCase);

                if (laDuongDanNghiepVu)
                {
                    context.Response.Redirect("/Admin?blocked=business");
                    return;
                }
            }
        }
    }

    await next();
});

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();