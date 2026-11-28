using QLDKHP.Web.Data;

namespace QLDKHP.Web.Services.MoRong;

/// <summary>Đăng ký dịch vụ (repository, lớp điều khiển) của Đợt 2. Chỉ luồng Đợt 2 sửa file này.</summary>
public static class DichVuDot2
{
    public static IServiceCollection ThemDot2(this IServiceCollection services)
    {
        services.AddScoped<ITaiKhoanRepository, TaiKhoanRepository>();
        services.AddScoped<ICoVanRepository, CoVanRepository>();
        services.AddScoped<IHocPhanQuanLyRepository, HocPhanQuanLyRepository>();
        services.AddScoped<IQuanTriRepository, QuanTriRepository>();
        services.AddScoped<DieuKhienTaiKhoan>();
        services.AddScoped<DieuKhienCoVan>();
        services.AddScoped<DieuKhienHocPhan>();
        services.AddScoped<DieuKhienQuanTri>();
        return services;
    }
}
