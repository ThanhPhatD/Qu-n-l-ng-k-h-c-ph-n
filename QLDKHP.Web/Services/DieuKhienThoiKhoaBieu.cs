using System.Text;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

/// <summary>
/// Thời khóa biểu (UC05, UC07) và phiếu đăng ký (UC04 mở rộng): ghép từ lớp học phần và lịch học, không lưu riêng.
/// </summary>
public class DieuKhienThoiKhoaBieu(
    IDanhMucRepository danhMuc,
    IDangKyRepository dkRepo,
    ILopHocPhanRepository lopRepo,
    IThongKeRepository thongKe,
    IKetNoiKHTC khtc)
{
    // ------------------------------------------------------------------ Quy ước giờ tiết (dùng cho CSV, ICS và bản in)
    // Tiết 1 bắt đầu lúc 07:00, mỗi tiết 50 phút, các tiết liền nhau (không tính giờ nghỉ giữa tiết); tiết 15 kết thúc lúc 19:30.
    public static readonly TimeSpan GioTiet1 = TimeSpan.FromHours(7);
    public const int PhutMoiTiet = 50;

    public static TimeSpan GioBatDau(int tiet) => GioTiet1 + TimeSpan.FromMinutes((tiet - 1) * PhutMoiTiet);
    public static TimeSpan GioKetThuc(int tiet, int soTiet) => GioBatDau(tiet) + TimeSpan.FromMinutes(soTiet * PhutMoiTiet);
    public static string TenThu(int thu) => thu == 8 ? "Chủ nhật" : $"Thứ {thu}";
    public static string Gio(TimeSpan t) => $"{(int)t.TotalHours:00}:{t.Minutes:00}";

    // ------------------------------------------------------------------ Nạp dữ liệu
    private static List<BuoiHoc> BuoiTuLop(IEnumerable<LopHocPhan> lop) =>
        lop.SelectMany(l => l.Lich.Select(x => new BuoiHoc
        {
            MaLHP = l.MaLHP, TenHP = l.TenHP, SoTinChi = l.SoTinChi, TenGV = l.TenGV, TrangThaiLop = l.TrangThai,
            MaLich = x.MaLich, MaPhong = x.MaPhong, Thu = x.Thu, TietBatDau = x.TietBatDau, SoTiet = x.SoTiet,
            TuanBatDau = x.TuanBatDau, TuanKetThuc = x.TuanKetThuc,
        })).OrderBy(b => b.Thu).ThenBy(b => b.TietBatDau).ToList();

    private static TrangThoiKhoaBieu Trang(string tieuDe, string ma, string ten, string? phu, HocKyInfo? hk, List<BuoiHoc> buoi, int? tuan, string trang, string csv, string ics)
    {
        var tuanToiDa = buoi.Count == 0 ? 0 : buoi.Max(b => (int)b.TuanKetThuc);
        return new TrangThoiKhoaBieu
        {
            TieuDe = tieuDe, MaNguoi = ma, TenNguoi = ten, Phu = phu, HocKy = hk, Buoi = buoi, SoTuanToiDa = tuanToiDa,
            Tuan = tuan is >= 1 && tuan <= tuanToiDa ? tuan : null,
            ActionTrang = trang, ActionCsv = csv, ActionIcs = ics,
        };
    }

    public async Task<TrangThoiKhoaBieu> TkbSinhVien(string maSV, int? tuan)
    {
        var sv = await danhMuc.SinhVien(maSV) ?? new SinhVien { MaSV = maSV };
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var dk = await dkRepo.CuaSinhVien(maSV, maHK);
        return Trang("Thời khóa biểu", sv.MaSV, sv.HoTen, $"Lớp {sv.MaLopSH} · Khóa {sv.KhoaHoc}", await thongKe.HocKy(maHK),
            BuoiTuLop(dk.Select(d => d.Lop)), tuan, "Index", "Csv", "Ics");
    }

    public async Task<TrangThoiKhoaBieu> TkbGiangVien(string maGV, string tenGV, int? tuan)
    {
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var lop = await lopRepo.LopCuaGiangVien(maGV, maHK);
        return Trang("Lịch giảng dạy", maGV, tenGV, null, await thongKe.HocKy(maHK), BuoiTuLop(lop), tuan, "GiangVien", "GiangVienCsv", "GiangVienIcs");
    }

    public async Task<TrangPhieuDangKy?> PhieuDangKy(string maSV)
    {
        var sv = await danhMuc.SinhVien(maSV);
        if (sv is null) return null;
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var dk = await dkRepo.CuaSinhVien(maSV, maHK);
        var tong = dk.Sum(d => (int)d.Lop.SoTinChi);
        return new TrangPhieuDangKy
        {
            SinhVien = sv, HocKy = await thongKe.HocKy(maHK), DaDangKy = dk, TongTinChi = tong,
            HocPhi = khtc.TinhHocPhi(maSV, tong), NgayIn = DateTime.Now,
        };
    }

    // ------------------------------------------------------------------ CSV
    public static string Csv(TrangThoiKhoaBieu t)
    {
        var sb = new StringBuilder();
        sb.AppendLine(TienIchCsv.Dong(t.TieuDe, t.TenNguoi, TienIchCsv.So(t.MaNguoi)));
        sb.AppendLine(TienIchCsv.Dong(t.HocKy?.Ten, "Xuất lúc", DateTime.Now.ToString("HH:mm dd/MM/yyyy")));
        sb.AppendLine(TienIchCsv.Dong("Giờ tiết", $"Tiết 1 bắt đầu {Gio(GioTiet1)}, mỗi tiết {PhutMoiTiet} phút"));
        sb.AppendLine();
        sb.AppendLine("Thứ;Tiết bắt đầu;Tiết kết thúc;Giờ bắt đầu;Giờ kết thúc;Mã lớp;Học phần;Tín chỉ;Phòng;Giảng viên;Tuần bắt đầu;Tuần kết thúc");
        foreach (var b in t.Buoi)
            sb.AppendLine(TienIchCsv.Dong(TenThu(b.Thu), b.TietBatDau, b.TietKetThuc, Gio(GioBatDau(b.TietBatDau)), Gio(GioKetThuc(b.TietBatDau, b.SoTiet)),
                b.MaLHP, b.TenHP, b.SoTinChi, b.MaPhong, b.TenGV, b.TuanBatDau, b.TuanKetThuc));
        return sb.ToString();
    }

    // ------------------------------------------------------------------ iCalendar (RFC 5545)
    /// <summary>Ngày thứ Hai của tuần 1: ngày bắt đầu học kỳ, lùi về thứ Hai nếu rơi vào giữa tuần.</summary>
    public static DateTime NgayDauTuan1(HocKyInfo hk)
    {
        var ngay = hk.NgayBatDau.Date;
        return ngay.AddDays(-(((int)ngay.DayOfWeek + 6) % 7));
    }

    /// <summary>Mỗi buổi học là một VEVENT lặp hằng tuần (RRULE COUNT = số tuần). Giờ ghi dạng giờ địa phương (không múi giờ),
    /// lịch ứng dụng hiểu theo múi giờ của người dùng; lịch được tạo cho học kỳ tại Việt Nam.</summary>
    public static string Ics(TrangThoiKhoaBieu t)
    {
        var sb = new StringBuilder();
        void Dong(string s)
        {
            // Gấp dòng tại 75 octet UTF-8, không cắt giữa ký tự; dòng tiếp theo bắt đầu bằng một dấu cách.
            var bytes = 0; var cur = new StringBuilder();
            foreach (var r in s.EnumerateRunes())
            {
                var n = r.Utf8SequenceLength;
                if (bytes + n > 75) { sb.Append(cur).Append("\r\n"); cur.Clear().Append(' '); bytes = 1; }
                cur.Append(r.ToString()); bytes += n;
            }
            sb.Append(cur).Append("\r\n");
        }
        static string Esc(string? s) => (s ?? "").Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r", "").Replace("\n", "\\n");

        Dong("BEGIN:VCALENDAR");
        Dong("VERSION:2.0");
        Dong("PRODID:-//TDMU//QLDKHP//VI");
        Dong("CALSCALE:GREGORIAN");
        Dong("METHOD:PUBLISH");
        Dong("X-WR-CALNAME:" + Esc($"{t.TieuDe} {t.HocKy?.Ten}"));
        Dong("X-WR-TIMEZONE:Asia/Ho_Chi_Minh");
        if (t.HocKy is not null)
        {
            var tuan1 = NgayDauTuan1(t.HocKy);
            var dau = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'");
            foreach (var b in t.Buoi)
            {
                var ngay = tuan1.AddDays((b.TuanBatDau - 1) * 7 + (b.Thu - 2));
                var bd = ngay + GioBatDau(b.TietBatDau);
                var kt = ngay + GioKetThuc(b.TietBatDau, b.SoTiet);
                Dong("BEGIN:VEVENT");
                Dong($"UID:{b.MaLHP}-{b.MaLich}@qldkhp.tdmu");
                Dong($"DTSTAMP:{dau}");
                Dong($"DTSTART:{bd:yyyyMMdd'T'HHmmss}");
                Dong($"DTEND:{kt:yyyyMMdd'T'HHmmss}");
                Dong($"RRULE:FREQ=WEEKLY;COUNT={b.TuanKetThuc - b.TuanBatDau + 1}");
                Dong("SUMMARY:" + Esc($"{b.TenHP} ({b.MaLHP})"));
                Dong("LOCATION:" + Esc($"Phòng {b.MaPhong}"));
                Dong("DESCRIPTION:" + Esc($"Tiết {b.TietBatDau}-{b.TietKetThuc}, tuần {b.TuanBatDau}-{b.TuanKetThuc}" + (string.IsNullOrEmpty(b.TenGV) ? "" : $", GV {b.TenGV}")));
                Dong("END:VEVENT");
            }
        }
        Dong("END:VCALENDAR");
        return sb.ToString();
    }
}

/// <summary>Lớp điều khiển UC03 – Tra cứu học phần, lớp học phần đang mở.</summary>
public class DieuKhienTraCuu(IDanhMucRepository danhMuc, ILopHocPhanRepository lopRepo, ITraCuuRepository traCuu, IThongKeRepository thongKe)
{
    public async Task<TrangTraCuu> Tim(string? tuKhoa, bool caChuaMoLop)
    {
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var t = new TrangTraCuu { TuKhoa = tuKhoa?.Trim(), CaChuaMoLop = caChuaMoLop, HocKy = await thongKe.HocKy(maHK) };
        var lopMo = (await lopRepo.DanhSachTheoHocKy(maHK)).Where(l => l.TrangThai == TrangThaiLHP.DangMo).ToLookup(l => l.MaHP);
        var kw = t.TuKhoa;
        // Từ khóa khớp mã/tên học phần/khoa (trong SQL) hoặc mã lớp, tên giảng viên của lớp đang mở (trong bộ nhớ)
        var hp = await traCuu.TimHocPhan(kw);
        var maTheoLop = string.IsNullOrEmpty(kw) ? new HashSet<string>() : lopMo.SelectMany(g => g)
            .Where(l => l.MaLHP.Contains(kw, StringComparison.OrdinalIgnoreCase) || (l.TenGV?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false))
            .Select(l => l.MaHP).ToHashSet();
        if (maTheoLop.Count > 0)
        {
            var co = hp.Select(h => h.MaHP).ToHashSet();
            foreach (var h in await traCuu.TimHocPhan(null))
                if (maTheoLop.Contains(h.MaHP) && !co.Contains(h.MaHP)) hp.Add(h);
            hp = hp.OrderBy(h => h.TenHP).ToList();
        }
        t.KetQua = hp.Select(h => new KetQuaTraCuu { HocPhan = h, LopMo = lopMo[h.MaHP].ToList() })
            .Where(k => caChuaMoLop || k.LopMo.Count > 0).ToList();
        return t;
    }

    public async Task<TrangChiTietHocPhan?> ChiTiet(string maHP)
    {
        var hp = await traCuu.HocPhan(maHP);
        if (hp is null) return null;
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var lop = (await lopRepo.DanhSachTheoHocKy(maHK)).Where(l => l.MaHP == maHP && l.TrangThai is not (TrangThaiLHP.DaHuy or TrangThaiLHP.DaGhep)).ToList();
        return new TrangChiTietHocPhan
        {
            HocKy = await thongKe.HocKy(maHK), HocPhan = hp, DieuKien = await danhMuc.DieuKien(maHP),
            LopMo = lop.Where(l => l.TrangThai == TrangThaiLHP.DangMo).ToList(),
            SoLopKhac = lop.Count(l => l.TrangThai != TrangThaiLHP.DangMo),
        };
    }
}
