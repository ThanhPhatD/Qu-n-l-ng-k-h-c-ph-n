using NSubstitute;
using QLDKHP.Web.Models;

namespace QLDKHP.Tests;

/// <summary>UC04.2 – Hủy đăng ký (DieuKhienDangKy.HuyDangKy), gồm luồng 5a gửi yêu cầu hủy cho cố vấn duyệt.</summary>
public class HuyDangKyTests
{
    private readonly BoiCanhDangKy bc = new();

    /// <summary>Sinh viên có 4 lớp, tổng 15 tín chỉ (mức tối thiểu 14). Hủy lớp 4 tín chỉ còn 11 &lt; 14.</summary>
    private void BonLop()
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01", soTinChi: 4, thu: 2), 1);
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0512.20262.02", soTinChi: 4, thu: 3), 2);
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0611.20262.01", soTinChi: 4, thu: 4), 3);
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("POL0102.20262.02", soTinChi: 3, thu: 5), 4);
    }

    [Fact]
    public async Task TrongThoiGianDangKy_HuyNgayVaTraCho()
    {
        BonLop();
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV01", 1, "127.0.0.1", guiYeuCau: false, lyDo: null);
        Assert.True(kq.ThanhCong);
        await bc.DangKyRepo.Received(1).HuyDangKy(1, null, "127.0.0.1");
        await bc.DangKyRepo.DidNotReceiveWithAnyArgs().GuiYeuCauHuy(default, default!, default!);
    }

    [Fact]
    public async Task TrongThoiGianDangKy_DuoiMucToiThieuVanHuyTuDo()
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01", soTinChi: 3), 1);   // còn 0 tín chỉ sau hủy
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV01", 1, null, false, null);
        Assert.True(kq.ThanhCong);
        await bc.DangKyRepo.Received(1).HuyDangKy(1, null, null);
    }

    [Fact]
    public async Task BanDangKyKhongCon_KhongHopLe()
    {
        BonLop();
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV01", 999, null, false, null);
        Assert.Equal(LyDoTuChoi.KhongHopLe, kq.LyDo);
        await bc.DangKyRepo.DidNotReceiveWithAnyArgs().HuyDangKy(default, default, default);
    }

    [Fact]
    public async Task DangChoDuyetHuy_KhongHuyLanNua()
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01"), 1, TrangThaiDangKy.ChoDuyetHuy);
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV01", 1, null, false, null);
        Assert.Equal(LyDoTuChoi.KhongHopLe, kq.LyDo);
    }

    [Fact]
    public async Task KhongPhaiBanCuaMinh_KhongHuyDuoc()
    {
        BonLop();
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV_KHAC", 1, null, false, null);
        Assert.False(kq.ThanhCong);
        await bc.DangKyRepo.DidNotReceiveWithAnyArgs().HuyDangKy(default, default, default);
    }

    [Fact]
    public async Task HetHanDieuChinh_NgoaiThoiGian()
    {
        BonLop();
        bc.Dot = BoiCanhDangKy.TaoDot(HetHan: true);
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV01", 1, null, false, null);
        Assert.Equal(LyDoTuChoi.NgoaiThoiGian, kq.LyDo);
    }

    [Theory]
    [InlineData(TrangThaiLHP.DaChot)]
    [InlineData(TrangThaiLHP.DangGiangDay)]
    [InlineData(TrangThaiLHP.DaKetThuc)]
    public async Task LopDaChotDanhSach_KhongTuHuy(string trangThai)
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01", trangThai: trangThai), 1);
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV01", 1, null, false, null);
        Assert.Equal(LyDoTuChoi.KhongHopLe, kq.LyDo);
        await bc.DangKyRepo.DidNotReceiveWithAnyArgs().HuyDangKy(default, default, default);
    }

    [Fact]
    public async Task DieuChinh_DuoiToiThieu_KhongGuiYeuCau_TuChoiVaGoiYGuiCoVan()
    {
        BonLop();
        bc.Dot = BoiCanhDangKy.TaoDot(DieuChinh: true);
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV01", 1, null, guiYeuCau: false, lyDo: null);
        Assert.Equal(LyDoTuChoi.VuotTinChi, kq.LyDo);
        Assert.Contains("11", kq.ChiTiet);
        await bc.DangKyRepo.DidNotReceiveWithAnyArgs().HuyDangKy(default, default, default);
        await bc.DangKyRepo.DidNotReceiveWithAnyArgs().GuiYeuCauHuy(default, default!, default!);
    }

    [Fact]
    public async Task DieuChinh_DuoiToiThieu_GuiYeuCau_ChuyenChoDuyetHuyChuaTraCho()
    {
        BonLop();
        bc.Dot = BoiCanhDangKy.TaoDot(DieuChinh: true);
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV01", 1, null, guiYeuCau: true, lyDo: "Đi làm buổi tối");
        Assert.True(kq.ThanhCong);
        await bc.DangKyRepo.Received(1).GuiYeuCauHuy(1, "SV01", "Đi làm buổi tối");
        await bc.DangKyRepo.DidNotReceiveWithAnyArgs().HuyDangKy(default, default, default);
    }

    [Fact]
    public async Task DieuChinh_GuiYeuCauKhongCoLyDo_DungLyDoMacDinh()
    {
        BonLop();
        bc.Dot = BoiCanhDangKy.TaoDot(DieuChinh: true);
        await bc.TaoDieuKhien().HuyDangKy("SV01", 1, null, guiYeuCau: true, lyDo: "  ");
        await bc.DangKyRepo.Received(1).GuiYeuCauHuy(1, "SV01", Arg.Is<string>(s => s.Contains("tối thiểu")));
    }

    [Fact]
    public async Task DieuChinh_ConDuTinChi_HuyNgay()
    {
        BonLop();
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("ENG0203.20262.01", soTinChi: 3, thu: 6), 5);   // tổng 18, hủy 4 còn 14
        bc.Dot = BoiCanhDangKy.TaoDot(DieuChinh: true);
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV01", 1, null, false, null);
        Assert.True(kq.ThanhCong);
        await bc.DangKyRepo.Received(1).HuyDangKy(1, null, null);
    }

    [Fact]
    public async Task ThuTucHuyBaoDaHuyTruocDo_KhongHopLe()
    {
        BonLop();
        bc.KetQuaHuy = 1;
        var kq = await bc.TaoDieuKhien().HuyDangKy("SV01", 1, null, false, null);
        Assert.Equal(LyDoTuChoi.KhongHopLe, kq.LyDo);
    }
}
