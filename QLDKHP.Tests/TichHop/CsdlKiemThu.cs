using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using QLDKHP.Web.Data;
using QLDKHP.Web.Services;

namespace QLDKHP.Tests.TichHop;

/// <summary>
/// Kiểm thử tích hợp chạy trên SQL Server thật: mỗi lớp kiểm thử tạo một CSDL riêng tên DKHP_KiemThu_xxxx
/// bằng chính DbInitializer của ứng dụng (script GĐ4 + dữ liệu mẫu + script nâng cấp), rồi xóa khi xong.
/// Máy chủ lấy từ biến môi trường QLDKHP_TEST_SQL (mặc định localhost, đăng nhập Windows).
/// Không kết nối được thì các bài tích hợp được bỏ qua (Skipped), không báo lỗi.
/// </summary>
public sealed class CsdlKiemThu : IAsyncLifetime
{
    public string ChuoiKetNoi { get; }
    public string? LyDoBoQua { get; private set; }
    private readonly string tenDb = "DKHP_KiemThu_" + Guid.NewGuid().ToString("N")[..8];

    public CsdlKiemThu()
    {
        var b = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("QLDKHP_TEST_SQL")
            ?? "Server=localhost;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False")
        {
            InitialCatalog = tenDb,
            ConnectTimeout = 5,
        };
        ChuoiKetNoi = b.ConnectionString;
    }

    public async Task InitializeAsync()
    {
        try
        {
            var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = ChuoiKetNoi }).Build();
            await DbInitializer.KhoiTaoAsync(cfg, NullLogger.Instance);
        }
        catch (SqlException ex)
        {
            LyDoBoQua = "Không kết nối được SQL Server để chạy kiểm thử tích hợp: " + ex.Message;
        }
    }

    public async Task DisposeAsync()
    {
        if (LyDoBoQua is not null) return;
        SqlConnection.ClearAllPools();
        var b = new SqlConnectionStringBuilder(ChuoiKetNoi) { InitialCatalog = "master" };
        await using var c = new SqlConnection(b.ConnectionString);
        await c.ExecuteAsync($"ALTER DATABASE [{tenDb}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{tenDb}];");
    }

    public void BoQuaNeuKhongCoSql() => Skip.If(LyDoBoQua is not null, LyDoBoQua);

    // ---- các lớp thật của ứng dụng, nối vào CSDL kiểm thử
    private IDbConnectionFactory Db => new SqlConnectionFactory(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Default"] = ChuoiKetNoi }).Build());

    public DieuKhienDangKy DieuKhienDangKy() =>
        new(new DanhMucRepository(Db), new LopHocPhanRepository(Db), new DangKyRepository(Db), new KetNoiKHTCGiaLap());

    public DieuKhienDuyetHuy DieuKhienDuyetHuy() =>
        new(new DuyetHuyRepository(Db), new DangKyRepository(Db), new DanhMucRepository(Db));

    public DuyetHuyRepository DuyetHuyRepo() => new(Db);

    // ---- truy vấn trực tiếp để kiểm tra trạng thái sau thao tác
    public async Task<T> Scalar<T>(string sql, object? p = null)
    {
        await using var c = new SqlConnection(ChuoiKetNoi);
        return await c.ExecuteScalarAsync<T>(sql, p);
    }

    public async Task Exec(string sql, object? p = null)
    {
        await using var c = new SqlConnection(ChuoiKetNoi);
        await c.ExecuteAsync(sql, p);
    }

    public Task<short> SiSo(string maLHP) => Scalar<short>("SELECT SiSoHienTai FROM LOP_HOC_PHAN WHERE MaLHP=@maLHP", new { maLHP });

    public Task<long> MaDK(string maSV, string maLHP) =>
        Scalar<long>("SELECT TOP 1 MaDK FROM DANG_KY WHERE MaSV=@maSV AND MaLHP=@maLHP ORDER BY MaDK DESC", new { maSV, maLHP });

    public Task<string?> TrangThai(long maDK) => Scalar<string?>("SELECT TrangThai FROM DANG_KY WHERE MaDK=@maDK", new { maDK });
}
