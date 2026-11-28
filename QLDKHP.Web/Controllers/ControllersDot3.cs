using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Web.Controllers;

/// <summary>UC12 – Thống kê, báo cáo (Phòng Đào tạo, Quản trị).</summary>
[Authorize(Roles = VaiTro.ChuyenVien + "," + VaiTro.QuanTri)]
public class ThongKeController(DieuKhienThongKe dieuKhien) : Controller
{
    public async Task<IActionResult> Index(string? trangThai, short? khoa) => View(await dieuKhien.NapTrang(trangThai, khoa));

    /// <summary>?loai= lop | hocphan | sinhvien | tong. CSV có BOM UTF-8, dấu chấm phẩy.</summary>
    public async Task<IActionResult> Excel(string loai, string? trangThai, short? khoa)
    {
        var t = await dieuKhien.NapTrang(trangThai, khoa);
        var (noiDung, ten) = loai switch
        {
            "lop" => (DieuKhienThongKe.CsvLop(t), "SiSoLopHocPhan"),
            "hocphan" => (DieuKhienThongKe.CsvHocPhan(t), "SiSoHocPhan"),
            "sinhvien" => (DieuKhienThongKe.CsvSinhVienThieu(t), "SinhVienChuaDuTinChi"),
            "tong" => (DieuKhienThongKe.CsvSoLieuTong(t), "SoLieuTong"),
            _ => (null, ""),
        };
        if (noiDung is null) return NotFound();
        return File(TienIchCsv.Bytes(noiDung), "text/csv", $"{ten}_{t.HocKy?.MaHK}_{DateTime.Now:yyyyMMdd_HHmm}.csv");
    }
}

/// <summary>UC03 – Tra cứu học phần, lớp học phần đang mở (mọi vai trò đã đăng nhập). ?id= là mã học phần đã mã hóa.</summary>
[Authorize]
public class TraCuuController(DieuKhienTraCuu dieuKhien, IMaHoaDuongDan maHoa) : Controller
{
    public async Task<IActionResult> Index(string? q, bool tatCa = false) => View(await dieuKhien.Tim(q, tatCa));

    public async Task<IActionResult> ChiTiet(string id)
    {
        var maHP = maHoa.Giai(id);
        if (maHP is null) return NotFound();
        var t = await dieuKhien.ChiTiet(maHP);
        return t is null ? NotFound() : View(t);
    }
}

/// <summary>UC05 – Xuất thời khóa biểu (sinh viên); UC07 – Lịch giảng dạy (giảng viên). Chỉ xem dữ liệu của chính mình.</summary>
public class ThoiKhoaBieuController(DieuKhienThoiKhoaBieu dieuKhien) : Controller
{
    private string Ma => User.Identity!.Name!;
    private string TenGV => User.FindFirstValue("HoTen") ?? Ma;

    private FileContentResult TaiCsv(TrangThoiKhoaBieu t, string tenFile) =>
        File(TienIchCsv.Bytes(DieuKhienThoiKhoaBieu.Csv(t)), "text/csv", $"{tenFile}_{t.HocKy?.MaHK}_{DateTime.Now:yyyyMMdd_HHmm}.csv");

    private FileContentResult TaiIcs(TrangThoiKhoaBieu t, string tenFile) =>
        File(System.Text.Encoding.UTF8.GetBytes(DieuKhienThoiKhoaBieu.Ics(t)), "text/calendar; charset=utf-8", $"{tenFile}_{t.HocKy?.MaHK}.ics");

    [Authorize(Roles = VaiTro.SinhVien)]
    public async Task<IActionResult> Index(int? tuan) => View(await dieuKhien.TkbSinhVien(Ma, tuan));

    [Authorize(Roles = VaiTro.SinhVien)]
    public async Task<IActionResult> Csv() => TaiCsv(await dieuKhien.TkbSinhVien(Ma, null), "TKB");

    [Authorize(Roles = VaiTro.SinhVien)]
    public async Task<IActionResult> Ics() => TaiIcs(await dieuKhien.TkbSinhVien(Ma, null), "TKB");

    [Authorize(Roles = VaiTro.GiangVien)]
    public async Task<IActionResult> GiangVien(int? tuan) => View(await dieuKhien.TkbGiangVien(Ma, TenGV, tuan));

    [Authorize(Roles = VaiTro.GiangVien)]
    public async Task<IActionResult> GiangVienCsv() => TaiCsv(await dieuKhien.TkbGiangVien(Ma, TenGV, null), "LichGiangDay");

    [Authorize(Roles = VaiTro.GiangVien)]
    public async Task<IActionResult> GiangVienIcs() => TaiIcs(await dieuKhien.TkbGiangVien(Ma, TenGV, null), "LichGiangDay");
}

/// <summary>UC04 «extend» – In phiếu đăng ký học phần (sinh viên, chỉ của chính mình).</summary>
[Authorize(Roles = VaiTro.SinhVien)]
public class InAnController(DieuKhienThoiKhoaBieu dieuKhien) : Controller
{
    public async Task<IActionResult> PhieuDangKy()
    {
        var t = await dieuKhien.PhieuDangKy(User.Identity!.Name!);
        return t is null ? NotFound() : View(t);
    }
}
