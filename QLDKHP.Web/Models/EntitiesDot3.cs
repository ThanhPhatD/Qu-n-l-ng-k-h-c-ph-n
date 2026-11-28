using QLDKHP.Web.Data;

namespace QLDKHP.Web.Models;

// Đợt 3: các lớp dữ liệu của thống kê, tra cứu, in ấn và thời khóa biểu.

public class HocKyInfo
{
    public string MaHK { get; set; } = "";
    public string NamHoc { get; set; } = "";
    public string LoaiHK { get; set; } = "";
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }

    public string Ten => $"{(LoaiHK == "HE" ? "Học kỳ hè" : "Học kỳ " + MaHK[^1])} năm học {NamHoc}";
}

/// <summary>Số liệu tổng của học kỳ (UC12 – mục c).</summary>
public class SoLieuTong
{
    public int LuotDangKy { get; set; }
    public int SoSinhVienDaDangKy { get; set; }
    public int ChoDuyetHuy { get; set; }
    public int YeuCauMoLopCho { get; set; }
    public int TongSinhVien { get; set; }
}

/// <summary>Một sinh viên chưa đăng ký hoặc chưa đủ tín chỉ tối thiểu của đợt.</summary>
public class SinhVienThieuTinChi
{
    public string MaSV { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string MaLopSH { get; set; } = "";
    public short KhoaHoc { get; set; }
    public byte TinChiToiThieu { get; set; }
    public int TongTinChi { get; set; }
    public int SoLop { get; set; }
    public int ConThieu => Math.Max(0, TinChiToiThieu - TongTinChi);
}

public class SiSoLopSH
{
    public string MaLopSH { get; set; } = "";
    public int TongSV { get; set; }
}

/// <summary>Một dòng thống kê theo lớp học phần.</summary>
public class DongThongKeLop
{
    public LopHocPhan Lop { get; set; } = new();
    public double TiLe => Lop.SiSoToiDa == 0 ? 0 : Lop.SiSoHienTai * 100.0 / Lop.SiSoToiDa;
    /// <summary>Thiếu sĩ số tối thiểu: chỉ tính lớp đã công bố và chưa kết thúc.</summary>
    public bool Thieu => Lop.ThieuSiSo && Lop.TrangThai is TrangThaiLHP.DangMo or TrangThaiLHP.DongDangKy or TrangThaiLHP.DaChot or TrangThaiLHP.DangGiangDay;
}

/// <summary>Một dòng thống kê gộp theo học phần.</summary>
public class DongThongKeHocPhan
{
    public string MaHP { get; set; } = "";
    public string TenHP { get; set; } = "";
    public byte SoTinChi { get; set; }
    public int SoLop { get; set; }
    public int TongCho { get; set; }
    public int DaDangKy { get; set; }
    public int LopThieuSiSo { get; set; }
    public double TiLe => TongCho == 0 ? 0 : DaDangKy * 100.0 / TongCho;
}

public class NhomLopSH
{
    public string MaLopSH { get; set; } = "";
    public int TongSV { get; set; }
    public List<SinhVienThieuTinChi> SinhVien { get; set; } = new();
}

public class TrangThongKe
{
    public HocKyInfo? HocKy { get; set; }
    public string TrangThaiLoc { get; set; } = "";
    public short? KhoaLoc { get; set; }
    public List<DotDangKy> Dot { get; set; } = new();
    public SoLieuTong Tong { get; set; } = new();
    public List<DongThongKeLop> Lop { get; set; } = new();
    public List<DongThongKeHocPhan> HocPhan { get; set; } = new();
    public List<NhomLopSH> LopSH { get; set; } = new();
    public int SoSVThieu => LopSH.Sum(n => n.SinhVien.Count);
}

/// <summary>Một buổi học trong thời khóa biểu (sinh viên hoặc giảng viên).</summary>
public class BuoiHoc
{
    public string MaLHP { get; set; } = "";
    public string TenHP { get; set; } = "";
    public byte SoTinChi { get; set; }
    public string? TenGV { get; set; }
    public string TrangThaiLop { get; set; } = "";
    public int MaLich { get; set; }
    public string MaPhong { get; set; } = "";
    public byte Thu { get; set; }
    public byte TietBatDau { get; set; }
    public byte SoTiet { get; set; }
    public byte TuanBatDau { get; set; }
    public byte TuanKetThuc { get; set; }
    public int TietKetThuc => TietBatDau + SoTiet - 1;
    public bool CoTrongTuan(int tuan) => TuanBatDau <= tuan && tuan <= TuanKetThuc;
}

public class TrangThoiKhoaBieu
{
    public string TieuDe { get; set; } = "";
    public string TenNguoi { get; set; } = "";
    public string MaNguoi { get; set; } = "";
    public string? Phu { get; set; }
    public HocKyInfo? HocKy { get; set; }
    public List<BuoiHoc> Buoi { get; set; } = new();
    public int? Tuan { get; set; }
    public int SoTuanToiDa { get; set; }
    /// <summary>Hành động (trong ThoiKhoaBieu) để tải CSV, ICS và mở lại trang.</summary>
    public string ActionCsv { get; set; } = "Csv";
    public string ActionIcs { get; set; } = "Ics";
    public string ActionTrang { get; set; } = "Index";
}

public class TrangPhieuDangKy
{
    public SinhVien SinhVien { get; set; } = new();
    public HocKyInfo? HocKy { get; set; }
    public List<DangKyCuaSV> DaDangKy { get; set; } = new();
    public int TongTinChi { get; set; }
    public decimal? HocPhi { get; set; }
    public DateTime NgayIn { get; set; }
}

public class HocPhanTraCuu : HocPhan
{
    public string TenKhoa { get; set; } = "";
}

public class KetQuaTraCuu
{
    public HocPhanTraCuu HocPhan { get; set; } = new();
    public List<LopHocPhan> LopMo { get; set; } = new();
    public int TongChoTrong => LopMo.Sum(l => l.SoChoTrong);
}

public class TrangTraCuu
{
    public string? TuKhoa { get; set; }
    public bool CaChuaMoLop { get; set; }
    public HocKyInfo? HocKy { get; set; }
    public List<KetQuaTraCuu> KetQua { get; set; } = new();
}

public class TrangChiTietHocPhan
{
    public HocKyInfo? HocKy { get; set; }
    public HocPhanTraCuu HocPhan { get; set; } = new();
    public List<DieuKienHocPhan> DieuKien { get; set; } = new();
    public List<LopHocPhan> LopMo { get; set; } = new();
    public int SoLopKhac { get; set; }
}
