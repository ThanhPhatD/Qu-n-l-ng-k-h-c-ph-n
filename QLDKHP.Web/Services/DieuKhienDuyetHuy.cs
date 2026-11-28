using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

public class TrangDuyetHuy
{
    public string MaHK { get; set; } = "";
    /// <summary>null = xem mọi lớp sinh hoạt (Phòng Đào tạo, quản trị); ngược lại là các lớp do CVHT phụ trách.</summary>
    public List<string>? LopCoVan { get; set; }
    public List<YeuCauHuy> YeuCau { get; set; } = new();
}

/// <summary>
/// UC08 – Duyệt yêu cầu hủy đăng ký (UC04.2 luồng 5a): sinh viên hủy trong thời gian điều chỉnh làm số tín chỉ
/// còn lại dưới mức tối thiểu thì bản đăng ký chuyển sang "Chờ duyệt hủy". Cố vấn học tập của lớp sinh hoạt
/// (hoặc Phòng Đào tạo) duyệt – gọi sp_HuyDangKy để hủy và trả chỗ – hoặc từ chối – bản đăng ký trở lại "Đã đăng ký".
/// </summary>
public class DieuKhienDuyetHuy(IDuyetHuyRepository repo, IDangKyRepository dkRepo, IDanhMucRepository danhMuc)
{
    /// <summary>Phạm vi được duyệt: null = tất cả; danh sách rỗng = không có quyền.</summary>
    public async Task<List<string>?> PhamVi(string tenDangNhap, string vaiTro) => vaiTro switch
    {
        VaiTro.ChuyenVien or VaiTro.QuanTri => null,
        VaiTro.GiangVien => await repo.LopCoVan(tenDangNhap),
        _ => new List<string>(),
    };

    public async Task<TrangDuyetHuy?> NapTrang(string tenDangNhap, string vaiTro)
    {
        var phamVi = await PhamVi(tenDangNhap, vaiTro);
        if (phamVi is { Count: 0 }) return null;
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        return new TrangDuyetHuy { MaHK = maHK, LopCoVan = phamVi, YeuCau = await repo.DangCho(maHK, phamVi) };
    }

    private async Task<(YeuCauHuy? Yc, string? Loi)> LayTrongPhamVi(long maDK, string nguoi, string vaiTro)
    {
        var phamVi = await PhamVi(nguoi, vaiTro);
        if (phamVi is { Count: 0 }) return (null, "Bạn không có quyền duyệt yêu cầu hủy.");
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var yc = await repo.Lay(maDK, maHK);
        if (yc is null) return (null, "Yêu cầu không còn ở trạng thái chờ duyệt (có thể đã được xử lý).");
        if (phamVi is not null && !phamVi.Contains(yc.MaLopSH))
            return (null, "Sinh viên này không thuộc lớp sinh hoạt bạn cố vấn.");
        return (yc, null);
    }

    public async Task<KetQuaThaoTac> Duyet(long maDK, string nguoi, string vaiTro, string? ip)
    {
        var (yc, loi) = await LayTrongPhamVi(maDK, nguoi, vaiTro);
        if (yc is null) return new(false, loi!);
        var lyDo = $"Đã duyệt hủy: {yc.LyDoHuy}";
        if (await dkRepo.HuyDangKy(maDK, lyDo[..Math.Min(200, lyDo.Length)], ip) != 0)
            return new(false, "Bản đăng ký đã được hủy trước đó.");
        await danhMuc.GhiNhatKy(nguoi, "DUYET_HUY", $"{yc.MaSV}:{yc.MaLHP}", ip);
        await danhMuc.GuiThongBao(new[] { yc.MaSV }, $"Yêu cầu hủy lớp {yc.MaLHP} đã được duyệt",
            $"Đăng ký lớp {yc.MaLHP} – {yc.TenHP} đã được hủy. Số tín chỉ còn lại của bạn: {yc.TinChiSauHuy}.");
        return new(true, $"Đã duyệt hủy lớp {yc.MaLHP} cho {yc.HoTenSV}.");
    }

    public async Task<KetQuaThaoTac> TuChoi(long maDK, string? lyDoTuChoi, string nguoi, string vaiTro, string? ip)
    {
        lyDoTuChoi = lyDoTuChoi?.Trim();
        if (lyDoTuChoi is { Length: > 300 }) return new(false, "Lý do tối đa 300 ký tự.");
        var (yc, loi) = await LayTrongPhamVi(maDK, nguoi, vaiTro);
        if (yc is null) return new(false, loi!);
        if (await repo.TuChoi(maDK) == 0) return new(false, "Yêu cầu không còn ở trạng thái chờ duyệt.");
        await danhMuc.GhiNhatKy(nguoi, "TU_CHOI_HUY", $"{yc.MaSV}:{yc.MaLHP}", ip);
        await danhMuc.GuiThongBao(new[] { yc.MaSV }, $"Yêu cầu hủy lớp {yc.MaLHP} chưa được chấp nhận",
            $"Bạn vẫn học lớp {yc.MaLHP} – {yc.TenHP}." + (string.IsNullOrEmpty(lyDoTuChoi) ? "" : $" Lý do: {lyDoTuChoi}"));
        return new(true, $"Đã từ chối yêu cầu của {yc.HoTenSV}; sinh viên vẫn giữ lớp {yc.MaLHP}.");
    }
}
