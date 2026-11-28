namespace QLDKHP.Web.Models;

// Các lớp thực thể theo sơ đồ lớp mức thiết kế (Hình 4.2).
// Tên thuộc tính trùng tên cột trong CSDL (Bảng 4.1) để Dapper ánh xạ trực tiếp.

public static class VaiTro
{
    public const string SinhVien = "SINH_VIEN";
    public const string GiangVien = "GIANG_VIEN";
    public const string ChuyenVien = "CHUYEN_VIEN";
    public const string QuanTri = "QUAN_TRI";
}

public static class TrangThaiLHP
{
    public const string ChoCongBo = "CHO_CONG_BO";
    public const string DangMo = "DANG_MO";
    public const string DongDangKy = "DONG_DANG_KY";
    public const string DaChot = "DA_CHOT";
    public const string DangGiangDay = "DANG_GIANG_DAY";
    public const string DaKetThuc = "DA_KET_THUC";
    public const string DaHuy = "DA_HUY";
    public const string DaGhep = "DA_GHEP";

    public static string Ten(string tt) => tt switch
    {
        ChoCongBo => "Chờ công bố",
        DangMo => "Đang mở",
        DongDangKy => "Đóng đăng ký",
        DaChot => "Đã chốt",
        DangGiangDay => "Đang giảng dạy",
        DaKetThuc => "Đã kết thúc",
        DaHuy => "Đã hủy",
        DaGhep => "Đã ghép",
        _ => tt
    };
}

public static class TrangThaiDangKy
{
    public const string DaDangKy = "DA_DANG_KY";
    public const string ChoDuyetHuy = "CHO_DUYET_HUY";
    public const string DaHuy = "DA_HUY";
}

public class NguoiDung
{
    public string TenDangNhap { get; set; } = "";
    public string MatKhauBam { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string VaiTro { get; set; } = "";
    public bool DangHoatDong { get; set; }
}

public class SinhVien
{
    public string MaSV { get; set; } = "";
    public string HoTen { get; set; } = "";
    public short KhoaHoc { get; set; }
    public bool BiKhoaDangKy { get; set; }
    public string MaLopSH { get; set; } = "";
    public string MaCTDT { get; set; } = "";
}

public class HocPhan
{
    public string MaHP { get; set; } = "";
    public string TenHP { get; set; } = "";
    public byte SoTinChi { get; set; }
    public string LoaiHP { get; set; } = "";
    public string MaKhoa { get; set; } = "";
}

public class DieuKienHocPhan
{
    public string MaHP { get; set; } = "";
    public string MaHPDieuKien { get; set; } = "";
    public string TenHPDieuKien { get; set; } = "";
    public string LoaiDieuKien { get; set; } = "";
    public decimal? DiemToiThieu { get; set; }

    /// <summary>Bảng 4.4: TIEN_QUYET cần đạt và đủ điểm; HOC_TRUOC chỉ cần đã học.</summary>
    public bool ThoaMan(KetQuaHocTap? kq)
    {
        if (kq is null) return false;
        if (LoaiDieuKien == "HOC_TRUOC") return true;
        return kq.DaDat && (DiemToiThieu is null || (kq.DiemTongKet ?? 0) >= DiemToiThieu);
    }
}

public class KetQuaHocTap
{
    public string MaHP { get; set; } = "";
    public decimal? DiemTongKet { get; set; }
    public bool DaDat { get; set; }
}

public class DotDangKy
{
    public int MaDot { get; set; }
    public string MaHK { get; set; } = "";
    public string NamHoc { get; set; } = "";
    public string LoaiHK { get; set; } = "";
    public short KhoaApDung { get; set; }
    public DateTime ThoiGianMo { get; set; }
    public DateTime ThoiGianDong { get; set; }
    public DateTime HanDieuChinh { get; set; }
    public byte TinChiToiThieu { get; set; }
    public byte TinChiToiDa { get; set; }
    public string TrangThai { get; set; } = "";

    /// <summary>Bảng 4.4: đợt đang mở với khóa của sinh viên và thời điểm nằm trong khoảng mở – đóng.</summary>
    public bool DangMo(short khoaHoc, DateTime luc) =>
        TrangThai == "DANG_MO" && khoaHoc == KhoaApDung && ThoiGianMo <= luc && luc <= ThoiGianDong;

    /// <summary>Chỉ xét mức tối đa khi đăng ký; mức tối thiểu xét lúc hủy (UC04.2 bước 5).</summary>
    public bool KiemTraTinChi(int tongHienTai, int them) => tongHienTai + them <= TinChiToiDa;

    public bool ConHanDieuChinh(DateTime luc) => TrangThai != "CHUA_MO" && luc <= HanDieuChinh;

    /// <summary>Sau giờ đóng đợt nhưng chưa hết hạn điều chỉnh.</summary>
    public bool DangDieuChinh(DateTime luc) => luc > ThoiGianDong && luc <= HanDieuChinh;

    public string TenHocKy => $"{(LoaiHK == "HE" ? "Học kỳ hè" : "Học kỳ " + MaHK[^1])} năm học {NamHoc}";
}

public class LichHoc
{
    public int MaLich { get; set; }
    public string MaLHP { get; set; } = "";
    public string MaPhong { get; set; } = "";
    public byte Thu { get; set; }
    public byte TietBatDau { get; set; }
    public byte SoTiet { get; set; }
    public byte TuanBatDau { get; set; }
    public byte TuanKetThuc { get; set; }

    public int TietKetThuc => TietBatDau + SoTiet - 1;

    /// <summary>QT-02: trùng khi cùng thứ, đoạn tiết giao nhau và đoạn tuần giao nhau.</summary>
    public bool TrungVoi(LichHoc khac) =>
        Thu == khac.Thu
        && TietBatDau <= khac.TietKetThuc && khac.TietBatDau <= TietKetThuc
        && TuanBatDau <= khac.TuanKetThuc && khac.TuanBatDau <= TuanKetThuc;

    public static string TenThu(int thu) => thu == 8 ? "CN" : $"T{thu}";
    public string MoTa => $"{TenThu(Thu)}, tiết {TietBatDau}–{TietKetThuc}";
}

public class LopHocPhan
{
    public string MaLHP { get; set; } = "";
    public string MaHP { get; set; } = "";
    public string TenHP { get; set; } = "";
    public byte SoTinChi { get; set; }
    public string MaKhoa { get; set; } = "";
    public string MaHK { get; set; } = "";
    public string? MaGV { get; set; }
    public string? TenGV { get; set; }
    public short SiSoToiDa { get; set; }
    public short SiSoToiThieu { get; set; }
    public short SiSoHienTai { get; set; }
    public string TrangThai { get; set; } = "";
    public string? GhiChu { get; set; }
    public string? MaLHPGhepVao { get; set; }
    public List<LichHoc> Lich { get; set; } = new();

    public bool ConCho() => SiSoHienTai < SiSoToiDa;
    public int SoChoTrong => Math.Max(0, SiSoToiDa - SiSoHienTai);
    public bool ThieuSiSo => SiSoHienTai < SiSoToiThieu;
    public string TenTrangThai => TrangThaiLHP.Ten(TrangThai);
    public string MoTaLich => Lich.Count == 0 ? "Chưa xếp lịch" : string.Join("; ", Lich.Select(l => l.MoTa));
    public string MoTaPhong => string.Join(", ", Lich.Select(l => l.MaPhong).Distinct());

    /// <summary>Bảng 4.4: trả về lớp đầu tiên bị trùng lịch, null nếu không trùng.</summary>
    public LopHocPhan? TrungLich(IEnumerable<LopHocPhan> ds) =>
        ds.FirstOrDefault(l => l.MaLHP != MaLHP && l.Lich.Any(a => Lich.Any(b => b.TrungVoi(a))));
}

public class DangKy
{
    public long MaDK { get; set; }
    public string MaSV { get; set; } = "";
    public string MaLHP { get; set; } = "";
    public DateTime ThoiDiemDangKy { get; set; }
    public string TrangThai { get; set; } = "";
}

public class ThongBao
{
    public long MaTB { get; set; }
    public string TieuDe { get; set; } = "";
    public string NoiDung { get; set; } = "";
    public DateTime ThoiDiemGui { get; set; }
    public bool DaDoc { get; set; }
}

public class PhongHoc
{
    public string MaPhong { get; set; } = "";
    public short SucChua { get; set; }
    public string LoaiPhong { get; set; } = "";
}

public class GiangVienInfo
{
    public string MaGV { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string? HocVi { get; set; }
    public string MaKhoa { get; set; } = "";
}

public class YeuCauMoLop
{
    public int MaYC { get; set; }
    public string MaSV { get; set; } = "";
    public string HoTenSV { get; set; } = "";
    public string MaHP { get; set; } = "";
    public string TenHP { get; set; } = "";
    public DateTime NgayGui { get; set; }
    public string LyDo { get; set; } = "";
}
