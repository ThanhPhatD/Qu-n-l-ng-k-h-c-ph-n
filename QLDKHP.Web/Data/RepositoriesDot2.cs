using Dapper;
using Microsoft.Data.SqlClient;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Data;

// Tầng truy cập dữ liệu của Đợt 2: chỉ tầng này viết câu lệnh SQL.

// ======================================================================== UC02 Tài khoản cá nhân
public interface ITaiKhoanRepository
{
    Task<HoSoCaNhan?> HoSo(string tenDangNhap);
    /// <summary>0 = đã đổi, 1 = email đã được tài khoản khác dùng.</summary>
    Task<int> DoiEmail(string tenDangNhap, string email);
    Task DatMatKhau(string tenDangNhap, string matKhauBam);
}

public class TaiKhoanRepository(IDbConnectionFactory db) : ITaiKhoanRepository
{
    public async Task<HoSoCaNhan?> HoSo(string tenDangNhap)
    {
        using var c = db.Tao();
        return await c.QuerySingleOrDefaultAsync<HoSoCaNhan>("""
            SELECT nd.TenDangNhap, nd.HoTen, nd.Email, nd.VaiTro, nd.DangHoatDong,
                   sv.MaLopSH, lsh.TenLop AS TenLopSH, sv.KhoaHoc, sv.MaCTDT, ct.TenNganh,
                   gv.HocVi, gv.MaKhoa, k.TenKhoa, cv.PhongBan
            FROM NGUOI_DUNG nd
            LEFT JOIN SINH_VIEN sv ON sv.MaSV = nd.TenDangNhap
            LEFT JOIN LOP_SINH_HOAT lsh ON lsh.MaLopSH = sv.MaLopSH
            LEFT JOIN CHUONG_TRINH_DAO_TAO ct ON ct.MaCTDT = sv.MaCTDT
            LEFT JOIN GIANG_VIEN gv ON gv.MaGV = nd.TenDangNhap
            LEFT JOIN KHOA k ON k.MaKhoa = gv.MaKhoa
            LEFT JOIN CHUYEN_VIEN_DAO_TAO cv ON cv.MaCV = nd.TenDangNhap
            WHERE nd.TenDangNhap = @tenDangNhap
            """, new { tenDangNhap });
    }

    public async Task<int> DoiEmail(string tenDangNhap, string email)
    {
        using var c = db.Tao();
        var trung = await c.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM NGUOI_DUNG WHERE Email = @email AND TenDangNhap <> @tenDangNhap", new { email, tenDangNhap });
        if (trung > 0) return 1;
        try
        {
            await c.ExecuteAsync("UPDATE NGUOI_DUNG SET Email = @email WHERE TenDangNhap = @tenDangNhap", new { email, tenDangNhap });
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return 1; }
        return 0;
    }

    public async Task DatMatKhau(string tenDangNhap, string matKhauBam)
    {
        using var c = db.Tao();
        await c.ExecuteAsync("UPDATE NGUOI_DUNG SET MatKhauBam = @matKhauBam WHERE TenDangNhap = @tenDangNhap", new { tenDangNhap, matKhauBam });
    }
}

// ======================================================================== UC08 Cố vấn học tập
public interface ICoVanRepository
{
    Task<bool> LaCoVan(string maGV);
    Task<List<LopSinhHoat>> LopCoVan(string maGV);
    Task<List<SVTheoDoi>> TheoDoiLop(string maLopSH, string maHK);
    Task<bool> SVThuocLopCoVan(string maSV, string maGV);
    Task<List<string>> SVCuaLop(string maLopSH);
}

public class CoVanRepository(IDbConnectionFactory db) : ICoVanRepository
{
    public async Task<bool> LaCoVan(string maGV)
    {
        using var c = db.Tao();
        return await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM LOP_SINH_HOAT WHERE MaGVCoVan = @maGV", new { maGV }) > 0;
    }

    public async Task<List<LopSinhHoat>> LopCoVan(string maGV)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<LopSinhHoat>("""
            SELECT l.MaLopSH, l.TenLop, l.KhoaHoc, l.MaGVCoVan,
                   (SELECT COUNT(*) FROM SINH_VIEN sv WHERE sv.MaLopSH = l.MaLopSH) AS SoSV
            FROM LOP_SINH_HOAT l WHERE l.MaGVCoVan = @maGV ORDER BY l.MaLopSH
            """, new { maGV })).ToList();
    }

    /// <summary>Số lớp và số tín chỉ còn hiệu lực (chưa hủy) của từng sinh viên trong học kỳ.</summary>
    public async Task<List<SVTheoDoi>> TheoDoiLop(string maLopSH, string maHK)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<SVTheoDoi>("""
            SELECT sv.MaSV, nd.HoTen, sv.BiKhoaDangKy,
                   COUNT(l.MaLHP) AS SoLop, ISNULL(SUM(CAST(hp.SoTinChi AS INT)), 0) AS SoTinChi
            FROM SINH_VIEN sv
            JOIN NGUOI_DUNG nd ON nd.TenDangNhap = sv.MaSV
            LEFT JOIN DANG_KY dk ON dk.MaSV = sv.MaSV AND dk.TrangThai <> 'DA_HUY'
            LEFT JOIN LOP_HOC_PHAN l ON l.MaLHP = dk.MaLHP AND l.MaHK = @maHK
            LEFT JOIN HOC_PHAN hp ON hp.MaHP = l.MaHP
            WHERE sv.MaLopSH = @maLopSH
            GROUP BY sv.MaSV, nd.HoTen, sv.BiKhoaDangKy
            ORDER BY nd.HoTen, sv.MaSV
            """, new { maLopSH, maHK })).ToList();
    }

    public async Task<bool> SVThuocLopCoVan(string maSV, string maGV)
    {
        using var c = db.Tao();
        return await c.ExecuteScalarAsync<int>("""
            SELECT COUNT(*) FROM SINH_VIEN sv JOIN LOP_SINH_HOAT l ON l.MaLopSH = sv.MaLopSH
            WHERE sv.MaSV = @maSV AND l.MaGVCoVan = @maGV
            """, new { maSV, maGV }) > 0;
    }

    public async Task<List<string>> SVCuaLop(string maLopSH)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<string>("SELECT MaSV FROM SINH_VIEN WHERE MaLopSH = @maLopSH", new { maLopSH })).ToList();
    }
}

// ======================================================================== UC09 Học phần & CTĐT
public interface IHocPhanQuanLyRepository
{
    Task<List<HocPhanDong>> Tim(string? tuKhoa, string? maKhoa);
    Task<HocPhanDong?> Lay(string maHP);
    Task<List<KhoaInfo>> DanhSachKhoa();
    /// <summary>0 = đã thêm, 1 = mã học phần đã tồn tại.</summary>
    Task<int> Them(HocPhanNhap hp);
    Task Sua(HocPhanNhap hp);
    /// <summary>Danh sách lý do không thể xóa (rỗng nếu xóa được).</summary>
    Task<List<string>> LyDoKhongXoa(string maHP);
    Task Xoa(string maHP);

    Task<List<DieuKienHocPhan>> DieuKienCua(string maHP);
    Task<List<DieuKienHocPhan>> DieuKienDangLaCuaHP(string maHP);
    Task<List<(string MaHP, string MaHPDieuKien)>> TatCaCanhDieuKien();
    Task ThemDieuKien(DieuKienNhap dk);
    Task XoaDieuKien(string maHP, string maHPDieuKien);

    Task<List<CTDTInfo>> DanhSachCTDT();
    Task<CTDTInfo?> LayCTDT(string maCTDT);
    Task<List<HocPhanTrongCTDT>> HocPhanCuaCTDT(string maCTDT);
    Task LuuHocPhanVaoCTDT(CTDTHocPhanNhap n);
    Task<int> BoKhoiCTDT(string maCTDT, string maHP);
}

public class HocPhanQuanLyRepository(IDbConnectionFactory db) : IHocPhanQuanLyRepository
{
    private const string SelectHP = """
        SELECT hp.MaHP, hp.TenHP, hp.SoTinChi, hp.LoaiHP, hp.MaKhoa, k.TenKhoa
        FROM HOC_PHAN hp JOIN KHOA k ON k.MaKhoa = hp.MaKhoa
        """;

    public async Task<List<HocPhanDong>> Tim(string? tuKhoa, string? maKhoa)
    {
        using var c = db.Tao();
        var tk = string.IsNullOrWhiteSpace(tuKhoa) ? null : "%" + tuKhoa.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        return (await c.QueryAsync<HocPhanDong>(SelectHP + """
             WHERE (@tk IS NULL OR hp.MaHP LIKE @tk OR hp.TenHP LIKE @tk)
               AND (@maKhoa IS NULL OR hp.MaKhoa = @maKhoa)
             ORDER BY hp.MaHP
            """, new { tk, maKhoa = string.IsNullOrEmpty(maKhoa) ? null : maKhoa })).ToList();
    }

    public async Task<HocPhanDong?> Lay(string maHP)
    {
        using var c = db.Tao();
        return await c.QuerySingleOrDefaultAsync<HocPhanDong>(SelectHP + " WHERE hp.MaHP = @maHP", new { maHP });
    }

    public async Task<List<KhoaInfo>> DanhSachKhoa()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<KhoaInfo>("SELECT MaKhoa, TenKhoa FROM KHOA ORDER BY TenKhoa")).ToList();
    }

    public async Task<int> Them(HocPhanNhap hp)
    {
        using var c = db.Tao();
        try
        {
            await c.ExecuteAsync("INSERT INTO HOC_PHAN (MaHP, TenHP, SoTinChi, LoaiHP, MaKhoa) VALUES (@MaHP, @TenHP, @SoTinChi, @LoaiHP, @MaKhoa)", hp);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return 1; }
        return 0;
    }

    public async Task Sua(HocPhanNhap hp)
    {
        using var c = db.Tao();
        await c.ExecuteAsync("UPDATE HOC_PHAN SET TenHP=@TenHP, SoTinChi=@SoTinChi, LoaiHP=@LoaiHP, MaKhoa=@MaKhoa WHERE MaHP=@MaHP", hp);
    }

    public async Task<List<string>> LyDoKhongXoa(string maHP)
    {
        using var c = db.Tao();
        var r = await c.QuerySingleAsync<(int Lop, int KQ, int CT, int DK, int YC)>("""
            SELECT (SELECT COUNT(*) FROM LOP_HOC_PHAN WHERE MaHP=@maHP),
                   (SELECT COUNT(*) FROM KET_QUA_HOC_TAP WHERE MaHP=@maHP),
                   (SELECT COUNT(*) FROM CTDT_HOC_PHAN WHERE MaHP=@maHP),
                   (SELECT COUNT(*) FROM DIEU_KIEN_HOC_PHAN WHERE MaHPDieuKien=@maHP),
                   (SELECT COUNT(*) FROM YEU_CAU_MO_LOP WHERE MaHP=@maHP)
            """, new { maHP });
        var ds = new List<string>();
        if (r.Lop > 0) ds.Add($"đã có {r.Lop} lớp học phần");
        if (r.KQ > 0) ds.Add($"đã có {r.KQ} kết quả học tập");
        if (r.CT > 0) ds.Add($"đang nằm trong {r.CT} chương trình đào tạo");
        if (r.DK > 0) ds.Add($"là điều kiện của {r.DK} học phần khác");
        if (r.YC > 0) ds.Add($"có {r.YC} yêu cầu mở lớp của sinh viên");
        return ds;
    }

    public async Task Xoa(string maHP)
    {
        using var c = db.Tao();
        await c.OpenAsync();
        using var tx = c.BeginTransaction();
        await c.ExecuteAsync("DELETE FROM DIEU_KIEN_HOC_PHAN WHERE MaHP=@maHP", new { maHP }, tx);
        await c.ExecuteAsync("DELETE FROM HOC_PHAN WHERE MaHP=@maHP", new { maHP }, tx);
        tx.Commit();
    }

    public async Task<List<DieuKienHocPhan>> DieuKienCua(string maHP)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<DieuKienHocPhan>("""
            SELECT dk.MaHP, dk.MaHPDieuKien, hp.TenHP AS TenHPDieuKien, dk.LoaiDieuKien, dk.DiemToiThieu
            FROM DIEU_KIEN_HOC_PHAN dk JOIN HOC_PHAN hp ON hp.MaHP = dk.MaHPDieuKien
            WHERE dk.MaHP = @maHP ORDER BY dk.MaHPDieuKien
            """, new { maHP })).ToList();
    }

    /// <summary>Các học phần đang yêu cầu maHP làm điều kiện (để hiển thị; TenHPDieuKien chứa tên học phần yêu cầu).</summary>
    public async Task<List<DieuKienHocPhan>> DieuKienDangLaCuaHP(string maHP)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<DieuKienHocPhan>("""
            SELECT dk.MaHP, dk.MaHPDieuKien, hp.TenHP AS TenHPDieuKien, dk.LoaiDieuKien, dk.DiemToiThieu
            FROM DIEU_KIEN_HOC_PHAN dk JOIN HOC_PHAN hp ON hp.MaHP = dk.MaHP
            WHERE dk.MaHPDieuKien = @maHP ORDER BY dk.MaHP
            """, new { maHP })).ToList();
    }

    public async Task<List<(string MaHP, string MaHPDieuKien)>> TatCaCanhDieuKien()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<(string, string)>("SELECT MaHP, MaHPDieuKien FROM DIEU_KIEN_HOC_PHAN")).ToList();
    }

    public async Task ThemDieuKien(DieuKienNhap dk)
    {
        using var c = db.Tao();
        await c.ExecuteAsync("""
            MERGE DIEU_KIEN_HOC_PHAN AS t
            USING (SELECT @MaHP AS MaHP, @MaHPDieuKien AS MaHPDieuKien) AS s ON t.MaHP = s.MaHP AND t.MaHPDieuKien = s.MaHPDieuKien
            WHEN MATCHED THEN UPDATE SET LoaiDieuKien = @LoaiDieuKien, DiemToiThieu = @DiemToiThieu
            WHEN NOT MATCHED THEN INSERT (MaHP, MaHPDieuKien, LoaiDieuKien, DiemToiThieu) VALUES (@MaHP, @MaHPDieuKien, @LoaiDieuKien, @DiemToiThieu);
            """, dk);
    }

    public async Task XoaDieuKien(string maHP, string maHPDieuKien)
    {
        using var c = db.Tao();
        await c.ExecuteAsync("DELETE FROM DIEU_KIEN_HOC_PHAN WHERE MaHP=@maHP AND MaHPDieuKien=@maHPDieuKien", new { maHP, maHPDieuKien });
    }

    public async Task<List<CTDTInfo>> DanhSachCTDT()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<CTDTInfo>("""
            SELECT ct.MaCTDT, ct.TenNganh, ct.KhoaApDung, ct.TongTinChi,
                   (SELECT COUNT(*) FROM CTDT_HOC_PHAN x WHERE x.MaCTDT = ct.MaCTDT) AS SoHocPhan,
                   ISNULL((SELECT SUM(CAST(hp.SoTinChi AS INT)) FROM CTDT_HOC_PHAN x JOIN HOC_PHAN hp ON hp.MaHP = x.MaHP WHERE x.MaCTDT = ct.MaCTDT), 0) AS TinChiCuaHP,
                   (SELECT COUNT(*) FROM SINH_VIEN sv WHERE sv.MaCTDT = ct.MaCTDT) AS SoSV
            FROM CHUONG_TRINH_DAO_TAO ct ORDER BY ct.KhoaApDung DESC, ct.MaCTDT
            """)).ToList();
    }

    public async Task<CTDTInfo?> LayCTDT(string maCTDT) => (await DanhSachCTDT()).FirstOrDefault(c => c.MaCTDT == maCTDT);

    public async Task<List<HocPhanTrongCTDT>> HocPhanCuaCTDT(string maCTDT)
    {
        using var c = db.Tao();
        return (await c.QueryAsync<HocPhanTrongCTDT>("""
            SELECT hp.*, ct.BatBuoc, ct.HocKyGoiY FROM CTDT_HOC_PHAN ct JOIN HOC_PHAN hp ON hp.MaHP = ct.MaHP
            WHERE ct.MaCTDT = @maCTDT ORDER BY ISNULL(ct.HocKyGoiY, 99), hp.MaHP
            """, new { maCTDT })).ToList();
    }

    public async Task LuuHocPhanVaoCTDT(CTDTHocPhanNhap n)
    {
        using var c = db.Tao();
        await c.ExecuteAsync("""
            MERGE CTDT_HOC_PHAN AS t
            USING (SELECT @MaCTDT AS MaCTDT, @MaHP AS MaHP) AS s ON t.MaCTDT = s.MaCTDT AND t.MaHP = s.MaHP
            WHEN MATCHED THEN UPDATE SET HocKyGoiY = @HocKyGoiY, BatBuoc = @BatBuoc
            WHEN NOT MATCHED THEN INSERT (MaCTDT, MaHP, HocKyGoiY, BatBuoc) VALUES (@MaCTDT, @MaHP, @HocKyGoiY, @BatBuoc);
            """, n);
    }

    public async Task<int> BoKhoiCTDT(string maCTDT, string maHP)
    {
        using var c = db.Tao();
        return await c.ExecuteAsync("DELETE FROM CTDT_HOC_PHAN WHERE MaCTDT=@maCTDT AND MaHP=@maHP", new { maCTDT, maHP });
    }
}

// ======================================================================== UC13 Quản trị
public interface IQuanTriRepository
{
    Task<Dictionary<string, int>> ThongKeVaiTro();
    Task<int> SoTaiKhoanKhoa();
    Task<List<TaiKhoanDong>> DanhSachTaiKhoan(string? vaiTro, string? tuKhoa);
    /// <summary>0 = đã tạo, 1 = tên đăng nhập đã có, 2 = email đã có.</summary>
    Task<int> TaoTaiKhoan(TaiKhoanMoi t, string matKhauBam);
    Task<int> DatHoatDong(string tenDangNhap, bool hoatDong);
    Task<int> DatMatKhau(string tenDangNhap, string matKhauBam);
    Task<KetQuaPhanTrang<NhatKyDong>> NhatKy(LocNhatKy loc, int coTrang);
    Task<List<string>> CacHanhDong();
    Task<List<LopSinhHoat>> CacLopSH();
    Task<List<CTDTInfo>> CacCTDT();
    Task<List<KhoaInfo>> CacKhoa();
    Task<(string Tep, string? ThuMuc)> SaoLuu(string? hauTo = null);
    /// <summary>Các bản sao lưu toàn bộ của CSDL đang dùng, mới nhất trước (lịch sử msdb).</summary>
    Task<List<BanSaoLuu>> CacBanSaoLuu();
    /// <summary>Phục hồi CSDL từ bản sao lưu có mã trong msdb. Trả về tệp đã dùng, null nếu không tìm thấy bản đó.</summary>
    Task<string?> PhucHoi(int maBanSaoLuu);
    /// <summary>Đổi vai trò; khi vướng khóa ngoại thì trả về tên bảng đang tham chiếu.</summary>
    Task<(KetQuaDoiVaiTro KetQua, string? VaiTroCu, string? BangVuong)> DoiVaiTro(YeuCauDoiVaiTro yc);
}

public class QuanTriRepository(IDbConnectionFactory db) : IQuanTriRepository
{
    public async Task<Dictionary<string, int>> ThongKeVaiTro()
    {
        using var c = db.Tao();
        var rows = await c.QueryAsync<(string, int)>("SELECT VaiTro, COUNT(*) FROM NGUOI_DUNG GROUP BY VaiTro");
        return rows.ToDictionary(r => r.Item1, r => r.Item2);
    }

    public async Task<int> SoTaiKhoanKhoa()
    {
        using var c = db.Tao();
        return await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM NGUOI_DUNG WHERE DangHoatDong = 0");
    }

    public async Task<List<TaiKhoanDong>> DanhSachTaiKhoan(string? vaiTro, string? tuKhoa)
    {
        using var c = db.Tao();
        var tk = string.IsNullOrWhiteSpace(tuKhoa) ? null : "%" + tuKhoa.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        return (await c.QueryAsync<TaiKhoanDong>("""
            SELECT TOP 300 nd.TenDangNhap, nd.HoTen, nd.Email, nd.VaiTro, nd.DangHoatDong,
                   CASE nd.VaiTro
                     WHEN 'SINH_VIEN' THEN (SELECT N'Lớp ' + sv.MaLopSH + N' · khóa ' + CAST(sv.KhoaHoc AS NVARCHAR(6)) FROM SINH_VIEN sv WHERE sv.MaSV = nd.TenDangNhap)
                     WHEN 'GIANG_VIEN' THEN (SELECT ISNULL(gv.HocVi + N' · ', N'') + gv.MaKhoa FROM GIANG_VIEN gv WHERE gv.MaGV = nd.TenDangNhap)
                     WHEN 'CHUYEN_VIEN' THEN (SELECT cv.PhongBan FROM CHUYEN_VIEN_DAO_TAO cv WHERE cv.MaCV = nd.TenDangNhap)
                     ELSE N'' END AS ChiTiet
            FROM NGUOI_DUNG nd
            WHERE (@vaiTro IS NULL OR nd.VaiTro = @vaiTro)
              AND (@tk IS NULL OR nd.TenDangNhap LIKE @tk OR nd.HoTen LIKE @tk OR nd.Email LIKE @tk)
            ORDER BY nd.VaiTro, nd.TenDangNhap
            """, new { vaiTro = string.IsNullOrEmpty(vaiTro) ? null : vaiTro, tk })).ToList();
    }

    public async Task<int> TaoTaiKhoan(TaiKhoanMoi t, string matKhauBam)
    {
        using var c = db.Tao();
        await c.OpenAsync();
        if (await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM NGUOI_DUNG WHERE TenDangNhap=@TenDangNhap", t) > 0) return 1;
        if (await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM NGUOI_DUNG WHERE Email=@Email", t) > 0) return 2;
        using var tx = c.BeginTransaction();
        try
        {
            await c.ExecuteAsync("""
                INSERT INTO NGUOI_DUNG (TenDangNhap, MatKhauBam, HoTen, Email, VaiTro) VALUES (@TenDangNhap, @matKhauBam, @HoTen, @Email, @VaiTro)
                """, new { t.TenDangNhap, matKhauBam, t.HoTen, t.Email, t.VaiTro }, tx);
            switch (t.VaiTro)
            {
                case VaiTro.SinhVien:
                    await c.ExecuteAsync("INSERT INTO SINH_VIEN (MaSV, KhoaHoc, MaLopSH, MaCTDT) VALUES (@TenDangNhap, @KhoaHoc, @MaLopSH, @MaCTDT)", t, tx);
                    break;
                case VaiTro.GiangVien:
                    await c.ExecuteAsync("INSERT INTO GIANG_VIEN (MaGV, HocVi, MaKhoa) VALUES (@TenDangNhap, @HocVi, @MaKhoa)", t, tx);
                    break;
                case VaiTro.ChuyenVien:
                    await c.ExecuteAsync("INSERT INTO CHUYEN_VIEN_DAO_TAO (MaCV, PhongBan) VALUES (@TenDangNhap, @PhongBan)", t, tx);
                    break;
                case VaiTro.QuanTri:
                    await c.ExecuteAsync("INSERT INTO QUAN_TRI_VIEN (MaQTV) VALUES (@TenDangNhap)", t, tx);
                    break;
            }
            tx.Commit();
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            tx.Rollback();
            return ex.Message.Contains("Email", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
        }
        return 0;
    }

    public async Task<int> DatHoatDong(string tenDangNhap, bool hoatDong)
    {
        using var c = db.Tao();
        return await c.ExecuteAsync("UPDATE NGUOI_DUNG SET DangHoatDong=@hoatDong WHERE TenDangNhap=@tenDangNhap", new { tenDangNhap, hoatDong });
    }

    public async Task<int> DatMatKhau(string tenDangNhap, string matKhauBam)
    {
        using var c = db.Tao();
        return await c.ExecuteAsync("UPDATE NGUOI_DUNG SET MatKhauBam=@matKhauBam WHERE TenDangNhap=@tenDangNhap", new { tenDangNhap, matKhauBam });
    }

    public async Task<KetQuaPhanTrang<NhatKyDong>> NhatKy(LocNhatKy loc, int coTrang)
    {
        using var c = db.Tao();
        string? Like(string? s) => string.IsNullOrWhiteSpace(s) ? null : "%" + s.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        var trang = Math.Max(1, loc.Trang);
        var p = new
        {
            nguoi = Like(loc.Nguoi),
            hanhDong = string.IsNullOrWhiteSpace(loc.HanhDong) ? null : loc.HanhDong.Trim(),
            tu = loc.TuNgay?.Date,
            den = loc.DenNgay?.Date.AddDays(1),
            bo = (trang - 1) * coTrang,
            coTrang
        };
        const string dieuKien = """
            FROM NHAT_KY_THAO_TAC nk JOIN NGUOI_DUNG nd ON nd.TenDangNhap = nk.TenDangNhap
            WHERE (@nguoi IS NULL OR nk.TenDangNhap LIKE @nguoi OR nd.HoTen LIKE @nguoi)
              AND (@hanhDong IS NULL OR nk.HanhDong = @hanhDong)
              AND (@tu IS NULL OR nk.ThoiDiem >= @tu)
              AND (@den IS NULL OR nk.ThoiDiem < @den)
            """;
        var tong = await c.ExecuteScalarAsync<int>("SELECT COUNT(*) " + dieuKien, p);
        var dong = (await c.QueryAsync<NhatKyDong>(
            "SELECT nk.MaNK, nk.TenDangNhap, nd.HoTen, nk.ThoiDiem, nk.HanhDong, nk.DoiTuong, nk.DiaChiIP " + dieuKien +
            " ORDER BY nk.ThoiDiem DESC, nk.MaNK DESC OFFSET @bo ROWS FETCH NEXT @coTrang ROWS ONLY", p)).ToList();
        return new KetQuaPhanTrang<NhatKyDong> { Dong = dong, Tong = tong, Trang = trang, CoTrang = coTrang };
    }

    public async Task<List<string>> CacHanhDong()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<string>("SELECT DISTINCT HanhDong FROM NHAT_KY_THAO_TAC ORDER BY HanhDong")).ToList();
    }

    public async Task<List<LopSinhHoat>> CacLopSH()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<LopSinhHoat>("SELECT MaLopSH, TenLop, KhoaHoc, MaGVCoVan FROM LOP_SINH_HOAT ORDER BY MaLopSH")).ToList();
    }

    public async Task<List<CTDTInfo>> CacCTDT()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<CTDTInfo>("SELECT MaCTDT, TenNganh, KhoaApDung, TongTinChi FROM CHUONG_TRINH_DAO_TAO ORDER BY MaCTDT")).ToList();
    }

    public async Task<List<KhoaInfo>> CacKhoa()
    {
        using var c = db.Tao();
        return (await c.QueryAsync<KhoaInfo>("SELECT MaKhoa, TenKhoa FROM KHOA ORDER BY TenKhoa")).ToList();
    }

    /// <summary>BACKUP DATABASE ra thư mục sao lưu mặc định của SQL Server. Ném SqlException nếu thiếu quyền.</summary>
    public async Task<(string Tep, string? ThuMuc)> SaoLuu(string? hauTo = null)
    {
        using var c = db.Tao();
        await c.OpenAsync();
        var tenDb = c.Database;
        // Thêm mili giây để hai lần sao lưu liền nhau không ghi đè cùng một tệp (WITH INIT).
        var tep = $"{tenDb}_{DateTime.Now:yyyyMMdd_HHmmss_fff}{hauTo}.bak";
        string? thuMuc = null;
        try { thuMuc = await c.ExecuteScalarAsync<string?>("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500))"); }
        catch (SqlException) { }
        // Tên tệp không có đường dẫn: SQL Server ghi vào thư mục sao lưu mặc định của phiên bản.
        await c.ExecuteAsync($"BACKUP DATABASE [{tenDb.Replace("]", "]]")}] TO DISK = @tep WITH INIT, NAME = @ten", new { tep, ten = "Sao lưu " + tenDb }, commandTimeout: 600);
        return (tep, thuMuc);
    }

    private const string SqlBanSaoLuu = """
        SELECT bs.backup_set_id AS Ma, mf.physical_device_name AS Tep, bs.backup_finish_date AS ThoiGian,
               CAST(bs.backup_size AS DECIMAL(20,0)) AS KichThuoc, CAST(bs.position AS INT) AS ViTri
        FROM msdb.dbo.backupset bs
        JOIN msdb.dbo.backupmediafamily mf ON mf.media_set_id = bs.media_set_id
        WHERE bs.database_name = @tenDb AND bs.type = 'D' AND mf.device_type IN (2, 102) AND mf.family_sequence_number = 1
        """;

    public async Task<List<BanSaoLuu>> CacBanSaoLuu()
    {
        using var c = db.Tao();
        await c.OpenAsync();
        var ds = (await c.QueryAsync<BanSaoLuu>($"SELECT TOP 20 * FROM ({SqlBanSaoLuu}) x ORDER BY ThoiGian DESC", new { tenDb = c.Database })).ToList();
        foreach (var b in ds)
        {
            // sys.dm_os_file_exists có từ SQL Server 2017; thiếu quyền hoặc bản cũ thì để null.
            try { b.TonTai = await c.ExecuteScalarAsync<bool>("SELECT file_exists FROM sys.dm_os_file_exists(@Tep)", new { b.Tep }); }
            catch (SqlException) { b.TonTai = null; }
        }
        return ds;
    }

    public async Task<string?> PhucHoi(int maBanSaoLuu)
    {
        string tep, tenDb;
        int viTri;
        using (var c = db.Tao())
        {
            await c.OpenAsync();
            tenDb = c.Database;
            var ban = await c.QuerySingleOrDefaultAsync<BanSaoLuu>(
                $"SELECT * FROM ({SqlBanSaoLuu}) x WHERE Ma = @maBanSaoLuu", new { tenDb, maBanSaoLuu });
            if (ban is null) return null;
            (tep, viTri) = (ban.Tep, ban.ViTri);
        }
        // Mã bản sao lưu đã lọc theo tên CSDL nên đường dẫn tệp lấy từ msdb, không lấy từ người dùng.
        var ten = "[" + tenDb.Replace("]", "]]") + "]";
        SqlConnection.ClearAllPools();
        try
        {
            using var c = db.Tao();
            await c.OpenAsync();
            // Ngắt các kết nối khác rồi rời CSDL trong cùng một lô để không ai chen vào trước lệnh RESTORE.
            await c.ExecuteAsync($"""
                ALTER DATABASE {ten} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                USE master;
                RESTORE DATABASE {ten} FROM DISK = @tep WITH FILE = @viTri, REPLACE;
                """, new { tep, viTri }, commandTimeout: 900);
        }
        finally
        {
            SqlConnection.ClearAllPools();
            // Dù phục hồi thành công hay lỗi, trả CSDL về chế độ nhiều người dùng.
            string csMaster;
            using (var tam = db.Tao()) csMaster = new SqlConnectionStringBuilder(tam.ConnectionString) { InitialCatalog = "master" }.ConnectionString;
            await using var m = new SqlConnection(csMaster);
            await m.OpenAsync();
            await m.ExecuteAsync($"IF DB_ID(@tenDb) IS NOT NULL ALTER DATABASE {ten} SET MULTI_USER", new { tenDb });
        }
        // Bản sao lưu có thể có trước một số script nâng cấp: chạy lại (các script chạy lại không lỗi).
        using (var c = db.Tao())
        {
            await c.OpenAsync();
            await DbInitializer.ChayNangCap(c, Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance);
        }
        return tep;
    }

    public async Task<(KetQuaDoiVaiTro KetQua, string? VaiTroCu, string? BangVuong)> DoiVaiTro(YeuCauDoiVaiTro yc)
    {
        using var c = db.Tao();
        await c.OpenAsync();
        using var tx = c.BeginTransaction();
        var cu = await c.ExecuteScalarAsync<string?>(
            "SELECT VaiTro FROM NGUOI_DUNG WITH (UPDLOCK) WHERE TenDangNhap = @TenDangNhap", yc, tx);
        if (cu is null) return (KetQuaDoiVaiTro.KhongTimThay, null, null);
        if (cu == VaiTro.SinhVien) return (KetQuaDoiVaiTro.LaSinhVien, cu, null);
        if (cu == yc.VaiTro) return (KetQuaDoiVaiTro.TrungVaiTro, cu, null);
        try
        {
            var xoa = cu switch
            {
                VaiTro.GiangVien => "DELETE FROM GIANG_VIEN WHERE MaGV = @TenDangNhap",
                VaiTro.ChuyenVien => "DELETE FROM CHUYEN_VIEN_DAO_TAO WHERE MaCV = @TenDangNhap",
                _ => "DELETE FROM QUAN_TRI_VIEN WHERE MaQTV = @TenDangNhap",
            };
            await c.ExecuteAsync(xoa, yc, tx);
            var them = yc.VaiTro switch
            {
                VaiTro.GiangVien => "INSERT INTO GIANG_VIEN (MaGV, HocVi, MaKhoa) VALUES (@TenDangNhap, @HocVi, @MaKhoa)",
                VaiTro.ChuyenVien => "INSERT INTO CHUYEN_VIEN_DAO_TAO (MaCV, PhongBan) VALUES (@TenDangNhap, @PhongBan)",
                _ => "INSERT INTO QUAN_TRI_VIEN (MaQTV) VALUES (@TenDangNhap)",
            };
            await c.ExecuteAsync(them, yc, tx);
            await c.ExecuteAsync("UPDATE NGUOI_DUNG SET VaiTro = @VaiTro WHERE TenDangNhap = @TenDangNhap", yc, tx);
            tx.Commit();
            return (KetQuaDoiVaiTro.DaDoi, cu, null);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            tx.Rollback();
            var m = System.Text.RegularExpressions.Regex.Match(ex.Message, @"table ""(?:dbo\.)?([^""]+)""");
            return (KetQuaDoiVaiTro.VuongDuLieu, cu, m.Success ? m.Groups[1].Value : null);
        }
    }
}
