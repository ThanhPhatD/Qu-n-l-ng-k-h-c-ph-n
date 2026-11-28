using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Controllers;

/// <summary>UC01 – Đăng nhập (CN-01). Mật khẩu lưu dạng băm (PCN-03).</summary>
public class AccountController(IDanhMucRepository danhMuc) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string tenDangNhap, string matKhau, string? returnUrl = null)
    {
        tenDangNhap = (tenDangNhap ?? "").Trim();
        var nd = string.IsNullOrEmpty(tenDangNhap) ? null : await danhMuc.NguoiDung(tenDangNhap);
        var dung = nd is not null && new PasswordHasher<NguoiDung>()
            .VerifyHashedPassword(nd, nd.MatKhauBam, matKhau ?? "") != PasswordVerificationResult.Failed;
        if (!dung || nd is null)
        {
            ViewData["Loi"] = "Tên đăng nhập hoặc mật khẩu chưa đúng.";
            ViewData["TenDangNhap"] = tenDangNhap;
            return View();
        }
        if (!nd.DangHoatDong)
        {
            ViewData["Loi"] = "Tài khoản đang bị khóa. Vui lòng liên hệ quản trị viên.";
            return View();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, nd.TenDangNhap),
            new(ClaimTypes.Role, nd.VaiTro),
            new("HoTen", nd.HoTen),
        };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        await danhMuc.GhiNhatKy(nd.TenDangNhap, "DANG_NHAP", nd.TenDangNhap, HttpContext.Connection.RemoteIpAddress?.ToString());

        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }
}
