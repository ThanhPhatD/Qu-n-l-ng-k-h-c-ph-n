using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Data;

// Tầng truy cập dữ liệu cho các chức năng Đợt 1: duyệt yêu cầu hủy (UC08), sửa lớp học phần (UC10), thiết lập đợt đăng ký (UC11).

/// <summary>Một yêu cầu hủy đang chờ duyệt (DANG_KY.TrangThai = CHO_DUYET_HUY).</summary>
public class YeuCauHuy
{
    public long MaDK { get; set; }
    public string MaSV { get; set; } = "";
    public string HoTenSV { get; set; } = "";
    public string MaLopSH { get; set; } = "";
    public short KhoaHoc { get; set; }
    public string MaLHP { get; set; } = "";
    public string MaHP { get; set; } = "";
    public string TenHP { get; set; } = "";
    public byte SoTinChi { get; set; }
    public string TrangThaiLop { get; set; } = "";
    public DateTime ThoiDiemDangKy { get; set; }
    public string? LyDoHuy { get; set; }
    /// <summary>Tổng tín chỉ còn hiệu lực của SV trong học kỳ (kể cả lớp đang xin hủy).</summary>
    public int TongTinChi { get; set; }
    public byte? TinChiToiThieu { get; set; }

    public int TinChiSauHuy => TongTinChi - SoTinChi;
}

public interface IDuyetHuyRepository
{
    /// <summary>Lớp sinh hoạt do giảng viên làm cố vấn (rỗng nếu không phải CVHT).</summary>
    Task<List<string>> LopCoVan(string maGV);
    /// <summary>Yêu cầu hủy đang chờ của học kỳ; <paramref name="lopSH"/> = null nghĩa là mọi lớp sinh hoạt.</summary>
    Task<List<YeuCauHuy>> DangCho(string maHK, IReadOnlyCollection<string>? lopSH);
    Task<int> DemDangCho(string maHK, IReadOnlyCollection<string>? lopSH);
    Task<YeuCauHuy?> Lay(long maDK, string maHK);
    /// <summary>Từ chối: trả bản đăng ký về DA_DANG_KY (vẫn giữ chỗ).</summary>
    Task<int> TuChoi(long maDK);
}

public class DuyetHuyRepository(IDbConnectionFactory db) : IDuyetHuyRepository
{
    private const string SelectYeuCau = """
        SELECT dk.MaDK, dk.MaSV, nd.HoTen AS HoTenSV, sv.MaLopSH, sv.KhoaHoc, l.MaLHP, l.MaHP, hp.TenHP, hp.SoTinChi,
               l.TrangThai AS TrangThaiLop, dk.ThoiDiemDangKy, dk.LyDoHuy,
               (SELECT ISNULL(SUM(hp2.SoTinChi), 0) FROM DANG_KY d2
                  JOIN LOP_HOC_PHAN l2 ON l2.MaLHP = d2.MaLHP JOIN HOC_PHAN hp2 ON hp2.MaHP = l2.MaHP
                 WHERE d2.MaSV = dk.MaSV AND l2.MaHK = l.MaHK AND d2.TrangThai <> 'DA_HUY') AS TongTinChi,
               (SELECT TOP 1 dot.TinChiToiThieu FROM DOT_DANG_KY dot WHERE dot.MaHK = l.MaHK AND dot.KhoaApDung = sv.KhoaHoc) AS TinChiToiThieu
        FROM DANG_KY dk
        JOIN SINH_VIEN sv ON sv.MaSV = dk.MaSV
        JOIN NGUOI_DUNG nd ON nd.TenDangNhap = sv.MaSV
        JOIN LOP_HOC_PHAN l ON l.MaLHP = dk.MaLHP
        JOIN HOC_PHAN hp ON hp.MaHP = l.MaHP
        WHERE dk.TrangThai = 'CHO_DUYET_HUY' AND l.MaHK = @maHK
        """;

    public async Task<List<string>> LopCoVan(string maGV)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<string>("SELECT MaLopSH FROM LOP_SINH_HOAT WHERE MaGVCoVan = @maGV ORDER BY MaLopSH", new { maGV })).ToList();
    }

    public async Task<List<YeuCauHuy>> DangCho(string maHK, IReadOnlyCollection<string>? lopSH)
    {
        using var c = db.Tao();
        var loc = lopSH is null ? "" : " AND sv.MaLopSH IN @lopSH";
        return (await c.QueryAsync<YeuCauHuy>(SelectYeuCau + loc + " ORDER BY sv.MaLopSH, nd.HoTen, dk.MaDK",
            new { maHK, lopSH = lopSH?.ToArray() })).ToList();
    }

    public async Task<int> DemDangCho(string maHK, IReadOnlyCollection<string>? lopSH)
    {
        if (lopSH is { Count: 0 }) return 0;
        using var c = db.Tao();
        var loc = lopSH is null ? "" : " AND sv.MaLopSH IN @lopSH";
        return await c.ExecuteScalarAsync<int>("""
            SELECT COUNT(*) FROM DANG_KY dk JOIN SINH_VIEN sv ON sv.MaSV = dk.MaSV JOIN LOP_HOC_PHAN l ON l.MaLHP = dk.MaLHP
            WHERE dk.TrangThai = 'CHO_DUYET_HUY' AND l.MaHK = @maHK
            """ + loc, new { maHK, lopSH = lopSH?.ToArray() });
    }

    public async Task<YeuCauHuy?> Lay(long maDK, string maHK)
    {
        using var c = db.Tao();
        return await c.QuerySingleOrDefaultAsync<YeuCauHuy>(SelectYeuCau + " AND dk.MaDK = @maDK", new { maHK, maDK });
    }

    public async Task<int> TuChoi(long maDK)
    {
        using var c = db.Tao();
        return await c.ExecuteAsync(
            "UPDATE DANG_KY SET TrangThai = 'DA_DANG_KY', LyDoHuy = NULL WHERE MaDK = @maDK AND TrangThai = 'CHO_DUYET_HUY'", new { maDK });
    }
}

// ======================================================================== Sửa lớp học phần
public interface ISuaLopRepository
{
    /// <summary>Cập nhật giảng viên, sĩ số và (nếu <paramref name="lichMoi"/> khác null) thay toàn bộ lịch học trong một giao dịch.
    /// Trả về false khi lớp đã đổi trạng thái hoặc sĩ số tối đa nhỏ hơn số SV đang có.</summary>
    Task<bool> CapNhat(string maLHP, string[] trangThaiChoPhep, string? maGV, short siSoToiDa, short siSoToiThieu,
                       string? ghiChu, IEnumerable<LichHoc>? lichMoi);
}

public class SuaLopRepository(IDbConnectionFactory db) : ISuaLopRepository
{
    public async Task<bool> CapNhat(string maLHP, string[] trangThaiChoPhep, string? maGV, short siSoToiDa, short siSoToiThieu,
                                    string? ghiChu, IEnumerable<LichHoc>? lichMoi)
    {
        using var c = db.Tao();
        await c.OpenAsync();
        using var tx = c.BeginTransaction(IsolationLevel.Serializable);
        var n = await c.ExecuteAsync("""
            UPDATE LOP_HOC_PHAN
            SET MaGV = @maGV, SiSoToiDa = @siSoToiDa, SiSoToiThieu = @siSoToiThieu, GhiChu = @ghiChu
            WHERE MaLHP = @maLHP AND TrangThai IN @tt AND SiSoHienTai <= @siSoToiDa
            """, new { maLHP, tt = trangThaiChoPhep, maGV, siSoToiDa, siSoToiThieu, ghiChu }, tx);
        if (n == 0) { tx.Rollback(); return false; }
        if (lichMoi is not null)
        {
            await c.ExecuteAsync("DELETE FROM LICH_HOC WHERE MaLHP = @maLHP", new { maLHP }, tx);
            foreach (var l in lichMoi)
            {
                l.MaLHP = maLHP;
                await c.ExecuteAsync("""
                    INSERT INTO LICH_HOC (MaLHP, MaPhong, Thu, TietBatDau, SoTiet, TuanBatDau, TuanKetThuc)
                    VALUES (@MaLHP, @MaPhong, @Thu, @TietBatDau, @SoTiet, @TuanBatDau, @TuanKetThuc)
                    """, l, tx);
            }
        }
        tx.Commit();
        return true;
    }
}

// ======================================================================== Thiết lập đợt đăng ký
public class HocKyInfo
{
    public string MaHK { get; set; } = "";
    public string NamHoc { get; set; } = "";
    public string LoaiHK { get; set; } = "";
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }

    public string Ten => $"{(LoaiHK == "HE" ? "Học kỳ hè" : "Học kỳ " + MaHK[^1])} {NamHoc}";
}

public class DotDangKyChiTiet : DotDangKy
{
    /// <summary>Số sinh viên thuộc khóa áp dụng.</summary>
    public int SoSinhVien { get; set; }
    /// <summary>Số sinh viên của khóa đã có đăng ký còn hiệu lực trong học kỳ.</summary>
    public int SoSinhVienDaDangKy { get; set; }
}

public interface IDotDangKyRepository
{
    Task<List<HocKyInfo>> HocKy();
    Task<List<short>> CacKhoaHoc();
    Task<List<DotDangKyChiTiet>> TatCa();
    Task<DotDangKyChiTiet?> Lay(int maDot);
    Task<bool> TrungKhoa(string maHK, short khoa, int? boQuaMaDot);
    Task<int> Tao(DotDangKy d);
    Task<int> CapNhat(DotDangKy d);
    Task<int> Xoa(int maDot);
    Task<List<string>> SinhVienCuaKhoa(short khoa);
}

public class DotDangKyRepository(IDbConnectionFactory db) : IDotDangKyRepository
{
    private const string SelectDot = """
        SELECT d.MaDot, d.MaHK, hk.NamHoc, hk.LoaiHK, d.KhoaApDung, d.ThoiGianMo, d.ThoiGianDong, d.HanDieuChinh,
               d.TinChiToiThieu, d.TinChiToiDa, d.TrangThai,
               (SELECT COUNT(*) FROM SINH_VIEN sv WHERE sv.KhoaHoc = d.KhoaApDung) AS SoSinhVien,
               (SELECT COUNT(DISTINCT dk.MaSV) FROM DANG_KY dk
                  JOIN SINH_VIEN sv ON sv.MaSV = dk.MaSV JOIN LOP_HOC_PHAN l ON l.MaLHP = dk.MaLHP
                 WHERE sv.KhoaHoc = d.KhoaApDung AND l.MaHK = d.MaHK AND dk.TrangThai <> 'DA_HUY') AS SoSinhVienDaDangKy
        FROM DOT_DANG_KY d JOIN HOC_KY hk ON hk.MaHK = d.MaHK
        """;

    public async Task<List<HocKyInfo>> HocKy()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<HocKyInfo>("SELECT * FROM HOC_KY ORDER BY NgayBatDau DESC")).ToList();
    }

    public async Task<List<short>> CacKhoaHoc()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<short>("""
            SELECT KhoaHoc FROM SINH_VIEN UNION SELECT KhoaHoc FROM LOP_SINH_HOAT UNION SELECT KhoaApDung FROM CHUONG_TRINH_DAO_TAO
            ORDER BY 1 DESC
            """)).ToList();
    }

    public async Task<List<DotDangKyChiTiet>> TatCa()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<DotDangKyChiTiet>(SelectDot + " ORDER BY hk.NgayBatDau DESC, d.KhoaApDung")).ToList();
    }

    public async Task<DotDangKyChiTiet?> Lay(int maDot)
    {
        using var c = db.Tao();
        return await c.QuerySingleOrDefaultAsync<DotDangKyChiTiet>(SelectDot + " WHERE d.MaDot = @maDot", new { maDot });
    }

    public async Task<bool> TrungKhoa(string maHK, short khoa, int? boQuaMaDot)
    {
        using var c = db.Tao();
        return await c.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM DOT_DANG_KY WHERE MaHK = @maHK AND KhoaApDung = @khoa AND (@boQua IS NULL OR MaDot <> @boQua)",
            new { maHK, khoa, boQua = boQuaMaDot }) > 0;
    }

    public async Task<int> Tao(DotDangKy d)
    {
        using var c = db.Tao();
        return await c.ExecuteScalarAsync<int>("""
            INSERT INTO DOT_DANG_KY (MaHK, KhoaApDung, ThoiGianMo, ThoiGianDong, HanDieuChinh, TinChiToiThieu, TinChiToiDa, TrangThai)
            OUTPUT INSERTED.MaDot
            VALUES (@MaHK, @KhoaApDung, @ThoiGianMo, @ThoiGianDong, @HanDieuChinh, @TinChiToiThieu, @TinChiToiDa, 'CHUA_MO')
            """, d);
    }

    public async Task<int> CapNhat(DotDangKy d)
    {
        using var c = db.Tao();
        return await c.ExecuteAsync("""
            UPDATE DOT_DANG_KY SET MaHK = @MaHK, KhoaApDung = @KhoaApDung, ThoiGianMo = @ThoiGianMo, ThoiGianDong = @ThoiGianDong,
                   HanDieuChinh = @HanDieuChinh, TinChiToiThieu = @TinChiToiThieu, TinChiToiDa = @TinChiToiDa
            WHERE MaDot = @MaDot
            """, d);
    }

    public async Task<int> Xoa(int maDot)
    {
        using var c = db.Tao();
        return await c.ExecuteAsync("DELETE FROM DOT_DANG_KY WHERE MaDot = @maDot AND TrangThai = 'CHUA_MO'", new { maDot });
    }

    public async Task<List<string>> SinhVienCuaKhoa(short khoa)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<string>("SELECT MaSV FROM SINH_VIEN WHERE KhoaHoc = @khoa", new { khoa })).ToList();
    }
}
