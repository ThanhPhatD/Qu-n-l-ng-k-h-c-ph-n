using QLDKHP.Web.Data;

namespace QLDKHP.Web.Services.MoRong;

/// <summary>Đăng ký dịch vụ (repository, lớp điều khiển) của Đợt 3. Chỉ luồng Đợt 3 sửa file này.</summary>
public static class DichVuDot3
{
    public static IServiceCollection ThemDot3(this IServiceCollection services)
    {
        services.AddScoped<IThongKeRepository, ThongKeRepository>();
        services.AddScoped<ITraCuuRepository, TraCuuRepository>();
        services.AddScoped<DieuKhienThongKe>();
        services.AddScoped<DieuKhienThoiKhoaBieu>();
        services.AddScoped<DieuKhienTraCuu>();
        return services;
    }
}
