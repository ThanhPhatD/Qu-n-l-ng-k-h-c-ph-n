namespace QLDKHP.Web.Models;

/// <summary>Kiểu liệt kê LyDoTuChoi (Bảng 4.3): mỗi giá trị ứng với một ngoại lệ của UC04.1.</summary>
public enum LyDoTuChoi
{
    NgoaiThoiGian,      // 2a
    TaiKhoanBiKhoa,     // tiền điều kiện
    DaCoLopCungHP,      // 5a
    ChuaDatTienQuyet,   // 6a
    TrungLich,          // 7a
    LopDay,             // 8a, 10a
    VuotTinChi,         // 9a
    DaDangKy,           // bấm đăng ký hai lần
    KhongHopLe
}

/// <summary>Kết quả trả về giao diện thay cho đúng/sai (Hình 4.3): mang lý do và nội dung chi tiết.</summary>
public class KetQuaDangKy
{
    public bool ThanhCong { get; init; }
    public LyDoTuChoi? LyDo { get; init; }
    public string TieuDe { get; init; } = "";
    public string ChiTiet { get; init; } = "";

    public static KetQuaDangKy Ok(string tieuDe, string chiTiet = "") =>
        new() { ThanhCong = true, TieuDe = tieuDe, ChiTiet = chiTiet };

    public static KetQuaDangKy TuChoi(LyDoTuChoi lyDo, string tieuDe, string chiTiet) =>
        new() { ThanhCong = false, LyDo = lyDo, TieuDe = tieuDe, ChiTiet = chiTiet };
}

/// <summary>Kết quả chung cho các thao tác của Phòng Đào tạo.</summary>
public record KetQuaThaoTac(bool ThanhCong, string ThongDiep);

/// <summary>Một dòng kết quả kiểm tra lịch ở WF3: ok, loi (phải sửa), canhbao.</summary>
public record DongKiemTra(string Muc, string NoiDung);
