using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Web.Controllers;

public record YeuCauKhoaTK(string TenDangNhap, bool Khoa);
public record YeuCauDatLaiMK(string TenDangNhap, string? MatKhau);

public class TrangQuanTri
{
    public Dictionary<string, int> SoTheoVaiTro { get; set; } = new();
    public int SoKhoa { get; set; }
    public List<NhatKyDong> NhatKyGanDay { get; set; } = new();
}

public class TrangTaiKhoan
{
    public List<TaiKhoanDong> TaiKhoan { get; set; } = new();
    public string? VaiTro { get; set; }
    public string? TuKhoa { get; set; }
    public List<LopSinhHoat> LopSH { get; set; } = new();
    public List<CTDTInfo> CTDT { get; set; } = new();
    public List<KhoaInfo> Khoa { get; set; } = new();
}

public record YeuCauPhucHoi(int Ma);

public class TrangSaoLuu
{
    public List<BanSaoLuu> BanSaoLuu { get; set; } = new();
    public string? Loi { get; set; }
}

public class TrangNhatKy
{
    public KetQuaPhanTrang<NhatKyDong> Ket { get; set; } = new();
    public LocNhatKy Loc { get; set; } = new();
    public List<string> CacHanhDong { get; set; } = new();
}

/// <summary>UC13 – Quản trị hệ thống (tài khoản, nhật ký thao tác, sao lưu).</summary>
[Authorize(Roles = VaiTro.QuanTri)]
public class QuanTriController(DieuKhienQuanTri dieuKhien) : Controller
{
    private string Nguoi => User.Identity!.Name!;
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    private IActionResult KetQua(KetQuaThaoTac kq)
    {
        if (kq.ThanhCong) TempData["Toast"] = kq.ThongDiep;
        return Json(kq);
    }

    public async Task<IActionResult> Index() => View(new TrangQuanTri
    {
        SoTheoVaiTro = await dieuKhien.ThongKeVaiTro(),
        SoKhoa = await dieuKhien.SoTaiKhoanKhoa(),
        NhatKyGanDay = (await dieuKhien.NhatKy(new LocNhatKy())).Dong.Take(8).ToList(),
    });

    public async Task<IActionResult> TaiKhoan(string? vaiTro, string? tuKhoa) => View(new TrangTaiKhoan
    {
        TaiKhoan = await dieuKhien.DanhSachTaiKhoan(vaiTro, tuKhoa),
        VaiTro = vaiTro,
        TuKhoa = tuKhoa,
        LopSH = await dieuKhien.CacLopSH(),
        CTDT = await dieuKhien.CacCTDT(),
        Khoa = await dieuKhien.CacKhoa(),
    });

    [HttpPost]
    public async Task<IActionResult> TaoTaiKhoan([FromBody] TaiKhoanMoi t) => KetQua(await dieuKhien.TaoTaiKhoan(t, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> Khoa([FromBody] YeuCauKhoaTK yc) => KetQua(await dieuKhien.DatKhoa(yc.TenDangNhap, yc.Khoa, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> DatLaiMatKhau([FromBody] YeuCauDatLaiMK yc) =>
        KetQua(await dieuKhien.DatLaiMatKhau(yc.TenDangNhap, yc.MatKhau, Nguoi, Ip));

    public async Task<IActionResult> NhatKy([FromQuery] LocNhatKy loc) => View(new TrangNhatKy
    {
        Ket = await dieuKhien.NhatKy(loc),
        Loc = loc,
        CacHanhDong = await dieuKhien.CacHanhDong(),
    });

    [HttpGet]
    public async Task<IActionResult> SaoLuu()
    {
        var (ds, loi) = await dieuKhien.CacBanSaoLuu();
        return View(new TrangSaoLuu { BanSaoLuu = ds, Loi = loi });
    }

    [HttpPost]
    public async Task<IActionResult> ThucHienSaoLuu() => Json(await dieuKhien.SaoLuu(Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> PhucHoi([FromBody] YeuCauPhucHoi yc) => KetQua(await dieuKhien.PhucHoi(yc.Ma, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> DoiVaiTro([FromBody] YeuCauDoiVaiTro yc) => KetQua(await dieuKhien.DoiVaiTro(yc, Nguoi, Ip));
}
