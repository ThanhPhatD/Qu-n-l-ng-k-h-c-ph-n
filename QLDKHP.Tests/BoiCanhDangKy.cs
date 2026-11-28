using NSubstitute;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Tests;

/// <summary>
/// Dữ liệu giả cho kiểm thử đơn vị lớp điều khiển: repository là đối tượng giả (NSubstitute),
/// nên các bài kiểm thử không cần SQL Server và chỉ kiểm tra quy tắc nghiệp vụ trong DieuKhien*.
/// </summary>
public class BoiCanhDangKy
{
    public static readonly DateTime Nay = DateTime.Now;

    public IDanhMucRepository DanhMuc { get; } = Substitute.For<IDanhMucRepository>();
    public ILopHocPhanRepository LopRepo { get; } = Substitute.For<ILopHocPhanRepository>();
    public IDangKyRepository DangKyRepo { get; } = Substitute.For<IDangKyRepository>();

    public SinhVien SinhVien { get; } = new() { MaSV = "SV01", HoTen = "Sinh viên thử", KhoaHoc = 2024, MaLopSH = "D24CNTT04", MaCTDT = "CNTT-K24" };

    /// <summary>Mặc định: đợt của khóa 2024 đang mở (mở hôm qua, đóng sau 5 ngày, hạn điều chỉnh sau 10 ngày).</summary>
    public DotDangKy Dot { get; set; } = TaoDot(DangMo: true);

    public List<DangKyCuaSV> DaDangKy { get; } = new();
    public List<KetQuaHocTap> KetQua { get; } = new();
    public List<DieuKienHocPhan> DieuKien { get; } = new();
    public Dictionary<string, LopHocPhan> Lop { get; } = new();

    /// <summary>Giá trị sp_GiuChoVaDangKy trả về: 0 thành công, 1 lớp đầy, 2 đã đăng ký.</summary>
    public int KetQuaGiuCho { get; set; }
    public int KetQuaHuy { get; set; }

    public static DotDangKy TaoDot(bool DangMo = true, bool DieuChinh = false, bool HetHan = false) => new()
    {
        MaDot = 1, MaHK = "20262", NamHoc = "2026-2027", LoaiHK = "CHINH", KhoaApDung = 2024,
        TrangThai = DangMo ? "DANG_MO" : "DA_DONG",
        ThoiGianMo = Nay.AddDays(-10),
        ThoiGianDong = DieuChinh || HetHan ? Nay.AddDays(-2) : Nay.AddDays(5),
        HanDieuChinh = HetHan ? Nay.AddDays(-1) : Nay.AddDays(10),
        TinChiToiThieu = 14, TinChiToiDa = 25,
    };

    public static LopHocPhan TaoLop(string maLHP, byte soTinChi = 3, byte thu = 2, byte tiet = 1, byte soTiet = 4,
        string trangThai = TrangThaiLHP.DangMo, string? maHP = null) => new()
    {
        MaLHP = maLHP,
        MaHP = maHP ?? maLHP.Split('.')[0],
        TenHP = "Học phần " + (maHP ?? maLHP.Split('.')[0]),
        SoTinChi = soTinChi,
        MaHK = "20262",
        SiSoToiDa = 40, SiSoToiThieu = 20, SiSoHienTai = 10,
        TrangThai = trangThai,
        Lich = { new LichHoc { MaLHP = maLHP, MaPhong = "A1.101", Thu = thu, TietBatDau = tiet, SoTiet = soTiet, TuanBatDau = 1, TuanKetThuc = 15 } },
    };

    public LopHocPhan ThemLop(LopHocPhan l) { Lop[l.MaLHP] = l; return l; }

    public DangKyCuaSV ThemDaDangKy(LopHocPhan l, long maDK, string trangThai = TrangThaiDangKy.DaDangKy)
    {
        Lop[l.MaLHP] = l;
        var dk = new DangKyCuaSV { MaDK = maDK, TrangThai = trangThai, ThoiDiemDangKy = Nay.AddDays(-1), Lop = l };
        DaDangKy.Add(dk);
        return dk;
    }

    public DieuKhienDangKy TaoDieuKhien()
    {
        DanhMuc.SinhVien(Arg.Any<string>()).Returns(ci => ci.Arg<string>() == SinhVien.MaSV ? SinhVien : null);
        DanhMuc.DotCuaKhoa(Arg.Any<short>()).Returns(_ => Dot);
        DanhMuc.KetQua(Arg.Any<string>()).Returns(_ => KetQua.ToList());
        DanhMuc.DieuKien(Arg.Any<string>()).Returns(ci => DieuKien.Where(d => d.MaHP == ci.Arg<string>()).ToList());
        LopRepo.Lay(Arg.Any<string>()).Returns(ci => Lop.GetValueOrDefault(ci.Arg<string>()));
        DangKyRepo.CuaSinhVien(Arg.Any<string>(), Arg.Any<string>()).Returns(_ => DaDangKy.ToList());
        DangKyRepo.GiuChoVaDangKy(default!, default!, default).ReturnsForAnyArgs(_ => KetQuaGiuCho);
        DangKyRepo.HuyDangKy(default, default, default).ReturnsForAnyArgs(_ => KetQuaHuy);
        DangKyRepo.GuiYeuCauHuy(default, default!, default!).ReturnsForAnyArgs(1);
        return new DieuKhienDangKy(DanhMuc, LopRepo, DangKyRepo, new KetNoiKHTCGiaLap());
    }
}
