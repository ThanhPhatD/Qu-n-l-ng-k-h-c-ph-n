using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

/// <summary>
/// Tầng tích hợp: gửi số tín chỉ sang Hệ thống Kế hoạch – Tài chính (IKetNoiKHTC, Hình 4.3).
/// Hệ thống thật nằm ngoài phạm vi đề tài nên bản này giả lập đơn giá một tín chỉ.
/// </summary>
public interface IKetNoiKHTC
{
    decimal? TinhHocPhi(string maSV, int tongTinChi);
}

public class KetNoiKHTCGiaLap : IKetNoiKHTC
{
    public const decimal DonGiaTinChi = 450_000m;
    public decimal? TinhHocPhi(string maSV, int tongTinChi) => tongTinChi * DonGiaTinChi;
}

/// <summary>Dữ liệu một lần mở trang đăng ký của sinh viên (WF1 + WF2 gộp một màn hình).</summary>
public class TrangDangKy
{
    public SinhVien SinhVien { get; set; } = new();
    public DotDangKy? Dot { get; set; }
    public bool DotDangMo { get; set; }
    public bool DangDieuChinh { get; set; }
    public List<HocPhanTrongCTDT> HocPhan { get; set; } = new();
    public Dictionary<string, string> NhanHocPhan { get; set; } = new();     // MaHP -> "da" | "thieu-tq" | ""
    public Dictionary<string, int> SoLopMo { get; set; } = new();
    public Dictionary<string, string> GhiChuTienQuyet { get; set; } = new(); // MaHP -> mô tả điều kiện còn thiếu
    public HocPhan? HocPhanChon { get; set; }
    public List<LopHocPhan> LopMo { get; set; } = new();
    public List<DangKyCuaSV> DaDangKy { get; set; } = new();
    public int TongTinChi { get; set; }
    public decimal? HocPhi { get; set; }
}

/// <summary>Lớp điều khiển của UC04.1 và UC04.2 (Bảng 3.4, Hình 4.3).</summary>
public class DieuKhienDangKy(
    IDanhMucRepository danhMuc,
    ILopHocPhanRepository lopRepo,
    IDangKyRepository dkRepo,
    IKetNoiKHTC khtc)
{
    public async Task<TrangDangKy> NapTrang(string maSV, string? maHPChon)
    {
        var sv = await danhMuc.SinhVien(maSV) ?? throw new InvalidOperationException("Không tìm thấy sinh viên");
        var dot = await danhMuc.DotCuaKhoa(sv.KhoaHoc);
        var maHK = dot?.MaHK ?? await danhMuc.HocKyHienTai() ?? "";
        var now = DateTime.Now;
        var trang = new TrangDangKy
        {
            SinhVien = sv,
            Dot = dot,
            DotDangMo = dot?.DangMo(sv.KhoaHoc, now) ?? false,
            DangDieuChinh = dot?.DangDieuChinh(now) ?? false,
            HocPhan = await danhMuc.HocPhanCuaCTDT(sv.MaCTDT),
            DaDangKy = await dkRepo.CuaSinhVien(maSV, maHK),
        };
        trang.TongTinChi = trang.DaDangKy.Sum(d => d.Lop.SoTinChi);
        trang.HocPhi = khtc.TinhHocPhi(maSV, trang.TongTinChi);

        var ketQua = (await danhMuc.KetQua(maSV)).ToDictionary(k => k.MaHP);
        var dieuKien = (await danhMuc.TatCaDieuKien()).ToLookup(d => d.MaHP);
        var tatCaLop = await lopRepo.DanhSachTheoHocKy(maHK);
        var daDangKyHP = trang.DaDangKy.Select(d => d.Lop.MaHP).ToHashSet();
        foreach (var hp in trang.HocPhan)
        {
            trang.SoLopMo[hp.MaHP] = tatCaLop.Count(l => l.MaHP == hp.MaHP && l.TrangThai == TrangThaiLHP.DangMo);
            var thieu = dieuKien[hp.MaHP].Where(d => !d.ThoaMan(ketQua.GetValueOrDefault(d.MaHPDieuKien))).ToList();
            if (daDangKyHP.Contains(hp.MaHP)) trang.NhanHocPhan[hp.MaHP] = "da";
            else if (ketQua.TryGetValue(hp.MaHP, out var kq) && kq.DaDat) trang.NhanHocPhan[hp.MaHP] = "dat";
            else if (thieu.Count > 0) trang.NhanHocPhan[hp.MaHP] = "thieu-tq";
            else trang.NhanHocPhan[hp.MaHP] = "";
            if (thieu.Count > 0)
                trang.GhiChuTienQuyet[hp.MaHP] = "Cần " + string.Join(", ", thieu.Select(MoTaDieuKien));
        }

        // Học phần đã đạt xếp xuống cuối để sinh viên thấy trước những môn cần đăng ký
        trang.HocPhan = trang.HocPhan.OrderBy(h => trang.NhanHocPhan[h.MaHP] == "dat" ? 1 : 0)
                                     .ThenBy(h => h.HocKyGoiY).ThenBy(h => h.TenHP).ToList();

        // Học phần đang xem: theo lựa chọn, nếu không thì học phần đầu tiên còn có thể đăng ký
        var chon = trang.HocPhan.FirstOrDefault(h => h.MaHP == maHPChon)
                   ?? trang.HocPhan.FirstOrDefault(h => trang.NhanHocPhan[h.MaHP] == "" && trang.SoLopMo[h.MaHP] > 0)
                   ?? trang.HocPhan.FirstOrDefault();
        trang.HocPhanChon = chon;
        if (chon is not null)
            trang.LopMo = tatCaLop.Where(l => l.MaHP == chon.MaHP && l.TrangThai == TrangThaiLHP.DangMo).ToList();
        return trang;
    }

    private static string MoTaDieuKien(DieuKienHocPhan d) => d.LoaiDieuKien == "HOC_TRUOC"
        ? $"đã học {d.TenHPDieuKien}"
        : $"đạt {d.TenHPDieuKien}" + (d.DiemToiThieu is { } m ? $" (từ {m:0.0} điểm)" : "");

    /// <summary>
    /// UC04.1 – Đăng ký lớp học phần. Thứ tự kiểm tra theo Bảng 4.4 và Hình 3.4: các bước chỉ đọc trước,
    /// giữ chỗ sau cùng trong một giao dịch (sp_GiuChoVaDangKy). Khi <paramref name="maLHPCu"/> có giá trị là chuyển lớp.
    /// </summary>
    public async Task<KetQuaDangKy> DangKy(string maSV, string maLHP, string? ip, string? maLHPCu = null)
    {
        var sv = await danhMuc.SinhVien(maSV);
        var lop = await lopRepo.Lay(maLHP);
        if (sv is null || lop is null)
            return KetQuaDangKy.TuChoi(LyDoTuChoi.KhongHopLe, "Không tìm thấy lớp", "Lớp học phần không tồn tại.");

        // 2a – đợt đăng ký (QT-05)
        var dot = await danhMuc.DotCuaKhoa(sv.KhoaHoc);
        if (dot is null || dot.MaHK != lop.MaHK || !dot.DangMo(sv.KhoaHoc, DateTime.Now))
            return KetQuaDangKy.TuChoi(LyDoTuChoi.NgoaiThoiGian, "Hiện không trong thời gian đăng ký",
                dot is null ? "Chưa có đợt đăng ký cho khóa của bạn." :
                $"Đợt của khóa {dot.KhoaApDung} mở từ {dot.ThoiGianMo:HH:mm dd/MM} đến {dot.ThoiGianDong:HH:mm dd/MM/yyyy}.");

        // Tiền điều kiện: tài khoản bị khóa đăng ký (còn nợ học phí)
        if (sv.BiKhoaDangKy)
            return KetQuaDangKy.TuChoi(LyDoTuChoi.TaiKhoanBiKhoa, "Tài khoản đang bị khóa đăng ký",
                "Bạn còn nợ học phí kỳ trước. Vui lòng liên hệ Phòng Kế hoạch – Tài chính.");

        var daDangKy = await dkRepo.CuaSinhVien(maSV, lop.MaHK);
        var dkCu = maLHPCu is null ? null : daDangKy.FirstOrDefault(d => d.Lop.MaLHP == maLHPCu);
        if (maLHPCu is not null && (dkCu is null || dkCu.Lop.MaHP != lop.MaHP))
            return KetQuaDangKy.TuChoi(LyDoTuChoi.KhongHopLe, "Không thể chuyển lớp", "Chỉ chuyển được giữa các lớp của cùng một học phần.");
        var conLai = daDangKy.Where(d => d.Lop.MaLHP != maLHPCu).ToList();

        if (conLai.Any(d => d.Lop.MaLHP == maLHP))
            return KetQuaDangKy.TuChoi(LyDoTuChoi.DaDangKy, "Bạn đã đăng ký lớp này", $"Lớp {maLHP} đã có trong danh sách của bạn.");

        // 5a – BR3: mỗi học phần chỉ một lớp trong học kỳ
        var cungHP = conLai.FirstOrDefault(d => d.Lop.MaHP == lop.MaHP);
        if (cungHP is not null)
            return KetQuaDangKy.TuChoi(LyDoTuChoi.DaCoLopCungHP, "Bạn đã có một lớp của học phần này",
                $"Bạn đang học lớp {cungHP.Lop.MaLHP}. Bấm “Chuyển sang lớp này” nếu muốn đổi lớp.");

        // 6a – môn tiên quyết (QT-01, BR2)
        var ketQua = (await danhMuc.KetQua(maSV)).ToDictionary(k => k.MaHP);
        var thieu = (await danhMuc.DieuKien(lop.MaHP)).Where(d => !d.ThoaMan(ketQua.GetValueOrDefault(d.MaHPDieuKien))).ToList();
        if (thieu.Count > 0)
            return KetQuaDangKy.TuChoi(LyDoTuChoi.ChuaDatTienQuyet, "Chưa đạt môn tiên quyết",
                $"Muốn học {lop.TenHP}, bạn cần {string.Join(", ", thieu.Select(MoTaDieuKien))}.");

        // 7a – trùng lịch (QT-02): LopHocPhan.trungLich() so từng buổi bằng LichHoc.trungVoi()
        var trung = lop.TrungLich(conLai.Select(d => d.Lop));
        if (trung is not null)
        {
            var buoi = lop.Lich.First(a => trung.Lich.Any(b => b.TrungVoi(a)));
            return KetQuaDangKy.TuChoi(LyDoTuChoi.TrungLich, "Trùng lịch học",
                $"Lớp {lop.MaLHP} ({buoi.MoTa}) trùng với lớp {trung.MaLHP} – {trung.TenHP} bạn đã đăng ký.");
        }

        // 9a – giới hạn tín chỉ (QT-04, BR1)
        var tongHienTai = conLai.Sum(d => d.Lop.SoTinChi);
        if (!dot.KiemTraTinChi(tongHienTai, lop.SoTinChi))
            return KetQuaDangKy.TuChoi(LyDoTuChoi.VuotTinChi, "Vượt số tín chỉ tối đa",
                $"Bạn đang có {tongHienTai} tín chỉ, thêm {lop.SoTinChi} tín chỉ sẽ vượt mức tối đa {dot.TinChiToiDa}.");

        // 8a, 10a – giữ chỗ và ghi nhận trong một giao dịch
        var ma = await dkRepo.GiuChoVaDangKy(maSV, maLHP, ip);
        if (ma == 1)
            return KetQuaDangKy.TuChoi(LyDoTuChoi.LopDay, "Lớp đã đủ sĩ số",
                $"Lớp {maLHP} vừa hết chỗ. Hãy chọn một lớp khác của học phần này.");
        if (ma == 2)
            return KetQuaDangKy.TuChoi(LyDoTuChoi.DaDangKy, "Bạn đã đăng ký lớp này", "Yêu cầu bị gửi hai lần; hệ thống chỉ ghi nhận một lần.");

        // Chuyển lớp: chỉ trả chỗ lớp cũ sau khi đã giữ được chỗ lớp mới
        if (dkCu is not null)
        {
            await dkRepo.HuyDangKy(dkCu.MaDK, $"Chuyển sang lớp {maLHP}", ip);
            return KetQuaDangKy.Ok("Chuyển lớp thành công", $"Bạn đã chuyển từ lớp {dkCu.Lop.MaLHP} sang lớp {maLHP}.");
        }

        var hocPhi = khtc.TinhHocPhi(maSV, tongHienTai + lop.SoTinChi);
        return KetQuaDangKy.Ok("Đăng ký thành công",
            $"Đã ghi nhận lớp {maLHP} – {lop.TenHP}." + (hocPhi is null ? " Học phí đang cập nhật." : ""));
    }

    /// <summary>UC04.2 – Hủy đăng ký. <paramref name="guiYeuCau"/> = luồng 5a gửi cố vấn học tập duyệt.</summary>
    public async Task<KetQuaDangKy> HuyDangKy(string maSV, long maDK, string? ip, bool guiYeuCau, string? lyDo)
    {
        var sv = await danhMuc.SinhVien(maSV);
        var dot = sv is null ? null : await danhMuc.DotCuaKhoa(sv.KhoaHoc);
        if (sv is null || dot is null)
            return KetQuaDangKy.TuChoi(LyDoTuChoi.KhongHopLe, "Không thể hủy", "Không tìm thấy đợt đăng ký.");

        var daDangKy = await dkRepo.CuaSinhVien(maSV, dot.MaHK);
        var dk = daDangKy.FirstOrDefault(d => d.MaDK == maDK && d.TrangThai == TrangThaiDangKy.DaDangKy);
        if (dk is null)
            return KetQuaDangKy.TuChoi(LyDoTuChoi.KhongHopLe, "Không thể hủy", "Bản đăng ký không còn hiệu lực.");

        // 4a – hết hạn hủy (BR4); 4b – lớp đã chốt danh sách
        if (!dot.ConHanDieuChinh(DateTime.Now))
            return KetQuaDangKy.TuChoi(LyDoTuChoi.NgoaiThoiGian, "Đã hết hạn hủy đăng ký",
                $"Hạn tự hủy là {dot.HanDieuChinh:HH:mm dd/MM/yyyy}.");
        if (dk.Lop.TrangThai is TrangThaiLHP.DaChot or TrangThaiLHP.DangGiangDay or TrangThaiLHP.DaKetThuc)
            return KetQuaDangKy.TuChoi(LyDoTuChoi.KhongHopLe, "Lớp đã được chốt danh sách", "Bạn không thể tự hủy lớp này nữa.");

        // 5 – sau khi đợt đóng, số tín chỉ còn lại không được dưới mức tối thiểu; nếu có lý do thì gửi yêu cầu (5a)
        var conLai = daDangKy.Where(d => d.MaDK != maDK).Sum(d => d.Lop.SoTinChi);
        if (dot.DangDieuChinh(DateTime.Now) && conLai < dot.TinChiToiThieu)
        {
            if (!guiYeuCau)
                return KetQuaDangKy.TuChoi(LyDoTuChoi.VuotTinChi, "Số tín chỉ còn lại dưới mức tối thiểu",
                    $"Hủy lớp này bạn còn {conLai} tín chỉ, dưới mức {dot.TinChiToiThieu}. Bạn có thể gửi yêu cầu để cố vấn học tập duyệt.");
            await dkRepo.GuiYeuCauHuy(maDK, maSV, string.IsNullOrWhiteSpace(lyDo) ? "Xin hủy dưới mức tín chỉ tối thiểu" : lyDo);
            return KetQuaDangKy.Ok("Đã gửi yêu cầu hủy", $"Lớp {dk.Lop.MaLHP} chuyển sang trạng thái Chờ duyệt hủy.");
        }

        var ma = await dkRepo.HuyDangKy(maDK, lyDo, ip);
        return ma == 0
            ? KetQuaDangKy.Ok("Đã hủy đăng ký", $"Lớp {dk.Lop.MaLHP} – {dk.Lop.TenHP} đã được hủy và trả chỗ cho lớp.")
            : KetQuaDangKy.TuChoi(LyDoTuChoi.KhongHopLe, "Không thể hủy", "Bản đăng ký đã được hủy trước đó.");
    }
}
