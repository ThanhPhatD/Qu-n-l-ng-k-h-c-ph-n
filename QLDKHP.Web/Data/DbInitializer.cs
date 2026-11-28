using System.Text.RegularExpressions;
using Dapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using QLDKHP.Web.Models;

namespace QLDKHP.Web.Data;

/// <summary>
/// Lần chạy đầu: tạo CSDL, chạy nguyên file Nhom2_GD4_CSDL.sql (giai đoạn 4) rồi nạp dữ liệu mẫu để chạy thử.
/// Các lần sau thấy bảng đã có thì bỏ qua.
/// </summary>
public static class DbInitializer
{
    public const string MatKhauMau = "123456";

    public static async Task KhoiTaoAsync(IConfiguration cfg, ILogger logger)
    {
        var cs = cfg.GetConnectionString("Default")!;
        var b = new SqlConnectionStringBuilder(cs);
        var tenDb = b.InitialCatalog;
        b.InitialCatalog = "master";

        await using (var master = new SqlConnection(b.ConnectionString))
        {
            if (await master.ExecuteScalarAsync<int?>("SELECT DB_ID(@tenDb)", new { tenDb }) is null)
            {
                logger.LogInformation("Tạo cơ sở dữ liệu {Db}", tenDb);
                await master.ExecuteAsync($"CREATE DATABASE [{tenDb.Replace("]", "]]")}]");
            }
        }

        await using var c = new SqlConnection(cs);
        await c.OpenAsync();
        if (await c.ExecuteScalarAsync<int?>("SELECT OBJECT_ID('dbo.LOP_HOC_PHAN')") is null)
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Database", "Nhom2_GD4_CSDL.sql");
            logger.LogInformation("Chạy script {Path}", path);
            var script = await File.ReadAllTextAsync(path);
            foreach (var batch in Regex.Split(script, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                if (!string.IsNullOrWhiteSpace(batch))
                    await c.ExecuteAsync(batch);
        }

        if (await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM NGUOI_DUNG") == 0)
        {
            logger.LogInformation("Nạp dữ liệu mẫu");
            await NapDuLieuMau(c);
        }

        await ChayNangCap(c, logger);
    }

    /// <summary>Chạy các script trong Database/NangCap theo thứ tự tên (mỗi script tự kiểm tra để chạy lại không lỗi).</summary>
    internal static async Task ChayNangCap(SqlConnection c, ILogger logger)
    {
        var thuMuc = Path.Combine(AppContext.BaseDirectory, "Database", "NangCap");
        if (!Directory.Exists(thuMuc)) return;
        foreach (var file in Directory.GetFiles(thuMuc, "*.sql").OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))
        {
            logger.LogInformation("Nâng cấp CSDL: {File}", Path.GetFileName(file));
            var script = await File.ReadAllTextAsync(file);
            foreach (var batch in Regex.Split(script, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
                if (!string.IsNullOrWhiteSpace(batch))
                    await c.ExecuteAsync(batch);
        }
    }

    private static async Task NapDuLieuMau(SqlConnection c)
    {
        using var tx = c.BeginTransaction();
        var hasher = new PasswordHasher<NguoiDung>();
        var bam = hasher.HashPassword(new NguoiDung(), MatKhauMau);
        var now = DateTime.Now;

        Task Exec(string sql, object? p = null) => c.ExecuteAsync(sql, p, tx);

        async Task NguoiDungMoi(string ten, string hoTen, string vaiTro) =>
            await Exec("INSERT INTO NGUOI_DUNG (TenDangNhap, MatKhauBam, HoTen, Email, VaiTro) VALUES (@ten, @bam, @hoTen, @email, @vaiTro)",
                new { ten, bam, hoTen, email = $"{ten}@demo.local", vaiTro });

        await Exec("INSERT INTO KHOA VALUES ('VCNS', N'Viện Công nghệ số')");

        // Giảng viên, chuyên viên, quản trị
        var gv = new[] { ("gv01", "Trần Minh Khoa", "ThS."), ("gv02", "Phạm Thu Hà", "TS."), ("gv03", "Võ Quốc Bảo", "ThS.") };
        foreach (var (ma, hoTenGV, hv) in gv)
        {
            await NguoiDungMoi(ma, hoTenGV, VaiTro.GiangVien);
            await Exec("INSERT INTO GIANG_VIEN (MaGV, HocVi, MaKhoa) VALUES (@ma, @hv, 'VCNS')", new { ma, hv });
        }
        await NguoiDungMoi("pdt01", "Nguyễn Thị Lan", VaiTro.ChuyenVien);
        await Exec("INSERT INTO CHUYEN_VIEN_DAO_TAO VALUES ('pdt01', N'Phòng Đào tạo')");
        await NguoiDungMoi("admin", "Quản trị hệ thống", VaiTro.QuanTri);
        await Exec("INSERT INTO QUAN_TRI_VIEN VALUES ('admin')");

        await Exec("INSERT INTO LOP_SINH_HOAT VALUES ('D24CNTT04', N'Công nghệ thông tin K24 – lớp 04', 2024, 'gv01')");
        await Exec("INSERT INTO LOP_SINH_HOAT VALUES ('D24CNTT05', N'Công nghệ thông tin K24 – lớp 05', 2024, 'gv03')");
        await Exec("INSERT INTO CHUONG_TRINH_DAO_TAO VALUES ('CNTT-K24', N'Công nghệ thông tin', 2024, 150)");

        // Học phần và chương trình đào tạo
        var hp = new (string Ma, string Ten, int Tc, string Loai, int Hk)[]
        {
            ("INF0123", "Nhập môn lập trình", 3, "Lý thuyết", 1),
            ("INF0234", "Lập trình hướng đối tượng", 3, "Lý thuyết", 2),
            ("INF0345", "Cấu trúc dữ liệu và giải thuật", 3, "Lý thuyết", 3),
            ("INF0456", "Phân tích, thiết kế hướng đối tượng", 3, "Lý thuyết", 5),
            ("INF0467", "Cơ sở dữ liệu nâng cao", 3, "Lý thuyết", 5),
            ("INF0512", "Lập trình Web", 3, "Thực hành", 5),
            ("INF0523", "Mạng máy tính", 3, "Lý thuyết", 5),
            ("INF0611", "Trí tuệ nhân tạo", 3, "Lý thuyết", 6),
            ("INF0702", "Phát triển ứng dụng di động", 3, "Thực hành", 6),
            ("ENG0203", "Tiếng Anh 3", 2, "Lý thuyết", 4),
            ("POL0102", "Kinh tế chính trị Mác – Lênin", 2, "Lý thuyết", 4),
        };
        foreach (var h in hp)
        {
            await Exec("INSERT INTO HOC_PHAN VALUES (@Ma, @Ten, @Tc, @Loai, 'VCNS')", new { h.Ma, h.Ten, h.Tc, h.Loai });
            await Exec("INSERT INTO CTDT_HOC_PHAN VALUES ('CNTT-K24', @Ma, @Hk, 1)", new { h.Ma, h.Hk });
        }
        await Exec("INSERT INTO DIEU_KIEN_HOC_PHAN VALUES ('INF0234', 'INF0123', 'TIEN_QUYET', 4.0)");
        await Exec("INSERT INTO DIEU_KIEN_HOC_PHAN VALUES ('INF0456', 'INF0234', 'TIEN_QUYET', 4.0)");
        await Exec("INSERT INTO DIEU_KIEN_HOC_PHAN VALUES ('INF0611', 'INF0345', 'TIEN_QUYET', 4.0)");
        await Exec("INSERT INTO DIEU_KIEN_HOC_PHAN VALUES ('INF0467', 'INF0345', 'HOC_TRUOC', NULL)");
        await Exec("INSERT INTO DIEU_KIEN_HOC_PHAN VALUES ('INF0702', 'INF0512', 'TIEN_QUYET', 4.0)");

        // Sinh viên: 5 thành viên nhóm + sinh viên mẫu để lớp có sẵn sĩ số
        var nhom = new[]
        {
            ("2424802010011", "Nguyễn Ngọc Tiến"), ("2424802010069", "Lê Thanh Phát"), ("2424802010301", "Lê Trần Chiến"),
            ("2424802010282", "Nguyễn Phạm Thúy An"), ("2424802010395", "Lương Thị Hồng Nguyên"),
        };
        string[] ho = { "Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Huỳnh", "Phan", "Võ", "Đặng", "Bùi", "Đỗ", "Ngô" };
        string[] dem = { "Văn", "Thị", "Minh", "Ngọc", "Thanh", "Quốc", "Gia", "Hoài", "Bảo", "Khánh" };
        string[] ten = { "An", "Bình", "Chi", "Dũng", "Giang", "Hải", "Hạnh", "Khoa", "Linh", "Long", "Mai", "Nam", "Nhi", "Phúc", "Quân", "Tâm", "Thảo", "Trang", "Tú", "Vy" };
        var tatCaSV = new List<string>();
        var rnd = new Random(2026);
        foreach (var (ma, hoTen) in nhom)
        {
            await NguoiDungMoi(ma, hoTen, VaiTro.SinhVien);
            await Exec("INSERT INTO SINH_VIEN (MaSV, KhoaHoc, MaLopSH, MaCTDT) VALUES (@ma, 2024, 'D24CNTT04', 'CNTT-K24')", new { ma });
        }
        var mau = new List<string>();
        for (var i = 1; i <= 100; i++)
        {
            var ma = $"2424802019{i:000}";
            await NguoiDungMoi(ma, $"{ho[rnd.Next(ho.Length)]} {dem[rnd.Next(dem.Length)]} {ten[rnd.Next(ten.Length)]}", VaiTro.SinhVien);
            await Exec("INSERT INTO SINH_VIEN (MaSV, KhoaHoc, MaLopSH, MaCTDT) VALUES (@ma, 2024, @lop, 'CNTT-K24')",
                new { ma, lop = i % 2 == 0 ? "D24CNTT04" : "D24CNTT05" });
            mau.Add(ma);
        }
        tatCaSV.AddRange(nhom.Select(n => n.Item1));
        tatCaSV.AddRange(mau);

        // Kết quả học tập: đã đạt 3 học phần nền tảng, chưa học Lập trình Web
        long maKQ = 1;
        foreach (var sv in tatCaSV)
            foreach (var (mahp, diem) in new[] { ("INF0123", 7.5m), ("INF0234", 6.8m), ("INF0345", 7.0m) })
                await Exec("INSERT INTO KET_QUA_HOC_TAP VALUES (@maKQ, @sv, @mahp, '20251', @diem, 'B', 1)",
                    new { maKQ = maKQ++, sv, mahp, diem });

        // Học kỳ và đợt đăng ký: đợt đang mở tính từ thời điểm nạp dữ liệu
        await Exec("INSERT INTO HOC_KY VALUES ('20261', '2026-2027', 'CHINH', '2026-09-07', '2027-01-10')");
        await Exec("INSERT INTO HOC_KY VALUES ('20262', '2026-2027', 'CHINH', '2027-01-25', '2027-06-06')");
        await Exec("""
            INSERT INTO DOT_DANG_KY (MaHK, KhoaApDung, ThoiGianMo, ThoiGianDong, HanDieuChinh, TinChiToiThieu, TinChiToiDa, TrangThai)
            VALUES ('20262', 2024, @mo, @dong, @han, 14, 25, 'DANG_MO')
            """, new { mo = now.Date.AddDays(-2).AddHours(7), dong = now.Date.AddDays(12).AddHours(23).AddMinutes(59), han = now.Date.AddDays(26).AddHours(23).AddMinutes(59) });
        await Exec("""
            INSERT INTO DOT_DANG_KY (MaHK, KhoaApDung, ThoiGianMo, ThoiGianDong, HanDieuChinh, TinChiToiThieu, TinChiToiDa, TrangThai)
            VALUES ('20262', 2025, @mo, @dong, @han, 14, 25, 'CHUA_MO')
            """, new { mo = now.Date.AddDays(14).AddHours(7), dong = now.Date.AddDays(24), han = now.Date.AddDays(30) });

        foreach (var (ma, suc, loai) in new[] { ("A1.101", 70, "Lý thuyết"), ("A1.102", 60, "Lý thuyết"), ("B2.201", 45, "Lý thuyết"),
                                                ("B2.202", 45, "Lý thuyết"), ("LAB.301", 35, "Phòng máy") })
            await Exec("INSERT INTO PHONG_HOC VALUES (@ma, @suc, @loai)", new { ma, suc, loai });

        var hocPhanCua = mau.ToDictionary(sv => sv, _ => new HashSet<string>());
        var lichCua = mau.ToDictionary(sv => sv, _ => new List<LichHoc>());

        // Lớp học phần HK2: (mã, HP, GV, max, min, đã ĐK, trạng thái, lịch[thứ, tiết, số tiết, phòng])
        var lop = new (string Ma, string Hp, string? Gv, int Max, int Min, int Da, string Tt, (int Thu, int Tiet, int So, string Phong)[] Lich)[]
        {
            ("INF0456.20262.01", "INF0456", "gv01", 60, 20, 35, "DANG_MO", new[] { (2, 1, 4, "A1.101") }),
            ("INF0456.20262.02", "INF0456", "gv01", 40, 20, 39, "DANG_MO", new[] { (4, 7, 4, "B2.201") }),
            ("INF0467.20262.01", "INF0467", "gv01", 50, 20, 20, "DANG_MO", new[] { (3, 1, 4, "A1.102") }),
            ("INF0512.20262.01", "INF0512", "gv02", 35, 15, 30, "DANG_MO", new[] { (2, 1, 4, "LAB.301") }),
            ("INF0512.20262.02", "INF0512", "gv02", 35, 15, 12, "DANG_MO", new[] { (5, 7, 4, "LAB.301") }),
            ("INF0523.20262.01", "INF0523", "gv03", 40, 20, 8, "DANG_MO", new[] { (6, 1, 4, "B2.202") }),
            ("INF0611.20262.01", "INF0611", "gv03", 40, 20, 40, "DANG_MO", new[] { (3, 7, 4, "B2.201") }),
            ("INF0702.20262.01", "INF0702", "gv02", 35, 15, 5, "DANG_MO", new[] { (7, 1, 4, "LAB.301") }),
            ("ENG0203.20262.01", "ENG0203", "gv03", 40, 20, 10, "DANG_MO", new[] { (4, 1, 3, "B2.202") }),
            ("POL0102.20262.01", "POL0102", "gv03", 60, 20, 3, "DANG_MO", new[] { (5, 1, 3, "A1.101") }),
            ("POL0102.20262.02", "POL0102", "gv03", 60, 20, 30, "DANG_MO", new[] { (6, 7, 3, "A1.102") }),
            ("INF0523.20262.02", "INF0523", null, 40, 20, 0, "CHO_CONG_BO", new[] { (7, 7, 4, "B2.202") }),
        };
        foreach (var l in lop)
        {
            await Exec("""
                INSERT INTO LOP_HOC_PHAN (MaLHP, MaHP, MaHK, MaGV, SiSoToiDa, SiSoToiThieu, SiSoHienTai, TrangThai, GhiChu)
                VALUES (@Ma, @Hp, '20262', @Gv, @Max, @Min, @Da, @Tt, @GhiChu)
                """, new { l.Ma, l.Hp, l.Gv, l.Max, l.Min, l.Da, l.Tt, GhiChu = l.Gv is null ? "Chưa phân công" : null });
            foreach (var (thu, tiet, so, phong) in l.Lich)
                await Exec("INSERT INTO LICH_HOC (MaLHP, MaPhong, Thu, TietBatDau, SoTiet, TuanBatDau, TuanKetThuc) VALUES (@ma, @phong, @thu, @tiet, @so, 1, 15)",
                    new { ma = l.Ma, phong, thu, tiet, so });
            // Sinh viên mẫu đã đăng ký trước (không dùng 5 tài khoản của nhóm). Dữ liệu mẫu cũng tuân theo
            // BR3 (mỗi học phần một lớp) và QT-02 (không trùng lịch) như khi đăng ký qua hệ thống.
            var lichLop = l.Lich.Select(x => new LichHoc { Thu = (byte)x.Thu, TietBatDau = (byte)x.Tiet, SoTiet = (byte)x.So, TuanBatDau = 1, TuanKetThuc = 15 }).ToList();
            var chon = mau.OrderBy(_ => rnd.Next())
                .Where(sv => !hocPhanCua[sv].Contains(l.Hp) && !lichCua[sv].Any(a => lichLop.Any(b => b.TrungVoi(a))))
                .Take(l.Da).ToList();
            if (chon.Count < l.Da) throw new InvalidOperationException($"Không đủ sinh viên mẫu cho lớp {l.Ma}");
            foreach (var (sv, k) in chon.Select((sv, k) => (sv, k)))
            {
                hocPhanCua[sv].Add(l.Hp);
                lichCua[sv].AddRange(lichLop);
                await Exec("INSERT INTO DANG_KY (MaSV, MaLHP, ThoiDiemDangKy) VALUES (@sv, @ma, @t)",
                    new { sv, ma = l.Ma, t = now.Date.AddDays(-2).AddHours(7).AddSeconds(37 * k + rnd.Next(30)) });
            }
        }

        // Lê Thanh Phát đã đăng ký sẵn Tiếng Anh 3 để màn hình có dữ liệu
        await Exec("INSERT INTO DANG_KY (MaSV, MaLHP, ThoiDiemDangKy) VALUES ('2424802010069', 'ENG0203.20262.01', @t)", new { t = now.AddHours(-20) });
        await Exec("UPDATE LOP_HOC_PHAN SET SiSoHienTai = SiSoHienTai + 1 WHERE MaLHP = 'ENG0203.20262.01'");
        await Exec("""
            INSERT INTO THONG_BAO (TenDangNhap, TieuDe, NoiDung)
            SELECT TenDangNhap, N'Đợt đăng ký học kỳ 2 đã mở', N'Khóa 2024 đăng ký từ nay đến hết ngày ' + FORMAT(@dong, 'dd/MM/yyyy') + N'. Mức tín chỉ cho phép: 14–25.'
            FROM NGUOI_DUNG WHERE TenDangNhap IN ('2424802010011','2424802010069','2424802010301','2424802010282','2424802010395')
            """, new { dong = now.Date.AddDays(12) });

        tx.Commit();
    }
}
