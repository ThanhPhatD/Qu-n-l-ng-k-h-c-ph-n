using System.Text;
using System.Text.RegularExpressions;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

public class KetQuaNhapCSV
{
    public int SoDong { get; set; }
    public int SoThem { get; set; }
    public List<string> Loi { get; set; } = new();
}

/// <summary>UC09 – Quản lý học phần, điều kiện học phần và chương trình đào tạo.</summary>
public partial class DieuKhienHocPhan(IHocPhanQuanLyRepository repo, IDanhMucRepository danhMuc)
{
    [GeneratedRegex(@"^[A-Za-z0-9]{3,10}$")]
    private static partial Regex MaHPHopLe();

    public Task<List<HocPhanDong>> Tim(string? tuKhoa, string? maKhoa) => repo.Tim(tuKhoa, maKhoa);
    public Task<HocPhanDong?> Lay(string maHP) => repo.Lay(maHP);
    public Task<List<KhoaInfo>> DanhSachKhoa() => repo.DanhSachKhoa();
    public Task<List<CTDTInfo>> DanhSachCTDT() => repo.DanhSachCTDT();
    public Task<CTDTInfo?> LayCTDT(string maCTDT) => repo.LayCTDT(maCTDT);
    public Task<List<HocPhanTrongCTDT>> HocPhanCuaCTDT(string maCTDT) => repo.HocPhanCuaCTDT(maCTDT);
    public Task<List<DieuKienHocPhan>> DieuKienCua(string maHP) => repo.DieuKienCua(maHP);
    public Task<List<DieuKienHocPhan>> LaDieuKienCuaHP(string maHP) => repo.DieuKienDangLaCuaHP(maHP);

    // ------------------------------------------------------------ Học phần
    private async Task<string?> KiemTra(HocPhanNhap hp)
    {
        hp.MaHP = (hp.MaHP ?? "").Trim().ToUpperInvariant();
        hp.TenHP = (hp.TenHP ?? "").Trim();
        hp.LoaiHP = (hp.LoaiHP ?? "").Trim();
        hp.MaKhoa = (hp.MaKhoa ?? "").Trim();
        if (!MaHPHopLe().IsMatch(hp.MaHP)) return "Mã học phần gồm 3–10 chữ cái hoặc chữ số, không dấu cách.";
        if (hp.TenHP.Length == 0 || hp.TenHP.Length > 150) return "Tên học phần bắt buộc, tối đa 150 ký tự.";
        if (hp.SoTinChi is < 1 or > 10) return "Số tín chỉ phải từ 1 đến 10.";
        if (hp.LoaiHP.Length == 0 || hp.LoaiHP.Length > 30) return "Loại học phần bắt buộc, tối đa 30 ký tự (ví dụ: Lý thuyết, Thực hành).";
        var khoa = (await repo.DanhSachKhoa()).FirstOrDefault(k => string.Equals(k.MaKhoa, hp.MaKhoa, StringComparison.OrdinalIgnoreCase));
        if (khoa is null) return $"Mã khoa '{hp.MaKhoa}' không tồn tại.";
        hp.MaKhoa = khoa.MaKhoa;
        return null;
    }

    public async Task<KetQuaThaoTac> LuuHocPhan(HocPhanNhap hp, string nguoi, string? ip)
    {
        var loi = await KiemTra(hp);
        if (loi is not null) return new(false, loi);
        if (hp.Sua)
        {
            if (await repo.Lay(hp.MaHP) is null) return new(false, "Không tìm thấy học phần cần sửa.");
            await repo.Sua(hp);
            await danhMuc.GhiNhatKy(nguoi, "SUA_HOC_PHAN", hp.MaHP, ip);
            return new(true, $"Đã cập nhật học phần {hp.MaHP}.");
        }
        if (await repo.Them(hp) != 0) return new(false, $"Mã học phần {hp.MaHP} đã tồn tại.");
        await danhMuc.GhiNhatKy(nguoi, "THEM_HOC_PHAN", hp.MaHP, ip);
        return new(true, $"Đã thêm học phần {hp.MaHP}.");
    }

    public async Task<KetQuaThaoTac> XoaHocPhan(string maHP, string nguoi, string? ip)
    {
        if (await repo.Lay(maHP) is null) return new(false, "Không tìm thấy học phần.");
        var lyDo = await repo.LyDoKhongXoa(maHP);
        if (lyDo.Count > 0) return new(false, $"Không thể xóa học phần {maHP} vì " + string.Join("; ", lyDo) + ".");
        await repo.Xoa(maHP);
        await danhMuc.GhiNhatKy(nguoi, "XOA_HOC_PHAN", maHP, ip);
        return new(true, $"Đã xóa học phần {maHP}.");
    }

    // ------------------------------------------------------------ Điều kiện học phần
    /// <summary>Thêm điều kiện "maHP cần maHPDieuKien"; chặn vòng lặp (kể cả gián tiếp A → B → C → A).</summary>
    public async Task<KetQuaThaoTac> ThemDieuKien(DieuKienNhap dk, string nguoi, string? ip)
    {
        if (await repo.Lay(dk.MaHP) is null) return new(false, "Không tìm thấy học phần.");
        if (await repo.Lay(dk.MaHPDieuKien) is null) return new(false, "Hãy chọn học phần điều kiện hợp lệ.");
        if (dk.MaHP == dk.MaHPDieuKien) return new(false, "Một học phần không thể là điều kiện của chính nó.");
        if (dk.LoaiDieuKien is not ("TIEN_QUYET" or "HOC_TRUOC")) return new(false, "Loại điều kiện phải là Tiên quyết hoặc Học trước.");
        if (dk.LoaiDieuKien == "HOC_TRUOC") dk.DiemToiThieu = null;
        else if (dk.DiemToiThieu is < 0 or > 10) return new(false, "Điểm tối thiểu phải từ 0 đến 10.");
        else if (dk.DiemToiThieu is not null) dk.DiemToiThieu = Math.Round(dk.DiemToiThieu.Value, 1);

        var chuoi = await TimDuongVong(dk.MaHP, dk.MaHPDieuKien);
        if (chuoi is not null)
            return new(false, $"Không thể thêm vì tạo vòng lặp điều kiện: {string.Join(" cần ", chuoi)}.");

        await repo.ThemDieuKien(dk);
        await danhMuc.GhiNhatKy(nguoi, "THEM_DIEU_KIEN_HP", $"{dk.MaHP}<-{dk.MaHPDieuKien}", ip);
        return new(true, $"Đã lưu điều kiện: {dk.MaHP} cần {dk.MaHPDieuKien}.");
    }

    /// <summary>Thêm cạnh maHP → maDK gây vòng khi từ maDK đi theo các điều kiện vẫn tới được maHP. Trả về chuỗi vòng nếu có.</summary>
    private async Task<List<string>?> TimDuongVong(string maHP, string maDK)
    {
        var canh = (await repo.TatCaCanhDieuKien()).ToLookup(c => c.MaHP, c => c.MaHPDieuKien);
        var daTham = new HashSet<string>();
        List<string>? DFS(string hienTai, List<string> duong)
        {
            if (hienTai == maHP) return duong;
            if (!daTham.Add(hienTai)) return null;
            foreach (var tiep in canh[hienTai])
            {
                var kq = DFS(tiep, [.. duong, tiep]);
                if (kq is not null) return kq;
            }
            return null;
        }
        var tim = DFS(maDK, [maHP, maDK]);
        return tim;
    }

    public async Task<KetQuaThaoTac> XoaDieuKien(string maHP, string maHPDieuKien, string nguoi, string? ip)
    {
        await repo.XoaDieuKien(maHP, maHPDieuKien);
        await danhMuc.GhiNhatKy(nguoi, "XOA_DIEU_KIEN_HP", $"{maHP}<-{maHPDieuKien}", ip);
        return new(true, "Đã bỏ điều kiện.");
    }

    // ------------------------------------------------------------ Chương trình đào tạo
    public async Task<KetQuaThaoTac> LuuHocPhanVaoCTDT(CTDTHocPhanNhap n, string nguoi, string? ip)
    {
        if (await repo.LayCTDT(n.MaCTDT) is null) return new(false, "Không tìm thấy chương trình đào tạo.");
        if (await repo.Lay(n.MaHP) is null) return new(false, "Hãy chọn học phần hợp lệ.");
        if (n.HocKyGoiY is < 1 or > 12) return new(false, "Học kỳ gợi ý phải từ 1 đến 12 (hoặc để trống).");
        await repo.LuuHocPhanVaoCTDT(n);
        await danhMuc.GhiNhatKy(nguoi, "GAN_HP_CTDT", $"{n.MaCTDT}:{n.MaHP}", ip);
        return new(true, $"Đã lưu học phần {n.MaHP} vào chương trình {n.MaCTDT}.");
    }

    public async Task<KetQuaThaoTac> BoKhoiCTDT(string maCTDT, string maHP, string nguoi, string? ip)
    {
        if (await repo.BoKhoiCTDT(maCTDT, maHP) == 0) return new(false, "Học phần không có trong chương trình này.");
        await danhMuc.GhiNhatKy(nguoi, "BO_HP_CTDT", $"{maCTDT}:{maHP}", ip);
        return new(true, $"Đã bỏ học phần {maHP} khỏi chương trình {maCTDT}.");
    }

    // ------------------------------------------------------------ Nhập CSV
    /// <summary>Cột: MaHP;TenHP;SoTinChi;LoaiHP;MaKhoa. UTF-8 có/không BOM, phân cách ; hoặc , (tự nhận biết). Dòng đầu là tiêu đề thì bỏ qua.</summary>
    public async Task<KetQuaNhapCSV> NhapCSV(Stream luong, string nguoi, string? ip)
    {
        var kq = new KetQuaNhapCSV();
        string noiDung;
        using (var doc = new StreamReader(luong, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true))
            noiDung = await doc.ReadToEndAsync();
        var dong = noiDung.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var dau = dong.FirstOrDefault(d => !string.IsNullOrWhiteSpace(d)) ?? "";
        var phanCach = dau.Count(c => c == ';') >= dau.Count(c => c == ',') ? ';' : ',';

        for (var i = 0; i < dong.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(dong[i])) continue;
            var cot = TachDong(dong[i], phanCach);
            if (cot.Count < 5) { kq.SoDong++; kq.Loi.Add($"Dòng {i + 1}: cần đủ 5 cột (MaHP;TenHP;SoTinChi;LoaiHP;MaKhoa), đọc được {cot.Count}."); continue; }
            // Bỏ dòng tiêu đề (cột tín chỉ không phải số và cột 1 là "MaHP")
            if (kq.SoDong == 0 && !int.TryParse(cot[2].Trim(), out _) && cot[0].Trim().Equals("MaHP", StringComparison.OrdinalIgnoreCase)) continue;
            kq.SoDong++;
            if (!int.TryParse(cot[2].Trim(), out var tc)) { kq.Loi.Add($"Dòng {i + 1}: số tín chỉ '{cot[2].Trim()}' không phải số."); continue; }
            var hp = new HocPhanNhap { MaHP = cot[0], TenHP = cot[1], SoTinChi = tc, LoaiHP = cot[3], MaKhoa = cot[4] };
            var loi = await KiemTra(hp);
            if (loi is not null) { kq.Loi.Add($"Dòng {i + 1} ({hp.MaHP}): {loi}"); continue; }
            if (await repo.Them(hp) != 0) { kq.Loi.Add($"Dòng {i + 1} ({hp.MaHP}): mã học phần đã tồn tại, bỏ qua."); continue; }
            kq.SoThem++;
        }
        await danhMuc.GhiNhatKy(nguoi, "NHAP_CSV_HOC_PHAN", $"{kq.SoThem}/{kq.SoDong} dòng", ip);
        return kq;
    }

    private static List<string> TachDong(string dong, char phanCach)
    {
        var kq = new List<string>();
        var sb = new StringBuilder();
        var trongNgoac = false;
        for (var i = 0; i < dong.Length; i++)
        {
            var ch = dong[i];
            if (trongNgoac)
            {
                if (ch == '"' && i + 1 < dong.Length && dong[i + 1] == '"') { sb.Append('"'); i++; }
                else if (ch == '"') trongNgoac = false;
                else sb.Append(ch);
            }
            else if (ch == '"') trongNgoac = true;
            else if (ch == phanCach) { kq.Add(sb.ToString().Trim()); sb.Clear(); }
            else sb.Append(ch);
        }
        kq.Add(sb.ToString().Trim());
        return kq;
    }
}
