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

        var loi = await KiemTraThongTinVaiTro(t);
        if (loi is not null) return new(false, loi);

        var kq = await repo.TaoTaiKhoan(t, new PasswordHasher<NguoiDung>().HashPassword(new NguoiDung(), matKhau));
        if (kq == 1) return new(false, $"Tên đăng nhập {t.TenDangNhap} đã tồn tại.");
        if (kq == 2) return new(false, "Email này đã được tài khoản khác sử dụng.");
        await danhMuc.GhiNhatKy(nguoi, "TAO_TAI_KHOAN", $"{t.TenDangNhap} ({t.VaiTro})", ip);
        return new(true, $"Đã tạo tài khoản {t.TenDangNhap}.");
    }

    /// <summary>Kiểm tra (và chuẩn hóa) thông tin riêng của vai trò. Trả về thông báo lỗi, null nếu hợp lệ.</summary>
    private async Task<string?> KiemTraThongTinVaiTro(TaiKhoanMoi t)
    {
        switch (t.VaiTro)
        {
            case VaiTro.SinhVien:
                if (t.KhoaHoc is null or < 2000 or > 2100) return "Sinh viên cần khóa học hợp lệ (ví dụ 2024).";
                if (!(await repo.CacLopSH()).Any(l => l.MaLopSH == t.MaLopSH)) return "Hãy chọn lớp sinh hoạt hợp lệ.";
                if (!(await repo.CacCTDT()).Any(c => c.MaCTDT == t.MaCTDT)) return "Hãy chọn chương trình đào tạo hợp lệ.";
                return null;
            case VaiTro.GiangVien:
                if (!(await repo.CacKhoa()).Any(k => k.MaKhoa == t.MaKhoa)) return "Hãy chọn khoa hợp lệ.";
                t.HocVi = string.IsNullOrWhiteSpace(t.HocVi) ? null : t.HocVi.Trim();
                if (t.HocVi?.Length > 30) return "Học vị tối đa 30 ký tự.";
                return null;
            case VaiTro.ChuyenVien:
                t.PhongBan = (t.PhongBan ?? "").Trim();
                if (t.PhongBan.Length is 0 or > 50) return "Chuyên viên cần nhập phòng ban (tối đa 50 ký tự).";
                return null;
            case VaiTro.QuanTri:
                return null;
            default:
                return "Vai trò không hợp lệ.";
        }
    }

    /// <summary>
    /// UC13 – đổi vai trò giữa giảng viên, chuyên viên Phòng Đào tạo và quản trị viên. Tài khoản sinh viên gắn với
    /// lớp, chương trình, kết quả học tập nên không đổi được (và không đổi sang sinh viên được).
    /// </summary>
    public async Task<KetQuaThaoTac> DoiVaiTro(YeuCauDoiVaiTro yc, string nguoi, string? ip)
    {
        yc.TenDangNhap = (yc.TenDangNhap ?? "").Trim();
        if (string.Equals(yc.TenDangNhap, nguoi, StringComparison.OrdinalIgnoreCase))
            return new(false, "Bạn không thể tự đổi vai trò của chính mình.");
        if (yc.VaiTro is not (VaiTro.GiangVien or VaiTro.ChuyenVien or VaiTro.QuanTri))
            return new(false, "Chỉ đổi được sang giảng viên, chuyên viên Phòng Đào tạo hoặc quản trị viên.");
        var t = new TaiKhoanMoi { VaiTro = yc.VaiTro, MaKhoa = yc.MaKhoa, HocVi = yc.HocVi, PhongBan = yc.PhongBan };
        var loi = await KiemTraThongTinVaiTro(t);
        if (loi is not null) return new(false, loi);
        (yc.HocVi, yc.PhongBan) = (t.HocVi, t.PhongBan);

        var (kq, cu, bang) = await repo.DoiVaiTro(yc);
        switch (kq)
        {
            case KetQuaDoiVaiTro.KhongTimThay: return new(false, "Không tìm thấy tài khoản.");
            case KetQuaDoiVaiTro.LaSinhVien: return new(false, "Không đổi được vai trò của tài khoản sinh viên. Hãy khóa tài khoản và tạo tài khoản mới.");
            case KetQuaDoiVaiTro.TrungVaiTro: return new(false, $"Tài khoản {yc.TenDangNhap} đã là {ChuThuong(TenVaiTro.Cua(yc.VaiTro))}.");
            case KetQuaDoiVaiTro.VuongDuLieu:
                return new(false, $"Không đổi được: tài khoản còn gắn với {MoTaBang(bang)} của vai trò {ChuThuong(TenVaiTro.Cua(cu!))}. Hãy chuyển các dữ liệu đó cho người khác trước.");
        }
        await danhMuc.GhiNhatKy(nguoi, "DOI_VAI_TRO", $"{yc.TenDangNhap}: {cu} → {yc.VaiTro}", ip);
        return new(true, $"Đã đổi {yc.TenDangNhap} từ {ChuThuong(TenVaiTro.Cua(cu!))} sang {ChuThuong(TenVaiTro.Cua(yc.VaiTro))}. Phiên đăng nhập đang mở của người dùng (nếu có) sẽ kết thúc, lần đăng nhập sau có quyền mới.");
    }

    private static string ChuThuong(string s) => s.Length == 0 ? s : char.ToLower(s[0]) + s[1..];

    private static string MoTaBang(string? bang) => bang switch
    {
        "LOP_HOC_PHAN" => "lớp học phần được phân công",
        "LOP_SINH_HOAT" => "lớp sinh hoạt đang làm cố vấn",
        null => "dữ liệu khác",
        _ => $"dữ liệu trong bảng {bang}",
    };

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

    /// <summary>Danh sách bản sao lưu để phục hồi; rỗng nếu không đọc được lịch sử sao lưu (thiếu quyền msdb).</summary>
    public async Task<(List<BanSaoLuu> Ds, string? Loi)> CacBanSaoLuu()
    {
        try { return (await repo.CacBanSaoLuu(), null); }
        catch (SqlException ex) { return (new(), "Không đọc được lịch sử sao lưu của SQL Server: " + ex.Message); }
    }

    /// <summary>
    /// UC13 – phục hồi CSDL từ một bản sao lưu. Trước khi phục hồi tự sao lưu trạng thái hiện tại để có thể quay lại.
    /// Nhật ký ghi vào CSDL sau khi phục hồi (nhật ký cũ hơn bản sao lưu bị thay cùng dữ liệu).
    /// </summary>
    public async Task<KetQuaThaoTac> PhucHoi(int maBanSaoLuu, string nguoi, string? ip)
    {
        var ban = (await repo.CacBanSaoLuu()).FirstOrDefault(b => b.Ma == maBanSaoLuu);
        if (ban is null) return new(false, "Không tìm thấy bản sao lưu này (chỉ phục hồi được từ 20 bản gần nhất).");
        if (ban.TonTai == false) return new(false, $"Tệp {ban.Tep} không còn trên máy chủ SQL Server.");

        string tepAnToan;
        try { tepAnToan = (await repo.SaoLuu("_truoc_phuc_hoi")).Tep; }
        catch (SqlException ex) { return new(false, "Không tạo được bản sao lưu an toàn trước khi phục hồi, nên chưa phục hồi: " + ex.Message); }

        try
        {
            var tep = await repo.PhucHoi(maBanSaoLuu);
            if (tep is null) return new(false, "Không tìm thấy bản sao lưu này.");
        }
        catch (SqlException ex)
        {
            return new(false, $"Phục hồi không thành công: {ex.Message} Dữ liệu trước khi phục hồi đã được lưu ở tệp {tepAnToan}.");
        }
        await danhMuc.GhiNhatKy(nguoi, "PHUC_HOI_CSDL", $"{Path.GetFileName(ban.Tep)} ({ban.ThoiGian:dd/MM/yyyy HH:mm}); bản an toàn {tepAnToan}", ip);
        return new(true, $"Đã phục hồi dữ liệu về thời điểm {ban.ThoiGian:dd/MM/yyyy HH:mm:ss}. Trạng thái ngay trước khi phục hồi được lưu ở tệp {tepAnToan}.");
    }
}
