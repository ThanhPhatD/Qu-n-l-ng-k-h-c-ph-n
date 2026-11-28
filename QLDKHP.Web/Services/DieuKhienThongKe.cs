using System.Text;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

/// <summary>Tiện ích CSV mở được bằng Excel: BOM UTF-8, dấu chấm phẩy (giống GiangVienController.Excel).</summary>
public static class TienIchCsv
{
    public static string O(object? v)
    {
        var s = v switch { null => "", IFormattable f => f.ToString(null, System.Globalization.CultureInfo.CurrentCulture), _ => v.ToString() ?? "" };
        if (s.StartsWith("=\"") && s.EndsWith('"')) return s;   // kết quả của So(): giữ nguyên như GiangVienController.Excel
        return s.IndexOfAny([';', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }

    /// <summary>Mã số dài (MSSV) viết dạng ="..." để Excel không đổi thành số khoa học.</summary>
    public static string So(string s) => $"=\"{s}\"";

    public static string Dong(params object?[] o) => string.Join(';', o.Select(O));

    public static byte[] Bytes(string noiDung) => Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(noiDung)).ToArray();
}

/// <summary>Lớp điều khiển UC12 – Thống kê, báo cáo của học kỳ hiện tại.</summary>
public class DieuKhienThongKe(IDanhMucRepository danhMuc, ILopHocPhanRepository lopRepo, IThongKeRepository thongKe)
{
    /// <summary>Giá trị lọc trạng thái: "" = đang hoạt động (bỏ lớp đã hủy, đã ghép), "ALL" = mọi trạng thái, còn lại là mã trạng thái.</summary>
    public const string TatCa = "ALL";

    public async Task<TrangThongKe> NapTrang(string? trangThai, short? khoa)
    {
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var t = new TrangThongKe { TrangThaiLoc = trangThai ?? "", KhoaLoc = khoa, HocKy = await thongKe.HocKy(maHK) };
        if (t.HocKy is null) return t;

        t.Dot = await danhMuc.CacDot(maHK);
        t.Tong = await thongKe.SoLieuTong(maHK);

        var lop = await lopRepo.DanhSachTheoHocKy(maHK);
        lop = trangThai switch
        {
            null or "" => lop.Where(l => l.TrangThai is not (TrangThaiLHP.DaHuy or TrangThaiLHP.DaGhep)).ToList(),
            TatCa => lop,
            _ => lop.Where(l => l.TrangThai == trangThai).ToList(),
        };
        t.Lop = lop.Select(l => new DongThongKeLop { Lop = l }).ToList();
        t.HocPhan = t.Lop.GroupBy(d => d.Lop.MaHP).Select(g => new DongThongKeHocPhan
        {
            MaHP = g.Key,
            TenHP = g.First().Lop.TenHP,
            SoTinChi = g.First().Lop.SoTinChi,
            SoLop = g.Count(),
            TongCho = g.Sum(d => (int)d.Lop.SiSoToiDa),
            DaDangKy = g.Sum(d => (int)d.Lop.SiSoHienTai),
            LopThieuSiSo = g.Count(d => d.Thieu),
        }).OrderBy(h => h.TenHP).ToList();

        var thieu = await thongKe.SinhVienThieuTinChi(maHK, khoa);
        var tongLopSH = (await thongKe.SiSoLopSH(t.Dot.Select(d => d.KhoaApDung).Distinct())).ToDictionary(x => x.MaLopSH, x => x.TongSV);
        t.LopSH = thieu.GroupBy(s => s.MaLopSH).OrderBy(g => g.Key)
            .Select(g => new NhomLopSH { MaLopSH = g.Key, TongSV = tongLopSH.GetValueOrDefault(g.Key), SinhVien = g.ToList() }).ToList();
        return t;
    }

    public static string TenLoc(string? trangThai) => trangThai switch
    {
        null or "" => "Đang hoạt động (trừ lớp đã hủy, đã ghép)",
        TatCa => "Mọi trạng thái",
        _ => TrangThaiLHP.Ten(trangThai),
    };

    // ---------------------------------------------------------------- xuất CSV
    private static string TieuDe(TrangThongKe t, string ten) =>
        TienIchCsv.Dong(ten, t.HocKy?.Ten) + "\n" + TienIchCsv.Dong("Xuất lúc", DateTime.Now.ToString("HH:mm dd/MM/yyyy")) + "\n";

    public static string CsvLop(TrangThongKe t)
    {
        var sb = new StringBuilder(TieuDe(t, "Sĩ số theo lớp học phần"));
        sb.AppendLine(TienIchCsv.Dong("Trạng thái lọc", TenLoc(t.TrangThaiLoc)));
        sb.AppendLine();
        sb.AppendLine("STT;Mã lớp;Học phần;Giảng viên;Trạng thái;Sĩ số tối thiểu;Sĩ số tối đa;Đã đăng ký;Tỉ lệ lấp đầy (%);Thiếu sĩ số");
        var i = 1;
        foreach (var d in t.Lop)
            sb.AppendLine(TienIchCsv.Dong(i++, d.Lop.MaLHP, d.Lop.TenHP, d.Lop.TenGV, d.Lop.TenTrangThai, d.Lop.SiSoToiThieu, d.Lop.SiSoToiDa,
                d.Lop.SiSoHienTai, Math.Round(d.TiLe, 1), d.Thieu ? "Có" : ""));
        return sb.ToString();
    }

    public static string CsvHocPhan(TrangThongKe t)
    {
        var sb = new StringBuilder(TieuDe(t, "Sĩ số gộp theo học phần"));
        sb.AppendLine(TienIchCsv.Dong("Trạng thái lọc", TenLoc(t.TrangThaiLoc)));
        sb.AppendLine();
        sb.AppendLine("STT;Mã học phần;Học phần;Tín chỉ;Số lớp;Tổng chỗ;Đã đăng ký;Tỉ lệ lấp đầy (%);Số lớp thiếu sĩ số");
        var i = 1;
        foreach (var h in t.HocPhan)
            sb.AppendLine(TienIchCsv.Dong(i++, h.MaHP, h.TenHP, h.SoTinChi, h.SoLop, h.TongCho, h.DaDangKy, Math.Round(h.TiLe, 1), h.LopThieuSiSo));
        return sb.ToString();
    }

    public static string CsvSinhVienThieu(TrangThongKe t)
    {
        var sb = new StringBuilder(TieuDe(t, "Sinh viên chưa đăng ký hoặc chưa đủ tín chỉ tối thiểu"));
        sb.AppendLine();
        sb.AppendLine("STT;Lớp sinh hoạt;MSSV;Họ và tên;Khóa;Số lớp đã đăng ký;Tín chỉ đã đăng ký;Tín chỉ tối thiểu;Còn thiếu");
        var i = 1;
        foreach (var n in t.LopSH)
            foreach (var s in n.SinhVien)
                sb.AppendLine(TienIchCsv.Dong(i++, s.MaLopSH, TienIchCsv.So(s.MaSV), s.HoTen, s.KhoaHoc, s.SoLop, s.TongTinChi, s.TinChiToiThieu, s.ConThieu));
        return sb.ToString();
    }

    public static string CsvSoLieuTong(TrangThongKe t)
    {
        var sb = new StringBuilder(TieuDe(t, "Số liệu tổng"));
        sb.AppendLine();
        sb.AppendLine("Chỉ tiêu;Giá trị");
        sb.AppendLine(TienIchCsv.Dong("Tổng lượt đăng ký còn hiệu lực", t.Tong.LuotDangKy));
        sb.AppendLine(TienIchCsv.Dong("Số sinh viên đã đăng ký", t.Tong.SoSinhVienDaDangKy));
        sb.AppendLine(TienIchCsv.Dong("Tổng số sinh viên", t.Tong.TongSinhVien));
        sb.AppendLine(TienIchCsv.Dong("Yêu cầu hủy chờ duyệt", t.Tong.ChoDuyetHuy));
        sb.AppendLine(TienIchCsv.Dong("Yêu cầu mở lớp chờ xử lý", t.Tong.YeuCauMoLopCho));
        return sb.ToString();
    }
}
