using QLDKHP.Web.Data;

namespace QLDKHP.Web.Services.MoRong;

/// <summary>Đăng ký dịch vụ (repository, lớp điều khiển) của Đợt 1. Chỉ luồng Đợt 1 sửa file này.</summary>
public static class DichVuDot1
{
    public static IServiceCollection ThemDot1(this IServiceCollection services)
    {
        // UC08 duyệt yêu cầu hủy, UC10 sửa lớp / phân công lại giảng viên, UC11 thiết lập đợt đăng ký
        services.AddScoped<IDuyetHuyRepository, DuyetHuyRepository>();
        services.AddScoped<ISuaLopRepository, SuaLopRepository>();
        services.AddScoped<IDotDangKyRepository, DotDangKyRepository>();
        services.AddScoped<DieuKhienDuyetHuy>();
        services.AddScoped<DieuKhienSuaLop>();
        services.AddScoped<DieuKhienDotDangKy>();
        return services;
    }
}
