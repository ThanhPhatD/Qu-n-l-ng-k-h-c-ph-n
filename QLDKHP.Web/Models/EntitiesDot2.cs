namespace QLDKHP.Web.Models;

// Các lớp dữ liệu của Đợt 2 (tài khoản cá nhân, cố vấn học tập, học phần & CTĐT, quản trị).

public static class TenVaiTro
{
    public static string Cua(string vaiTro) => vaiTro switch
    {
        VaiTro.SinhVien => "Sinh viên",
        VaiTro.GiangVien => "Giảng viên",
        VaiTro.ChuyenVien => "Chuyên viên Phòng Đào tạo",
        VaiTro.QuanTri => "Quản trị viên",
        _ => vaiTro
    };
}

/// <summary>UC02: hồ sơ cá nhân, các trường theo vai trò để trống khi không áp dụng.</summary>
public class HoSoCaNhan
{
    public string TenDangNhap { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string VaiTro { get; set; } = "";
    public bool DangHoatDong { get; set; }
    // Sinh viên
    public string? MaLopSH { get; set; }
    public string? TenLopSH { get; set; }
    public short? KhoaHoc { get; set; }
    public string? MaCTDT { get; set; }
    public string? TenNganh { get; set; }
    // Giảng viên
    public string? HocVi { get; set; }
    public string? MaKhoa { get; set; }
    public string? TenKhoa { get; set; }
    // Chuyên viên
    public string? PhongBan { get; set; }

    public string TenVaiTro => TenVaiTro_(VaiTro);
    private static string TenVaiTro_(string v) => Models.TenVaiTro.Cua(v);
}

// ---------------------------------------------------------------- UC08 Cố vấn học tập
public class LopSinhHoat
{
    public string MaLopSH { get; set; } = "";
    public string TenLop { get; set; } = "";
    public short KhoaHoc { get; set; }
    public string? MaGVCoVan { get; set; }
    public int SoSV { get; set; }
}

public class SVTheoDoi
{
    public string MaSV { get; set; } = "";
    public string HoTen { get; set; } = "";
    public bool BiKhoaDangKy { get; set; }
    public int SoLop { get; set; }
    public int SoTinChi { get; set; }
}

public class TrangCoVan
{
    public List<LopSinhHoat> CacLop { get; set; } = new();
    public LopSinhHoat? LopChon { get; set; }
    public string MaHK { get; set; } = "";
    public DotDangKy? Dot { get; set; }
    public List<SVTheoDoi> SinhVien { get; set; } = new();
    public int TCToiThieu => Dot?.TinChiToiThieu ?? 0;
    public int TCToiDa => Dot?.TinChiToiDa ?? 0;
    public int SoChuaDangKy => SinhVien.Count(s => s.SoLop == 0);
    public int SoChuaDuTC => SinhVien.Count(s => s.SoTinChi < TCToiThieu);
}

// ---------------------------------------------------------------- UC09 Học phần & CTĐT
public class HocPhanDong : HocPhan
{
    public string TenKhoa { get; set; } = "";
}

public class KhoaInfo
{
    public string MaKhoa { get; set; } = "";
    public string TenKhoa { get; set; } = "";
}

public class CTDTInfo
{
    public string MaCTDT { get; set; } = "";
    public string TenNganh { get; set; } = "";
    public short KhoaApDung { get; set; }
    public short TongTinChi { get; set; }
    public int SoHocPhan { get; set; }
    public int TinChiCuaHP { get; set; }
    public int SoSV { get; set; }
}

public class HocPhanNhap
{
    public string MaHP { get; set; } = "";
    public string TenHP { get; set; } = "";
    public int SoTinChi { get; set; }
    public string LoaiHP { get; set; } = "";
    public string MaKhoa { get; set; } = "";
    /// <summary>true: đang sửa học phần có sẵn.</summary>
    public bool Sua { get; set; }
}

public class DieuKienNhap
{
    public string MaHP { get; set; } = "";
    public string MaHPDieuKien { get; set; } = "";
    public string LoaiDieuKien { get; set; } = "";
    public decimal? DiemToiThieu { get; set; }
}

public class CTDTHocPhanNhap
{
    public string MaCTDT { get; set; } = "";
    public string MaHP { get; set; } = "";
    public byte? HocKyGoiY { get; set; }
    public bool BatBuoc { get; set; } = true;
}

// ---------------------------------------------------------------- UC13 Quản trị
public class TaiKhoanDong
{
    public string TenDangNhap { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string VaiTro { get; set; } = "";
    public bool DangHoatDong { get; set; }
    public string ChiTiet { get; set; } = "";
}

public class TaiKhoanMoi
{
    public string TenDangNhap { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string VaiTro { get; set; } = "";
    public string? MatKhau { get; set; }
    public short? KhoaHoc { get; set; }
    public string? MaLopSH { get; set; }
    public string? MaCTDT { get; set; }
    public string? MaKhoa { get; set; }
    public string? HocVi { get; set; }
    public string? PhongBan { get; set; }
}

public class NhatKyDong
{
    public long MaNK { get; set; }
    public string TenDangNhap { get; set; } = "";
    public string HoTen { get; set; } = "";
    public DateTime ThoiDiem { get; set; }
    public string HanhDong { get; set; } = "";
    public string DoiTuong { get; set; } = "";
    public string? DiaChiIP { get; set; }
}

public class LocNhatKy
{
    public string? Nguoi { get; set; }
    public string? HanhDong { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
    public int Trang { get; set; } = 1;
}

public class KetQuaPhanTrang<T>
{
    public List<T> Dong { get; set; } = new();
    public int Tong { get; set; }
    public int Trang { get; set; } = 1;
    public int CoTrang { get; set; } = 20;
    public int SoTrang => Math.Max(1, (int)Math.Ceiling(Tong / (double)CoTrang));
}

/// <summary>UC13: một bản sao lưu toàn bộ CSDL, lấy từ lịch sử sao lưu của SQL Server (msdb).</summary>
public class BanSaoLuu
{
    public int Ma { get; set; }
    public string Tep { get; set; } = "";
    public DateTime ThoiGian { get; set; }
    public decimal KichThuoc { get; set; }
    /// <summary>Thứ tự bản sao lưu trong tệp (RESTORE ... WITH FILE).</summary>
    public int ViTri { get; set; }
    /// <summary>null khi không kiểm tra được (thiếu quyền).</summary>
    public bool? TonTai { get; set; }
}

/// <summary>UC13: đổi vai trò giữa giảng viên, chuyên viên, quản trị; kèm thông tin của vai trò mới.</summary>
public class YeuCauDoiVaiTro
{
    public string TenDangNhap { get; set; } = "";
    public string VaiTro { get; set; } = "";
    public string? MaKhoa { get; set; }
    public string? HocVi { get; set; }
    public string? PhongBan { get; set; }
}

/// <summary>Kết quả đổi vai trò ở tầng dữ liệu.</summary>
public enum KetQuaDoiVaiTro { DaDoi, KhongTimThay, LaSinhVien, TrungVaiTro, VuongDuLieu }
