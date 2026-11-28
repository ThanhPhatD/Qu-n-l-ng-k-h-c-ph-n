using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Web.Controllers;

public record YeuCauMaDot(int MaDot);

/// <summary>UC11 – Thiết lập đợt đăng ký (Phòng Đào tạo).</summary>
[Authorize(Roles = VaiTro.ChuyenVien + "," + VaiTro.QuanTri)]
public class DotDangKyController(DieuKhienDotDangKy dieuKhien) : Controller
{
    private string Nguoi => User.Identity!.Name!;
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    private IActionResult KetQua(KetQuaThaoTac kq)
    {
        if (kq.ThanhCong) TempData["Toast"] = kq.ThongDiep;
        return Json(kq);
    }

    public async Task<IActionResult> Index() => View(await dieuKhien.NapTrang());

    [HttpPost]
    public async Task<IActionResult> Luu([FromBody] DotNhap nhap) => KetQua(await dieuKhien.Luu(nhap, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> Xoa([FromBody] YeuCauMaDot yc) => KetQua(await dieuKhien.Xoa(yc.MaDot, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> TrangThai([FromBody] YeuCauDot yc) => KetQua(await dieuKhien.DoiTrangThai(yc.MaDot, yc.Mo, Nguoi, Ip));
}
