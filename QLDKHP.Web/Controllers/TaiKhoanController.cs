using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Services;

namespace QLDKHP.Web.Controllers;

/// <summary>UC02 – Tài khoản cá nhân, dùng chung cho mọi vai trò.</summary>
[Authorize]
public class TaiKhoanController(DieuKhienTaiKhoan dieuKhien) : Controller
{
    private string Nguoi => User.Identity!.Name!;
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    public async Task<IActionResult> Index()
    {
        var hs = await dieuKhien.HoSo(Nguoi);
        if (hs is null) return RedirectToAction("Login", "Account");
        return View(hs);
    }

    [HttpPost]
    public async Task<IActionResult> DoiEmail(string? email)
    {
        var kq = await dieuKhien.DoiEmail(Nguoi, email, Ip);
        if (kq.ThanhCong) TempData["Toast"] = kq.ThongDiep;
        else { TempData["Loi"] = kq.ThongDiep; TempData["Tab"] = "email"; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DoiMatKhau(string? matKhauCu, string? matKhauMoi, string? nhapLai)
    {
        var kq = await dieuKhien.DoiMatKhau(Nguoi, matKhauCu, matKhauMoi, nhapLai, Ip);
        if (kq.ThanhCong) TempData["Toast"] = kq.ThongDiep;
        else { TempData["Loi"] = kq.ThongDiep; TempData["Tab"] = "matkhau"; }
        return RedirectToAction(nameof(Index));
    }
}
