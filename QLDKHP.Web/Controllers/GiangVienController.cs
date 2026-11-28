using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Web.Controllers;

public class TrangGiangVien
{
    public List<LopHocPhan> Lop { get; set; } = new();
    public LopHocPhan? LopChon { get; set; }
    public List<SinhVienTrongLop> SinhVien { get; set; } = new();
}

/// <summary>Lớp biên GiaoDienDanhSachLop (WF5) – UC07, CN-11.</summary>
[Authorize(Roles = VaiTro.GiangVien)]
public class GiangVienController(ILopHocPhanRepository lopRepo, IDangKyRepository dkRepo, IDanhMucRepository danhMuc, IMaHoaDuongDan maHoa) : Controller
{
    private string MaGV => User.Identity!.Name!;

    /// <summary>?lop= là mã lớp đã mã hóa.</summary>
    public async Task<IActionResult> Index(string? lop)
    {
        var maLop = maHoa.Giai(lop);
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var trang = new TrangGiangVien { Lop = await lopRepo.LopCuaGiangVien(MaGV, maHK) };
        trang.LopChon = trang.Lop.FirstOrDefault(l => l.MaLHP == maLop) ?? trang.Lop.FirstOrDefault();
        if (trang.LopChon is not null) trang.SinhVien = await dkRepo.DanhSachLop(trang.LopChon.MaLHP);
        return View(trang);
    }

    /// <summary>Tải danh sách lớp. File CSV có BOM UTF-8 nên Excel mở đúng tiếng Việt; tên file ghi thời điểm xuất.</summary>
    public async Task<IActionResult> Excel(string id)
    {
        var maLop = maHoa.Giai(id);
        if (maLop is null) return NotFound();
        var lop = await lopRepo.Lay(maLop);
        if (lop is null || lop.MaGV != MaGV) return NotFound();
        var ds = await dkRepo.DanhSachLop(maLop);
        var sb = new StringBuilder();
        sb.AppendLine($"Lớp học phần;{lop.MaLHP} – {lop.TenHP}");
        sb.AppendLine($"Trạng thái;{lop.TenTrangThai};Xuất lúc;{DateTime.Now:HH:mm dd/MM/yyyy}");
        sb.AppendLine();
        sb.AppendLine("STT;MSSV;Họ và tên;Lớp sinh hoạt;Thời điểm đăng ký");
        var i = 1;
        foreach (var sv in ds)
            sb.AppendLine($"{i++};=\"{sv.MaSV}\";{sv.HoTen};{sv.MaLopSH};{sv.ThoiDiemDangKy:dd/MM/yyyy HH:mm}");
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"DanhSach_{lop.MaLHP}_{DateTime.Now:yyyyMMdd_HHmm}.csv");
    }
}
