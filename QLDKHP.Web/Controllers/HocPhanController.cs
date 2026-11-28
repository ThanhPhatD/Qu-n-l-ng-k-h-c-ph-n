using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Web.Controllers;

public record YeuCauXoaHP(string MaHP);
public record YeuCauXoaDieuKien(string MaHP, string MaHPDieuKien);
public record YeuCauBoCTDT(string MaCTDT, string MaHP);

public class TrangHocPhan
{
    public List<HocPhanDong> HocPhan { get; set; } = new();
    public List<KhoaInfo> Khoa { get; set; } = new();
    public string? TuKhoa { get; set; }
    public string? MaKhoa { get; set; }
}

public class TrangDieuKien
{
    public HocPhanDong HocPhan { get; set; } = new();
    public List<DieuKienHocPhan> DieuKien { get; set; } = new();
    public List<DieuKienHocPhan> LaDieuKienCua { get; set; } = new();
    public List<HocPhanDong> UngVien { get; set; } = new();
}

public class TrangCTDT
{
    public List<CTDTInfo> DanhSach { get; set; } = new();
    public CTDTInfo? Chon { get; set; }
    public List<HocPhanTrongCTDT> HocPhan { get; set; } = new();
    public List<HocPhanDong> UngVien { get; set; } = new();
}

/// <summary>UC09 – Quản lý học phần, điều kiện tiên quyết/học trước và chương trình đào tạo.</summary>
[Authorize(Roles = VaiTro.ChuyenVien + "," + VaiTro.QuanTri)]
public class HocPhanController(DieuKhienHocPhan dieuKhien) : Controller
{
    private string Nguoi => User.Identity!.Name!;
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    private IActionResult KetQua(KetQuaThaoTac kq)
    {
        if (kq.ThanhCong) TempData["Toast"] = kq.ThongDiep;
        return Json(kq);
    }

    public async Task<IActionResult> Index(string? tuKhoa, string? maKhoa) => View(new TrangHocPhan
    {
        HocPhan = await dieuKhien.Tim(tuKhoa, maKhoa),
        Khoa = await dieuKhien.DanhSachKhoa(),
        TuKhoa = tuKhoa,
        MaKhoa = maKhoa,
    });

    [HttpPost]
    public async Task<IActionResult> Luu([FromBody] HocPhanNhap hp) => KetQua(await dieuKhien.LuuHocPhan(hp, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> Xoa([FromBody] YeuCauXoaHP yc) => KetQua(await dieuKhien.XoaHocPhan(yc.MaHP, Nguoi, Ip));

    // ---------------------------------------------------------- Nhập CSV
    [HttpGet]
    public IActionResult NhapCsv() => View();

    [HttpPost]
    public async Task<IActionResult> NhapCsv(IFormFile? tep)
    {
        if (tep is null || tep.Length == 0)
        {
            ViewData["Loi"] = "Hãy chọn tệp CSV cần nhập.";
            return View();
        }
        if (tep.Length > 2 * 1024 * 1024)
        {
            ViewData["Loi"] = "Tệp quá lớn (tối đa 2 MB).";
            return View();
        }
        await using var luong = tep.OpenReadStream();
        return View(await dieuKhien.NhapCSV(luong, Nguoi, Ip));
    }

    // ---------------------------------------------------------- Điều kiện học phần
    public async Task<IActionResult> DieuKien(string? ma)
    {
        var hp = string.IsNullOrEmpty(ma) ? null : await dieuKhien.Lay(ma);
        if (hp is null) return RedirectToAction(nameof(Index));
        var dk = await dieuKhien.DieuKienCua(hp.MaHP);
        var daCo = dk.Select(d => d.MaHPDieuKien).ToHashSet();
        return View(new TrangDieuKien
        {
            HocPhan = hp,
            DieuKien = dk,
            LaDieuKienCua = await dieuKhien.LaDieuKienCuaHP(hp.MaHP),
            UngVien = (await dieuKhien.Tim(null, null)).Where(h => h.MaHP != hp.MaHP && !daCo.Contains(h.MaHP)).ToList(),
        });
    }

    [HttpPost]
    public async Task<IActionResult> ThemDieuKien([FromBody] DieuKienNhap dk) => KetQua(await dieuKhien.ThemDieuKien(dk, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> XoaDieuKien([FromBody] YeuCauXoaDieuKien yc) =>
        KetQua(await dieuKhien.XoaDieuKien(yc.MaHP, yc.MaHPDieuKien, Nguoi, Ip));

    // ---------------------------------------------------------- Chương trình đào tạo
    public async Task<IActionResult> CTDT(string? ma)
    {
        var trang = new TrangCTDT { DanhSach = await dieuKhien.DanhSachCTDT() };
        trang.Chon = trang.DanhSach.FirstOrDefault(c => c.MaCTDT == ma) ?? trang.DanhSach.FirstOrDefault();
        if (trang.Chon is not null)
        {
            trang.HocPhan = await dieuKhien.HocPhanCuaCTDT(trang.Chon.MaCTDT);
            var daCo = trang.HocPhan.Select(h => h.MaHP).ToHashSet();
            trang.UngVien = (await dieuKhien.Tim(null, null)).Where(h => !daCo.Contains(h.MaHP)).ToList();
        }
        return View(trang);
    }

    [HttpPost]
    public async Task<IActionResult> LuuCTDT([FromBody] CTDTHocPhanNhap n) => KetQua(await dieuKhien.LuuHocPhanVaoCTDT(n, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> BoCTDT([FromBody] YeuCauBoCTDT yc) => KetQua(await dieuKhien.BoKhoiCTDT(yc.MaCTDT, yc.MaHP, Nguoi, Ip));
}
