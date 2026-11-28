using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

/// <summary>UC02 – Tài khoản cá nhân: xem hồ sơ, sửa email, đổi mật khẩu.</summary>
public class DieuKhienTaiKhoan(ITaiKhoanRepository repo, IDanhMucRepository danhMuc)
{
    public const int DoDaiMatKhauToiThieu = 6;

    public Task<HoSoCaNhan?> HoSo(string tenDangNhap) => repo.HoSo(tenDangNhap);

    public static bool EmailHopLe(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 100) return false;
        try { return new MailAddress(email).Address == email.Trim() && email.Contains('@') && email.Contains('.', StringComparison.Ordinal); }
        catch (FormatException) { return false; }
    }

    public async Task<KetQuaThaoTac> DoiEmail(string tenDangNhap, string? email, string? ip)
    {
        email = (email ?? "").Trim();
        if (!EmailHopLe(email)) return new(false, "Địa chỉ email chưa hợp lệ (tối đa 100 ký tự).");
        if (await repo.DoiEmail(tenDangNhap, email) != 0) return new(false, "Email này đã được tài khoản khác sử dụng.");
        await danhMuc.GhiNhatKy(tenDangNhap, "DOI_EMAIL", tenDangNhap, ip);
        return new(true, "Đã cập nhật email.");
    }

    public async Task<KetQuaThaoTac> DoiMatKhau(string tenDangNhap, string? cu, string? moi, string? nhapLai, string? ip)
    {
        var nd = await danhMuc.NguoiDung(tenDangNhap);
        if (nd is null) return new(false, "Không tìm thấy tài khoản.");
        var hasher = new PasswordHasher<NguoiDung>();
        if (string.IsNullOrEmpty(cu) || hasher.VerifyHashedPassword(nd, nd.MatKhauBam, cu) == PasswordVerificationResult.Failed)
            return new(false, "Mật khẩu cũ chưa đúng.");
        if (string.IsNullOrEmpty(moi) || moi.Length < DoDaiMatKhauToiThieu)
            return new(false, $"Mật khẩu mới phải có ít nhất {DoDaiMatKhauToiThieu} ký tự.");
        if (moi != nhapLai) return new(false, "Mật khẩu nhập lại không khớp.");
        if (moi == cu) return new(false, "Mật khẩu mới phải khác mật khẩu cũ.");
        await repo.DatMatKhau(tenDangNhap, hasher.HashPassword(nd, moi));
        await danhMuc.GhiNhatKy(tenDangNhap, "DOI_MAT_KHAU", tenDangNhap, ip);
        return new(true, "Đã đổi mật khẩu.");
    }
}
