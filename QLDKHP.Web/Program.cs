using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Data;
using QLDKHP.Web.Services;
using QLDKHP.Web.Services.MoRong;

var builder = WebApplication.CreateBuilder(args);

var vi = new System.Globalization.CultureInfo("vi-VN");
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = vi;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = vi;

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()))
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/Login";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        // Tài khoản bị khóa hoặc được đổi vai trò (UC13) thì phiên đăng nhập cũ hết hiệu lực ngay.
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var ten = ctx.Principal?.Identity?.Name;
            if (ten is null) return;
            var nd = await ctx.HttpContext.RequestServices.GetRequiredService<IDanhMucRepository>().NguoiDung(ten);
            if (nd is null || !nd.DangHoatDong || !ctx.Principal!.IsInRole(nd.VaiTro))
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

// Tầng truy cập dữ liệu (repository) và tầng nghiệp vụ (lớp điều khiển) – Hình 4.1, 4.3
builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();
builder.Services.AddScoped<ILopHocPhanRepository, LopHocPhanRepository>();
builder.Services.AddScoped<IDangKyRepository, DangKyRepository>();
builder.Services.AddScoped<IDanhMucRepository, DanhMucRepository>();
builder.Services.AddSingleton<IKetNoiKHTC, KetNoiKHTCGiaLap>();
builder.Services.AddScoped<DieuKhienDangKy>();
builder.Services.AddScoped<DieuKhienLopHocPhan>();

// Chức năng bổ sung theo kế hoạch phát triển tiếp: mỗi đợt đăng ký dịch vụ trong file riêng (Services/MoRong)
builder.Services.ThemDot1();
builder.Services.ThemDot2();
builder.Services.ThemDot3();

// Mã hóa tham số trên đường dẫn
builder.Services.AddDataProtection().SetApplicationName("QLDKHP");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IMaHoaDuongDan, MaHoaDuongDan>();

var app = builder.Build();

await DbInitializer.KhoiTaoAsync(app.Configuration, app.Logger);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
