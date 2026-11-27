using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Web.Controllers;

public record YeuCauDangKy(string MaLHP, string? MaLHPCu);
public record YeuCauHuy(long MaDK, bool GuiYeuCau, string? LyDo);
public record YeuCauMoLopMoi(string MaHP, string LyDo);

/// <summary>Lớp biên GiaoDienDangKy + GiaoDienKetQuaDangKy (WF1, WF2) gộp thành một màn hình.</summary>
[Authorize(Roles = VaiTro.SinhVien)]
public class SinhVienController(DieuKhienDangKy dieuKhien, IDanhMucRepository danhMuc, IMaHoaDuongDan maHoa) : Controller
{
    private string MaSV => User.Identity!.Name!;
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    /// <summary>?hp= là mã học phần đã mã hóa; mã sai hoặc của tài khoản khác thì mở học phần mặc định.</summary>
    public async Task<IActionResult> Index(string? hp) => View(await dieuKhien.NapTrang(MaSV, maHoa.Giai(hp)));

    [HttpPost]
    public async Task<IActionResult> DangKy([FromBody] YeuCauDangKy yc)
    {
        var kq = await dieuKhien.DangKy(MaSV, yc.MaLHP, Ip, yc.MaLHPCu);
        if (kq.ThanhCong) TempData["Toast"] = kq.ChiTiet;
        return Json(kq);
    }

    [HttpPost]
    public async Task<IActionResult> Huy([FromBody] YeuCauHuy yc)
    {
        var kq = await dieuKhien.HuyDangKy(MaSV, yc.MaDK, Ip, yc.GuiYeuCau, yc.LyDo);
        if (kq.ThanhCong) TempData["Toast"] = kq.ChiTiet;
        return Json(kq);
    }

    /// <summary>UC04.1 luồng 4a: gửi yêu cầu mở lớp ngoài kế hoạch.</summary>
    [HttpPost]
    public async Task<IActionResult> YeuCauMoLop([FromBody] YeuCauMoLopMoi yc)
    {
        if (string.IsNullOrWhiteSpace(yc.LyDo) || yc.LyDo.Length > 300)
            return Json(KetQuaDangKy.TuChoi(LyDoTuChoi.KhongHopLe, "Thiếu lý do", "Vui lòng ghi lý do (tối đa 300 ký tự)."));
        await danhMuc.GuiYeuCauMoLop(MaSV, yc.MaHP, yc.LyDo.Trim());
        TempData["Toast"] = "Đã gửi yêu cầu mở lớp tới Phòng Đào tạo.";
        return Json(KetQuaDangKy.Ok("Đã gửi yêu cầu"));
    }
}
