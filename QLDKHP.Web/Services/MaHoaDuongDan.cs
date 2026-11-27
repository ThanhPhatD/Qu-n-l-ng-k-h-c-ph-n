using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace QLDKHP.Web.Services;

/// <summary>
/// Mã hóa tham số trên đường dẫn (mã học phần, mã lớp) để URL không lộ dữ liệu và không sửa tay được.
/// Mã gắn với tài khoản đang đăng nhập: gửi link cho người khác thì không giải được.
/// Dùng ASP.NET Core Data Protection, kết quả đã ở dạng Base64Url nên đặt thẳng vào URL.
/// </summary>
public interface IMaHoaDuongDan
{
    string Ma(string giaTri);
    string? Giai(string? maHoa);
}

public class MaHoaDuongDan(IDataProtectionProvider dp, IHttpContextAccessor http) : IMaHoaDuongDan
{
    private IDataProtector BoMaHoa =>
        dp.CreateProtector("QLDKHP.DuongDan.v1", http.HttpContext?.User.Identity?.Name ?? "khach");

    public string Ma(string giaTri) => BoMaHoa.Protect(giaTri);

    public string? Giai(string? maHoa)
    {
        if (string.IsNullOrWhiteSpace(maHoa)) return null;
        try { return BoMaHoa.Unprotect(maHoa); }
        catch (CryptographicException) { return null; }   // mã bị sửa, hết hạn khóa hoặc của tài khoản khác
    }
}
