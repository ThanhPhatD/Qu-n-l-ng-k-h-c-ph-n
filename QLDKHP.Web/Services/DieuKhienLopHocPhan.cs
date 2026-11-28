using Microsoft.Data.SqlClient;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

public class LichNhap
{
    public byte Thu { get; set; }
    public byte TietBatDau { get; set; }
    public byte SoTiet { get; set; }
    public string MaPhong { get; set; } = "";
    public byte TuanBatDau { get; set; } = 1;
    public byte TuanKetThuc { get; set; } = 15;
}

public class LopNhap
{
    public string MaHP { get; set; } = "";
    public string? MaGV { get; set; }
    public short SiSoToiDa { get; set; }
    public short SiSoToiThieu { get; set; }
    public List<LichNhap> Lich { get; set; } = new();
    public int? MaYC { get; set; }
    /// <summary>Khi sửa lớp: mã lớp đang sửa, để bỏ qua chính nó lúc dò trùng phòng, trùng lịch giảng viên.</summary>
    public string? MaLHP { get; set; }
}

public class LuaChonGhep
{
    public LopHocPhan Lop { get; set; } = new();
    public bool DuCho { get; set; }
    public List<string> SinhVienTrungLich { get; set; } = new();
}

public class TrangQuanLyLop
{
    public string MaHK { get; set; } = "";
    public List<DotDangKy> Dot { get; set; } = new();
    public List<LopHocPhan> Lop { get; set; } = new();
    public List<YeuCauMoLop> YeuCau { get; set; } = new();
    public List<HocPhan> HocPhan { get; set; } = new();
    public List<GiangVienInfo> GiangVien { get; set; } = new();
    public List<PhongHoc> Phong { get; set; } = new();
}

/// <summary>Lớp điều khiển phía Phòng Đào tạo: UC10.1 Mở lớp, xử lý lớp sau đợt đăng ký (CN-09), UC10.2 Ghép lớp.</summary>
public class DieuKhienLopHocPhan(
    IDanhMucRepository danhMuc,
    ILopHocPhanRepository lopRepo,
    IDangKyRepository dkRepo)
{
    public async Task<TrangQuanLyLop> NapTrang()
    {
        var maHK = await danhMuc.HocKyHienTai() ?? "";
        return new TrangQuanLyLop
        {
            MaHK = maHK,
            Dot = await danhMuc.CacDot(maHK),
            Lop = await lopRepo.DanhSachTheoHocKy(maHK),
            YeuCau = await danhMuc.YeuCauDangCho(),
            HocPhan = await danhMuc.TatCaHocPhan(),
            GiangVien = await danhMuc.GiangVien(),
            Phong = await danhMuc.Phong(),
        };
    }

    /// <summary>UC10.1 bước 8: trùng phòng, trùng lịch giảng viên, sức chứa phòng (ngoại lệ 8a, 8b).</summary>
    public async Task<List<DongKiemTra>> KiemTraLich(LopNhap nhap)
    {
        var kq = new List<DongKiemTra>();
        if (nhap.SiSoToiThieu > nhap.SiSoToiDa)
            kq.Add(new("loi", "Sĩ số tối thiểu lớn hơn sĩ số tối đa (5a)."));
        if (nhap.Lich.Count == 0)
        {
            kq.Add(new("loi", "Lớp chưa có buổi học nào."));
            return kq;
        }

        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var phong = (await danhMuc.Phong()).ToDictionary(p => p.MaPhong);
        var lopKhac = (await lopRepo.DanhSachTheoHocKy(maHK))
            .Where(l => l.TrangThai is not (TrangThaiLHP.DaHuy or TrangThaiLHP.DaGhep) && l.MaLHP != nhap.MaLHP).ToList();

        for (var i = 0; i < nhap.Lich.Count; i++)
        {
            var n = nhap.Lich[i];
            var buoi = new LichHoc { Thu = n.Thu, TietBatDau = n.TietBatDau, SoTiet = n.SoTiet, MaPhong = n.MaPhong, TuanBatDau = n.TuanBatDau, TuanKetThuc = n.TuanKetThuc };
            var ten = $"Buổi {i + 1} ({buoi.MoTa}, {n.MaPhong})";
            if (n.Thu is < 2 or > 8 || n.TietBatDau < 1 || n.SoTiet < 1 || buoi.TietKetThuc > 15 || n.TuanKetThuc < n.TuanBatDau)
            {
                kq.Add(new("loi", $"{ten}: thứ, tiết hoặc tuần không hợp lệ."));
                continue;
            }
            // Các buổi của chính lớp này không được trùng nhau
            for (var j = 0; j < i; j++)
            {
                var m = nhap.Lich[j];
                var truoc = new LichHoc { Thu = m.Thu, TietBatDau = m.TietBatDau, SoTiet = m.SoTiet, TuanBatDau = m.TuanBatDau, TuanKetThuc = m.TuanKetThuc };
                if (buoi.TrungVoi(truoc)) kq.Add(new("loi", $"{ten} trùng với buổi {j + 1} của chính lớp này."));
            }
            // LichHoc.timTrungPhong()
            var trungPhong = lopKhac.FirstOrDefault(l => l.Lich.Any(x => x.MaPhong == n.MaPhong && x.TrungVoi(buoi)));
            kq.Add(trungPhong is null
                ? new("ok", $"{ten}: phòng trống.")
                : new("loi", $"{ten}: phòng {n.MaPhong} đã có lớp {trungPhong.MaLHP} – {trungPhong.TenHP} (8a)."));
            // LichHoc.timTrungGiangVien()
            if (!string.IsNullOrEmpty(nhap.MaGV))
            {
                var trungGV = lopKhac.FirstOrDefault(l => l.MaGV == nhap.MaGV && l.Lich.Any(x => x.TrungVoi(buoi)));
                if (trungGV is not null)
                    kq.Add(new("loi", $"{ten}: giảng viên đang dạy lớp {trungGV.MaLHP} cùng giờ (8a)."));
            }
            // PhongHoc.duSucChua()
            if (phong.TryGetValue(n.MaPhong, out var p) && p.SucChua < nhap.SiSoToiDa)
                kq.Add(new("canhbao", $"{ten}: phòng {p.MaPhong} chỉ chứa {p.SucChua} chỗ, ít hơn sĩ số tối đa {nhap.SiSoToiDa} (8b)."));
        }
        if (string.IsNullOrEmpty(nhap.MaGV))
            kq.Add(new("canhbao", "Chưa phân công giảng viên: lớp được lưu nhưng chưa công bố được (luồng 6a)."));
        return kq;
    }

    public async Task<KetQuaThaoTac> MoLop(LopNhap nhap, string nguoiThucHien, string? ip)
    {
        var hp = (await danhMuc.TatCaHocPhan()).FirstOrDefault(h => h.MaHP == nhap.MaHP);
        if (hp is null) return new(false, "Chưa chọn học phần.");
        if (nhap.SiSoToiDa <= 0 || nhap.SiSoToiThieu < 0) return new(false, "Sĩ số không hợp lệ.");
        var kiemTra = await KiemTraLich(nhap);
        if (kiemTra.Any(k => k.Muc == "loi")) return new(false, "Còn lỗi ở phần kiểm tra lịch, hãy sửa trước khi lưu.");

        var maHK = await danhMuc.HocKyHienTai() ?? "";
        var lop = new LopHocPhan
        {
            MaLHP = await lopRepo.SinhMaLop(hp.MaHP, maHK),
            MaHP = hp.MaHP, MaHK = maHK,
            MaGV = string.IsNullOrEmpty(nhap.MaGV) ? null : nhap.MaGV,
            SiSoToiDa = nhap.SiSoToiDa, SiSoToiThieu = nhap.SiSoToiThieu,
            GhiChu = string.IsNullOrEmpty(nhap.MaGV) ? "Chưa phân công" : null,
        };
        await lopRepo.TaoLop(lop, nhap.Lich.Select(n => new LichHoc
        {
            Thu = n.Thu, TietBatDau = n.TietBatDau, SoTiet = n.SoTiet, MaPhong = n.MaPhong, TuanBatDau = n.TuanBatDau, TuanKetThuc = n.TuanKetThuc
        }));
        await danhMuc.GhiNhatKy(nguoiThucHien, "MO_LOP", lop.MaLHP, ip);

        if (nhap.MaYC is { } maYC && await danhMuc.YeuCau(maYC) is { } yc)
        {
            await danhMuc.CapNhatYeuCau(maYC, "DA_MO_LOP");
            await danhMuc.GuiThongBao(new[] { yc.MaSV }, $"Đã mở lớp {lop.MaLHP}",
                $"Phòng Đào tạo đã mở lớp {lop.MaLHP} – {hp.TenHP} theo yêu cầu của bạn. Lớp sẽ nhận đăng ký sau khi được công bố.");
        }
        return new(true, $"Đã lưu lớp {lop.MaLHP} ở trạng thái Chờ công bố.");
    }

    /// <summary>LopHocPhan.congBo(): cần có giảng viên và ít nhất một buổi học (Bảng 3.6 dòng 3).</summary>
    public async Task<KetQuaThaoTac> CongBo(string maLHP, string nguoi, string? ip)
    {
        var lop = await lopRepo.Lay(maLHP);
        if (lop is null) return new(false, "Không tìm thấy lớp.");
        if (lop.MaGV is null) return new(false, "Lớp chưa có giảng viên nên chưa công bố được.");
        if (lop.Lich.Count == 0) return new(false, "Lớp chưa có lịch học.");
        if (await lopRepo.DoiTrangThai(maLHP, new[] { TrangThaiLHP.ChoCongBo }, TrangThaiLHP.DangMo) == 0)
            return new(false, "Chỉ công bố được lớp đang chờ công bố.");
        await danhMuc.GhiNhatKy(nguoi, "CONG_BO_LOP", maLHP, ip);
        if (lop.MaGV is not null)
            await danhMuc.GuiThongBao(new[] { lop.MaGV }, $"Lớp {maLHP} đã được công bố",
                $"Lớp {maLHP} – {lop.TenHP} ({lop.MoTaLich}) bắt đầu nhận đăng ký.");
        return new(true, $"Lớp {maLHP} đã mở nhận đăng ký.");
    }

    /// <summary>LopHocPhan.dongDangKy() (Bảng 3.6 dòng 7).</summary>
    public async Task<KetQuaThaoTac> DongDangKy(string maLHP, string nguoi, string? ip)
    {
        if (await lopRepo.DoiTrangThai(maLHP, new[] { TrangThaiLHP.DangMo }, TrangThaiLHP.DongDangKy) == 0)
            return new(false, "Chỉ đóng được lớp đang mở.");
        await danhMuc.GhiNhatKy(nguoi, "DONG_DANG_KY", maLHP, ip);
        return new(true, $"Lớp {maLHP} đã đóng đăng ký.");
    }

    /// <summary>LopHocPhan.chotDanhSach() [đủ sĩ số tối thiểu hoặc Phòng Đào tạo cho duy trì] (Bảng 3.6 dòng 11).</summary>
    public async Task<KetQuaThaoTac> ChotDanhSach(string maLHP, bool duyTri, string nguoi, string? ip)
    {
        var lop = await lopRepo.Lay(maLHP);
        if (lop is null) return new(false, "Không tìm thấy lớp.");
        if (lop.ThieuSiSo && !duyTri)
            return new(false, $"Lớp mới có {lop.SiSoHienTai}/{lop.SiSoToiThieu} sinh viên tối thiểu.");
        if (await lopRepo.DoiTrangThai(maLHP, new[] { TrangThaiLHP.DongDangKy }, TrangThaiLHP.DaChot) == 0)
            return new(false, "Chỉ chốt được lớp đã đóng đăng ký.");
        await danhMuc.GhiNhatKy(nguoi, "CHOT_DANH_SACH", maLHP, ip);
        var sv = (await dkRepo.DanhSachLop(maLHP)).Select(s => s.MaSV).ToList();
        if (lop.MaGV is not null) sv.Add(lop.MaGV);
        await danhMuc.GuiThongBao(sv, $"Lớp {maLHP} đã chốt danh sách", $"Danh sách lớp {maLHP} – {lop.TenHP} đã chính thức, gồm {lop.SiSoHienTai} sinh viên.");
        return new(true, $"Đã chốt danh sách lớp {maLHP}.");
    }

    /// <summary>LopHocPhan.huy() (Bảng 3.6 dòng 8, 9; QT-07).</summary>
    public async Task<KetQuaThaoTac> HuyLop(string maLHP, string nguoi, string? ip)
    {
        var lop = await lopRepo.Lay(maLHP);
        if (lop is null) return new(false, "Không tìm thấy lớp.");
        if (lop.TrangThai is not (TrangThaiLHP.ChoCongBo or TrangThaiLHP.DangMo or TrangThaiLHP.DongDangKy))
            return new(false, "Lớp ở trạng thái này không hủy được.");
        var sv = await lopRepo.HuyLop(maLHP, "Lớp bị hủy do không đủ sĩ số");
        await danhMuc.GhiNhatKy(nguoi, "HUY_LOP", maLHP, ip);
        await danhMuc.GuiThongBao(sv, $"Lớp {maLHP} đã bị hủy",
            $"Lớp {maLHP} – {lop.TenHP} bị hủy. Đăng ký của bạn đã được hủy và không tính học phí; vui lòng đăng ký lớp khác của học phần này.");
        return new(true, $"Đã hủy lớp {maLHP}" + (sv.Count > 0 ? $" và gửi thông báo cho {sv.Count} sinh viên." : "."));
    }

    /// <summary>UC10.2 bước 2–6: lớp đích có thể chọn, kèm số chỗ và sinh viên sẽ bị trùng lịch.</summary>
    public async Task<(LopHocPhan? Nguon, List<LuaChonGhep> LuaChon)> XemGhep(string maNguon)
    {
        var nguon = await lopRepo.Lay(maNguon);
        if (nguon is null) return (null, new());
        var dich = (await lopRepo.DanhSachTheoHocKy(nguon.MaHK))
            .Where(l => l.MaHP == nguon.MaHP && l.MaLHP != maNguon &&
                        l.TrangThai is TrangThaiLHP.DangMo or TrangThaiLHP.DongDangKy or TrangThaiLHP.DaChot).ToList();
        var svNguon = await dkRepo.DanhSachLop(maNguon);
        var lichKhac = new Dictionary<string, List<LopHocPhan>>();
        foreach (var sv in svNguon)
            lichKhac[sv.MaSV] = (await dkRepo.CuaSinhVien(sv.MaSV, nguon.MaHK)).Where(d => d.Lop.MaLHP != maNguon).Select(d => d.Lop).ToList();

        var kq = dich.Select(d => new LuaChonGhep
        {
            Lop = d,
            DuCho = d.SiSoHienTai + nguon.SiSoHienTai <= d.SiSoToiDa,
            SinhVienTrungLich = svNguon.Where(sv => d.TrungLich(lichKhac[sv.MaSV]) is not null)
                                       .Select(sv => $"{sv.HoTen} ({sv.MaSV})").ToList(),
        }).ToList();
        return (nguon, kq);
    }

    /// <summary>UC10.2 bước 7–9: ghép trong một giao dịch rồi gửi thông báo.</summary>
    public async Task<KetQuaThaoTac> GhepLop(string maNguon, string maDich, string nguoi, string? ip)
    {
        var (nguon, luaChon) = await XemGhep(maNguon);
        if (nguon is null) return new(false, "Không tìm thấy lớp nguồn.");
        if (nguon.TrangThai != TrangThaiLHP.DongDangKy) return new(false, "Chỉ ghép được lớp đã đóng đăng ký.");
        var chon = luaChon.FirstOrDefault(l => l.Lop.MaLHP == maDich);
        if (chon is null) return new(false, "Lớp đích phải cùng học phần, cùng học kỳ (2a).");
        if (!chon.DuCho) return new(false, $"Lớp đích chỉ còn {chon.Lop.SoChoTrong} chỗ, thiếu {nguon.SiSoHienTai - chon.Lop.SoChoTrong} chỗ (4a).");

        List<string> sv;
        try { sv = await lopRepo.GhepLop(maNguon, maDich); }
        catch (Exception ex) when (ex is InvalidOperationException or SqlException)
        {
            return new(false, "Không ghép được: " + ex.Message);
        }
        await danhMuc.GhiNhatKy(nguoi, "GHEP_LOP", $"{maNguon}>{maDich}", ip);
        var trung = chon.SinhVienTrungLich.ToHashSet();
        var svTrong = await dkRepo.DanhSachLop(maDich);
        foreach (var s in svTrong.Where(s => sv.Contains(s.MaSV)))
        {
            var biTrung = trung.Contains($"{s.HoTen} ({s.MaSV})");
            await danhMuc.GuiThongBao(new[] { s.MaSV }, $"Lớp {maNguon} đã được ghép vào lớp {maDich}",
                $"Bạn được chuyển sang lớp {maDich} ({chon.Lop.MoTaLich}, {chon.Lop.MoTaPhong})." +
                (biTrung ? " Lịch lớp mới trùng với một lớp khác của bạn; theo BR8 bạn có 3 ngày để tự hủy hoặc đổi lớp." : ""));
        }
        return new(true, $"Đã ghép {sv.Count} sinh viên từ lớp {maNguon} sang lớp {maDich}" +
                         (trung.Count > 0 ? $"; {trung.Count} sinh viên bị trùng lịch đã được báo." : "."));
    }

    public async Task<KetQuaThaoTac> DoiTrangThaiDot(int maDot, bool mo, string nguoi, string? ip)
    {
        await danhMuc.DoiTrangThaiDot(maDot, mo ? "DANG_MO" : "DA_DONG");
        await danhMuc.GhiNhatKy(nguoi, mo ? "MO_DOT" : "DONG_DOT", maDot.ToString(), ip);
        return new(true, mo ? "Đã mở đợt đăng ký." : "Đã đóng đợt đăng ký.");
    }

    public async Task<KetQuaThaoTac> TuChoiYeuCau(int maYC, string nguoi, string? ip)
    {
        var yc = await danhMuc.YeuCau(maYC);
        if (yc is null) return new(false, "Không tìm thấy yêu cầu.");
        await danhMuc.CapNhatYeuCau(maYC, "TU_CHOI");
        await danhMuc.GhiNhatKy(nguoi, "TU_CHOI_YEU_CAU", maYC.ToString(), ip);
        await danhMuc.GuiThongBao(new[] { yc.MaSV }, $"Yêu cầu mở lớp {yc.TenHP} chưa được chấp nhận",
            "Phòng Đào tạo chưa thể mở thêm lớp cho học phần này trong học kỳ.");
        return new(true, "Đã từ chối yêu cầu và báo cho sinh viên.");
    }
}
