# Mô tả màn hình

Ứng dụng chạy tại http://localhost:5084 (profile `http`). Tài khoản demo, mật khẩu đều là `123456`:

| Vai trò | Tài khoản |
|---|---|
| Sinh viên | `2424802010011` (ảnh sinh viên trong tài liệu chụp bằng `2424802019001`, tài khoản mẫu có sẵn 4 lớp) |
| Phòng Đào tạo (`CHUYEN_VIEN`) | `pdt01` |
| Giảng viên và cố vấn học tập | `gv01` (cố vấn lớp D24CNTT04) |
| Quản trị viên | `admin` |

Sau khi đăng nhập, `HomeController.Index` đưa mỗi vai trò tới màn hình đầu tiên: sinh viên `/SinhVien`, giảng viên `/GiangVien`, quản trị `/QuanTri`, Phòng Đào tạo `/DaoTao`. Các mục chức năng khác hiện trên thanh phụ dưới thanh menu theo vai trò (`Views/Shared/_MenuDot1/2/3.cshtml`). Chuông ở thanh menu là thông báo của người dùng (`/ThongBao`, dùng chung mọi vai trò). Ảnh chụp lưu trong `TaiLieu/AnhManHinh/`; kết quả kiểm thử giao diện xem [KiemThu.md](KiemThu.md).

Mục lục: [Chung](#chung) · [Sinh viên](#sinh-viên) · [Phòng Đào tạo](#phòng-đào-tạo) · [Giảng viên](#giảng-viên) · [Cố vấn học tập](#cố-vấn-học-tập) · [Quản trị viên](#quản-trị-viên)

## Chung

### 1. Đăng nhập (UC01)

Đường dẫn `/Account/Login`, lớp biên `AccountController.Login`. Người dùng nhập tên đăng nhập và mật khẩu. Báo lỗi khi sai thông tin hoặc khi tài khoản bị khóa (`DangHoatDong = 0`). Thành công thì tạo cookie đăng nhập 8 giờ (kèm vai trò và họ tên), ghi nhật ký `DANG_NHAP`, chuyển tới màn hình đầu tiên theo vai trò.

![Đăng nhập](AnhManHinh/01_dang_nhap.png)

### 5. Tra cứu học phần (UC03)

Đường dẫn `/TraCuu`, mọi vai trò đã đăng nhập. Ô tìm theo mã học phần, tên hoặc khoa; mỗi kết quả cho biết loại, số tín chỉ, số lớp đang mở và số chỗ trống. Nút Chi tiết (`/TraCuu/ChiTiet?id=...`, mã học phần được mã hóa) hiện điều kiện tiên quyết và danh sách lớp đang mở (lịch, phòng, giảng viên, chỗ trống). Tùy chọn hiển thị cả học phần chưa mở lớp.

![Tra cứu học phần](AnhManHinh/05_tra_cuu_hoc_phan.png)

### 6. Tài khoản cá nhân (UC02)

Đường dẫn `/TaiKhoan`, mọi vai trò. Xem hồ sơ (họ tên, vai trò, lớp sinh hoạt, chương trình đào tạo, khoa, học vị hoặc phòng ban tùy vai trò), đổi email (trùng email thì báo lỗi), đổi mật khẩu (nhập mật khẩu cũ, mật khẩu mới ít nhất 6 ký tự, nhập lại). Ghi nhật ký `DOI_EMAIL`, `DOI_MAT_KHAU`.

![Tài khoản cá nhân](AnhManHinh/06_tai_khoan_ca_nhan.png)

## Sinh viên

### 2. Đăng ký học phần (UC04.1, UC04.2, UC06)

Đường dẫn `/SinhVien`, lớp biên `SinhVienController` (gộp hai wireframe WF1 và WF2 của GĐ4). Bên trái là danh sách học phần trong chương trình đào tạo, kèm nhãn đã đăng ký, đã đạt, thiếu tiên quyết (có ghi điều kiện còn thiếu) và số lớp đang mở; chọn một học phần thì bên phải hiện các lớp đang mở của học phần đó (mã lớp, giảng viên, lịch học, phòng, chỗ trống). Nút Đăng ký, Chuyển sang lớp này (khi đã có lớp cùng học phần), Đã đầy, Chưa mở. Hộp thoại báo kết quả hoặc lý do từ chối (ngoài thời gian đăng ký, bị khóa, trùng lịch, thiếu tiên quyết, vượt tín chỉ, lớp đầy). Phần dưới có hai tab: Lớp đã đăng ký (nút Hủy, trạng thái Chờ duyệt hủy, tổng tín chỉ, học phí tạm tính theo `IKetNoiKHTC`) và Thời khóa biểu tuần. Nút In phiếu mở màn hình 04. Liên kết gửi yêu cầu mở lớp khi học phần chưa có lớp (luồng 4a). Khi hủy làm số tín chỉ dưới mức tối thiểu trong thời gian điều chỉnh, hệ thống hỏi lý do rồi gửi yêu cầu cho cố vấn.

![Sinh viên đăng ký học phần](AnhManHinh/02_sv_dang_ky_hoc_phan.png)

Giao diện điện thoại (dưới 768px, bảng chuyển thành thẻ):

![Đăng ký học phần trên điện thoại](AnhManHinh/21_dien_thoai_sv_dang_ky.png)

### 3. Thời khóa biểu (UC05)

Đường dẫn `/ThoiKhoaBieu`. Lưới thời khóa biểu theo tuần (chọn tuần), danh sách lớp, nút tải CSV (`/ThoiKhoaBieu/Csv`) và lịch ICS (`/ThoiKhoaBieu/Ics`) cho Google Calendar hoặc Outlook. Chỉ xem được dữ liệu của chính mình.

![Thời khóa biểu](AnhManHinh/03_sv_thoi_khoa_bieu.png)

Chế độ in (A4 ngang, có tiêu đề trường, lưới tiết và bảng Danh sách lớp; khi chưa có lớp in dòng "Chưa có lịch học"): [bản PDF](AnhManHinh/03_sv_thoi_khoa_bieu_ban_in.pdf).

![Thời khóa biểu, chế độ in](AnhManHinh/03b_sv_thoi_khoa_bieu_che_do_in.png)

### 4. Phiếu đăng ký (UC04, UC06)

Đường dẫn `/InAn/PhieuDangKy`. Phiếu in được gồm thông tin sinh viên, học kỳ, bảng các lớp đã đăng ký (mã lớp, học phần, giảng viên, lịch, phòng, trạng thái), tổng tín chỉ và học phí tạm tính (đơn giá giả lập 450.000 đồng mỗi tín chỉ), ngày in.

![Phiếu đăng ký](AnhManHinh/04_sv_phieu_dang_ky.png)

Bản in: [PDF](AnhManHinh/04_sv_phieu_dang_ky_ban_in.pdf).

![Phiếu đăng ký, chế độ in](AnhManHinh/04b_sv_phieu_dang_ky_che_do_in.png)

## Phòng Đào tạo

### 7. Quản lý lớp học phần (UC10)

Đường dẫn `/DaoTao`, lớp biên `DaoTaoController` (vai trò `CHUYEN_VIEN` và `QUAN_TRI`; gộp WF3 và WF4 của GĐ4). Gồm: danh sách các đợt đăng ký của học kỳ với nút Mở đợt hoặc Đóng đợt; bảng lớp học phần (mã lớp, học phần, giảng viên, lịch và phòng, sĩ số, trạng thái, thao tác); bảng yêu cầu mở lớp ngoài kế hoạch của sinh viên (nút Mở lớp điền sẵn học phần, nút Từ chối). Thao tác theo trạng thái lớp: Công bố, Đóng ĐK, Chốt danh sách (có hộp xác nhận duy trì khi thiếu sĩ số), Hủy, Ghép (ngăn bên phải liệt kê lớp đích, số chỗ và sinh viên sẽ bị trùng lịch), Sửa và Phân công giảng viên. Hộp thoại Mở lớp mới có nút Kiểm tra lịch (kết quả ok, lỗi, cảnh báo) và chỉ cho Lưu lớp khi hết lỗi.

![Quản lý lớp học phần](AnhManHinh/07_pdt_quan_ly_lop.png)

### 8. Thiết lập đợt đăng ký (UC11)

Đường dẫn `/DotDangKy`. Bảng các đợt (học kỳ, khóa áp dụng, thời gian mở, đóng, hạn điều chỉnh, tín chỉ tối thiểu và tối đa, số sinh viên đã đăng ký, trạng thái) và hộp thoại tạo hoặc sửa đợt. Tạo, sửa, xóa (chỉ đợt chưa mở), Mở đợt, Đóng đợt. Kiểm tra: đóng sau mở, hạn điều chỉnh không trước giờ đóng và trước khi học kỳ kết thúc, tín chỉ trong 1 đến 40, mỗi học kỳ một đợt cho mỗi khóa.

![Thiết lập đợt đăng ký](AnhManHinh/08_pdt_dot_dang_ky.png)

### 9. Học phần và chương trình đào tạo (UC09)

Đường dẫn `/HocPhan`. Danh sách học phần có ô tìm và lọc theo khoa; thêm, sửa, xóa học phần (xóa bị chặn nếu đang được tham chiếu). Từ mỗi dòng có trang Điều kiện (`/HocPhan/DieuKien`, thêm hoặc bỏ tiên quyết hoặc học trước, kiểm tra vòng lặp). Các trang liên quan: `/HocPhan/CTDT` (gán học phần vào chương trình đào tạo, học kỳ gợi ý, bắt buộc) và `/HocPhan/NhapCsv` (nhập học phần từ tệp CSV).

![Quản lý học phần](AnhManHinh/09_pdt_hoc_phan.png)

### 10. Thống kê (UC12)

Đường dẫn `/ThongKe`. Bộ lọc trạng thái lớp và khóa. Số liệu tổng (lượt đăng ký, số sinh viên đã đăng ký, yêu cầu chờ duyệt hủy, yêu cầu mở lớp chờ), sĩ số theo lớp học phần (tỉ lệ lấp đầy, lớp thiếu sĩ số tối thiểu), sĩ số gộp theo học phần, và danh sách sinh viên chưa đăng ký hoặc chưa đủ tín chỉ tối thiểu theo lớp sinh hoạt. Mỗi bảng có nút xuất CSV (`/ThongKe/Excel?loai=...`).

![Thống kê](AnhManHinh/10_pdt_thong_ke.png)

### 11. Duyệt yêu cầu hủy (UC08), góc nhìn Phòng Đào tạo

Đường dẫn `/DuyetHuy`. Phòng Đào tạo và quản trị thấy yêu cầu của mọi lớp sinh hoạt. Mỗi dòng gồm sinh viên, lớp sinh hoạt, lớp học phần, số tín chỉ trước và sau khi hủy (cảnh báo nếu dưới mức tối thiểu), lý do của sinh viên; nút Duyệt hủy (hủy đăng ký và trả chỗ) và Từ chối (nhập lý do, sinh viên giữ lớp). Mỗi xử lý gửi thông báo cho sinh viên và ghi nhật ký.

![Duyệt yêu cầu hủy (Phòng Đào tạo)](AnhManHinh/11_pdt_duyet_huy.png)

## Giảng viên

### 12. Lớp của tôi (UC07)

Đường dẫn `/GiangVien`, lớp biên `GiangVienController`. Danh sách lớp được phân công trong học kỳ hiện tại, chọn một lớp để xem danh sách sinh viên (STT, MSSV, họ tên, lớp sinh hoạt, thời điểm đăng ký) và tải CSV (mở được bằng Excel, có BOM UTF-8). Chỉ tải được lớp của chính mình.

![Lớp của tôi](AnhManHinh/12_gv_lop_cua_toi.png)

### 13. Lịch giảng dạy (UC07)

Đường dẫn `/ThoiKhoaBieu/GiangVien`. Lịch dạy theo tuần của giảng viên, nút tải CSV và ICS (`GiangVienCsv`, `GiangVienIcs`).

![Lịch giảng dạy](AnhManHinh/13_gv_lich_giang_day.png)

## Cố vấn học tập

Cố vấn học tập là giảng viên có tên trong `LOP_SINH_HOAT.MaGVCoVan`; mục menu chỉ hiện với họ. Tài khoản demo `gv01` làm cố vấn lớp D24CNTT04.

### 14. Theo dõi đăng ký lớp cố vấn (UC08)

Đường dẫn `/CoVan`. Chọn lớp sinh hoạt phụ trách; bảng sinh viên với số lớp, số tín chỉ so với mức tối thiểu của đợt, trạng thái. Nút Xem lớp đã đăng ký (hộp thoại chi tiết) và gửi thông báo nhắc cho sinh viên chưa đủ tín chỉ (ghi nhật ký `NHAC_DANG_KY`).

![Cố vấn học tập](AnhManHinh/14_cvht_co_van.png)

### 15. Duyệt yêu cầu hủy (UC08), góc nhìn cố vấn

Cùng màn hình `/DuyetHuy` nhưng chỉ hiện yêu cầu của sinh viên thuộc lớp mình cố vấn; thao tác ngoài phạm vi bị từ chối. Dữ liệu demo có sẵn 3 yêu cầu chờ duyệt (2 của D24CNTT04, 1 của D24CNTT05).

![Duyệt yêu cầu hủy (cố vấn)](AnhManHinh/15_cvht_duyet_huy.png)

## Quản trị viên

### 16. Quản trị hệ thống (UC13)

Đường dẫn `/QuanTri`. Tổng quan: số tài khoản theo vai trò, số tài khoản đang bị khóa và các thao tác gần đây từ nhật ký.

![Quản trị hệ thống](AnhManHinh/16_admin_quan_tri.png)

### 17. Quản lý tài khoản (UC13)

Đường dẫn `/QuanTri/TaiKhoan`. Bảng tài khoản có lọc theo vai trò và từ khóa. Tạo tài khoản (nhập thông tin riêng của từng vai trò), Khóa hoặc Mở khóa (không tự khóa chính mình), Đặt lại mật khẩu (mặc định hoặc mật khẩu nhập, ít nhất 6 ký tự), Đổi vai trò (chỉ giữa giảng viên, chuyên viên, quản trị; không áp dụng cho sinh viên và không tự đổi vai trò mình; bị từ chối nếu giảng viên còn lớp đang dạy hoặc đang cố vấn). Mỗi thao tác ghi nhật ký.

![Quản lý tài khoản](AnhManHinh/17_admin_tai_khoan.png)

Hộp thoại Đổi vai trò (nút "Vai trò" trên mỗi dòng): chọn vai trò mới, nhập khoa hoặc học vị (giảng viên) hoặc phòng ban (chuyên viên), kèm lưu ý phiên đăng nhập đang mở của người dùng sẽ kết thúc.

![Đổi vai trò tài khoản](AnhManHinh/20_admin_doi_vai_tro.png)

### 18. Sao lưu và phục hồi (UC13)

Đường dẫn `/QuanTri/SaoLuu`, hai khung. Sao lưu ngay: nút Sao lưu cơ sở dữ liệu tạo tệp `.bak` (tên có mili giây) trong thư mục sao lưu mặc định của SQL Server và ghi nhật ký `SAO_LUU_CSDL`. Phục hồi: bảng tối đa 20 bản sao lưu gần nhất lấy từ lịch sử `msdb.dbo.backupset` (thời điểm, tệp, dung lượng, nút Phục hồi); chọn một bản và xác nhận thì hệ thống tự sao lưu bản hiện tại (tệp có hậu tố `_truoc_phuc_hoi`), ghi đè bằng bản đã chọn và ghi nhật ký `PHUC_HOI_CSDL`. Phục hồi thay toàn bộ dữ liệu hiện tại và ngắt kết nối của mọi người dùng đang thao tác, nên chỉ quản trị viên được dùng.

![Sao lưu và phục hồi](AnhManHinh/18_admin_sao_luu.png)

### 19. Nhật ký thao tác (UC13)

Đường dẫn `/QuanTri/NhatKy`. Bảng nhật ký phân trang 20 dòng (thời điểm, người thực hiện, hành động, đối tượng, địa chỉ IP), lọc theo người, hành động và khoảng ngày.

![Nhật ký thao tác](AnhManHinh/19_admin_nhat_ky.png)
