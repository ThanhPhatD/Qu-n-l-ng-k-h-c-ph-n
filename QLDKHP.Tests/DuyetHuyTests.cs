using NSubstitute;
using QLDKHP.Web.Data;
using QLDKHP.Web.Models;
using QLDKHP.Web.Services;

namespace QLDKHP.Tests;

/// <summary>UC08 – Duyệt / từ chối yêu cầu hủy đăng ký (DieuKhienDuyetHuy).</summary>
public class DuyetHuyTests
{
    private readonly IDuyetHuyRepository repo = Substitute.For<IDuyetHuyRepository>();
    private readonly IDangKyRepository dkRepo = Substitute.For<IDangKyRepository>();
    private readonly IDanhMucRepository danhMuc = Substitute.For<IDanhMucRepository>();
    private readonly DieuKhienDuyetHuy dk;

    private static YeuCauHuy YeuCau(long maDK, string lopSH) => new()
    {
        MaDK = maDK, MaSV = "SV" + maDK, HoTenSV = "Sinh viên " + maDK, MaLopSH = lopSH, KhoaHoc = 2024,
        MaLHP = "INF0456.20262.01", MaHP = "INF0456", TenHP = "Phân tích, thiết kế hướng đối tượng", SoTinChi = 3,
        TrangThaiLop = TrangThaiLHP.DangMo, LyDoHuy = "Đi làm buổi tối", TongTinChi = 12, TinChiToiThieu = 14,
    };

    public DuyetHuyTests()
    {
        danhMuc.HocKyHienTai().Returns("20262");
        repo.LopCoVan("gv01").Returns(new List<string> { "D24CNTT04" });
        repo.LopCoVan("gv02").Returns(new List<string>());
        repo.Lay(1, "20262").Returns(YeuCau(1, "D24CNTT04"));
        repo.Lay(2, "20262").Returns(YeuCau(2, "D24CNTT05"));
        repo.Lay(99, "20262").Returns((YeuCauHuy?)null);
        repo.TuChoi(Arg.Any<long>()).Returns(1);
        dkRepo.HuyDangKy(default, default, default).ReturnsForAnyArgs(0);
        dk = new DieuKhienDuyetHuy(repo, dkRepo, danhMuc);
    }

    [Fact]
    public async Task PhamVi_TheoVaiTro()
    {
        Assert.Null(await dk.PhamVi("pdt01", VaiTro.ChuyenVien));
        Assert.Null(await dk.PhamVi("admin", VaiTro.QuanTri));
        Assert.Equal(new[] { "D24CNTT04" }, await dk.PhamVi("gv01", VaiTro.GiangVien));
        Assert.Empty((await dk.PhamVi("SV01", VaiTro.SinhVien))!);
    }

    [Fact]
    public async Task SinhVienKhongMoDuocTrangDuyet()
    {
        Assert.Null(await dk.NapTrang("SV01", VaiTro.SinhVien));
        Assert.Null(await dk.NapTrang("gv02", VaiTro.GiangVien));   // giảng viên không cố vấn lớp nào
    }

    [Fact]
    public async Task CoVanDuyetSinhVienLopMinh_HuyTraChoGhiNhatKyVaBaoSinhVien()
    {
        var kq = await dk.Duyet(1, "gv01", VaiTro.GiangVien, "127.0.0.1");

        Assert.True(kq.ThanhCong, kq.ThongDiep);
        await dkRepo.Received(1).HuyDangKy(1, Arg.Is<string>(s => s.StartsWith("Đã duyệt hủy")), "127.0.0.1");
        await danhMuc.Received(1).GhiNhatKy("gv01", "DUYET_HUY", "SV1:INF0456.20262.01", "127.0.0.1");
        await danhMuc.Received(1).GuiThongBao(Arg.Is<IEnumerable<string>>(n => n.Single() == "SV1"),
            Arg.Is<string>(t => t.Contains("đã được duyệt")), Arg.Is<string>(nd => nd.Contains("9")));   // 12 - 3 tín chỉ
    }

    [Fact]
    public async Task CoVanKhongDuyetDuocSinhVienLopKhac()
    {
        var kq = await dk.Duyet(2, "gv01", VaiTro.GiangVien, null);
        Assert.False(kq.ThanhCong);
        Assert.Contains("không thuộc lớp", kq.ThongDiep);
        await dkRepo.DidNotReceiveWithAnyArgs().HuyDangKy(default, default, default);
    }

    [Fact]
    public async Task PhongDaoTaoDuyetDuocMoiLop()
    {
        var kq = await dk.Duyet(2, "pdt01", VaiTro.ChuyenVien, null);
        Assert.True(kq.ThanhCong);
        await dkRepo.Received(1).HuyDangKy(2, Arg.Any<string?>(), Arg.Is<string?>(x => x == null));
    }

    [Theory]
    [InlineData("gv02", VaiTro.GiangVien)]
    [InlineData("SV01", VaiTro.SinhVien)]
    public async Task KhongCoQuyenDuyet(string nguoi, string vaiTro)
    {
        var kq = await dk.Duyet(1, nguoi, vaiTro, null);
        Assert.False(kq.ThanhCong);
        Assert.Contains("không có quyền", kq.ThongDiep);
        await dkRepo.DidNotReceiveWithAnyArgs().HuyDangKy(default, default, default);
    }

    [Fact]
    public async Task YeuCauDaDuocXuLy_KhongDuyetLai()
    {
        var kq = await dk.Duyet(99, "pdt01", VaiTro.ChuyenVien, null);
        Assert.False(kq.ThanhCong);
        await dkRepo.DidNotReceiveWithAnyArgs().HuyDangKy(default, default, default);
    }

    [Fact]
    public async Task ThuTucHuyThatBai_KhongGuiThongBao()
    {
        dkRepo.HuyDangKy(default, default, default).ReturnsForAnyArgs(1);
        var kq = await dk.Duyet(1, "gv01", VaiTro.GiangVien, null);
        Assert.False(kq.ThanhCong);
        await danhMuc.DidNotReceiveWithAnyArgs().GuiThongBao(default!, default!, default!);
        await danhMuc.DidNotReceiveWithAnyArgs().GhiNhatKy(default!, default!, default!, default);
    }

    [Fact]
    public async Task LyDoDuyetDaiCatCon200KyTu()
    {
        var yc = YeuCau(3, "D24CNTT04");
        yc.LyDoHuy = new string('x', 400);
        repo.Lay(3, "20262").Returns(yc);
        await dk.Duyet(3, "pdt01", VaiTro.ChuyenVien, null);
        await dkRepo.Received(1).HuyDangKy(3, Arg.Is<string>(s => s.Length == 200), Arg.Is<string?>(x => x == null));
    }

    [Fact]
    public async Task TuChoi_SinhVienGiuLopVaNhanLyDo()
    {
        var kq = await dk.TuChoi(1, "  Chưa đủ lý do  ", "gv01", VaiTro.GiangVien, null);
        Assert.True(kq.ThanhCong);
        await repo.Received(1).TuChoi(1);
        await dkRepo.DidNotReceiveWithAnyArgs().HuyDangKy(default, default, default);
        await danhMuc.Received(1).GhiNhatKy("gv01", "TU_CHOI_HUY", "SV1:INF0456.20262.01", null);
        await danhMuc.Received(1).GuiThongBao(Arg.Any<IEnumerable<string>>(), Arg.Any<string>(),
            Arg.Is<string>(nd => nd.EndsWith("Lý do: Chưa đủ lý do")));
    }

    [Fact]
    public async Task TuChoi_LyDoQua300KyTu()
    {
        var kq = await dk.TuChoi(1, new string('a', 301), "gv01", VaiTro.GiangVien, null);
        Assert.False(kq.ThanhCong);
        await repo.DidNotReceiveWithAnyArgs().TuChoi(default);
    }

    [Fact]
    public async Task TuChoi_NgoaiPhamVi()
    {
        var kq = await dk.TuChoi(2, null, "gv01", VaiTro.GiangVien, null);
        Assert.False(kq.ThanhCong);
        await repo.DidNotReceiveWithAnyArgs().TuChoi(default);
    }

    [Fact]
    public async Task TuChoi_YeuCauVuaDuocNguoiKhacXuLy()
    {
        repo.TuChoi(1).Returns(0);
        var kq = await dk.TuChoi(1, null, "gv01", VaiTro.GiangVien, null);
        Assert.False(kq.ThanhCong);
        await danhMuc.DidNotReceiveWithAnyArgs().GuiThongBao(default!, default!, default!);
    }
}
