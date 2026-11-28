using NSubstitute;
using QLDKHP.Web.Models;

namespace QLDKHP.Tests;

/// <summary>UC04.1 – Đăng ký lớp học phần (DieuKhienDangKy.DangKy): từng ngoại lệ của Bảng 4.4 / Hình 3.4.</summary>
public class DangKyTests
{
    private readonly BoiCanhDangKy bc = new();

    [Fact]
    public async Task HopLe_GiuChoVaBaoThanhCong()
    {
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20262.01"));
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.01", "127.0.0.1");

        Assert.True(kq.ThanhCong);
        Assert.Null(kq.LyDo);
        await bc.DangKyRepo.Received(1).GiuChoVaDangKy("SV01", "INF0456.20262.01", "127.0.0.1");
    }

    [Fact]
    public async Task LopKhongTonTai_KhongHopLe()
    {
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "KHONG.CO", null);
        Assert.Equal(LyDoTuChoi.KhongHopLe, kq.LyDo);
        await bc.DangKyRepo.DidNotReceiveWithAnyArgs().GiuChoVaDangKy(default!, default!, default);
    }

    [Fact]
    public async Task ChuaCoDot_NgoaiThoiGian()
    {
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20262.01"));
        bc.Dot = null!;
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.01", null);
        Assert.Equal(LyDoTuChoi.NgoaiThoiGian, kq.LyDo);
    }

    [Fact]
    public async Task DotDaDong_NgoaiThoiGian()
    {
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20262.01"));
        bc.Dot = BoiCanhDangKy.TaoDot(DieuChinh: true);   // đã qua giờ đóng, đang điều chỉnh: không đăng ký mới
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.01", null);
        Assert.Equal(LyDoTuChoi.NgoaiThoiGian, kq.LyDo);
        await bc.DangKyRepo.DidNotReceiveWithAnyArgs().GiuChoVaDangKy(default!, default!, default);
    }

    [Fact]
    public async Task DotKhacHocKyCuaLop_NgoaiThoiGian()
    {
        var lop = bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20261.01"));
        lop.MaHK = "20261";
        var kq = await bc.TaoDieuKhien().DangKy("SV01", lop.MaLHP, null);
        Assert.Equal(LyDoTuChoi.NgoaiThoiGian, kq.LyDo);
    }

    [Fact]
    public async Task DotChuaMoChoKhoaKhac_NgoaiThoiGian()
    {
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20262.01"));
        bc.Dot.KhoaApDung = 2025;
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.01", null);
        Assert.Equal(LyDoTuChoi.NgoaiThoiGian, kq.LyDo);
    }

    [Fact]
    public async Task TaiKhoanBiKhoaDangKy_TuChoi()
    {
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20262.01"));
        bc.SinhVien.BiKhoaDangKy = true;
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.01", null);
        Assert.Equal(LyDoTuChoi.TaiKhoanBiKhoa, kq.LyDo);
    }

    [Fact]
    public async Task DaDangKyChinhLopNay_TuChoi()
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01"), 1);
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.01", null);
        Assert.Equal(LyDoTuChoi.DaDangKy, kq.LyDo);
    }

    [Fact]
    public async Task DaCoLopKhacCungHocPhan_TuChoiTheoBR3()
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01", thu: 2), 1);
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20262.02", thu: 4));
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.02", null);
        Assert.Equal(LyDoTuChoi.DaCoLopCungHP, kq.LyDo);
        Assert.Contains("INF0456.20262.01", kq.ChiTiet);
    }

    [Fact]
    public async Task ChuaHocMonTienQuyet_TuChoi()
    {
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0702.20262.01"));
        bc.DieuKien.Add(new DieuKienHocPhan { MaHP = "INF0702", MaHPDieuKien = "INF0512", TenHPDieuKien = "Lập trình Web", LoaiDieuKien = "TIEN_QUYET" });
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0702.20262.01", null);
        Assert.Equal(LyDoTuChoi.ChuaDatTienQuyet, kq.LyDo);
        Assert.Contains("Lập trình Web", kq.ChiTiet);
    }

    [Theory]
    [InlineData("TIEN_QUYET", 4.0, true, 6.8, true)]    // đạt và đủ điểm
    [InlineData("TIEN_QUYET", 7.0, true, 6.8, false)]   // đạt nhưng dưới điểm tối thiểu
    [InlineData("TIEN_QUYET", null, false, 3.0, false)] // đã học nhưng chưa đạt
    [InlineData("HOC_TRUOC", null, false, 3.0, true)]   // học trước: chỉ cần đã học
    public async Task DieuKienHocPhan_XetTheoLoaiVaDiem(string loai, double? diemToiThieu, bool daDat, double diem, bool duocDangKy)
    {
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20262.01"));
        bc.DieuKien.Add(new DieuKienHocPhan { MaHP = "INF0456", MaHPDieuKien = "INF0234", TenHPDieuKien = "CTDL", LoaiDieuKien = loai, DiemToiThieu = (decimal?)diemToiThieu });
        bc.KetQua.Add(new KetQuaHocTap { MaHP = "INF0234", DaDat = daDat, DiemTongKet = (decimal)diem });
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.01", null);
        Assert.Equal(duocDangKy, kq.ThanhCong);
        if (!duocDangKy) Assert.Equal(LyDoTuChoi.ChuaDatTienQuyet, kq.LyDo);
    }

    [Fact]
    public async Task TrungLichVoiLopDaDangKy_TuChoi()
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01", thu: 2, tiet: 1, soTiet: 4), 1);
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0512.20262.01", thu: 2, tiet: 3, soTiet: 3));
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0512.20262.01", null);
        Assert.Equal(LyDoTuChoi.TrungLich, kq.LyDo);
        Assert.Contains("INF0456.20262.01", kq.ChiTiet);
    }

    [Fact]
    public async Task CungThuKhacTiet_KhongTrungLich()
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01", thu: 2, tiet: 1, soTiet: 4), 1);
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0512.20262.01", thu: 2, tiet: 5, soTiet: 3));
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0512.20262.01", null);
        Assert.True(kq.ThanhCong);
    }

    [Theory]
    [InlineData(22, 3, true)]    // đúng 25 tín chỉ: vẫn được
    [InlineData(23, 3, false)]   // 26 > 25: vượt
    public async Task GioiHanTinChiToiDa(int daCo, byte them, bool duoc)
    {
        // các lớp đã đăng ký xếp ở thứ khác nhau để không trùng lịch
        var conLai = daCo; byte thu = 3; var i = 0;
        while (conLai > 0)
        {
            var tc = (byte)Math.Min(4, conLai);
            bc.ThemDaDangKy(BoiCanhDangKy.TaoLop($"HP{i}.20262.01", soTinChi: tc, thu: thu, tiet: (byte)(1 + 5 * (i % 3)), soTiet: 2), i + 1);
            conLai -= tc; i++; if (i % 3 == 0) thu++;
        }
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20262.01", soTinChi: them, thu: 2));
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.01", null);
        Assert.Equal(duoc, kq.ThanhCong);
        if (!duoc) Assert.Equal(LyDoTuChoi.VuotTinChi, kq.LyDo);
    }

    [Theory]
    [InlineData(1, LyDoTuChoi.LopDay)]
    [InlineData(2, LyDoTuChoi.DaDangKy)]
    public async Task ThuTucGiuChoTuChoi_TraVeLyDoTuongUng(int ma, LyDoTuChoi lyDo)
    {
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0611.20262.01"));
        bc.KetQuaGiuCho = ma;
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0611.20262.01", null);
        Assert.False(kq.ThanhCong);
        Assert.Equal(lyDo, kq.LyDo);
    }

    [Fact]
    public async Task KiemTraTheoThuTu_KhoaTaiKhoanTruocTrungLich()
    {
        bc.SinhVien.BiKhoaDangKy = true;
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01", thu: 2), 1);
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0512.20262.01", thu: 2));
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0512.20262.01", null);
        Assert.Equal(LyDoTuChoi.TaiKhoanBiKhoa, kq.LyDo);
    }

    [Fact]
    public async Task ChuyenLop_GiuChoLopMoiRoiMoiTraLopCu()
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01", thu: 2), 11);
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20262.02", thu: 2));   // trùng giờ với chính lớp cũ: không tính là trùng
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.02", null, maLHPCu: "INF0456.20262.01");

        Assert.True(kq.ThanhCong, kq.ChiTiet);
        Received.InOrder(() =>
        {
            bc.DangKyRepo.GiuChoVaDangKy("SV01", "INF0456.20262.02", null);
            bc.DangKyRepo.HuyDangKy(11, Arg.Any<string?>(), Arg.Is<string?>(x => x == null));
        });
    }

    [Fact]
    public async Task ChuyenLop_LopMoiHetCho_GiuNguyenLopCu()
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01", thu: 2), 11);
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0456.20262.02", thu: 4));
        bc.KetQuaGiuCho = 1;
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0456.20262.02", null, maLHPCu: "INF0456.20262.01");
        Assert.Equal(LyDoTuChoi.LopDay, kq.LyDo);
        await bc.DangKyRepo.DidNotReceiveWithAnyArgs().HuyDangKy(default, default, default);
    }

    [Fact]
    public async Task ChuyenLop_KhacHocPhan_KhongHopLe()
    {
        bc.ThemDaDangKy(BoiCanhDangKy.TaoLop("INF0456.20262.01", thu: 2), 11);
        bc.ThemLop(BoiCanhDangKy.TaoLop("INF0512.20262.02", thu: 5));
        var kq = await bc.TaoDieuKhien().DangKy("SV01", "INF0512.20262.02", null, maLHPCu: "INF0456.20262.01");
        Assert.Equal(LyDoTuChoi.KhongHopLe, kq.LyDo);
    }
}
