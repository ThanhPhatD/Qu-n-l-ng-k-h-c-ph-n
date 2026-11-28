using QLDKHP.Web.Models;

namespace QLDKHP.Tests;

/// <summary>Phương thức nghiệp vụ trên lớp thực thể dùng trong đăng ký/hủy (LichHoc, DotDangKy, LopHocPhan).</summary>
public class QuyTacThucTheTests
{
    private static LichHoc L(byte thu, byte tiet, byte so, byte tuan1 = 1, byte tuan2 = 15) =>
        new() { Thu = thu, TietBatDau = tiet, SoTiet = so, TuanBatDau = tuan1, TuanKetThuc = tuan2 };

    [Theory]
    [InlineData(2, 1, 4, 2, 4, 3, true)]    // tiết 1–4 và 4–6 giao nhau ở tiết 4
    [InlineData(2, 1, 4, 2, 5, 3, false)]   // tiết 1–4 và 5–7 liền nhau, không giao
    [InlineData(2, 1, 4, 3, 1, 4, false)]   // khác thứ
    public void LichHoc_TrungVoi_TheoThuVaTiet(byte thu1, byte tiet1, byte so1, byte thu2, byte tiet2, byte so2, bool trung) =>
        Assert.Equal(trung, L(thu1, tiet1, so1).TrungVoi(L(thu2, tiet2, so2)));

    [Fact]
    public void LichHoc_KhacTuan_KhongTrung() =>
        Assert.False(L(2, 1, 4, 1, 7).TrungVoi(L(2, 1, 4, 8, 15)));

    [Fact]
    public void LopHocPhan_TrungLich_BoQuaChinhNo()
    {
        var a = new LopHocPhan { MaLHP = "A", Lich = { L(2, 1, 4) } };
        var b = new LopHocPhan { MaLHP = "B", Lich = { L(3, 1, 4), L(2, 3, 2) } };
        Assert.Same(b, a.TrungLich(new[] { a, b }));
        Assert.Null(a.TrungLich(new[] { a }));
    }

    [Fact]
    public void DotDangKy_CacMocThoiGian()
    {
        var mo = new DateTime(2027, 1, 1, 7, 0, 0);
        var d = new DotDangKy
        {
            KhoaApDung = 2024, TrangThai = "DANG_MO", ThoiGianMo = mo, ThoiGianDong = mo.AddDays(10),
            HanDieuChinh = mo.AddDays(20), TinChiToiThieu = 14, TinChiToiDa = 25,
        };
        Assert.False(d.DangMo(2024, mo.AddMinutes(-1)));
        Assert.True(d.DangMo(2024, mo));
        Assert.False(d.DangMo(2025, mo.AddDays(1)));
        Assert.False(d.DangDieuChinh(mo.AddDays(5)));
        Assert.True(d.DangDieuChinh(mo.AddDays(15)));
        Assert.True(d.ConHanDieuChinh(mo.AddDays(20)));
        Assert.False(d.ConHanDieuChinh(mo.AddDays(20).AddSeconds(1)));
        Assert.True(d.KiemTraTinChi(22, 3));
        Assert.False(d.KiemTraTinChi(23, 3));

        d.TrangThai = "CHUA_MO";
        Assert.False(d.DangMo(2024, mo.AddDays(1)));
        Assert.False(d.ConHanDieuChinh(mo.AddDays(1)));
    }
}
