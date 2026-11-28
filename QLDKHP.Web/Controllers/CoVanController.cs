using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Web.Controllers;

public record YeuCauChiTietSV(string MaSV);
public record YeuCauNhacNho(string MaLopSH, List<string>? DanhSachSV, string? LoiNhan);

/// <summary>UC08 – Cố vấn học tập theo dõi đăng ký của lớp sinh hoạt mình phụ trách.</summary>
[Authorize(Roles = VaiTro.GiangVien)]
public class CoVanController(DieuKhienCoVan dieuKhien) : Controller
{
    private string MaGV => User.Identity!.Name!;
    private string? Ip => HttpContext.Connection.RemoteIpAddress?.ToString();

    public async Task<IActionResult> Index(string? lop) => View(await dieuKhien.NapTrang(MaGV, lop));

    [HttpPost]
    public async Task<IActionResult> ChiTiet([FromBody] YeuCauChiTietSV yc)
    {
        var ct = await dieuKhien.ChiTiet(MaGV, yc.MaSV);
        if (ct is null) return Json(new { thanhCong = false, thongDiep = "Sinh viên không thuộc lớp bạn cố vấn." });
        return Json(new
        {
            thanhCong = true,
            ct.MaSV, ct.HoTen, ct.TongTinChi,
            lop = ct.DangKy.Select(d => new
            {
                d.Lop.MaLHP, d.Lop.TenHP, d.Lop.SoTinChi, gv = d.Lop.TenGV, lich = d.Lop.MoTaLich, phong = d.Lop.MoTaPhong,
                trangThai = d.TrangThai == TrangThaiDangKy.ChoDuyetHuy ? "Chờ duyệt hủy" : "Đã đăng ký",
                choDuyetHuy = d.TrangThai == TrangThaiDangKy.ChoDuyetHuy,
            }),
        });
    }

    [HttpPost]
    public async Task<IActionResult> NhacNho([FromBody] YeuCauNhacNho yc) =>
        Json(await dieuKhien.NhacNho(MaGV, yc.MaLopSH, yc.DanhSachSV, yc.LoiNhan, Ip));
}
