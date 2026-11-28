using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

/// <summary>UC13 – Quản trị hệ thống: tài khoản, nhật ký thao tác, sao lưu.</summary>
public partial class DieuKhienQuanTri(IQuanTriRepository repo, IDanhMucRepository danhMuc)
{
    public const int CoTrangNhatKy = 20;

    [GeneratedRegex(@"^[A-Za-z0-9._-]{3,20}$")]
    private static partial Regex TenDangNhapHopLe();

    public Task<Dictionary<string, int>> ThongKeVaiTro() => repo.ThongKeVaiTro();
    public Task<int> SoTaiKhoanKhoa() => repo.SoTaiKhoanKhoa();
    public Task<List<TaiKhoanDong>> DanhSachTaiKhoan(string? vaiTro, string? tuKhoa) => repo.DanhSachTaiKhoan(vaiTro, tuKhoa);
    public Task<KetQuaPhanTrang<NhatKyDong>> NhatKy(LocNhatKy loc) => repo.NhatKy(loc, CoTrangNhatKy);
    public Task<List<string>> CacHanhDong() => repo.CacHanhDong();
    public Task<List<LopSinhHoat>> CacLopSH() => repo.CacLopSH();
    public Task<List<CTDTInfo>> CacCTDT() => repo.CacCTDT();
    public Task<List<KhoaInfo>> CacKhoa() => repo.CacKhoa();

    public async Task<KetQuaThaoTac> TaoTaiKhoan(TaiKhoanMoi t, string nguoi, string? ip)
    {
        t.TenDangNhap = (t.TenDangNhap ?? "").Trim();
        t.HoTen = (t.HoTen ?? "").Trim();
        t.Email = (t.Email ?? "").Trim();
        if (!TenDangNhapHopLe().IsMatch(t.TenDangNhap)) return new(false, "Tên đăng nhập gồm 3–20 ký tự (chữ, số, . _ -), không dấu cách.");
        if (t.HoTen.Length == 0 || t.HoTen.Length > 100) return new(false, "Họ tên bắt buộc, tối đa 100 ký tự.");
        if (!DieuKhienTaiKhoan.EmailHopLe(t.Email)) return new(false, "Địa chỉ email chưa hợp lệ.");
        var matKhau = string.IsNullOrEmpty(t.MatKhau) ? DbInitializer.MatKhauMau : t.MatKhau;
        if (matKhau.Length < DieuKhienTaiKhoan.DoDaiMatKhauToiThieu) return new(false, $"Mật khẩu phải có ít nhất {DieuKhienTaiKhoan.DoDaiMatKhauToiThieu} ký tự.");

        switch (t.VaiTro)
        {
            case VaiTro.SinhVien:
                if (t.KhoaHoc is null or < 2000 or > 2100) return new(false, "Sinh viên cần khóa học hợp lệ (ví dụ 2024).");
                if (!(await repo.CacLopSH()).Any(l => l.MaLopSH == t.MaLopSH)) return new(false, "Hãy chọn lớp sinh hoạt hợp lệ.");
                if (!(await repo.CacCTDT()).Any(c => c.MaCTDT == t.MaCTDT)) return new(false, "Hãy chọn chương trình đào tạo hợp lệ.");
                break;
            case VaiTro.GiangVien:
                if (!(await repo.CacKhoa()).Any(k => k.MaKhoa == t.MaKhoa)) return new(false, "Hãy chọn khoa hợp lệ.");
                t.HocVi = string.IsNullOrWhiteSpace(t.HocVi) ? null : t.HocVi.Trim();
                if (t.HocVi?.Length > 30) return new(false, "Học vị tối đa 30 ký tự.");
                break;
            case VaiTro.ChuyenVien:
                t.PhongBan = (t.PhongBan ?? "").Trim();
                if (t.PhongBan.Length is 0 or > 50) return new(false, "Chuyên viên cần nhập phòng ban (tối đa 50 ký tự).");
                break;
            case VaiTro.QuanTri:
                break;
            default:
                return new(false, "Vai trò không hợp lệ.");
        }

        var kq = await repo.TaoTaiKhoan(t, new PasswordHasher<NguoiDung>().HashPassword(new NguoiDung(), matKhau));
        if (kq == 1) return new(false, $"Tên đăng nhập {t.TenDangNhap} đã tồn tại.");
        if (kq == 2) return new(false, "Email này đã được tài khoản khác sử dụng.");
        await danhMuc.GhiNhatKy(nguoi, "TAO_TAI_KHOAN", $"{t.TenDangNhap} ({t.VaiTro})", ip);
        return new(true, $"Đã tạo tài khoản {t.TenDangNhap}.");
    }

    public async Task<KetQuaThaoTac> DatKhoa(string tenDangNhap, bool khoa, string nguoi, string? ip)
    {
        if (khoa && string.Equals(tenDangNhap, nguoi, StringComparison.OrdinalIgnoreCase))
            return new(false, "Bạn không thể tự khóa tài khoản của chính mình.");
        if (await repo.DatHoatDong(tenDangNhap, !khoa) == 0) return new(false, "Không tìm thấy tài khoản.");
        await danhMuc.GhiNhatKy(nguoi, khoa ? "KHOA_TAI_KHOAN" : "MO_KHOA_TAI_KHOAN", tenDangNhap, ip);
        return new(true, khoa ? $"Đã khóa tài khoản {tenDangNhap}." : $"Đã mở khóa tài khoản {tenDangNhap}.");
    }

    /// <summary>Đặt lại mật khẩu về mật khẩu mặc định hoặc mật khẩu nhập (≥ 6 ký tự).</summary>
    public async Task<KetQuaThaoTac> DatLaiMatKhau(string tenDangNhap, string? matKhau, string nguoi, string? ip)
    {
        var mk = string.IsNullOrEmpty(matKhau) ? DbInitializer.MatKhauMau : matKhau;
        if (mk.Length < DieuKhienTaiKhoan.DoDaiMatKhauToiThieu) return new(false, $"Mật khẩu phải có ít nhất {DieuKhienTaiKhoan.DoDaiMatKhauToiThieu} ký tự.");
        if (await repo.DatMatKhau(tenDangNhap, new PasswordHasher<NguoiDung>().HashPassword(new NguoiDung(), mk)) == 0)
            return new(false, "Không tìm thấy tài khoản.");
        await danhMuc.GhiNhatKy(nguoi, "DAT_LAI_MAT_KHAU", tenDangNhap, ip);
        return new(true, string.IsNullOrEmpty(matKhau)
            ? $"Đã đặt lại mật khẩu của {tenDangNhap} về mật khẩu mặc định ({DbInitializer.MatKhauMau})."
            : $"Đã đặt mật khẩu mới cho {tenDangNhap}.");
    }

    public async Task<KetQuaThaoTac> SaoLuu(string nguoi, string? ip)
    {
        try
        {
            var (tep, thuMuc) = await repo.SaoLuu();
            await danhMuc.GhiNhatKy(nguoi, "SAO_LUU_CSDL", tep, ip);
            var noi = string.IsNullOrEmpty(thuMuc) ? "thư mục sao lưu mặc định của SQL Server" : thuMuc;
            return new(true, $"Đã sao lưu cơ sở dữ liệu thành tệp {tep} trong {noi}.");
        }
        catch (SqlException ex)
        {
            var goiY = ex.Number is 3201 or 3013 or 916 or 262 or 229
                ? " Tài khoản SQL Server đang dùng chưa đủ quyền sao lưu hoặc dịch vụ SQL Server không có quyền ghi vào thư mục sao lưu mặc định."
                : "";
            return new(false, $"Không sao lưu được: {ex.Message}{goiY}");
        }
    }
}
