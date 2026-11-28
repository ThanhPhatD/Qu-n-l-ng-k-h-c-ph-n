# Kiểm thử

## 1. Kiểm thử tự động (`QLDKHP.Tests`)

Dự án xUnit (kèm NSubstitute và Xunit.SkippableFact), 64 bài, tất cả đạt.

| Tệp | Loại | Nội dung |
|---|---|---|
| `DangKyTests.cs` | đơn vị | `DieuKhienDangKy.DangKy`: từng lý do từ chối (`LyDoTuChoi`) theo đúng thứ tự kiểm tra, đăng ký thành công, chuyển lớp |
| `HuyDangKyTests.cs` | đơn vị | `DieuKhienDangKy.HuyDangKy`: hủy trong thời gian đăng ký, quá hạn điều chỉnh, lớp đã chốt, dưới tín chỉ tối thiểu (từ chối, rồi gửi yêu cầu `CHO_DUYET_HUY`) |
| `DuyetHuyTests.cs` | đơn vị | `DieuKhienDuyetHuy`: phạm vi theo vai trò, duyệt, từ chối, yêu cầu ngoài lớp cố vấn hoặc không còn chờ |
| `QuyTacThucTheTests.cs` | đơn vị | Quy tắc của lớp thực thể: `LichHoc.TrungVoi` (theo thứ, tiết, tuần), `LopHocPhan.TrungLich`, các mốc thời gian của `DotDangKy` |
| `BoiCanhDangKy.cs` | hỗ trợ | Dựng repository giả (NSubstitute) cho các bài đơn vị |
| `TichHop/*` (`CsdlKiemThu`, `DangKyTichHopTests`, `DieuChinhTichHopTests`) | tích hợp | Chạy trên SQL Server thật: mỗi lớp kiểm thử tạo CSDL `DKHP_KiemThu_xxxx` bằng `DbInitializer`, chạy xong thì xóa. Kiểm tra giữ chỗ và trả chỗ qua hai thủ tục, đăng ký đồng thời không vượt sĩ số, các trường hợp từ chối trên dữ liệu mẫu, hủy dưới mức tối thiểu rồi cố vấn duyệt, hết hạn điều chỉnh, duyệt và từ chối trên dữ liệu demo |

Kiểm thử tích hợp lấy máy chủ SQL Server từ biến môi trường `QLDKHP_TEST_SQL` (mặc định `localhost`, đăng nhập Windows); không kết nối được SQL Server thì các bài này được đánh dấu Skipped chứ không lỗi.

Lệnh chạy, ở thư mục gốc của mã nguồn:

```
dotnet test
dotnet test --filter Loai!=TichHop
```

Lệnh thứ hai chỉ chạy kiểm thử đơn vị, không cần SQL Server.

## 2. Kiểm thử giao diện theo vai trò

Chụp tự động bằng Edge không giao diện ngày 28/11/2026, đăng nhập lần lượt từng vai trò và mở từng trang. Kết quả: tất cả đều OK, không có lỗi JavaScript, lỗi console hay lỗi HTTP.

| Vai trò | Trang | Kết quả | Tiêu đề / kiểm tra | Ảnh |
|---|---|---|---|---|
| Khách | `/Account/Login` | OK | Hệ thống đăng ký học phần | 01_dang_nhap.png |
| Sinh viên | `/SinhVien` | OK | Đăng ký học phần | 02_sv_dang_ky_hoc_phan.png |
| Sinh viên | `/ThoiKhoaBieu` | OK | Thời khóa biểu | 03_sv_thoi_khoa_bieu.png |
| Sinh viên | `/InAn/PhieuDangKy` | OK | Phiếu đăng ký học phần | 04_sv_phieu_dang_ky.png |
| Sinh viên | `/ThoiKhoaBieu/Csv` (tải tệp) | OK (200, text/csv, 643 ký tự) | chứa dấu phẩy: đúng | |
| Sinh viên | `/ThoiKhoaBieu/Ics` (tải tệp) | OK (200, text/calendar, 1369 ký tự) | chứa `BEGIN:VCALENDAR`: đúng | |
| Sinh viên | `/TraCuu?q=INF` | OK | Tra cứu học phần | 05_tra_cuu_hoc_phan.png |
| Sinh viên | `/TaiKhoan` | OK | Tài khoản của tôi | 06_tai_khoan_ca_nhan.png |
| Sinh viên (không có quyền) | `/DaoTao` | Bị chặn, chuyển về `/SinhVien` | Đăng ký học phần | |
| Sinh viên chưa có lớp | `/ThoiKhoaBieu` | OK | Thời khóa biểu | |
| Sinh viên chưa có lớp | `/ThoiKhoaBieu` (chế độ in) | OK | bản in hiện "Chưa có lịch học": đúng | |
| Phòng Đào tạo | `/DaoTao` | OK | Quản lý lớp học phần | 07_pdt_quan_ly_lop.png |
| Phòng Đào tạo | `/DotDangKy` | OK | Thiết lập đợt đăng ký | 08_pdt_dot_dang_ky.png |
| Phòng Đào tạo | `/HocPhan` | OK | Quản lý học phần | 09_pdt_hoc_phan.png |
| Phòng Đào tạo | `/HocPhan/CTDT` | OK | Chương trình đào tạo | |
| Phòng Đào tạo | `/HocPhan/DieuKien` | OK | Quản lý học phần | |
| Phòng Đào tạo | `/HocPhan/NhapCsv` | OK | Nhập học phần từ tệp CSV | |
| Phòng Đào tạo | `/ThongKe` | OK | Thống kê, báo cáo | 10_pdt_thong_ke.png |
| Phòng Đào tạo | `/DuyetHuy` | OK | Duyệt yêu cầu hủy đăng ký | 11_pdt_duyet_huy.png |
| Phòng Đào tạo | `/TraCuu` | OK | Tra cứu học phần | |
| Giảng viên, cố vấn | `/GiangVien` | OK | Lớp học phần được phân công | 12_gv_lop_cua_toi.png |
| Giảng viên, cố vấn | `/ThoiKhoaBieu/GiangVien` | OK | Lịch giảng dạy | 13_gv_lich_giang_day.png |
| Giảng viên, cố vấn | `/ThoiKhoaBieu/GiangVienIcs` (tải tệp) | OK (200, text/calendar, 1108 ký tự) | chứa `BEGIN:VCALENDAR`: đúng | |
| Giảng viên, cố vấn | `/CoVan` | OK | Cố vấn học tập | 14_cvht_co_van.png |
| Giảng viên, cố vấn | `/DuyetHuy` | OK | Duyệt yêu cầu hủy đăng ký | 15_cvht_duyet_huy.png |
| Giảng viên (không có quyền) | `/QuanTri` | Bị chặn, chuyển về `/GiangVien` | Lớp học phần được phân công | |
| Quản trị | `/QuanTri` | OK | Quản trị hệ thống | 16_admin_quan_tri.png |
| Quản trị | `/QuanTri/TaiKhoan` | OK | Quản lý tài khoản | 17_admin_tai_khoan.png |
| Quản trị | `/QuanTri/SaoLuu` | OK | Sao lưu và phục hồi | 18_admin_sao_luu.png |
| Quản trị | `/QuanTri/NhatKy` | OK | Nhật ký thao tác | 19_admin_nhat_ky.png |
| Sinh viên (điện thoại) | `/SinhVien` | OK | Đăng ký học phần | 21_dien_thoai_sv_dang_ky.png |

Ảnh sinh viên chụp bằng tài khoản `2424802019001` (có sẵn 4 lớp).

## 3. Lỗi tìm thấy và đã sửa khi kiểm thử

1. Bản in thời khóa biểu khi sinh viên chưa có lớp ra trang trắng; nay in dòng "Chưa có lịch học".
2. Bảng "Danh sách lớp" trong bản in thời khóa biểu lệch cột; đã sửa trong `wwwroot/css/dot3.css`.
3. Hai lần sao lưu trong cùng một giây ghi đè cùng một tệp; đã thêm mili giây vào tên tệp sao lưu.

## 4. Kiểm thử tay chức năng mới của UC13

| Chức năng | Kết quả |
|---|---|
| Phục hồi từ bản sao lưu | Dữ liệu về đúng thời điểm của bản sao lưu: tài khoản tạo sau bản đó biến mất |
| Đổi vai trò `gv01` | Bị từ chối vì `gv01` đang làm cố vấn lớp sinh hoạt (khóa ngoại) |
| Đổi vai trò tài khoản sinh viên | Bị từ chối |
| Tự đổi vai trò của chính mình | Bị từ chối |
| Phiên của người bị đổi vai trò | Bị đăng xuất ngay ở yêu cầu kế tiếp (`OnValidatePrincipal`) |
