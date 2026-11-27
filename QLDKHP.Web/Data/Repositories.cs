using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Data;

// Tầng truy cập dữ liệu (Hình 4.1): chỉ tầng này viết câu lệnh SQL.

public interface IDbConnectionFactory
{
    SqlConnection Tao();
}

public class SqlConnectionFactory(IConfiguration cfg) : IDbConnectionFactory
{
    private readonly string _cs = cfg.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Thiếu chuỗi kết nối 'Default' trong appsettings.json");

    public SqlConnection Tao() => new(_cs);
}

public class DangKyCuaSV
{
    public long MaDK { get; set; }
    public string TrangThai { get; set; } = "";
    public DateTime ThoiDiemDangKy { get; set; }
    public LopHocPhan Lop { get; set; } = new();
}

public class SinhVienTrongLop
{
    public string MaSV { get; set; } = "";
    public string HoTen { get; set; } = "";
    public string MaLopSH { get; set; } = "";
    public DateTime ThoiDiemDangKy { get; set; }
    public string TrangThai { get; set; } = "";
}

public class HocPhanTrongCTDT : HocPhan
{
    public bool BatBuoc { get; set; }
    public byte? HocKyGoiY { get; set; }
}

// ======================================================================== Lớp học phần
public interface ILopHocPhanRepository
{
    Task<List<LopHocPhan>> DanhSachTheoHocKy(string maHK);
    Task<List<LopHocPhan>> DanhSachDangMo(string maHP, string maHK);
    Task<LopHocPhan?> Lay(string maLHP);
    Task<List<LopHocPhan>> LopCuaGiangVien(string maGV, string maHK);
    Task<string> SinhMaLop(string maHP, string maHK);
    Task TaoLop(LopHocPhan lop, IEnumerable<LichHoc> lich);
    Task<int> DoiTrangThai(string maLHP, string[] tuTrangThai, string trangThaiMoi);
    Task<List<string>> HuyLop(string maLHP, string lyDo);
    Task<List<string>> GhepLop(string maNguon, string maDich);
}

public class LopHocPhanRepository(IDbConnectionFactory db) : ILopHocPhanRepository
{
    private const string SelectLop = """
        SELECT l.MaLHP, l.MaHP, hp.TenHP, hp.SoTinChi, hp.MaKhoa, l.MaHK, l.MaGV, nd.HoTen AS TenGV,
               l.SiSoToiDa, l.SiSoToiThieu, l.SiSoHienTai, l.TrangThai, l.GhiChu, l.MaLHPGhepVao
        FROM LOP_HOC_PHAN l
        JOIN HOC_PHAN hp ON hp.MaHP = l.MaHP
        LEFT JOIN NGUOI_DUNG nd ON nd.TenDangNhap = l.MaGV
        """;

    private static async Task<List<LopHocPhan>> KemLich(SqlConnection c, List<LopHocPhan> ds)
    {
        if (ds.Count == 0) return ds;
        var lich = (await c.QueryAsync<LichHoc>(
            "SELECT * FROM LICH_HOC WHERE MaLHP IN @ma ORDER BY Thu, TietBatDau",
            new { ma = ds.Select(l => l.MaLHP).ToArray() })).ToLookup(l => l.MaLHP);
        foreach (var l in ds) l.Lich = lich[l.MaLHP].ToList();
        return ds;
    }

    public async Task<List<LopHocPhan>> DanhSachTheoHocKy(string maHK)
    {
        using var c = db.Tao();
        var ds = (await c.QueryAsync<LopHocPhan>(SelectLop + " WHERE l.MaHK = @maHK ORDER BY l.MaHP, l.MaLHP", new { maHK })).ToList();
        return await KemLich(c, ds);
    }

    /// <summary>LopHocPhan.dsLopDangMo(maHP, maHK) – CN-05.</summary>
    public async Task<List<LopHocPhan>> DanhSachDangMo(string maHP, string maHK)
    {
        using var c = db.Tao();
        var ds = (await c.QueryAsync<LopHocPhan>(SelectLop +
            " WHERE l.MaHP = @maHP AND l.MaHK = @maHK AND l.TrangThai = 'DANG_MO' ORDER BY l.MaLHP", new { maHP, maHK })).ToList();
        return await KemLich(c, ds);
    }

    public async Task<LopHocPhan?> Lay(string maLHP)
    {
        using var c = db.Tao();
        var ds = (await c.QueryAsync<LopHocPhan>(SelectLop + " WHERE l.MaLHP = @maLHP", new { maLHP })).ToList();
        return (await KemLich(c, ds)).FirstOrDefault();
    }

    public async Task<List<LopHocPhan>> LopCuaGiangVien(string maGV, string maHK)
    {
        using var c = db.Tao();
        var ds = (await c.QueryAsync<LopHocPhan>(SelectLop +
            " WHERE l.MaGV = @maGV AND l.MaHK = @maHK AND l.TrangThai NOT IN ('DA_HUY','DA_GHEP') ORDER BY l.MaLHP",
            new { maGV, maHK })).ToList();
        return await KemLich(c, ds);
    }

    /// <summary>LopHocPhan.sinhMaLop(): mã HP + mã HK + số thứ tự.</summary>
    public async Task<string> SinhMaLop(string maHP, string maHK)
    {
        using var c = db.Tao();
        var daCo = (await c.QueryAsync<string>("SELECT MaLHP FROM LOP_HOC_PHAN WHERE MaHP=@maHP AND MaHK=@maHK", new { maHP, maHK })).ToHashSet();
        for (var i = 1; ; i++)
        {
            var ma = $"{maHP}.{maHK}.{i:00}";
            if (!daCo.Contains(ma)) return ma;
        }
    }

    public async Task TaoLop(LopHocPhan lop, IEnumerable<LichHoc> lich)
    {
        using var c = db.Tao();
        await c.OpenAsync();
        using var tx = c.BeginTransaction();
        await c.ExecuteAsync("""
            INSERT INTO LOP_HOC_PHAN (MaLHP, MaHP, MaHK, MaGV, SiSoToiDa, SiSoToiThieu, TrangThai, GhiChu)
            VALUES (@MaLHP, @MaHP, @MaHK, @MaGV, @SiSoToiDa, @SiSoToiThieu, 'CHO_CONG_BO', @GhiChu)
            """, lop, tx);
        foreach (var l in lich)
        {
            l.MaLHP = lop.MaLHP;
            await c.ExecuteAsync("""
                INSERT INTO LICH_HOC (MaLHP, MaPhong, Thu, TietBatDau, SoTiet, TuanBatDau, TuanKetThuc)
                VALUES (@MaLHP, @MaPhong, @Thu, @TietBatDau, @SoTiet, @TuanBatDau, @TuanKetThuc)
                """, l, tx);
        }
        tx.Commit();
    }

    public async Task<int> DoiTrangThai(string maLHP, string[] tuTrangThai, string trangThaiMoi)
    {
        using var c = db.Tao();
        return await c.ExecuteAsync(
            "UPDATE LOP_HOC_PHAN SET TrangThai = @moi WHERE MaLHP = @maLHP AND TrangThai IN @tu",
            new { maLHP, tu = tuTrangThai, moi = trangThaiMoi });
    }

    /// <summary>LopHocPhan.huy(): hủy các đăng ký còn hiệu lực, trả về MSSV bị ảnh hưởng.</summary>
    public async Task<List<string>> HuyLop(string maLHP, string lyDo)
    {
        using var c = db.Tao();
        await c.OpenAsync();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        var sv = (await c.QueryAsync<string>(
            "SELECT MaSV FROM DANG_KY WHERE MaLHP=@maLHP AND TrangThai <> 'DA_HUY'", new { maLHP }, tx)).ToList();
        await c.ExecuteAsync("""
            UPDATE DANG_KY SET TrangThai='DA_HUY', ThoiDiemHuy=SYSDATETIME(), LyDoHuy=@lyDo
            WHERE MaLHP=@maLHP AND TrangThai <> 'DA_HUY'
            """, new { maLHP, lyDo }, tx);
        await c.ExecuteAsync("UPDATE LOP_HOC_PHAN SET SiSoHienTai=0, TrangThai='DA_HUY' WHERE MaLHP=@maLHP", new { maLHP }, tx);
        tx.Commit();
        return sv;
    }

    /// <summary>LopHocPhan.ghepVao(lopDich): chuyển hết hoặc không chuyển ai (UC10.2 – yêu cầu khác).</summary>
    public async Task<List<string>> GhepLop(string maNguon, string maDich)
    {
        using var c = db.Tao();
        await c.OpenAsync();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        var sv = (await c.QueryAsync<string>(
            "SELECT MaSV FROM DANG_KY WHERE MaLHP=@maNguon AND TrangThai <> 'DA_HUY'", new { maNguon }, tx)).ToList();
        var n = sv.Count;
        var tang = await c.ExecuteAsync("""
            UPDATE LOP_HOC_PHAN SET SiSoHienTai = SiSoHienTai + @n
            WHERE MaLHP=@maDich AND SiSoHienTai + @n <= SiSoToiDa
            """, new { maDich, n }, tx);
        if (tang == 0) { tx.Rollback(); throw new InvalidOperationException("Lớp đích không còn đủ chỗ."); }
        try
        {
            await c.ExecuteAsync("UPDATE DANG_KY SET MaLHP=@maDich WHERE MaLHP=@maNguon AND TrangThai <> 'DA_HUY'", new { maNguon, maDich }, tx);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            tx.Rollback();
            throw new InvalidOperationException("Có sinh viên đang có đăng ký ở cả hai lớp (vi phạm BR3); cần xử lý trước khi ghép.");
        }
        await c.ExecuteAsync("""
            UPDATE LOP_HOC_PHAN SET SiSoHienTai=0, TrangThai='DA_GHEP', MaLHPGhepVao=@maDich WHERE MaLHP=@maNguon
            """, new { maNguon, maDich }, tx);
        tx.Commit();
        return sv;
    }
}

// ======================================================================== Đăng ký
public interface IDangKyRepository
{
    Task<int> GiuChoVaDangKy(string maSV, string maLHP, string? ip);
    Task<int> HuyDangKy(long maDK, string? lyDo, string? ip);
    Task<int> GuiYeuCauHuy(long maDK, string maSV, string lyDo);
    Task<List<DangKyCuaSV>> CuaSinhVien(string maSV, string maHK);
    Task<List<SinhVienTrongLop>> DanhSachLop(string maLHP);
}

public class DangKyRepository(IDbConnectionFactory db) : IDangKyRepository
{
    private static async Task<int> GoiThuTuc(SqlConnection c, string ten, DynamicParameters p)
    {
        p.Add("@ret", dbType: DbType.Int32, direction: ParameterDirection.ReturnValue);
        await c.ExecuteAsync(ten, p, commandType: CommandType.StoredProcedure);
        return p.Get<int>("@ret");
    }

    /// <summary>ILopHocPhanRepository.giuCho + tạo DangKy trong một giao dịch: sp_GiuChoVaDangKy (mục 4.3.5).
    /// Trả về 0 = thành công, 1 = lớp đầy hoặc không còn mở, 2 = đã có đăng ký còn hiệu lực.</summary>
    public async Task<int> GiuChoVaDangKy(string maSV, string maLHP, string? ip)
    {
        using var c = db.Tao();
        var p = new DynamicParameters(new { MaSV = maSV, MaLHP = maLHP, DiaChiIP = ip });
        return await GoiThuTuc(c, "sp_GiuChoVaDangKy", p);
    }

    /// <summary>sp_HuyDangKy: đổi trạng thái và trả chỗ cho lớp (traCho).</summary>
    public async Task<int> HuyDangKy(long maDK, string? lyDo, string? ip)
    {
        using var c = db.Tao();
        var p = new DynamicParameters(new { MaDK = maDK, LyDo = lyDo, DiaChiIP = ip });
        return await GoiThuTuc(c, "sp_HuyDangKy", p);
    }

    /// <summary>UC04.2 luồng 5a: chuyển sang "Chờ duyệt hủy", chưa trả chỗ.</summary>
    public async Task<int> GuiYeuCauHuy(long maDK, string maSV, string lyDo)
    {
        using var c = db.Tao();
        return await c.ExecuteAsync("""
            UPDATE DANG_KY SET TrangThai='CHO_DUYET_HUY', LyDoHuy=@lyDo
            WHERE MaDK=@maDK AND MaSV=@maSV AND TrangThai='DA_DANG_KY'
            """, new { maDK, maSV, lyDo });
    }

    /// <summary>DangKy.timTheoSinhVien(maSV, maHK): các bản đăng ký còn hiệu lực kèm lớp và lịch.</summary>
    public async Task<List<DangKyCuaSV>> CuaSinhVien(string maSV, string maHK)
    {
        using var c = db.Tao();
        var rows = (await c.QueryAsync<DangKyCuaSV, LopHocPhan, DangKyCuaSV>("""
            SELECT dk.MaDK, dk.TrangThai, dk.ThoiDiemDangKy,
                   l.MaLHP, l.MaHP, hp.TenHP, hp.SoTinChi, hp.MaKhoa, l.MaHK, l.MaGV, nd.HoTen AS TenGV,
                   l.SiSoToiDa, l.SiSoToiThieu, l.SiSoHienTai, l.TrangThai, l.GhiChu, l.MaLHPGhepVao
            FROM DANG_KY dk
            JOIN LOP_HOC_PHAN l ON l.MaLHP = dk.MaLHP
            JOIN HOC_PHAN hp ON hp.MaHP = l.MaHP
            LEFT JOIN NGUOI_DUNG nd ON nd.TenDangNhap = l.MaGV
            WHERE dk.MaSV = @maSV AND l.MaHK = @maHK AND dk.TrangThai <> 'DA_HUY'
            ORDER BY dk.ThoiDiemDangKy
            """, (dk, lop) => { dk.Lop = lop; return dk; }, new { maSV, maHK }, splitOn: "MaLHP")).ToList();
        if (rows.Count > 0)
        {
            var lich = (await c.QueryAsync<LichHoc>("SELECT * FROM LICH_HOC WHERE MaLHP IN @ma",
                new { ma = rows.Select(r => r.Lop.MaLHP).ToArray() })).ToLookup(l => l.MaLHP);
            foreach (var r in rows) r.Lop.Lich = lich[r.Lop.MaLHP].ToList();
        }
        return rows;
    }

    public async Task<List<SinhVienTrongLop>> DanhSachLop(string maLHP)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<SinhVienTrongLop>("""
            SELECT sv.MaSV, nd.HoTen, sv.MaLopSH, dk.ThoiDiemDangKy, dk.TrangThai
            FROM DANG_KY dk
            JOIN SINH_VIEN sv ON sv.MaSV = dk.MaSV
            JOIN NGUOI_DUNG nd ON nd.TenDangNhap = sv.MaSV
            WHERE dk.MaLHP = @maLHP AND dk.TrangThai <> 'DA_HUY'
            ORDER BY nd.HoTen
            """, new { maLHP })).ToList();
    }
}

// ======================================================================== Danh mục, thông báo, nhật ký
public interface IDanhMucRepository
{
    Task<NguoiDung?> NguoiDung(string tenDangNhap);
    Task<SinhVien?> SinhVien(string maSV);
    Task<string?> HocKyHienTai();
    Task<DotDangKy?> DotCuaKhoa(short khoaHoc);
    Task<List<DotDangKy>> CacDot(string maHK);
    Task<int> DoiTrangThaiDot(int maDot, string trangThai);
    Task<List<HocPhanTrongCTDT>> HocPhanCuaCTDT(string maCTDT);
    Task<List<HocPhan>> TatCaHocPhan();
    Task<List<DieuKienHocPhan>> DieuKien(string maHP);
    Task<List<DieuKienHocPhan>> TatCaDieuKien();
    Task<List<KetQuaHocTap>> KetQua(string maSV);
    Task<List<PhongHoc>> Phong();
    Task<List<GiangVienInfo>> GiangVien();
    Task GuiThongBao(IEnumerable<string> nguoiNhan, string tieuDe, string noiDung);
    Task<List<ThongBao>> ThongBaoCua(string tenDangNhap, int soLuong);
    Task DanhDauDaDoc(string tenDangNhap);
    Task GhiNhatKy(string tenDangNhap, string hanhDong, string doiTuong, string? ip);
    Task GuiYeuCauMoLop(string maSV, string maHP, string lyDo);
    Task<List<YeuCauMoLop>> YeuCauDangCho();
    Task<YeuCauMoLop?> YeuCau(int maYC);
    Task CapNhatYeuCau(int maYC, string trangThai);
}

public class DanhMucRepository(IDbConnectionFactory db) : IDanhMucRepository
{
    private const string SelectDot = """
        SELECT d.MaDot, d.MaHK, hk.NamHoc, hk.LoaiHK, d.KhoaApDung, d.ThoiGianMo, d.ThoiGianDong, d.HanDieuChinh,
               d.TinChiToiThieu, d.TinChiToiDa, d.TrangThai
        FROM DOT_DANG_KY d JOIN HOC_KY hk ON hk.MaHK = d.MaHK
        """;

    public async Task<NguoiDung?> NguoiDung(string tenDangNhap)
    {
        using var c = db.Tao();
        return await c.QuerySingleOrDefaultAsync<NguoiDung>("SELECT * FROM NGUOI_DUNG WHERE TenDangNhap=@tenDangNhap", new { tenDangNhap });
    }

    public async Task<SinhVien?> SinhVien(string maSV)
    {
        using var c = db.Tao();
        return await c.QuerySingleOrDefaultAsync<SinhVien>("""
            SELECT sv.*, nd.HoTen FROM SINH_VIEN sv JOIN NGUOI_DUNG nd ON nd.TenDangNhap = sv.MaSV WHERE sv.MaSV=@maSV
            """, new { maSV });
    }

    public async Task<string?> HocKyHienTai()
    {
        using var c = db.Tao();
        return await c.QueryFirstOrDefaultAsync<string>("SELECT TOP 1 MaHK FROM HOC_KY ORDER BY NgayBatDau DESC");
    }

    public async Task<DotDangKy?> DotCuaKhoa(short khoaHoc)
    {
        using var c = db.Tao();
        return await c.QueryFirstOrDefaultAsync<DotDangKy>(SelectDot + " WHERE d.KhoaApDung=@khoaHoc ORDER BY d.ThoiGianMo DESC", new { khoaHoc });
    }

    public async Task<List<DotDangKy>> CacDot(string maHK)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<DotDangKy>(SelectDot + " WHERE d.MaHK=@maHK ORDER BY d.KhoaApDung", new { maHK })).ToList();
    }

    public async Task<int> DoiTrangThaiDot(int maDot, string trangThai)
    {
        using var c = db.Tao();
        return await c.ExecuteAsync("UPDATE DOT_DANG_KY SET TrangThai=@trangThai WHERE MaDot=@maDot", new { maDot, trangThai });
    }

    public async Task<List<HocPhanTrongCTDT>> HocPhanCuaCTDT(string maCTDT)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<HocPhanTrongCTDT>("""
            SELECT hp.*, ct.BatBuoc, ct.HocKyGoiY FROM CTDT_HOC_PHAN ct JOIN HOC_PHAN hp ON hp.MaHP = ct.MaHP
            WHERE ct.MaCTDT = @maCTDT ORDER BY ct.HocKyGoiY, hp.TenHP
            """, new { maCTDT })).ToList();
    }

    public async Task<List<HocPhan>> TatCaHocPhan()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<HocPhan>("SELECT * FROM HOC_PHAN ORDER BY TenHP")).ToList();
    }

    private const string SelectDieuKien = """
        SELECT dk.MaHP, dk.MaHPDieuKien, hp.TenHP AS TenHPDieuKien, dk.LoaiDieuKien, dk.DiemToiThieu
        FROM DIEU_KIEN_HOC_PHAN dk JOIN HOC_PHAN hp ON hp.MaHP = dk.MaHPDieuKien
        """;

    public async Task<List<DieuKienHocPhan>> DieuKien(string maHP)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<DieuKienHocPhan>(SelectDieuKien + " WHERE dk.MaHP=@maHP", new { maHP })).ToList();
    }

    public async Task<List<DieuKienHocPhan>> TatCaDieuKien()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<DieuKienHocPhan>(SelectDieuKien)).ToList();
    }

    /// <summary>Kết quả tốt nhất của mỗi học phần (học lại thì có nhiều dòng).</summary>
    public async Task<List<KetQuaHocTap>> KetQua(string maSV)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<KetQuaHocTap>("""
            SELECT MaHP, MAX(DiemTongKet) AS DiemTongKet, CAST(MAX(CAST(DaDat AS INT)) AS BIT) AS DaDat
            FROM KET_QUA_HOC_TAP WHERE MaSV=@maSV GROUP BY MaHP
            """, new { maSV })).ToList();
    }

    public async Task<List<PhongHoc>> Phong()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<PhongHoc>("SELECT * FROM PHONG_HOC ORDER BY MaPhong")).ToList();
    }

    public async Task<List<GiangVienInfo>> GiangVien()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<GiangVienInfo>("""
            SELECT gv.MaGV, nd.HoTen, gv.HocVi, gv.MaKhoa FROM GIANG_VIEN gv JOIN NGUOI_DUNG nd ON nd.TenDangNhap = gv.MaGV
            WHERE nd.DangHoatDong = 1 ORDER BY nd.HoTen
            """)).ToList();
    }

    public async Task GuiThongBao(IEnumerable<string> nguoiNhan, string tieuDe, string noiDung)
    {
        using var c = db.Tao();
        foreach (var n in nguoiNhan.Distinct())
            await c.ExecuteAsync("INSERT INTO THONG_BAO (TenDangNhap, TieuDe, NoiDung) VALUES (@n, @tieuDe, @noiDung)", new { n, tieuDe, noiDung });
    }

    public async Task<List<ThongBao>> ThongBaoCua(string tenDangNhap, int soLuong)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<ThongBao>(
            "SELECT TOP (@soLuong) * FROM THONG_BAO WHERE TenDangNhap=@tenDangNhap ORDER BY ThoiDiemGui DESC", new { tenDangNhap, soLuong })).ToList();
    }

    public async Task DanhDauDaDoc(string tenDangNhap)
    {
        using var c = db.Tao();
        await c.ExecuteAsync("UPDATE THONG_BAO SET DaDoc=1 WHERE TenDangNhap=@tenDangNhap AND DaDoc=0", new { tenDangNhap });
    }

    /// <summary>NhatKyThaoTac.ghi() – PCN-06.</summary>
    public async Task GhiNhatKy(string tenDangNhap, string hanhDong, string doiTuong, string? ip)
    {
        using var c = db.Tao();
        await c.ExecuteAsync("""
            INSERT INTO NHAT_KY_THAO_TAC (TenDangNhap, HanhDong, DoiTuong, DiaChiIP) VALUES (@tenDangNhap, @hanhDong, @doiTuong, @ip)
            """, new { tenDangNhap, hanhDong = hanhDong[..Math.Min(30, hanhDong.Length)], doiTuong = doiTuong[..Math.Min(50, doiTuong.Length)], ip });
    }

    public async Task GuiYeuCauMoLop(string maSV, string maHP, string lyDo)
    {
        using var c = db.Tao();
        await c.ExecuteAsync("INSERT INTO YEU_CAU_MO_LOP (MaSV, MaHP, LyDo) VALUES (@maSV, @maHP, @lyDo)", new { maSV, maHP, lyDo });
    }

    private const string SelectYeuCau = """
        SELECT yc.MaYC, yc.MaSV, nd.HoTen AS HoTenSV, yc.MaHP, hp.TenHP, yc.NgayGui, yc.LyDo
        FROM YEU_CAU_MO_LOP yc JOIN NGUOI_DUNG nd ON nd.TenDangNhap = yc.MaSV JOIN HOC_PHAN hp ON hp.MaHP = yc.MaHP
        """;

    public async Task<List<YeuCauMoLop>> YeuCauDangCho()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<YeuCauMoLop>(SelectYeuCau + " WHERE yc.TrangThai='CHO_XU_LY' ORDER BY yc.NgayGui")).ToList();
    }

    public async Task<YeuCauMoLop?> YeuCau(int maYC)
    {
        using var c = db.Tao();
        return await c.QuerySingleOrDefaultAsync<YeuCauMoLop>(SelectYeuCau + " WHERE yc.MaYC=@maYC", new { maYC });
    }

    public async Task CapNhatYeuCau(int maYC, string trangThai)
    {
        using var c = db.Tao();
        await c.ExecuteAsync("UPDATE YEU_CAU_MO_LOP SET TrangThai=@trangThai WHERE MaYC=@maYC", new { maYC, trangThai });
    }
}
