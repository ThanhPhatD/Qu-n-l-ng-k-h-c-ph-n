using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Web.Controllers;

public record YeuCauThaoTac(string MaLHP, string HanhDong, bool DuyTri);
public record YeuCauGhep(string Nguon, string Dich);
public record YeuCauDot(int MaDot, bool Mo);
public record YeuCauTuChoi(int MaYC);

/// <summary>Lớp biên GiaoDienQuanLyLop + GiaoDienLopHocPhan (WF4, WF3): mở lớp và ghép lớp làm trong hộp thoại.</summary>
[Authorize(Roles = VaiTro.ChuyenVien + "," + VaiTro.QuanTri)]
public class DaoTaoController(DieuKhienLopHocPhan dieuKhien) : Controller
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
    public async Task<IActionResult> KiemTraLich([FromBody] LopNhap nhap) => Json(await dieuKhien.KiemTraLich(nhap));

    [HttpPost]
    public async Task<IActionResult> MoLop([FromBody] LopNhap nhap) => KetQua(await dieuKhien.MoLop(nhap, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> ThaoTac([FromBody] YeuCauThaoTac yc) => KetQua(yc.HanhDong switch
    {
        "cong-bo" => await dieuKhien.CongBo(yc.MaLHP, Nguoi, Ip),
        "dong" => await dieuKhien.DongDangKy(yc.MaLHP, Nguoi, Ip),
        "chot" => await dieuKhien.ChotDanhSach(yc.MaLHP, yc.DuyTri, Nguoi, Ip),
        "huy" => await dieuKhien.HuyLop(yc.MaLHP, Nguoi, Ip),
        _ => new KetQuaThaoTac(false, "Thao tác không hợp lệ."),
    });

    [HttpGet]
    public async Task<IActionResult> XemGhep(string maLHP)
    {
        var (nguon, luaChon) = await dieuKhien.XemGhep(maLHP);
        if (nguon is null) return NotFound();
        return Json(new
        {
            nguon = new { nguon.MaLHP, nguon.TenHP, nguon.SiSoHienTai },
            luaChon = luaChon.Select(l => new
            {
                l.Lop.MaLHP, l.Lop.MoTaLich, phong = l.Lop.MoTaPhong, gv = l.Lop.TenGV,
                l.Lop.SiSoHienTai, l.Lop.SiSoToiDa, trangThai = l.Lop.TenTrangThai, l.DuCho, l.SinhVienTrungLich,
            }),
        });
    }

    [HttpPost]
    public async Task<IActionResult> Ghep([FromBody] YeuCauGhep yc) => KetQua(await dieuKhien.GhepLop(yc.Nguon, yc.Dich, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> Dot([FromBody] YeuCauDot yc) => KetQua(await dieuKhien.DoiTrangThaiDot(yc.MaDot, yc.Mo, Nguoi, Ip));

    [HttpPost]
    public async Task<IActionResult> TuChoiYeuCau([FromBody] YeuCauTuChoi yc) => KetQua(await dieuKhien.TuChoiYeuCau(yc.MaYC, Nguoi, Ip));
}
