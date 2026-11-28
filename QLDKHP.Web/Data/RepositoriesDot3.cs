using Dapper;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Data;

// Đợt 3: truy cập dữ liệu cho thống kê, tra cứu, thời khóa biểu (chỉ tầng này viết SQL).

public interface IThongKeRepository
{
    Task<HocKyInfo?> HocKy(string maHK);
    Task<SoLieuTong> SoLieuTong(string maHK);
    Task<List<SinhVienThieuTinChi>> SinhVienThieuTinChi(string maHK, short? khoa);
    Task<List<SiSoLopSH>> SiSoLopSH(IEnumerable<short> khoa);
}

public class ThongKeRepository(IDbConnectionFactory db) : IThongKeRepository
{
    public async Task<HocKyInfo?> HocKy(string maHK)
    {
        using var c = db.Tao();
        return await c.QuerySingleOrDefaultAsync<HocKyInfo>("SELECT * FROM HOC_KY WHERE MaHK=@maHK", new { maHK });
    }

    public async Task<SoLieuTong> SoLieuTong(string maHK)
    {
        using var c = db.Tao();
        return await c.QuerySingleAsync<SoLieuTong>("""
            SELECT
              (SELECT COUNT(*) FROM DANG_KY dk JOIN LOP_HOC_PHAN l ON l.MaLHP = dk.MaLHP
                 WHERE l.MaHK = @maHK AND dk.TrangThai <> 'DA_HUY') AS LuotDangKy,
              (SELECT COUNT(DISTINCT dk.MaSV) FROM DANG_KY dk JOIN LOP_HOC_PHAN l ON l.MaLHP = dk.MaLHP
                 WHERE l.MaHK = @maHK AND dk.TrangThai <> 'DA_HUY') AS SoSinhVienDaDangKy,
              (SELECT COUNT(*) FROM DANG_KY dk JOIN LOP_HOC_PHAN l ON l.MaLHP = dk.MaLHP
                 WHERE l.MaHK = @maHK AND dk.TrangThai = 'CHO_DUYET_HUY') AS ChoDuyetHuy,
              (SELECT COUNT(*) FROM YEU_CAU_MO_LOP WHERE TrangThai = 'CHO_XU_LY') AS YeuCauMoLopCho,
              (SELECT COUNT(*) FROM SINH_VIEN) AS TongSinhVien
            """, new { maHK });
    }

    /// <summary>Sinh viên thuộc khóa có đợt đăng ký của học kỳ mà tổng tín chỉ còn hiệu lực nhỏ hơn mức tối thiểu của đợt
    /// (kể cả chưa đăng ký lớp nào). Đăng ký đã hủy không được tính; "chờ duyệt hủy" vẫn còn hiệu lực.</summary>
    public async Task<List<SinhVienThieuTinChi>> SinhVienThieuTinChi(string maHK, short? khoa)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<SinhVienThieuTinChi>("""
            SELECT sv.MaSV, nd.HoTen, sv.MaLopSH, sv.KhoaHoc, d.TinChiToiThieu,
                   ISNULL(SUM(CAST(hp.SoTinChi AS INT)), 0) AS TongTinChi, COUNT(l.MaLHP) AS SoLop
            FROM SINH_VIEN sv
            JOIN NGUOI_DUNG nd ON nd.TenDangNhap = sv.MaSV
            JOIN DOT_DANG_KY d ON d.KhoaApDung = sv.KhoaHoc AND d.MaHK = @maHK
            LEFT JOIN (DANG_KY dk
                       JOIN LOP_HOC_PHAN l ON l.MaLHP = dk.MaLHP AND l.MaHK = @maHK
                       JOIN HOC_PHAN hp ON hp.MaHP = l.MaHP)
                   ON dk.MaSV = sv.MaSV AND dk.TrangThai <> 'DA_HUY'
            WHERE (@khoa IS NULL OR sv.KhoaHoc = @khoa)
            GROUP BY sv.MaSV, nd.HoTen, sv.MaLopSH, sv.KhoaHoc, d.TinChiToiThieu
            HAVING ISNULL(SUM(CAST(hp.SoTinChi AS INT)), 0) < d.TinChiToiThieu
            ORDER BY sv.MaLopSH, nd.HoTen
            """, new { maHK, khoa })).ToList();
    }

    public async Task<List<SiSoLopSH>> SiSoLopSH(IEnumerable<short> khoa)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<SiSoLopSH>(
            "SELECT MaLopSH, COUNT(*) AS TongSV FROM SINH_VIEN WHERE KhoaHoc IN @khoa GROUP BY MaLopSH",
            new { khoa = khoa.ToArray() })).ToList();
    }
}

public interface ITraCuuRepository
{
    /// <summary>Học phần (kèm tên khoa) theo từ khóa trên mã, tên hoặc khoa; null/rỗng = tất cả.</summary>
    Task<List<HocPhanTraCuu>> TimHocPhan(string? tuKhoa);
    Task<HocPhanTraCuu?> HocPhan(string maHP);
}

public class TraCuuRepository(IDbConnectionFactory db) : ITraCuuRepository
{
    private const string Chon = """
        SELECT hp.MaHP, hp.TenHP, hp.SoTinChi, hp.LoaiHP, hp.MaKhoa, k.TenKhoa
        FROM HOC_PHAN hp JOIN KHOA k ON k.MaKhoa = hp.MaKhoa
        """;

    public async Task<List<HocPhanTraCuu>> TimHocPhan(string? tuKhoa)
    {
        using var c = db.Tao();
        var mau = string.IsNullOrWhiteSpace(tuKhoa) ? null
            : "%" + tuKhoa.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        return (await c.QueryAsync<HocPhanTraCuu>(Chon +
            " WHERE @mau IS NULL OR hp.MaHP LIKE @mau OR hp.TenHP LIKE @mau OR k.TenKhoa LIKE @mau ORDER BY hp.TenHP", new { mau })).ToList();
    }

    public async Task<HocPhanTraCuu?> HocPhan(string maHP)
    {
        using var c = db.Tao();
        return await c.QuerySingleOrDefaultAsync<HocPhanTraCuu>(Chon + " WHERE hp.MaHP = @maHP", new { maHP });
    }
}
