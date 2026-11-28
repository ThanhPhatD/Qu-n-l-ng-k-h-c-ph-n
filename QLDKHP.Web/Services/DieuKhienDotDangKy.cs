using QLDKHP.Web.Data;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Services;

public class DotNhap
{
    public int? MaDot { get; set; }
    public string MaHK { get; set; } = "";
    public short KhoaApDung { get; set; }
    public DateTime ThoiGianMo { get; set; }
    public DateTime ThoiGianDong { get; set; }
    public DateTime HanDieuChinh { get; set; }
    public byte TinChiToiThieu { get; set; }
    public byte TinChiToiDa { get; set; }
}

public class TrangDotDangKy
{
    public List<DotDangKyChiTiet> Dot { get; set; } = new();
    public List<HocKyInfo> HocKy { get; set; } = new();
    public List<short> KhoaHoc { get; set; } = new();
}

/// <summary>UC11 – Quản lý đợt đăng ký: tạo đợt, sửa thời gian và giới hạn tín chỉ, xóa đợt chưa mở, mở/đóng đợt.</summary>
public class DieuKhienDotDangKy(IDotDangKyRepository repo, IDanhMucRepository danhMuc)
{
    public const int TinChiTran = 40;

    public async Task<TrangDotDangKy> NapTrang() => new()
    {
        Dot = await repo.TatCa(),
        HocKy = await repo.HocKy(),
        KhoaHoc = await repo.CacKhoaHoc(),
    };

    /// <summary>Ràng buộc của bảng DOT_DANG_KY (CK_DOT_ThoiGian, CK_DOT_TinChi, UQ_DOT_HK_Khoa) kiểm tra trước để báo lỗi dễ hiểu.</summary>
    private async Task<string?> KiemTra(DotNhap d, DotDangKyChiTiet? cu)
    {
        var hk = (await repo.HocKy()).FirstOrDefault(h => h.MaHK == d.MaHK);
        if (hk is null) return "Chưa chọn học kỳ.";
        if (d.KhoaApDung is < 2000 or > 2100) return "Khóa áp dụng không hợp lệ.";
        if (d.ThoiGianMo >= d.ThoiGianDong) return "Thời gian đóng phải sau thời gian mở.";
        if (d.HanDieuChinh < d.ThoiGianDong) return "Hạn điều chỉnh không được trước thời gian đóng đăng ký.";
        if (d.HanDieuChinh.Date > hk.NgayKetThuc) return $"Hạn điều chỉnh phải trước khi học kỳ kết thúc ({hk.NgayKetThuc:dd/MM/yyyy}).";
        if (d.TinChiToiThieu < 1 || d.TinChiToiDa > TinChiTran) return $"Số tín chỉ phải trong khoảng 1–{TinChiTran}.";
        if (d.TinChiToiThieu > d.TinChiToiDa) return "Tín chỉ tối thiểu không được lớn hơn tối đa.";
        if (cu is not null && cu.TrangThai != "CHUA_MO" && (cu.MaHK != d.MaHK || cu.KhoaApDung != d.KhoaApDung))
            return "Đợt đã mở nên không đổi được học kỳ và khóa áp dụng; chỉ sửa thời gian và tín chỉ.";
        if (cu is null && d.ThoiGianDong <= DateTime.Now) return "Thời gian đóng của đợt mới phải ở tương lai.";
        if (await repo.TrungKhoa(d.MaHK, d.KhoaApDung, cu?.MaDot))
            return $"{hk.Ten} đã có đợt đăng ký cho khóa {d.KhoaApDung} (mỗi học kỳ một đợt cho mỗi khóa).";
        return null;
    }

    public async Task<KetQuaThaoTac> Luu(DotNhap nhap, string nguoi, string? ip)
    {
        // Bỏ giây cho gọn, như ô nhập ngày giờ trên giao diện
        DateTime Phut(DateTime t) => new(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0);
        nhap.ThoiGianMo = Phut(nhap.ThoiGianMo); nhap.ThoiGianDong = Phut(nhap.ThoiGianDong); nhap.HanDieuChinh = Phut(nhap.HanDieuChinh);

        var cu = nhap.MaDot is { } ma ? await repo.Lay(ma) : null;
        if (nhap.MaDot is not null && cu is null) return new(false, "Không tìm thấy đợt đăng ký.");
        if (await KiemTra(nhap, cu) is { } loi) return new(false, loi);

        var dot = new DotDangKy
        {
            MaDot = nhap.MaDot ?? 0, MaHK = nhap.MaHK, KhoaApDung = nhap.KhoaApDung,
            ThoiGianMo = nhap.ThoiGianMo, ThoiGianDong = nhap.ThoiGianDong, HanDieuChinh = nhap.HanDieuChinh,
            TinChiToiThieu = nhap.TinChiToiThieu, TinChiToiDa = nhap.TinChiToiDa,
        };
        if (cu is null)
        {
            var maMoi = await repo.Tao(dot);
            await danhMuc.GhiNhatKy(nguoi, "TAO_DOT", maMoi.ToString(), ip);
            return new(true, $"Đã tạo đợt đăng ký khóa {dot.KhoaApDung} ở trạng thái Chưa mở.");
        }

        await repo.CapNhat(dot);
        await danhMuc.GhiNhatKy(nguoi, "SUA_DOT", dot.MaDot.ToString(), ip);
        // Đợt đang mở mà đổi thời gian hoặc giới hạn tín chỉ thì báo cho sinh viên của khóa
        var doi = cu.ThoiGianMo != dot.ThoiGianMo || cu.ThoiGianDong != dot.ThoiGianDong || cu.HanDieuChinh != dot.HanDieuChinh
                  || cu.TinChiToiThieu != dot.TinChiToiThieu || cu.TinChiToiDa != dot.TinChiToiDa;
        if (doi && cu.TrangThai == "DANG_MO")
        {
            var sv = await repo.SinhVienCuaKhoa(dot.KhoaApDung);
            await danhMuc.GuiThongBao(sv, $"Đợt đăng ký {cu.TenHocKy} có thay đổi",
                $"Đăng ký từ {dot.ThoiGianMo:HH:mm dd/MM/yyyy} đến {dot.ThoiGianDong:HH:mm dd/MM/yyyy}, điều chỉnh đến {dot.HanDieuChinh:HH:mm dd/MM/yyyy}. " +
                $"Mức tín chỉ cho phép: {dot.TinChiToiThieu}–{dot.TinChiToiDa}.");
            return new(true, $"Đã cập nhật đợt và gửi thông báo cho {sv.Count} sinh viên khóa {dot.KhoaApDung}.");
        }
        return new(true, "Đã cập nhật đợt đăng ký.");
    }

    public async Task<KetQuaThaoTac> Xoa(int maDot, string nguoi, string? ip)
    {
        var cu = await repo.Lay(maDot);
        if (cu is null) return new(false, "Không tìm thấy đợt đăng ký.");
        if (cu.TrangThai != "CHUA_MO" || await repo.Xoa(maDot) == 0) return new(false, "Chỉ xóa được đợt chưa mở.");
        await danhMuc.GhiNhatKy(nguoi, "XOA_DOT", maDot.ToString(), ip);
        return new(true, $"Đã xóa đợt đăng ký khóa {cu.KhoaApDung}.");
    }

    /// <summary>Mở/đóng đợt; khi mở thì báo cho sinh viên của khóa.</summary>
    public async Task<KetQuaThaoTac> DoiTrangThai(int maDot, bool mo, string nguoi, string? ip)
    {
        var d = await repo.Lay(maDot);
        if (d is null) return new(false, "Không tìm thấy đợt đăng ký.");
        if (mo && d.TrangThai == "DANG_MO") return new(false, "Đợt đang mở rồi.");
        if (!mo && d.TrangThai != "DANG_MO") return new(false, "Chỉ đóng được đợt đang mở.");
        if (mo && d.HanDieuChinh < DateTime.Now) return new(false, "Đợt đã hết hạn điều chỉnh; hãy sửa thời gian trước khi mở lại.");
        await danhMuc.DoiTrangThaiDot(maDot, mo ? "DANG_MO" : "DA_DONG");
        await danhMuc.GhiNhatKy(nguoi, mo ? "MO_DOT" : "DONG_DOT", maDot.ToString(), ip);
        if (mo)
        {
            var sv = await repo.SinhVienCuaKhoa(d.KhoaApDung);
            await danhMuc.GuiThongBao(sv, $"Đợt đăng ký {d.TenHocKy} đã mở",
                $"Khóa {d.KhoaApDung} đăng ký từ {d.ThoiGianMo:HH:mm dd/MM/yyyy} đến {d.ThoiGianDong:HH:mm dd/MM/yyyy}. Mức tín chỉ cho phép: {d.TinChiToiThieu}–{d.TinChiToiDa}.");
            return new(true, $"Đã mở đợt và gửi thông báo cho {sv.Count} sinh viên khóa {d.KhoaApDung}.");
        }
        return new(true, "Đã đóng đợt đăng ký.");
    }
}
