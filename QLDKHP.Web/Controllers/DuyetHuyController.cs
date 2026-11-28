using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Web.Controllers;

public record YeuCauXuLyHuy(long MaDK, bool Duyet, string? LyDo);

/// <summary>UC08 – Duyệt yêu cầu hủy đăng ký: cố vấn học tập (giảng viên có lớp sinh hoạt) và Phòng Đào tạo.</summary>
[Authorize(Roles = VaiTro.GiangVien + "," + VaiTro.ChuyenVien + "," + VaiTro.QuanTri)]
public class DuyetHuyController(DieuKhienDuyetHuy dieuKhien) : Controller
{
    private string Nguoi => User.Identity!.Name!;
    private string VaiTroHienTai => User.FindFirstValue(ClaimTypes.Role) ?? "";
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    public async Task<IActionResult> Index()
    {
        var trang = await dieuKhien.NapTrang(Nguoi, VaiTroHienTai);
        if (trang is null) return RedirectToAction("Index", "Home");   // giảng viên không cố vấn lớp nào
        return View(trang);
    }

    [HttpPost]
    public async Task<IActionResult> XuLy([FromBody] YeuCauXuLyHuy? yc)
    {
        if (yc is null) return BadRequest();
        var kq = yc.Duyet
            ? await dieuKhien.Duyet(yc.MaDK, Nguoi, VaiTroHienTai, Ip)
            : await dieuKhien.TuChoi(yc.MaDK, yc.LyDo, Nguoi, VaiTroHienTai, Ip);
        if (kq.ThanhCong) TempData["Toast"] = kq.ThongDiep;
        return Json(kq);
    }
}
