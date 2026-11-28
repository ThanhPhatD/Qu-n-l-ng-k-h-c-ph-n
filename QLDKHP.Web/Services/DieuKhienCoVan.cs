using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

public class ChiTietDangKySV
{
    public string MaSV { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string MaHK { get; set; } = "";
    public List<DangKyCuaSV> DangKy { get; set; } = new();
    public int TongTinChi => DangKy.Sum(d => d.Lop.SoTinChi);
}

/// <summary>UC08 – Cố vấn học tập theo dõi đăng ký của lớp sinh hoạt mình phụ trách.</summary>
public class DieuKhienCoVan(ICoVanRepository repo, IDanhMucRepository danhMuc, IDangKyRepository dangKy)
{
    public async Task<TrangCoVan> NapTrang(string maGV, string? maLopSH)
    {
        var trang = new TrangCoVan { CacLop = await repo.LopCoVan(maGV) };
        trang.LopChon = trang.CacLop.FirstOrDefault(l => l.MaLopSH == maLopSH) ?? trang.CacLop.FirstOrDefault();
        trang.MaHK = await danhMuc.HocKyHienTai() ?? "";
        if (trang.LopChon is null) return trang;
        trang.Dot = (await danhMuc.CacDot(trang.MaHK)).FirstOrDefault(d => d.KhoaApDung == trang.LopChon.KhoaHoc);
        trang.SinhVien = await repo.TheoDoiLop(trang.LopChon.MaLopSH, trang.MaHK);
        return trang;
    }

    /// <summary>Các lớp học phần đã đăng ký của một sinh viên; null nếu sinh viên không thuộc lớp do giảng viên này cố vấn.</summary>
    public async Task<ChiTietDangKySV?> ChiTiet(string maGV, string maSV)
    {
        if (!await repo.SVThuocLopCoVan(maSV, maGV)) return null;
        var sv = await danhMuc.SinhVien(maSV);
        if (sv is null) return null;
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        return new ChiTietDangKySV { MaSV = maSV, HoTen = sv.HoTen, MaHK = maHK, DangKy = await dangKy.CuaSinhVien(maSV, maHK) };
    }

    /// <summary>Gửi thông báo nhắc đăng ký cho các sinh viên của lớp chưa đủ tín chỉ tối thiểu (hoặc danh sách được chọn trong số đó).</summary>
    public async Task<KetQuaThaoTac> NhacNho(string maGV, string maLopSH, IEnumerable<string>? chon, string? loiNhan, string? ip)
    {
        var lop = (await repo.LopCoVan(maGV)).FirstOrDefault(l => l.MaLopSH == maLopSH);
        if (lop is null) return new(false, "Bạn không phải cố vấn của lớp này.");
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var dot = (await danhMuc.CacDot(maHK)).FirstOrDefault(d => d.KhoaApDung == lop.KhoaHoc);
        if (dot is null) return new(false, "Khóa của lớp chưa có đợt đăng ký trong học kỳ hiện tại.");

        var thieu = (await repo.TheoDoiLop(maLopSH, maHK)).Where(s => s.SoTinChi < dot.TinChiToiThieu).ToList();
        if (chon is not null)
        {
            var tap = chon.ToHashSet();
            thieu = thieu.Where(s => tap.Contains(s.MaSV)).ToList();
        }
        if (thieu.Count == 0) return new(false, "Không có sinh viên nào cần nhắc (đã đủ tín chỉ tối thiểu hoặc chưa chọn ai).");

        var gv = await danhMuc.NguoiDung(maGV);
        var ghiChu = string.IsNullOrWhiteSpace(loiNhan) ? "" : " Lời nhắn: " + loiNhan.Trim();
        // Mỗi sinh viên nhận số tín chỉ hiện tại của mình để lời nhắc cụ thể hơn.
        foreach (var s in thieu)
            await danhMuc.GuiThongBao(new[] { s.MaSV }, "Nhắc đăng ký học phần",
                $"Cố vấn học tập {gv?.HoTen} nhắc bạn: học kỳ {maHK[^1]} bạn mới đăng ký {s.SoTinChi}/{dot.TinChiToiThieu} tín chỉ tối thiểu " +
                $"(hạn đăng ký {dot.ThoiGianDong:dd/MM/yyyy}, điều chỉnh đến {dot.HanDieuChinh:dd/MM/yyyy}).{ghiChu}");
        await danhMuc.GhiNhatKy(maGV, "NHAC_DANG_KY", $"{maLopSH}: {thieu.Count} SV", ip);
        return new(true, $"Đã gửi thông báo nhắc cho {thieu.Count} sinh viên.");
    }
}
