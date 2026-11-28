# Thiết kế cơ sở dữ liệu

Nguồn: `QLDKHP.Web/Database/Nhom2_GD4_CSDL.sql` (21 bảng, 2 thủ tục) và các script trong `QLDKHP.Web/Database/NangCap/`. Khi chạy lần đầu, `Data/DbInitializer.cs` tạo CSDL `DKHP_Nhom2_App` (đổi tên ở `ConnectionStrings:Default`), chạy script gốc, nạp dữ liệu mẫu rồi chạy mọi script trong `NangCap/` theo thứ tự tên (mỗi script phải chạy lại được nhiều lần).

**Về `NangCap/`:** ở thời điểm viết tài liệu, thư mục chỉ có `Dot1_DuLieuDemo.sql`, script này chỉ cập nhật dữ liệu (đưa bản đăng ký của 3 sinh viên mẫu sang `CHO_DUYET_HUY` và ghi một dòng nhật ký `DEMO_DOT1` để chỉ chạy một lần). Ba đợt phát triển tiếp theo không thêm bảng hay cột nào, nên lược đồ vẫn là 21 bảng của GĐ4. Các bảng và cột nêu ở GĐ5 (`LICH_CO_THE_DAY`, `GVDaXacNhan`, `HanDoiDacBiet`) chưa có. Nếu về sau có script `Dot*_*.sql` thêm bảng hoặc cột thì bổ sung vào sơ đồ ERD và mục 2 dưới đây.

## 1. Sơ đồ ERD

```mermaid
erDiagram
    KHOA ||--o{ GIANG_VIEN : "thuoc khoa"
    KHOA ||--o{ HOC_PHAN : "phu trach"
    NGUOI_DUNG ||--o| SINH_VIEN : "la"
    NGUOI_DUNG ||--o| GIANG_VIEN : "la"
    NGUOI_DUNG ||--o| CHUYEN_VIEN_DAO_TAO : "la"
    NGUOI_DUNG ||--o| QUAN_TRI_VIEN : "la"
    NGUOI_DUNG ||--o{ THONG_BAO : "nhan"
    NGUOI_DUNG ||--o{ NHAT_KY_THAO_TAC : "thuc hien"
    GIANG_VIEN |o--o{ LOP_SINH_HOAT : "co van"
    GIANG_VIEN |o--o{ LOP_HOC_PHAN : "giang day"
    LOP_SINH_HOAT ||--o{ SINH_VIEN : "gom"
    CHUONG_TRINH_DAO_TAO ||--o{ SINH_VIEN : "theo hoc"
    CHUONG_TRINH_DAO_TAO ||--o{ CTDT_HOC_PHAN : "gom"
    HOC_PHAN ||--o{ CTDT_HOC_PHAN : "thuoc"
    HOC_PHAN ||--o{ DIEU_KIEN_HOC_PHAN : "can dieu kien"
    HOC_PHAN ||--o{ DIEU_KIEN_HOC_PHAN : "la dieu kien cua"
    SINH_VIEN ||--o{ KET_QUA_HOC_TAP : "co"
    HOC_PHAN ||--o{ KET_QUA_HOC_TAP : "ung voi"
    HOC_KY ||--o{ DOT_DANG_KY : "co dot"
    HOC_KY ||--o{ LOP_HOC_PHAN : "mo trong"
    HOC_PHAN ||--o{ LOP_HOC_PHAN : "duoc mo thanh"
    LOP_HOC_PHAN |o--o{ LOP_HOC_PHAN : "ghep vao"
    LOP_HOC_PHAN ||--o{ LICH_HOC : "co buoi"
    PHONG_HOC ||--o{ LICH_HOC : "xep vao"
    SINH_VIEN ||--o{ DANG_KY : "dang ky"
    LOP_HOC_PHAN ||--o{ DANG_KY : "nhan"
    SINH_VIEN ||--o{ YEU_CAU_MO_LOP : "gui"
    HOC_PHAN ||--o{ YEU_CAU_MO_LOP : "cho"

    KHOA {
        varchar MaKhoa PK
        nvarchar TenKhoa UK
    }
    NGUOI_DUNG {
        varchar TenDangNhap PK
        varchar MatKhauBam
        nvarchar HoTen
        varchar Email UK
        varchar VaiTro "SINH_VIEN GIANG_VIEN CHUYEN_VIEN QUAN_TRI"
        bit DangHoatDong
    }
    GIANG_VIEN {
        varchar MaGV PK, FK
        nvarchar HocVi
        varchar MaKhoa FK
    }
    CHUYEN_VIEN_DAO_TAO {
        varchar MaCV PK, FK
        nvarchar PhongBan
    }
    QUAN_TRI_VIEN {
        varchar MaQTV PK, FK
    }
    LOP_SINH_HOAT {
        varchar MaLopSH PK
        nvarchar TenLop
        smallint KhoaHoc
        varchar MaGVCoVan FK
    }
    CHUONG_TRINH_DAO_TAO {
        varchar MaCTDT PK
        nvarchar TenNganh
        smallint KhoaApDung
        smallint TongTinChi
    }
    SINH_VIEN {
        varchar MaSV PK, FK
        smallint KhoaHoc
        bit BiKhoaDangKy
        varchar MaLopSH FK
        varchar MaCTDT FK
    }
    HOC_PHAN {
        varchar MaHP PK
        nvarchar TenHP
        tinyint SoTinChi
        nvarchar LoaiHP
        varchar MaKhoa FK
    }
    CTDT_HOC_PHAN {
        varchar MaCTDT PK, FK
        varchar MaHP PK, FK
        tinyint HocKyGoiY
        bit BatBuoc
    }
    DIEU_KIEN_HOC_PHAN {
        varchar MaHP PK, FK
        varchar MaHPDieuKien PK, FK
        varchar LoaiDieuKien "TIEN_QUYET HOC_TRUOC"
        decimal DiemToiThieu
    }
    KET_QUA_HOC_TAP {
        bigint MaKQ PK
        varchar MaSV FK
        varchar MaHP FK
        varchar HocKy
        decimal DiemTongKet
        varchar DiemChu
        bit DaDat
    }
    HOC_KY {
        varchar MaHK PK
        varchar NamHoc
        varchar LoaiHK "CHINH HE"
        date NgayBatDau
        date NgayKetThuc
    }
    DOT_DANG_KY {
        int MaDot PK
        varchar MaHK FK
        smallint KhoaApDung
        datetime2 ThoiGianMo
        datetime2 ThoiGianDong
        datetime2 HanDieuChinh
        tinyint TinChiToiThieu
        tinyint TinChiToiDa
        varchar TrangThai "CHUA_MO DANG_MO DA_DONG"
    }
    PHONG_HOC {
        varchar MaPhong PK
        smallint SucChua
        nvarchar LoaiPhong
    }
    LOP_HOC_PHAN {
        varchar MaLHP PK
        varchar MaHP FK
        varchar MaHK FK
        varchar MaGV FK
        smallint SiSoToiDa
        smallint SiSoToiThieu
        smallint SiSoHienTai
        varchar TrangThai
        nvarchar GhiChu
        varchar MaLHPGhepVao FK
    }
    LICH_HOC {
        int MaLich PK
        varchar MaLHP FK
        varchar MaPhong FK
        tinyint Thu
        tinyint TietBatDau
        tinyint SoTiet
        tinyint TuanBatDau
        tinyint TuanKetThuc
    }
    DANG_KY {
        bigint MaDK PK
        varchar MaSV FK
        varchar MaLHP FK
        datetime2 ThoiDiemDangKy
        varchar TrangThai "DA_DANG_KY CHO_DUYET_HUY DA_HUY"
        datetime2 ThoiDiemHuy
        nvarchar LyDoHuy
    }
    YEU_CAU_MO_LOP {
        int MaYC PK
        varchar MaSV FK
        varchar MaHP FK
        datetime2 NgayGui
        nvarchar LyDo
        varchar TrangThai "CHO_XU_LY DA_MO_LOP TU_CHOI"
    }
    THONG_BAO {
        bigint MaTB PK
        varchar TenDangNhap FK
        nvarchar TieuDe
        nvarchar NoiDung
        datetime2 ThoiDiemGui
        bit DaDoc
    }
    NHAT_KY_THAO_TAC {
        bigint MaNK PK
        varchar TenDangNhap FK
        datetime2 ThoiDiem
        varchar HanhDong
        varchar DoiTuong
        varchar DiaChiIP
    }
```

## 2. Mô tả từng bảng

Kiểu đầy đủ lấy từ script. PK là khóa chính, FK là khóa ngoại, UQ là ràng buộc duy nhất, CK là ràng buộc kiểm tra. 21 bảng chia theo cụm như trong script GĐ4.

### 2.1. Cụm người dùng

**KHOA**: `MaKhoa` varchar(10) PK; `TenKhoa` nvarchar(100) UQ (`UQ_KHOA_Ten`).

**NGUOI_DUNG**: `TenDangNhap` varchar(20) PK; `MatKhauBam` varchar(255) (băm PBKDF2 của `PasswordHasher`); `HoTen` nvarchar(100); `Email` varchar(100) UQ (`UQ_NGUOI_DUNG_Email`); `VaiTro` varchar(12) CK in (`SINH_VIEN`, `GIANG_VIEN`, `CHUYEN_VIEN`, `QUAN_TRI`); `DangHoatDong` bit mặc định 1 (0 là tài khoản bị khóa, không đăng nhập được).

**GIANG_VIEN**: `MaGV` varchar(20) PK, FK tới `NGUOI_DUNG`; `HocVi` nvarchar(30) null; `MaKhoa` varchar(10) FK `KHOA`.

**CHUYEN_VIEN_DAO_TAO**: `MaCV` varchar(20) PK, FK `NGUOI_DUNG`; `PhongBan` nvarchar(50).

**QUAN_TRI_VIEN**: `MaQTV` varchar(20) PK, FK `NGUOI_DUNG`.

Ba bảng trên là bảng con tách theo vai trò, khóa chính cũng là khóa ngoại về `NGUOI_DUNG` (một người dùng có đúng một dòng ở bảng con ứng với `VaiTro`). Chức năng đổi vai trò (UC13) xóa dòng ở bảng con cũ rồi thêm dòng ở bảng con mới trong một giao dịch.

**LOP_SINH_HOAT**: `MaLopSH` varchar(15) PK; `TenLop` nvarchar(100); `KhoaHoc` smallint; `MaGVCoVan` varchar(20) null FK `GIANG_VIEN` (cố vấn học tập; giảng viên nào có dòng trỏ tới là CVHT).

### 2.2. Cụm danh mục đào tạo

**CHUONG_TRINH_DAO_TAO**: `MaCTDT` varchar(15) PK; `TenNganh` nvarchar(100); `KhoaApDung` smallint; `TongTinChi` smallint CK > 0.

**SINH_VIEN**: `MaSV` varchar(20) PK, FK `NGUOI_DUNG`; `KhoaHoc` smallint; `BiKhoaDangKy` bit mặc định 0 (nợ học phí); `MaLopSH` FK `LOP_SINH_HOAT`; `MaCTDT` FK `CHUONG_TRINH_DAO_TAO`.

**HOC_PHAN**: `MaHP` varchar(10) PK; `TenHP` nvarchar(150); `SoTinChi` tinyint CK 1..10; `LoaiHP` nvarchar(30); `MaKhoa` FK `KHOA`.

**CTDT_HOC_PHAN** (bảng trung gian, bảng thứ 21): PK ghép (`MaCTDT`, `MaHP`), cả hai là FK; `HocKyGoiY` tinyint null; `BatBuoc` bit mặc định 1.

**DIEU_KIEN_HOC_PHAN**: PK ghép (`MaHP`, `MaHPDieuKien`), cả hai FK `HOC_PHAN`; `LoaiDieuKien` varchar(12) CK in (`TIEN_QUYET`, `HOC_TRUOC`); `DiemToiThieu` decimal(3,1) null. CK: `MaHP <> MaHPDieuKien` (`CK_DK_KhacNhau`) và chỉ `TIEN_QUYET` mới có điểm tối thiểu (`CK_DK_Diem`).

**KET_QUA_HOC_TAP**: `MaKQ` bigint PK (không tự tăng, chép từ hệ thống điểm); `MaSV` FK; `MaHP` FK; `HocKy` varchar(6); `DiemTongKet` decimal(4,2) null CK 0..10; `DiemChu` varchar(2) null; `DaDat` bit. Chỉ đọc trong ứng dụng. Chỉ mục `IX_KQ_SV_HP (MaSV, MaHP) INCLUDE (DiemTongKet, DaDat)` phục vụ kiểm tra tiên quyết.

### 2.3. Học kỳ, đợt đăng ký, phòng

**HOC_KY**: `MaHK` varchar(6) PK; `NamHoc` varchar(9); `LoaiHK` varchar(6) CK in (`CHINH`, `HE`); `NgayBatDau`, `NgayKetThuc` date, CK `NgayKetThuc > NgayBatDau`.

**DOT_DANG_KY**: `MaDot` int identity PK; `MaHK` FK `HOC_KY`; `KhoaApDung` smallint; `ThoiGianMo`, `ThoiGianDong`, `HanDieuChinh` datetime2; `TinChiToiThieu`, `TinChiToiDa` tinyint; `TrangThai` varchar(8) mặc định `CHUA_MO`, CK in (`CHUA_MO`, `DANG_MO`, `DA_DONG`). Ràng buộc: `CK_DOT_ThoiGian` (`ThoiGianMo < ThoiGianDong AND ThoiGianDong <= HanDieuChinh`), `CK_DOT_TinChi` (tối thiểu không vượt tối đa), `UQ_DOT_HK_Khoa` duy nhất (`MaHK`, `KhoaApDung`) nghĩa là mỗi học kỳ chỉ một đợt cho mỗi khóa.

**PHONG_HOC**: `MaPhong` varchar(10) PK; `SucChua` smallint CK > 0; `LoaiPhong` nvarchar(30).

### 2.4. Lớp học phần và lịch học

**LOP_HOC_PHAN**: `MaLHP` varchar(20) PK; `MaHP` FK `HOC_PHAN`; `MaHK` FK `HOC_KY`; `MaGV` varchar(20) null FK `GIANG_VIEN`; `SiSoToiDa`, `SiSoToiThieu`, `SiSoHienTai` smallint (mặc định 0); `TrangThai` varchar(15) mặc định `CHO_CONG_BO`, CK in (`CHO_CONG_BO`, `DANG_MO`, `DONG_DANG_KY`, `DA_CHOT`, `DANG_GIANG_DAY`, `DA_KET_THUC`, `DA_HUY`, `DA_GHEP`); `GhiChu` nvarchar(200) null; `MaLHPGhepVao` varchar(20) null FK tự tham chiếu `LOP_HOC_PHAN`. Ràng buộc:

- `CK_LHP_SiSo`: `SiSoToiThieu <= SiSoToiDa` và `SiSoHienTai` trong 0..`SiSoToiDa` (không cho vượt sĩ số khi đăng ký đồng thời).
- `CK_LHP_CongBo`: trạng thái khác `CHO_CONG_BO` và `DA_HUY` thì `MaGV` phải có giá trị.
- `CK_LHP_Ghep`: `MaLHPGhepVao` chỉ có giá trị khi trạng thái là `DA_GHEP` và không trỏ về chính nó.
- Chỉ mục `IX_LHP_HP_HK (MaHP, MaHK) INCLUDE (TrangThai, SiSoHienTai, SiSoToiDa)`.

**LICH_HOC**: `MaLich` int identity PK; `MaLHP` FK `LOP_HOC_PHAN` (ON DELETE CASCADE); `MaPhong` FK `PHONG_HOC`; `Thu` tinyint CK 2..8 (8 là Chủ nhật); `TietBatDau`, `SoTiet`, `TuanBatDau`, `TuanKetThuc` tinyint; CK `CK_LH_Tiet` (tiết bắt đầu >= 1, số tiết >= 1, tiết cuối <= 15) và `CK_LH_Tuan` (tuần cuối >= tuần đầu). Chỉ mục `IX_LH_Phong_Thu (MaPhong, Thu) INCLUDE (...)` cho việc dò trùng phòng và `IX_LH_LHP (MaLHP)`.

### 2.5. Đăng ký, yêu cầu

**DANG_KY**: `MaDK` bigint identity PK; `MaSV` FK `SINH_VIEN`; `MaLHP` FK `LOP_HOC_PHAN`; `ThoiDiemDangKy` datetime2(3) mặc định `SYSDATETIME()`; `TrangThai` varchar(13) mặc định `DA_DANG_KY`, CK in (`DA_DANG_KY`, `CHO_DUYET_HUY`, `DA_HUY`); `ThoiDiemHuy` datetime2(3) null; `LyDoHuy` nvarchar(200) null (lý do hủy, cũng chứa lý do xin hủy khi `CHO_DUYET_HUY`). CK `CK_DK_Huy`: trạng thái `DA_HUY` thì phải có `ThoiDiemHuy`.

- **`UX_DK_HieuLuc`**: chỉ mục duy nhất có lọc trên (`MaSV`, `MaLHP`) `WHERE TrangThai <> 'DA_HUY'`. Một sinh viên chỉ có một bản đăng ký còn hiệu lực (kể cả `CHO_DUYET_HUY`) cho mỗi lớp, còn bản đã hủy được giữ lại làm lịch sử. Thủ tục `sp_GiuChoVaDangKy` bắt lỗi 2601 và 2627 từ chỉ mục này để trả mã 2 (nhấn đăng ký hai lần). Chỉ mục có lọc yêu cầu `SET QUOTED_IDENTIFIER ON` nên script gốc bật ở đầu.
- `IX_DK_LHP (MaLHP, TrangThai)` cho danh sách lớp và đếm sĩ số.

**YEU_CAU_MO_LOP**: `MaYC` int identity PK; `MaSV` FK; `MaHP` FK; `NgayGui` datetime2 mặc định `SYSDATETIME()`; `LyDo` nvarchar(300); `TrangThai` varchar(10) mặc định `CHO_XU_LY`, CK in (`CHO_XU_LY`, `DA_MO_LOP`, `TU_CHOI`).

### 2.6. Thông báo và nhật ký

**THONG_BAO**: `MaTB` bigint identity PK; `TenDangNhap` FK `NGUOI_DUNG`; `TieuDe` nvarchar(200); `NoiDung` nvarchar(max); `ThoiDiemGui` datetime2 mặc định `SYSDATETIME()`; `DaDoc` bit mặc định 0. Chỉ mục `IX_TB_Nguoi (TenDangNhap, DaDoc)` cho chuông thông báo.

**NHAT_KY_THAO_TAC**: `MaNK` bigint identity PK; `TenDangNhap` FK `NGUOI_DUNG`; `ThoiDiem` datetime2 mặc định `SYSDATETIME()`; `HanhDong` varchar(30); `DoiTuong` varchar(50); `DiaChiIP` varchar(45) null. Chỉ mục `IX_NK_ThoiDiem (ThoiDiem)`. Giá trị `HanhDong` đang dùng trong mã: `DANG_NHAP`, `DANG_KY`, `HUY_DANG_KY` (do hai thủ tục ghi), `MO_LOP`, `SUA_LOP`, `PHAN_CONG_GV`, `CONG_BO_LOP`, `DONG_DANG_KY`, `CHOT_DANH_SACH`, `HUY_LOP`, `GHEP_LOP`, `TU_CHOI_YEU_CAU`, `TAO_DOT`, `SUA_DOT`, `XOA_DOT`, `MO_DOT`, `DONG_DOT`, `DUYET_HUY`, `TU_CHOI_HUY`, `NHAC_DANG_KY`, `THEM_HOC_PHAN`, `SUA_HOC_PHAN`, `XOA_HOC_PHAN`, `THEM_DIEU_KIEN_HP`, `XOA_DIEU_KIEN_HP`, `GAN_HP_CTDT`, `BO_HP_CTDT`, `NHAP_CSV_HOC_PHAN`, `DOI_EMAIL`, `DOI_MAT_KHAU`, `TAO_TAI_KHOAN`, `KHOA_TAI_KHOAN`, `MO_KHOA_TAI_KHOAN`, `DAT_LAI_MAT_KHAU`, `SAO_LUU_CSDL`, và hai giá trị của đợt bổ sung thứ tư `PHUC_HOI_CSDL`, `DOI_VAI_TRO`.

## 3. Thủ tục lưu trữ

| Thủ tục | Việc làm | Trả về |
|---|---|---|
| `sp_GiuChoVaDangKy(@MaSV, @MaLHP, @DiaChiIP)` | Một giao dịch: `UPDATE LOP_HOC_PHAN SET SiSoHienTai + 1` có điều kiện `TrangThai = 'DANG_MO' AND SiSoHienTai < SiSoToiDa`, chèn `DANG_KY`, ghi nhật ký `DANG_KY`. | 0 thành công; 1 lớp đầy hoặc không còn mở; 2 trùng bản đăng ký còn hiệu lực (lỗi 2601, 2627) |
| `sp_HuyDangKy(@MaDK, @LyDo, @DiaChiIP)` | Một giao dịch: đổi `DANG_KY` sang `DA_HUY` (ghi `ThoiDiemHuy`, `LyDoHuy`), giảm `SiSoHienTai`, ghi nhật ký `HUY_DANG_KY`. | 0 thành công; 1 không có bản đăng ký chưa hủy |

Các kiểm tra chỉ đọc (đợt đăng ký, tiên quyết, trùng lịch, tín chỉ) do `DieuKhienDangKy` làm trước; hai thủ tục chỉ làm phần phải nguyên tử. Lệnh `UPDATE` có điều kiện sĩ số kết hợp `CK_LHP_SiSo` bảo đảm không vượt sĩ số khi nhiều sinh viên đăng ký cùng lúc.

## 4. Sao lưu và phục hồi

Sao lưu dùng `BACKUP DATABASE` ra thư mục sao lưu mặc định của SQL Server (`SERVERPROPERTY('InstanceDefaultBackupPath')`), tên tệp `<tên CSDL>_yyyyMMdd_HHmmss.bak`. Danh sách bản sao lưu để phục hồi lấy từ `msdb.dbo.backupset` của CSDL hiện tại; phục hồi chạy qua `master` với `SINGLE_USER WITH ROLLBACK IMMEDIATE`, `RESTORE DATABASE ... WITH REPLACE`, `MULTI_USER`. Tài khoản kết nối cần quyền sao lưu và phục hồi (xem sơ đồ tuần tự mục 5).
