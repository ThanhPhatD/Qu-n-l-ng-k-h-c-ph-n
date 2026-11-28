using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Controllers;

public class HomeController : Controller
{
    /// <summary>Sau đăng nhập, đưa mỗi vai trò tới màn hình đầu tiên của mình (Hình 4.5).</summary>
    [Authorize]
    public IActionResult Index() => User.FindFirstValue(ClaimTypes.Role) switch
    {
        VaiTro.SinhVien => RedirectToAction("Index", "SinhVien"),
        VaiTro.GiangVien => RedirectToAction("Index", "GiangVien"),
        VaiTro.QuanTri => RedirectToAction("Index", "QuanTri"),
        _ => RedirectToAction("Index", "DaoTao"),
    };

    [AllowAnonymous]
    public IActionResult Error() => View();
}

/// <summary>Thông báo dùng chung cho mọi vai trò (biểu tượng chuông trên thanh menu).</summary>
[Authorize]
[Route("ThongBao")]
public class ThongBaoController(IDanhMucRepository danhMuc) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var ds = await danhMuc.ThongBaoCua(User.Identity!.Name!, 15);
        return Json(new
        {
            chuaDoc = ds.Count(t => !t.DaDoc),
            items = ds.Select(t => new { t.TieuDe, t.NoiDung, thoiGian = t.ThoiDiemGui.ToString("HH:mm dd/MM"), t.DaDoc })
        });
    }

    [HttpPost("DaDoc")]
    public async Task<IActionResult> DaDoc()
    {
        await danhMuc.DanhDauDaDoc(User.Identity!.Name!);
        return Ok();
    }
}
