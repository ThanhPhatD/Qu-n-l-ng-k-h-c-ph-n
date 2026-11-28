# Tài liệu thiết kế – Quản lý đăng ký học phần (Nhóm 2, VCNS.CQ.T106)

Tài liệu mô tả sản phẩm đúng như mã nguồn hiện tại (`QLDKHP.Web/`, ASP.NET Core MVC .NET 8, Dapper, SQL Server), bổ sung và đính chính cho các tài liệu GĐ2 đến GĐ5. Hướng dẫn chạy ứng dụng và tài khoản demo xem [`../README.md`](../README.md).

## Mục lục

| Tệp | Nội dung |
|---|---|
| [BieuDoLop.md](BieuDoLop.md) | Biểu đồ lớp mức thiết kế (Mermaid): lớp thực thể, lớp điều khiển, repository, lớp biên |
| [BieuDoTuanTu.md](BieuDoTuanTu.md) | Biểu đồ tuần tự: đăng ký, hủy đăng ký, duyệt hủy, mở và công bố lớp, sao lưu và phục hồi, đổi vai trò |
| [ThietKeCSDL.md](ThietKeCSDL.md) | ERD, mô tả 21 bảng, chỉ mục, ràng buộc, thủ tục lưu trữ |
| [ManHinh.md](ManHinh.md) | 19 màn hình theo vai trò, kèm ảnh trong `AnhManHinh/` (chụp sau) |
| [KiemThu.md](KiemThu.md) | Kiểm thử tự động (`QLDKHP.Tests`), kiểm thử giao diện theo vai trò, lỗi đã sửa, kiểm thử tay UC13 |
| [plantuml/](plantuml/) | Bản PlantUML tương đương của các sơ đồ lớp (`lop_*.puml`) và tuần tự (`tuan_tu_*.puml`) |

Mermaid hiển thị trực tiếp trên GitHub và VS Code (có tiện ích). Bản PlantUML dùng để xuất ảnh đưa vào báo cáo Word.

## Kiến trúc

Bốn tầng như Hình 4.1 của GĐ4:

| Tầng | Thư mục | Ghi chú |
|---|---|---|
| Giao diện (lớp biên) | `Controllers/`, `Views/`, `wwwroot/` | Controller nhận yêu cầu, trang Razor và JavaScript gọi `fetch` tới các action `POST` nhận JSON |
| Nghiệp vụ | `Services/DieuKhien*.cs`, `Models/` | Lớp điều khiển chứa quy tắc nghiệp vụ, trả `KetQuaDangKy` hoặc `KetQuaThaoTac` |
| Truy cập dữ liệu | `Data/Repositories*.cs` | Interface `I*Repository` và cài đặt bằng Dapper, chỉ tầng này viết SQL; `DbInitializer.cs` tạo CSDL |
| Tích hợp | `IKetNoiKHTC` (`KetNoiKHTCGiaLap`) | Học phí giả lập 450.000 đồng mỗi tín chỉ |

Đăng ký phụ thuộc: `Program.cs` và `Services/MoRong/DichVuDot1/2/3.cs`. Phân quyền bằng cookie và thuộc tính `[Authorize(Roles = ...)]` trên controller.

## Ánh xạ use case, mã nguồn, trang

Danh sách UC01 đến UC13 theo GĐ2 (UC04 tách thành UC04.1 đăng ký và UC04.2 hủy; UC10 thành UC10.1 mở lớp và UC10.2 ghép lớp).

| UC | Tên (GĐ2) | Controller (lớp biên) | Lớp điều khiển | Trang |
|---|---|---|---|---|
| UC01 | Đăng nhập | `AccountController` (`Login`, `Logout`); `HomeController.Index` chuyển theo vai trò | dùng trực tiếp `IDanhMucRepository.NguoiDung` và `PasswordHasher` | `/Account/Login` |
| UC02 | Quản lý tài khoản cá nhân | `TaiKhoanController` | `DieuKhienTaiKhoan` | `/TaiKhoan` |
| UC03 | Tra cứu học phần, lớp học phần | `TraCuuController` | `DieuKhienTraCuu` (trong `DieuKhienThoiKhoaBieu.cs`) | `/TraCuu`, `/TraCuu/ChiTiet` |
| UC04.1 | Đăng ký lớp học phần | `SinhVienController.DangKy`, `YeuCauMoLop` | `DieuKhienDangKy.DangKy` | `/SinhVien` |
| UC04.2 | Hủy đăng ký | `SinhVienController.Huy` | `DieuKhienDangKy.HuyDangKy` | `/SinhVien` |
| UC05 | Xem kết quả đăng ký, thời khóa biểu | `SinhVienController.Index`; `ThoiKhoaBieuController` (`Index`, `Csv`, `Ics`) | `DieuKhienDangKy.NapTrang`; `DieuKhienThoiKhoaBieu.TkbSinhVien` | `/SinhVien`, `/ThoiKhoaBieu` |
| UC06 | Xem học phí | (nằm trong UC04, UC05) `InAnController.PhieuDangKy` | `IKetNoiKHTC.TinhHocPhi`; `DieuKhienThoiKhoaBieu.PhieuDangKy` | `/SinhVien`, `/InAn/PhieuDangKy` |
| UC07 | Danh sách lớp được phân công | `GiangVienController` (`Index`, `Excel`); `ThoiKhoaBieuController.GiangVien*` | `ILopHocPhanRepository`, `IDangKyRepository` trực tiếp; `DieuKhienThoiKhoaBieu.TkbGiangVien` | `/GiangVien`, `/ThoiKhoaBieu/GiangVien` |
| UC08 | Theo dõi, duyệt đăng ký (cố vấn) | `CoVanController`; `DuyetHuyController` | `DieuKhienCoVan`; `DieuKhienDuyetHuy` | `/CoVan`, `/DuyetHuy` |
| UC09 | Quản lý học phần, chương trình đào tạo | `HocPhanController` | `DieuKhienHocPhan` | `/HocPhan`, `/HocPhan/DieuKien`, `/HocPhan/CTDT`, `/HocPhan/NhapCsv` |
| UC10.1 | Mở, sửa, hủy lớp; phân công, xếp lịch | `DaoTaoController` (`KiemTraLich`, `MoLop`, `ThaoTac`, `KiemTraSua`, `SuaLop`, `TuChoiYeuCau`) | `DieuKhienLopHocPhan`, `DieuKhienSuaLop` | `/DaoTao` |
| UC10.2 | Ghép lớp | `DaoTaoController.XemGhep`, `Ghep` | `DieuKhienLopHocPhan.XemGhep`, `GhepLop` | `/DaoTao` |
| UC11 | Quản lý đợt đăng ký | `DotDangKyController` (và `DaoTaoController.Dot`) | `DieuKhienDotDangKy` | `/DotDangKy` |
| UC12 | Thống kê, báo cáo | `ThongKeController` | `DieuKhienThongKe` | `/ThongKe` |
| UC13 | Quản trị hệ thống | `QuanTriController` | `DieuKhienQuanTri` | `/QuanTri`, `/QuanTri/TaiKhoan`, `/QuanTri/NhatKy`, `/QuanTri/SaoLuu` |

UC13 gồm: tạo tài khoản, khóa và mở khóa, đặt lại mật khẩu, nhật ký, sao lưu (`SaoLuu`), phục hồi (`DieuKhienQuanTri.CacBanSaoLuu()` trả `(Ds, Loi)`, `PhucHoi(int maBanSaoLuu, nguoi, ip)` chọn theo mã `backup_set_id` trong msdb, không nhận đường dẫn tệp; action `QuanTriController.PhucHoi([FromBody] YeuCauPhucHoi)`) và đổi vai trò (`DoiVaiTro(YeuCauDoiVaiTro, nguoi, ip)`; action `QuanTriController.DoiVaiTro`). Cookie đăng nhập kiểm tra lại `NGUOI_DUNG` ở mỗi yêu cầu (`OnValidatePrincipal` trong `Program.cs`): tài khoản bị khóa hoặc đổi vai trò thì phiên cũ bị đăng xuất ngay.

Mỗi use case ứng với vai trò: sinh viên (UC04, UC05, UC06), giảng viên (UC07), cố vấn học tập là giảng viên có lớp sinh hoạt (UC08), Phòng Đào tạo `CHUYEN_VIEN` (UC09 đến UC12), quản trị viên `QUAN_TRI` (UC13, và được dùng cả chức năng của Phòng Đào tạo). UC01 đến UC03 dùng chung cho mọi vai trò.

## Kiểm thử

Dự án `QLDKHP.Tests` (xUnit, NSubstitute, Xunit.SkippableFact; 64 bài, tất cả đạt) gồm kiểm thử đơn vị cho đăng ký, hủy đăng ký, duyệt hủy và quy tắc thực thể, cùng kiểm thử tích hợp trên SQL Server thật (thư mục `TichHop/`, tự tạo rồi xóa CSDL `DKHP_KiemThu_xxxx`; không có SQL thì Skipped). Chạy `dotnet test` ở thư mục gốc, hoặc `dotnet test --filter Loai!=TichHop` để chỉ chạy kiểm thử đơn vị. Chi tiết, kết quả kiểm thử giao diện theo vai trò và các lỗi đã sửa: [KiemThu.md](KiemThu.md).

## Khác biệt so với tài liệu GĐ2 đến GĐ5

Tài liệu cũ là thiết kế ban đầu; sản phẩm đã thay đổi như sau (các điểm dùng trong báo cáo cần chỉnh theo bảng này).

| Chủ đề | Tài liệu cũ | Sản phẩm hiện tại |
|---|---|---|
| Số màn hình | GĐ4 Bảng 4.18: 5 màn hình WF1 đến WF5, 5 lớp biên (`GiaoDienDangKy`, `GiaoDienKetQuaDangKy`, `GiaoDienLopHocPhan`, `GiaoDienQuanLyLop`, `GiaoDienDanhSachLop`) | 19 màn hình (xem [ManHinh.md](ManHinh.md)); lớp biên là các controller và trang Razor, WF1 với WF2 gộp thành `/SinhVien`, WF3 với WF4 gộp thành `/DaoTao` |
| Use case có cài đặt | Chỉ UC04.1, UC04.2, UC10.1 đặc tả chi tiết; GĐ5 cài một phần | Cài đủ UC01 đến UC13: thêm duyệt hủy (UC08), sửa lớp và phân công lại (UC10), đợt đăng ký (UC11), tài khoản cá nhân (UC02), học phần và CTĐT (UC09), thống kê (UC12), tra cứu (UC03), thời khóa biểu, phiếu in, quản trị (UC13) |
| Lớp thực thể | 20 lớp có phương thức (Hình 4.2), kể cả `GiangVien`, `ChuyenVienDaoTao`, `QuanTriVien`, `Khoa` | Mã chỉ có lớp dữ liệu cho phần lớn thực thể; logic nghiệp vụ chuyển lên `DieuKhien*`. Chỉ `DotDangKy`, `LopHocPhan`, `LichHoc`, `DieuKienHocPhan` giữ phương thức. Vai trò tách bảng con trong CSDL nhưng không tách lớp |
| Chữ ký `DangKy` | `DieuKhienDangKy.dangKy(maSV, maLHP)` | `DangKy(maSV, maLHP, ip, maLHPCu)`: có địa chỉ IP cho nhật ký và tham số `maLHPCu` để chuyển lớp |
| Phụ thuộc của `DieuKhienDangKy` | 4 interface gồm `IDonViGiaoDich`; cài đặt `DangKyRepositorySql`, `KetNoiKHTCApi` | Không có `IDonViGiaoDich` (tính nguyên tử nằm trong thủ tục `sp_GiuChoVaDangKy`, `sp_HuyDangKy`); cài đặt `DangKyRepository`, `KetNoiKHTCGiaLap`; thêm `IDanhMucRepository` |
| `LyDoTuChoi` | 7 giá trị (Bảng 4.3) | 9 giá trị: thêm `DaDangKy` (bấm đăng ký hai lần) và `KhongHopLe`, tên viết theo quy ước C# (`NgoaiThoiGian`, `TaiKhoanBiKhoa`, `DaCoLopCungHP`, `ChuaDatTienQuyet`, `TrungLich`, `LopDay`, `VuotTinChi`) |
| Hủy đăng ký, tín chỉ tối thiểu | UC04.2 bước 5 xét tối thiểu | Chỉ xét tối thiểu khi hủy trong thời gian điều chỉnh (sau `ThoiGianDong`, đến `HanDieuChinh`); trong thời gian đăng ký hủy tự do. Hủy làm dưới mức tối thiểu thì phải gửi yêu cầu (`CHO_DUYET_HUY`) để cố vấn hoặc Phòng Đào tạo duyệt (`DieuKhienDuyetHuy`) |
| Cơ sở dữ liệu | 21 bảng của GĐ4; GĐ5 nêu bảng và cột bổ sung (`LICH_CO_THE_DAY`, `GVDaXacNhan`, `HanDoiDacBiet`) | Vẫn đúng 21 bảng; `Database/NangCap/` chỉ chứa dữ liệu demo, chưa thêm bảng hay cột. Các mục GĐ5 nêu trên chưa cài. Chi tiết ở [ThietKeCSDL.md](ThietKeCSDL.md) |
| Điểm học tập | Tác vụ ban đêm chép điểm từ hệ thống điểm vào `KET_QUA_HOC_TAP` (Hình 4.1) | Không có tác vụ chép điểm; bảng được nạp dữ liệu mẫu và chỉ đọc |
| Mật khẩu | bcrypt (Bảng 4.7) | `PasswordHasher` của ASP.NET Core (PBKDF2), vẫn lưu ở cột `MatKhauBam` |
| Học phí | Gọi Hệ thống Kế hoạch – Tài chính | `KetNoiKHTCGiaLap`: 450.000 đồng mỗi tín chỉ |
| Hạn đổi đặc biệt (BR8) | Lưu `HanDoiDacBiet` | Khi ghép lớp làm trùng lịch, hệ thống báo trước và gửi thông báo nhưng không lưu hạn |
| Đợt đăng ký và đóng đợt | Mở và đóng đợt do Phòng Đào tạo | Có thêm trang `/DotDangKy` (tạo, sửa, xóa, mở, đóng) và nút mở, đóng đợt ở `/DaoTao` |
| Sao lưu, phục hồi | UC13 chỉ nêu mức mô tả ngắn | Sao lưu bằng `BACKUP DATABASE`; phục hồi trong ứng dụng từ 20 bản gần nhất trong `msdb.dbo.backupset` (tự sao lưu an toàn trước khi ghi đè, chạy lại script nâng cấp sau khi phục hồi); đổi vai trò tài khoản giữa giảng viên, chuyên viên, quản trị; phiên đăng nhập của tài khoản bị khóa hoặc đổi vai trò bị đăng xuất ngay |
| Bảo mật đường dẫn | Chưa nêu | Tham số `?hp=`, `?lop=`, `?id=` mã hóa bằng Data Protection (`MaHoaDuongDan`), gắn với tài khoản; thao tác ghi dùng `POST` kèm chống giả mạo yêu cầu (`AutoValidateAntiforgeryToken`) |
| Nhật ký thao tác | Chỉ đăng ký, hủy | Ghi mọi thao tác quan trọng (xem danh sách `HanhDong` ở [ThietKeCSDL.md](ThietKeCSDL.md)) và có trang xem, lọc cho quản trị viên |
| Giao diện | Wireframe đen trắng | Bootstrap, thích ứng điện thoại (bảng chuyển thành thẻ dưới 768px) |

## Ảnh màn hình

Ảnh dùng trong [ManHinh.md](ManHinh.md) đặt ở `TaiLieu/AnhManHinh/` với tên `01_dang_nhap.png` đến `19_admin_nhat_ky.png`. Thư mục chưa có ảnh đến khi chụp xong; liên kết ảnh sẽ hiển thị sau đó.
