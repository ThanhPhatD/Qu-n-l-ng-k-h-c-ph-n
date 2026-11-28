# Hệ thống quản lý đăng ký học phần – Nhóm 2 (VCNS.CQ.T106)

Ứng dụng web cài đặt theo báo cáo `Nhom2_GD5_Bao_cao_hoan_chinh.docx`: ASP.NET Core MVC (.NET 8) và SQL Server,
dùng nguyên file `Nhom2_GD4_CSDL.sql` của giai đoạn 4 (21 bảng, hai thủ tục `sp_GiuChoVaDangKy`, `sp_HuyDangKy`).

## Chạy ứng dụng

Yêu cầu: .NET 8 SDK, SQL Server chạy trên máy (`localhost`, đăng nhập Windows).

- **Visual Studio 2022:** mở `QLDKHP.sln`, chọn profile `http`, bấm F5.
- **VS Code / dòng lệnh:**
  ```
  dotnet run --project QLDKHP.Web --launch-profile http
  ```
  rồi mở http://localhost:5084

Lần chạy đầu, ứng dụng tự tạo CSDL `DKHP_Nhom2_App`, chạy `QLDKHP.Web/Database/Nhom2_GD4_CSDL.sql` rồi nạp dữ liệu mẫu
(học kỳ 2 năm học 2026–2027, đợt đăng ký khóa 2024 đang mở). Muốn làm lại từ đầu thì xóa CSDL này và chạy lại.
Đổi máy chủ SQL trong `QLDKHP.Web/appsettings.json` (chuỗi `ConnectionStrings:Default`).

## Tài khoản chạy thử (mật khẩu `123456`)

| Vai trò | Tài khoản | Ghi chú |
|---|---|---|
| Sinh viên | `2424802010069`, `2424802010011`, `2424802010301`, `2424802010282`, `2424802010395` | 5 thành viên nhóm, đã đạt 3 học phần nền tảng |
| Phòng Đào tạo | `pdt01` | |
| Giảng viên | `gv01`, `gv02`, `gv03` | `gv01`, `gv03` là cố vấn học tập |
| Quản trị | `admin` | |

## Ba màn hình, ứng với wireframe trong báo cáo

| Màn hình | Đường dẫn | Wireframe, use case |
|---|---|---|
| Đăng ký học phần (sinh viên) | `/SinhVien` | WF1 + WF2 gộp một trang: UC04.1, UC04.2, UC05, UC06, luồng 4a gửi yêu cầu mở lớp |
| Quản lý lớp học phần (Phòng Đào tạo) | `/DaoTao` | WF4 + WF3 (hộp thoại): UC10.1, UC10.2, CN-09, mở/đóng đợt |
| Lớp của tôi (giảng viên) | `/GiangVien` | WF5: UC07, CN-11, tải danh sách (CSV mở bằng Excel) |

Dữ liệu mẫu có sẵn các tình huống để demo: lớp `INF0456.20262.02` còn đúng 1 chỗ, `INF0611.20262.01` đã đầy,
`INF0512.20262.01` trùng lịch với `INF0456.20262.01`, `INF0702` thiếu tiên quyết, `POL0102.20262.01` thiếu sĩ số (để đóng rồi ghép),
`INF0523.20262.02` chưa phân công giảng viên (không công bố được).

## Mã hóa đường dẫn

Tham số trên URL (mã học phần `?hp=`, mã lớp `?lop=`, link tải Excel) được mã hóa bằng ASP.NET Core Data Protection
(`Services/MaHoaDuongDan.cs`). Mã gắn với tài khoản đang đăng nhập: sửa tay hoặc gửi link cho người khác thì không dùng được
(trang mở mục mặc định, link Excel trả 404). Các thao tác thay đổi dữ liệu đều gửi bằng POST, không đưa mã lên URL.

## Giao diện điện thoại

Dưới 768px các bảng chuyển thành thẻ có nhãn cột, thời khóa biểu chuyển thành danh sách theo ngày, hộp thoại mở lớp và ghép lớp
hiện toàn màn hình, thanh menu thu gọn. Toàn bộ nằm ở cuối `wwwroot/css/site.css`.

## Cấu trúc mã nguồn (theo kiến trúc 4 tầng, Hình 4.1)

| Thư mục | Nội dung | Tương ứng trong báo cáo |
|---|---|---|
| `Views/`, `Controllers/` | Tầng giao diện: lớp biên GiaoDienDangKy, GiaoDienQuanLyLop, GiaoDienDanhSachLop | Bảng 3.4, mục 4.4 |
| `Services/DieuKhienDangKy.cs` | Lớp điều khiển UC04.1, UC04.2; thứ tự kiểm tra theo Bảng 4.4 và Hình 3.4 | Hình 4.3 |
| `Services/DieuKhienLopHocPhan.cs` | Mở lớp, kiểm tra lịch, công bố, đóng, chốt, hủy, ghép lớp | UC10.1, UC10.2, Bảng 3.6 |
| `Models/` | Lớp thực thể và KetQuaDangKy, LyDoTuChoi | Hình 4.2, Bảng 4.3 |
| `Data/Repositories.cs` | ILopHocPhanRepository, IDangKyRepository; chỉ tầng này viết SQL | Hình 4.3, mục 4.3.5 |
| `Data/DbInitializer.cs` | Tạo CSDL từ script GĐ4 và nạp dữ liệu mẫu | |

## Khác biệt so với báo cáo

- Hệ thống Kế hoạch – Tài chính nằm ngoài phạm vi nên `KetNoiKHTCGiaLap` tính học phí giả lập 450.000 đ/tín chỉ.
- Mật khẩu băm bằng `PasswordHasher` của ASP.NET Core (PBKDF2) thay cho bcrypt ghi ở Bảng 4.7; cột `MatKhauBam` giữ nguyên.
- CSDL dùng đúng file SQL giai đoạn 4, nên phần bổ sung ở Chương 5 (bảng `LICH_CO_THE_DAY`, cột `GVDaXacNhan`, `HanDoiDacBiet`)
  chưa có. Khi ghép lớp làm sinh viên trùng lịch, hệ thống vẫn cảnh báo trước và gửi thông báo theo BR8, nhưng chưa lưu hạn đổi đặc biệt.
- Mức tín chỉ tối thiểu chỉ xét khi hủy trong thời gian điều chỉnh (sau giờ đóng đợt), để sinh viên còn đang xếp lịch thì hủy tự do.

## Chức năng bổ sung (phát triển tiếp, 28/11/2026)

Tài khoản quản trị: `admin` (mật khẩu `123456`). Cố vấn học tập: `gv01` (lớp D24CNTT04), `gv03` (lớp D24CNTT05).
Các mục mới nằm trên thanh chức năng dưới thanh menu, hiện theo vai trò.

| Đợt | Chức năng | Đường dẫn | Vai trò |
|---|---|---|---|
| 1 | Duyệt yêu cầu hủy đăng ký (UC08) | `/DuyetHuy` | CVHT (lớp mình), PĐT, quản trị |
| 1 | Sửa lớp, phân công lại giảng viên (UC10): nút bút chì / "Phân công" trên bảng lớp | `/DaoTao` | PĐT |
| 1 | Thiết lập đợt đăng ký: tạo, sửa, xóa, mở/đóng (UC11) | `/DotDangKy` | PĐT |
| 2 | Tài khoản cá nhân, đổi email, đổi mật khẩu (UC02) | `/TaiKhoan` | mọi vai trò |
| 2 | Theo dõi đăng ký lớp cố vấn, nhắc SV chưa đủ tín chỉ (UC08) | `/CoVan` | CVHT |
| 2 | Học phần, điều kiện tiên quyết, CTĐT, nhập CSV (UC09) | `/HocPhan` | PĐT, quản trị |
| 2 | Quản trị tài khoản (tạo, khóa, đặt lại mật khẩu, đổi vai trò), nhật ký, sao lưu và phục hồi (UC13) | `/QuanTri` | quản trị |
| 3 | Thống kê sĩ số, SV chưa đủ tín chỉ, xuất CSV (UC12) | `/ThongKe` | PĐT, quản trị |
| 3 | In phiếu đăng ký; TKB tuần, xuất CSV/ICS (UC04, UC05) | `/InAn/PhieuDangKy`, `/ThoiKhoaBieu` | SV |
| 3 | Lịch giảng dạy (UC07) | `/ThoiKhoaBieu/GiangVien` | GV |
| 3 | Tra cứu học phần, lớp (UC03) | `/TraCuu` | mọi vai trò |

Mã mới nằm trong file riêng của từng đợt (`*Dot1/2/3*`, `Services/MoRong/DichVuDot*.cs`, `Views/Shared/_MenuDot*.cshtml`, `wwwroot/css/dot*.css`).
Script trong `Database/NangCap/` chạy mỗi lần khởi động (chạy lại không lỗi); `Dot1_DuLieuDemo.sql` tạo sẵn 3 yêu cầu hủy chờ duyệt để demo.

## Kiểm thử tự động

Dự án `QLDKHP.Tests` (xUnit) kiểm thử đăng ký, hủy đăng ký và duyệt yêu cầu hủy:

- Kiểm thử đơn vị (`DangKyTests`, `HuyDangKyTests`, `DuyetHuyTests`, `QuyTacThucTheTests`): lớp điều khiển chạy với repository giả (NSubstitute), không cần CSDL.
- Kiểm thử tích hợp (`TichHop/`): chạy qua repository và thủ tục `sp_GiuChoVaDangKy`, `sp_HuyDangKy` thật. Mỗi lớp kiểm thử tự tạo CSDL `DKHP_KiemThu_xxxx` bằng `DbInitializer` rồi xóa khi xong. Máy chủ mặc định `localhost` (đăng nhập Windows), đổi bằng biến môi trường `QLDKHP_TEST_SQL`. Không kết nối được SQL Server thì các bài này được bỏ qua (Skipped).

```
dotnet test                                  # tất cả
dotnet test --filter "Loai!=TichHop"         # chỉ kiểm thử đơn vị
```

## Tài liệu thiết kế

Thư mục `TaiLieu/`: biểu đồ lớp, biểu đồ tuần tự (Mermaid, kèm bản PlantUML trong `TaiLieu/plantuml`), thiết kế CSDL,
mô tả màn hình kèm ảnh chụp (`TaiLieu/AnhManHinh`) và kết quả kiểm thử, khớp với mã nguồn hiện tại.