using QLDKHP.Web.Models;

namespace QLDKHP.Tests.TichHop;

/// <summary>
/// Thời gian điều chỉnh (sau giờ đóng đợt, trước hạn điều chỉnh): hủy làm số tín chỉ dưới mức tối thiểu phải gửi yêu cầu
/// (UC04.2 luồng 5a), lớp vẫn giữ chỗ cho tới khi cố vấn duyệt (UC08). CSDL riêng vì phải dời giờ đóng đợt về quá khứ.
/// </summary>
[Trait("Loai", "TichHop")]
public class DieuChinhTichHopTests(CsdlKiemThu csdl) : IClassFixture<CsdlKiemThu>
{
    [SkippableFact]
    public async Task HuyDuoiToiThieu_GuiYeuCau_CoVanDuyet_ThiMoiTraCho()
    {
        csdl.BoQuaNeuKhongCoSql();
        await csdl.Exec("UPDATE DOT_DANG_KY SET ThoiGianDong = DATEADD(HOUR, -1, SYSDATETIME()) WHERE KhoaApDung = 2024 AND MaHK = '20262'");

        // Lê Thanh Phát (lớp D24CNTT04, cố vấn gv01) chỉ có lớp Tiếng Anh 3 tín chỉ, dưới mức tối thiểu 14
        const string sv = "2424802010069", lop = "ENG0203.20262.01";
        var dk = csdl.DieuKhienDangKy();
        var maDK = await csdl.MaDK(sv, lop);
        var siSo = await csdl.SiSo(lop);

        var lan1 = await dk.HuyDangKy(sv, maDK, null, guiYeuCau: false, lyDo: null);
        Assert.Equal(LyDoTuChoi.VuotTinChi, lan1.LyDo);
        Assert.Equal(TrangThaiDangKy.DaDangKy, await csdl.TrangThai(maDK));

        // Đăng ký mới bị chặn vì đợt đã đóng
        Assert.Equal(LyDoTuChoi.NgoaiThoiGian, (await dk.DangKy(sv, "INF0467.20262.01", null)).LyDo);

        var lan2 = await dk.HuyDangKy(sv, maDK, null, guiYeuCau: true, lyDo: "Em bận việc gia đình");
        Assert.True(lan2.ThanhCong, lan2.ChiTiet);
        Assert.Equal(TrangThaiDangKy.ChoDuyetHuy, await csdl.TrangThai(maDK));
        Assert.Equal(siSo, await csdl.SiSo(lop));   // chưa trả chỗ

        var yc = Assert.Single(await csdl.DuyetHuyRepo().DangCho("20262", new[] { "D24CNTT04" }), y => y.MaDK == maDK);
        Assert.Equal("Em bận việc gia đình", yc.LyDoHuy);

        var duyet = await csdl.DieuKhienDuyetHuy().Duyet(maDK, "gv01", VaiTro.GiangVien, "127.0.0.1");
        Assert.True(duyet.ThanhCong, duyet.ThongDiep);
        Assert.Equal(TrangThaiDangKy.DaHuy, await csdl.TrangThai(maDK));
        Assert.Equal(siSo - 1, await csdl.SiSo(lop));
        Assert.Equal(1, await csdl.Scalar<int>("SELECT COUNT(*) FROM NHAT_KY_THAO_TAC WHERE TenDangNhap='gv01' AND HanhDong='DUYET_HUY'"));
    }

    [SkippableFact]
    public async Task HetHanDieuChinh_KhongHuyDuoc()
    {
        csdl.BoQuaNeuKhongCoSql();
        // Một sinh viên mẫu của lớp D24CNTT05 còn bản đăng ký hiệu lực
        var maDK = await csdl.Scalar<long>("""
            SELECT TOP 1 dk.MaDK FROM DANG_KY dk JOIN SINH_VIEN s ON s.MaSV = dk.MaSV
            WHERE dk.TrangThai = 'DA_DANG_KY' AND s.MaLopSH = 'D24CNTT05' ORDER BY dk.MaDK
            """);
        var sv = await csdl.Scalar<string>("SELECT MaSV FROM DANG_KY WHERE MaDK = @maDK", new { maDK });

        await csdl.Exec("""
            UPDATE DOT_DANG_KY SET ThoiGianMo = DATEADD(DAY, -20, SYSDATETIME()), ThoiGianDong = DATEADD(DAY, -10, SYSDATETIME()),
                   HanDieuChinh = DATEADD(DAY, -1, SYSDATETIME())
            WHERE KhoaApDung = 2024 AND MaHK = '20262'
            """);
        try
        {
            var kq = await csdl.DieuKhienDangKy().HuyDangKy(sv, maDK, null, guiYeuCau: true, lyDo: "x");
            Assert.Equal(LyDoTuChoi.NgoaiThoiGian, kq.LyDo);
            Assert.Equal(TrangThaiDangKy.DaDangKy, await csdl.TrangThai(maDK));
        }
        finally
        {
            // trả lại thời gian điều chỉnh cho bài kiểm thử còn lại trong lớp này
            await csdl.Exec("""
                UPDATE DOT_DANG_KY SET HanDieuChinh = DATEADD(DAY, 10, SYSDATETIME()), ThoiGianDong = DATEADD(HOUR, -1, SYSDATETIME())
                WHERE KhoaApDung = 2024 AND MaHK = '20262'
                """);
        }
    }
}
