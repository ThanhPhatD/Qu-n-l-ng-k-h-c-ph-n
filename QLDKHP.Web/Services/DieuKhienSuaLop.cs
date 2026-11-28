using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

/// <summary>
/// UC10 – Sửa lớp học phần: phân công lại giảng viên, đổi lịch, phòng, sĩ số.
/// Lớp chưa chốt (Chờ công bố, Đang mở, Đóng đăng ký) sửa được mọi thông tin;
/// lớp đã chốt hoặc đang giảng dạy chỉ đổi được giảng viên. Kiểm tra lịch dùng lại DieuKhienLopHocPhan.KiemTraLich.
/// </summary>
public class DieuKhienSuaLop(
    DieuKhienLopHocPhan dieuKhienLop,
    ILopHocPhanRepository lopRepo,
    IDangKyRepository dkRepo,
    IDanhMucRepository danhMuc,
    ISuaLopRepository suaRepo)
{
    public static readonly string[] SuaToanBo = { TrangThaiLHP.ChoCongBo, TrangThaiLHP.DangMo, TrangThaiLHP.DongDangKy };
    public static readonly string[] ChiDoiGiangVien = { TrangThaiLHP.DaChot, TrangThaiLHP.DangGiangDay };

    public static bool SuaDuoc(string trangThai) => SuaToanBo.Contains(trangThai) || ChiDoiGiangVien.Contains(trangThai);
    public static bool DoiDuocLich(string trangThai) => SuaToanBo.Contains(trangThai);

    private static List<LichHoc> ThanhLich(IEnumerable<LichNhap> ds) => ds.Select(n => new LichHoc
    {
        Thu = n.Thu, TietBatDau = n.TietBatDau, SoTiet = n.SoTiet, MaPhong = n.MaPhong, TuanBatDau = n.TuanBatDau, TuanKetThuc = n.TuanKetThuc
    }).ToList();

    private static string KhoaLich(IEnumerable<LichHoc> ds) =>
        string.Join("|", ds.Select(l => $"{l.Thu}-{l.TietBatDau}-{l.SoTiet}-{l.MaPhong}-{l.TuanBatDau}-{l.TuanKetThuc}").OrderBy(s => s));

    /// <summary>Lịch được dùng khi lưu: lớp chỉ đổi được giảng viên thì giữ nguyên lịch cũ.</summary>
    private static LopNhap ChuanHoa(LopNhap nhap, LopHocPhan lop)
    {
        var kq = new LopNhap
        {
            MaLHP = lop.MaLHP, MaHP = lop.MaHP,
            MaGV = string.IsNullOrWhiteSpace(nhap.MaGV) ? null : nhap.MaGV,
            SiSoToiDa = DoiDuocLich(lop.TrangThai) ? nhap.SiSoToiDa : lop.SiSoToiDa,
            SiSoToiThieu = DoiDuocLich(lop.TrangThai) ? nhap.SiSoToiThieu : lop.SiSoToiThieu,
            Lich = DoiDuocLich(lop.TrangThai)
                ? nhap.Lich
                : lop.Lich.Select(l => new LichNhap { Thu = l.Thu, TietBatDau = l.TietBatDau, SoTiet = l.SoTiet, MaPhong = l.MaPhong, TuanBatDau = l.TuanBatDau, TuanKetThuc = l.TuanKetThuc }).ToList(),
        };
        return kq;
    }

    /// <summary>Sinh viên của lớp sẽ bị trùng lịch nếu lớp đổi sang lịch mới.</summary>
    private async Task<List<string>> SinhVienBiTrung(LopHocPhan lop, List<LichHoc> lichMoi)
    {
        var lopMoi = new LopHocPhan { MaLHP = lop.MaLHP, Lich = lichMoi };
        var kq = new List<string>();
        foreach (var sv in await dkRepo.DanhSachLop(lop.MaLHP))
        {
            var cacLop = (await dkRepo.CuaSinhVien(sv.MaSV, lop.MaHK)).Select(d => d.Lop).Where(l => l.MaLHP != lop.MaLHP);
            if (lopMoi.TrungLich(cacLop) is { } trung) kq.Add($"{sv.HoTen} ({sv.MaSV}) – trùng {trung.MaLHP}");
        }
        return kq;
    }

    /// <summary>Kiểm tra trước khi lưu: phòng, giảng viên, sức chứa (như mở lớp) cộng sĩ số hiện tại và lịch của sinh viên đã đăng ký.</summary>
    public async Task<List<DongKiemTra>> KiemTra(LopNhap nhap)
    {
        var lop = nhap.MaLHP is null ? null : await lopRepo.Lay(nhap.MaLHP);
        if (lop is null) return new() { new("loi", "Không tìm thấy lớp.") };
        if (!SuaDuoc(lop.TrangThai)) return new() { new("loi", $"Lớp đang ở trạng thái {lop.TenTrangThai}, không sửa được.") };

        var n = ChuanHoa(nhap, lop);
        var kq = await dieuKhienLop.KiemTraLich(n);
        if (lop.TrangThai != TrangThaiLHP.ChoCongBo && n.MaGV is null)
            kq.Insert(0, new("loi", "Lớp đã công bố phải có giảng viên phụ trách."));
        if (n.SiSoToiDa < lop.SiSoHienTai)
            kq.Insert(0, new("loi", $"Lớp đang có {lop.SiSoHienTai} sinh viên, sĩ số tối đa không được nhỏ hơn số này."));
        if (n.SiSoToiDa <= 0 || n.SiSoToiThieu < 0)
            kq.Insert(0, new("loi", "Sĩ số không hợp lệ."));
        if (!DoiDuocLich(lop.TrangThai))
            kq.Insert(0, new("canhbao", $"Lớp {lop.TenTrangThai.ToLowerInvariant()}: chỉ đổi được giảng viên, lịch và sĩ số giữ nguyên."));

        var lichMoi = ThanhLich(n.Lich);
        if (KhoaLich(lichMoi) != KhoaLich(lop.Lich) && lop.SiSoHienTai > 0)
        {
            var trung = await SinhVienBiTrung(lop, lichMoi);
            kq.Add(trung.Count == 0
                ? new("ok", $"Lịch mới không trùng với lớp nào của {lop.SiSoHienTai} sinh viên đã đăng ký; các em sẽ nhận thông báo đổi lịch.")
                : new("canhbao", $"{trung.Count} sinh viên sẽ bị trùng lịch và được báo để tự đổi lớp: {string.Join("; ", trung.Take(8))}" +
                                 (trung.Count > 8 ? $" và {trung.Count - 8} sinh viên khác." : ".")));
        }
        if (n.MaGV != lop.MaGV && lop.MaGV is not null && n.MaGV is not null)
            kq.Add(new("ok", $"Đổi giảng viên từ {lop.TenGV}: cả hai giảng viên sẽ nhận thông báo."));
        return kq;
    }

    public async Task<KetQuaThaoTac> Luu(LopNhap nhap, string nguoi, string? ip)
    {
        var lop = nhap.MaLHP is null ? null : await lopRepo.Lay(nhap.MaLHP);
        if (lop is null) return new(false, "Không tìm thấy lớp.");
        if (!SuaDuoc(lop.TrangThai)) return new(false, $"Lớp đang ở trạng thái {lop.TenTrangThai}, không sửa được.");
        var kiemTra = await KiemTra(nhap);
        if (kiemTra.Any(k => k.Muc == "loi")) return new(false, "Còn lỗi ở phần kiểm tra, hãy sửa trước khi lưu.");

        var n = ChuanHoa(nhap, lop);
        var lichMoi = ThanhLich(n.Lich);
        var doiLich = KhoaLich(lichMoi) != KhoaLich(lop.Lich);
        var doiGV = n.MaGV != lop.MaGV;
        var doiSiSo = n.SiSoToiDa != lop.SiSoToiDa || n.SiSoToiThieu != lop.SiSoToiThieu;
        if (!doiLich && !doiGV && !doiSiSo) return new(false, "Chưa có thay đổi nào.");

        var ghiChu = n.MaGV is null ? "Chưa phân công" : lop.GhiChu == "Chưa phân công" ? null : lop.GhiChu;
        var trangThaiChoPhep = DoiDuocLich(lop.TrangThai) ? SuaToanBo : ChiDoiGiangVien;
        if (!await suaRepo.CapNhat(lop.MaLHP, trangThaiChoPhep, n.MaGV, n.SiSoToiDa, n.SiSoToiThieu, ghiChu, doiLich ? lichMoi : null))
            return new(false, "Lớp vừa thay đổi trạng thái hoặc sĩ số; hãy tải lại trang rồi thử lại.");

        if (doiGV) await danhMuc.GhiNhatKy(nguoi, "PHAN_CONG_GV", lop.MaLHP, ip);
        if (doiLich || doiSiSo) await danhMuc.GhiNhatKy(nguoi, "SUA_LOP", lop.MaLHP, ip);

        // Thông báo cho những người bị ảnh hưởng
        var moTaMoi = new LopHocPhan { Lich = lichMoi };
        if (doiGV && n.MaGV is not null)
            await danhMuc.GuiThongBao(new[] { n.MaGV }, $"Bạn được phân công dạy lớp {lop.MaLHP}",
                $"Lớp {lop.MaLHP} – {lop.TenHP} ({moTaMoi.MoTaLich}, phòng {moTaMoi.MoTaPhong}), sĩ số hiện tại {lop.SiSoHienTai}.");
        if (doiGV && lop.MaGV is not null)
            await danhMuc.GuiThongBao(new[] { lop.MaGV }, $"Bạn không còn phụ trách lớp {lop.MaLHP}",
                $"Phòng Đào tạo đã phân công giảng viên khác cho lớp {lop.MaLHP} – {lop.TenHP}.");
        if ((doiLich || doiGV) && lop.SiSoHienTai > 0)
        {
            var thayDoi = new List<string>();
            if (doiLich) thayDoi.Add($"lịch học mới: {moTaMoi.MoTaLich}, phòng {moTaMoi.MoTaPhong}");
            if (doiGV) thayDoi.Add("giảng viên: " + (n.MaGV is null ? "đang phân công" : (await danhMuc.NguoiDung(n.MaGV))?.HoTen ?? n.MaGV));
            var sv = (await dkRepo.DanhSachLop(lop.MaLHP)).Select(s => s.MaSV);
            var trung = doiLich ? await SinhVienBiTrung(lop, lichMoi) : new();
            await danhMuc.GuiThongBao(sv, $"Lớp {lop.MaLHP} có thay đổi",
                $"Lớp {lop.MaLHP} – {lop.TenHP} thay đổi {string.Join("; ", thayDoi)}." +
                (trung.Count > 0 ? " Nếu lịch mới trùng với lớp khác của bạn, hãy hủy hoặc đổi lớp trong thời gian điều chỉnh." : ""));
        }

        var phan = new List<string>();
        if (doiGV) phan.Add(n.MaGV is null ? "bỏ phân công giảng viên" : "phân công giảng viên");
        if (doiLich) phan.Add("đổi lịch học");
        if (doiSiSo) phan.Add("đổi sĩ số");
        return new(true, $"Đã cập nhật lớp {lop.MaLHP}: {string.Join(", ", phan)}.");
    }
}
