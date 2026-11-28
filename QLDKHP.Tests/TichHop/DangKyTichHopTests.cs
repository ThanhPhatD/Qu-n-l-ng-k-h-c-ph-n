using QLDKHP.Web.Models;

namespace QLDKHP.Tests.TichHop;

/// <summary>
/// Đăng ký, hủy, duyệt hủy chạy qua lớp điều khiển + repository + thủ tục lưu trữ thật (sp_GiuChoVaDangKy, sp_HuyDangKy)
/// trên dữ liệu mẫu của DbInitializer: đợt khóa 2024 đang mở, lớp INF0456.20262.02 còn 1 chỗ, INF0611.20262.01 đã đầy…
/// </summary>
[Trait("Loai", "TichHop")]
public class DangKyTichHopTests(CsdlKiemThu csdl) : IClassFixture<CsdlKiemThu>
{
    [SkippableFact]
    public async Task LopConMotCho_NguoiThuHaiBaoLopDay_HuyThiTraCho()
    {
        csdl.BoQuaNeuKhongCoSql();
        var dk = csdl.DieuKhienDangKy();
        const string lop = "INF0456.20262.02";
        Assert.Equal(39, await csdl.SiSo(lop));

        var a = await dk.DangKy("2424802010011", lop, "127.0.0.1");
        Assert.True(a.ThanhCong, a.ChiTiet);
        Assert.Equal(40, await csdl.SiSo(lop));

        var b = await dk.DangKy("2424802010301", lop, "127.0.0.1");
        Assert.Equal(LyDoTuChoi.LopDay, b.LyDo);
        Assert.Equal(40, await csdl.SiSo(lop));

        var maDK = await csdl.MaDK("2424802010011", lop);
        var huy = await dk.HuyDangKy("2424802010011", maDK, "127.0.0.1", guiYeuCau: false, lyDo: null);
        Assert.True(huy.ThanhCong, huy.ChiTiet);
        Assert.Equal(TrangThaiDangKy.DaHuy, await csdl.TrangThai(maDK));
        Assert.Equal(39, await csdl.SiSo(lop));

        var c = await dk.DangKy("2424802010301", lop, "127.0.0.1");
        Assert.True(c.ThanhCong, c.ChiTiet);
    }

    [SkippableFact]
    public async Task NhieuYeuCauCungLuc_KhongVuotSiSoToiDa()
    {
        csdl.BoQuaNeuKhongCoSql();
        const string lop = "ENG0203.20262.01";
        await csdl.Exec("UPDATE LOP_HOC_PHAN SET SiSoToiThieu = 1, SiSoToiDa = SiSoHienTai + 2 WHERE MaLHP = @lop", new { lop });
        var truoc = await csdl.SiSo(lop);

        var sv = new[] { "2424802010011", "2424802010301", "2424802010282", "2424802010395" };
        var kq = await Task.WhenAll(sv.Select(m => csdl.DieuKhienDangKy().DangKy(m, lop, null)));

        Assert.Equal(2, kq.Count(k => k.ThanhCong));
        Assert.All(kq.Where(k => !k.ThanhCong), k => Assert.Equal(LyDoTuChoi.LopDay, k.LyDo));
        Assert.Equal(truoc + 2, await csdl.SiSo(lop));
    }

    [SkippableFact]
    public async Task CacTruongHopTuChoiTrenDuLieuMau()
    {
        csdl.BoQuaNeuKhongCoSql();
        var dk = csdl.DieuKhienDangKy();

        Assert.Equal(LyDoTuChoi.LopDay, (await dk.DangKy("2424802010282", "INF0611.20262.01", null)).LyDo);
        Assert.Equal(LyDoTuChoi.ChuaDatTienQuyet, (await dk.DangKy("2424802010282", "INF0702.20262.01", null)).LyDo);
        Assert.Equal(LyDoTuChoi.KhongHopLe, (await dk.DangKy("2424802010282", "KHONG.TON.TAI", null)).LyDo);

        Assert.True((await dk.DangKy("2424802010395", "INF0456.20262.01", null)).ThanhCong);
        Assert.Equal(LyDoTuChoi.TrungLich, (await dk.DangKy("2424802010395", "INF0512.20262.01", null)).LyDo);
        Assert.Equal(LyDoTuChoi.DaDangKy, (await dk.DangKy("2424802010395", "INF0456.20262.01", null)).LyDo);
    }

    [SkippableFact]
    public async Task DuyetVaTuChoiYeuCauHuyCuaDuLieuDemo()
    {
        csdl.BoQuaNeuKhongCoSql();
        var duyet = csdl.DieuKhienDuyetHuy();
        var dangCho = await csdl.DuyetHuyRepo().DangCho("20262", null);
        Assert.Equal(3, dangCho.Count);   // Dot1_DuLieuDemo.sql: 2 SV lớp D24CNTT04, 1 SV lớp D24CNTT05

        var lop04 = dangCho.Where(y => y.MaLopSH == "D24CNTT04").ToList();
        var lop05 = dangCho.Single(y => y.MaLopSH == "D24CNTT05");

        // gv03 cố vấn D24CNTT05, không duyệt được sinh viên D24CNTT04
        Assert.False((await duyet.Duyet(lop04[0].MaDK, "gv03", VaiTro.GiangVien, null)).ThanhCong);
        Assert.Equal(TrangThaiDangKy.ChoDuyetHuy, await csdl.TrangThai(lop04[0].MaDK));

        // gv01 duyệt: bản đăng ký bị hủy, lớp trả 1 chỗ, sinh viên nhận thông báo
        var siSoTruoc = await csdl.SiSo(lop04[0].MaLHP);
        var ok = await duyet.Duyet(lop04[0].MaDK, "gv01", VaiTro.GiangVien, null);
        Assert.True(ok.ThanhCong, ok.ThongDiep);
        Assert.Equal(TrangThaiDangKy.DaHuy, await csdl.TrangThai(lop04[0].MaDK));
        Assert.Equal(siSoTruoc - 1, await csdl.SiSo(lop04[0].MaLHP));
        Assert.Equal(1, await csdl.Scalar<int>("SELECT COUNT(*) FROM THONG_BAO WHERE TenDangNhap=@MaSV AND TieuDe LIKE N'%đã được duyệt%'", lop04[0]));

        // duyệt lại lần hai: không còn chờ duyệt
        Assert.False((await duyet.Duyet(lop04[0].MaDK, "gv01", VaiTro.GiangVien, null)).ThanhCong);

        // gv01 từ chối yêu cầu còn lại: sinh viên giữ lớp, sĩ số không đổi
        var siSo2 = await csdl.SiSo(lop04[1].MaLHP);
        Assert.True((await duyet.TuChoi(lop04[1].MaDK, "Cần giữ đủ tín chỉ", "gv01", VaiTro.GiangVien, null)).ThanhCong);
        Assert.Equal(TrangThaiDangKy.DaDangKy, await csdl.TrangThai(lop04[1].MaDK));
        Assert.Equal(siSo2, await csdl.SiSo(lop04[1].MaLHP));

        // Phòng Đào tạo duyệt được mọi lớp
        Assert.True((await duyet.Duyet(lop05.MaDK, "pdt01", VaiTro.ChuyenVien, null)).ThanhCong);
        Assert.Empty(await csdl.DuyetHuyRepo().DangCho("20262", null));
    }
}
