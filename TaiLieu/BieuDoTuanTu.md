# Biểu đồ tuần tự

Các sơ đồ lấy tên phương thức đúng như trong mã (`Services/DieuKhien*.cs`, `Controllers/*.cs`, `Data/*.cs`). Bản PlantUML tương đương nằm trong [`plantuml/`](plantuml/) (`tuan_tu_01` đến `tuan_tu_06`).

Các lớp điều khiển trả `KetQuaDangKy` (UC04) hoặc `KetQuaThaoTac` (các chức năng khác); controller chuyển thành JSON cho trang gọi bằng `fetch`. Tham số `ip` là địa chỉ máy khách, `nguoi` là `User.Identity.Name`.

Mục lục: [1. Đăng ký](#1-đăng-ký-lớp-học-phần-uc041) · [2. Hủy đăng ký](#2-hủy-đăng-ký-uc042) · [3. Duyệt hoặc từ chối hủy](#3-duyệt-hoặc-từ-chối-yêu-cầu-hủy-uc08) · [4. Mở và công bố lớp](#4-mở-lớp-và-công-bố-uc101) · [5. Sao lưu và phục hồi](#5-sao-lưu-và-phục-hồi-cơ-sở-dữ-liệu-uc13) · [6. Đổi vai trò](#6-đổi-vai-trò-tài-khoản-uc13)

## 1. Đăng ký lớp học phần (UC04.1)

Thứ tự kiểm tra đúng như `DieuKhienDangKy.DangKy`: các bước chỉ đọc trước, giữ chỗ sau cùng trong một giao dịch của thủ tục `sp_GiuChoVaDangKy`.

```mermaid
sequenceDiagram
autonumber
actor SV as Sinh viên
participant C as SinhVienController
participant DK as DieuKhienDangKy
participant DM as IDanhMucRepository
participant LR as ILopHocPhanRepository
participant KR as IDangKyRepository
participant TC as IKetNoiKHTC
participant DB as SQL Server

SV->>C: POST /SinhVien/DangKy {MaLHP, MaLHPCu}
C->>DK: DangKy(maSV, maLHP, ip, maLHPCu)
DK->>DM: SinhVien(maSV)
DK->>LR: Lay(maLHP)
alt không có sinh viên hoặc lớp
  DK-->>C: TuChoi(KhongHopLe)
end
DK->>DM: DotCuaKhoa(sv.KhoaHoc)
alt đợt null, khác học kỳ của lớp hoặc DotDangKy.DangMo = false (2a)
  DK-->>C: TuChoi(NgoaiThoiGian)
end
alt sv.BiKhoaDangKy
  DK-->>C: TuChoi(TaiKhoanBiKhoa)
end
DK->>KR: CuaSinhVien(maSV, lop.MaHK)
Note over DK: Chuyển lớp (maLHPCu khác null) thì lớp cũ phải cùng học phần, nếu không thì KhongHopLe
alt đã có đúng lớp này trong danh sách
  DK-->>C: TuChoi(DaDangKy)
end
alt đã có lớp khác của cùng học phần (5a)
  DK-->>C: TuChoi(DaCoLopCungHP)
end
DK->>DM: KetQua(maSV)
DK->>DM: DieuKien(lop.MaHP)
Note over DK: DieuKienHocPhan.ThoaMan(kq) cho từng điều kiện
alt còn điều kiện chưa thỏa (6a)
  DK-->>C: TuChoi(ChuaDatTienQuyet)
end
Note over DK: LopHocPhan.TrungLich(các lớp còn lại) so từng buổi bằng LichHoc.TrungVoi
alt trùng lịch (7a)
  DK-->>C: TuChoi(TrungLich)
end
Note over DK: DotDangKy.KiemTraTinChi(tongHienTai, lop.SoTinChi)
alt vượt tín chỉ tối đa (9a)
  DK-->>C: TuChoi(VuotTinChi)
end
DK->>KR: GiuChoVaDangKy(maSV, maLHP, ip)
KR->>DB: EXEC sp_GiuChoVaDangKy
DB-->>KR: 0, 1 hoặc 2
alt trả 1 (lớp đầy hoặc không còn mở, 8a và 10a)
  DK-->>C: TuChoi(LopDay)
else trả 2 (đã có đăng ký còn hiệu lực)
  DK-->>C: TuChoi(DaDangKy)
end
opt chuyển lớp
  DK->>KR: HuyDangKy(dkCu.MaDK, "Chuyển sang lớp ...", ip)
  DK-->>C: Ok("Chuyển lớp thành công")
end
DK->>TC: TinhHocPhi(maSV, tongHienTai + lop.SoTinChi)
DK-->>C: Ok("Đăng ký thành công")
C-->>SV: Json(KetQuaDangKy)
```

Mức tín chỉ chỉ xét mức tối đa khi đăng ký (`KiemTraTinChi`); mức tối thiểu xét lúc hủy trong thời gian điều chỉnh (mục 2). Khi chuyển lớp, lớp cũ chỉ được hủy sau khi đã giữ được chỗ lớp mới.

## 2. Hủy đăng ký (UC04.2)

`DieuKhienDangKy.HuyDangKy` phân biệt hai giai đoạn của `DotDangKy`: trong thời gian đăng ký (đến `ThoiGianDong`) hủy tự do; từ `ThoiGianDong` đến `HanDieuChinh` (`DangDieuChinh`) nếu hủy làm số tín chỉ còn lại dưới `TinChiToiThieu` thì không hủy ngay mà tạo yêu cầu hủy (`CHO_DUYET_HUY`) để cố vấn học tập duyệt. Quá `HanDieuChinh` không còn tự hủy được.

```mermaid
sequenceDiagram
autonumber
actor SV as Sinh viên
participant C as SinhVienController
participant DK as DieuKhienDangKy
participant DM as IDanhMucRepository
participant KR as IDangKyRepository
participant DB as SQL Server

SV->>C: POST /SinhVien/Huy {MaDK, GuiYeuCau = false}
C->>DK: HuyDangKy(maSV, maDK, ip, guiYeuCau, lyDo)
DK->>DM: SinhVien(maSV)
DK->>DM: DotCuaKhoa(sv.KhoaHoc)
DK->>KR: CuaSinhVien(maSV, dot.MaHK)
alt không có bản DA_DANG_KY với MaDK này
  DK-->>C: TuChoi(KhongHopLe)
else DotDangKy.ConHanDieuChinh = false (4a)
  DK-->>C: TuChoi(NgoaiThoiGian)
else lớp DA_CHOT, DANG_GIANG_DAY hoặc DA_KET_THUC (4b)
  DK-->>C: TuChoi(KhongHopLe)
end
alt Trong thời gian đăng ký, hoặc sau đó nhưng số tín chỉ còn lại không dưới TinChiToiThieu
  DK->>KR: HuyDangKy(maDK, lyDo, ip)
  KR->>DB: EXEC sp_HuyDangKy (DA_HUY và SiSoHienTai - 1)
  DK-->>C: Ok("Đã hủy đăng ký")
else Thời gian điều chỉnh và số tín chỉ còn lại dưới TinChiToiThieu
  alt guiYeuCau = false (lần gọi đầu)
    DK-->>C: TuChoi(VuotTinChi), gợi ý gửi yêu cầu cho cố vấn
    C-->>SV: giao diện hỏi lý do
    SV->>C: POST /SinhVien/Huy {MaDK, GuiYeuCau = true, LyDo}
    C->>DK: HuyDangKy(..., guiYeuCau = true, lyDo)
  end
  DK->>KR: GuiYeuCauHuy(maDK, maSV, lyDo)
  KR->>DB: UPDATE DANG_KY SET TrangThai = CHO_DUYET_HUY, LyDoHuy
  DK-->>C: Ok("Đã gửi yêu cầu hủy")
end
C-->>SV: Json(KetQuaDangKy)
Note over DK,DB: Bản CHO_DUYET_HUY vẫn giữ chỗ, chưa trả sĩ số. Việc duyệt xem mục 3.
```

## 3. Duyệt hoặc từ chối yêu cầu hủy (UC08)

`DuyetHuyController.XuLy` gọi `DieuKhienDuyetHuy.Duyet` hoặc `TuChoi`; cả hai dùng phương thức riêng `LayTrongPhamVi` để kiểm tra quyền và phạm vi lớp sinh hoạt.

```mermaid
sequenceDiagram
autonumber
actor U as CVHT hoặc Phòng Đào tạo
participant C as DuyetHuyController
participant DH as DieuKhienDuyetHuy
participant HR as IDuyetHuyRepository
participant KR as IDangKyRepository
participant DM as IDanhMucRepository
participant DB as SQL Server

U->>C: POST /DuyetHuy/XuLy {MaDK, Duyet, LyDo}
alt Duyet = true
  C->>DH: Duyet(maDK, nguoi, vaiTro, ip)
else Duyet = false
  C->>DH: TuChoi(maDK, lyDo, nguoi, vaiTro, ip)
  Note over DH: lý do tối đa 300 ký tự
end
rect rgb(235, 240, 250)
Note over DH,DM: LayTrongPhamVi (phương thức private)
DH->>HR: LopCoVan(nguoi) khi vai trò là GIANG_VIEN
Note over DH: CHUYEN_VIEN và QUAN_TRI có phạm vi null, tức mọi lớp sinh hoạt
DH->>DM: HocKyHienTai()
DH->>HR: Lay(maDK, maHK)
Note over DH: Báo lỗi nếu không có quyền, yêu cầu không còn chờ duyệt, hoặc sinh viên ngoài lớp cố vấn
end
alt Duyệt
  DH->>KR: HuyDangKy(maDK, "Đã duyệt hủy: lý do", ip)
  KR->>DB: EXEC sp_HuyDangKy (DA_HUY, trả chỗ)
  DH->>DM: GhiNhatKy(nguoi, "DUYET_HUY", maSV:maLHP, ip)
  DH->>DM: GuiThongBao([maSV], "Yêu cầu hủy lớp ... đã được duyệt", ...)
else Từ chối
  DH->>HR: TuChoi(maDK)
  HR->>DB: UPDATE DANG_KY SET TrangThai = DA_DANG_KY, LyDoHuy = NULL (nếu đang CHO_DUYET_HUY)
  DH->>DM: GhiNhatKy(nguoi, "TU_CHOI_HUY", maSV:maLHP, ip)
  DH->>DM: GuiThongBao([maSV], "Yêu cầu hủy lớp ... chưa được chấp nhận", lý do)
end
DH-->>C: KetQuaThaoTac
C-->>U: Json(KetQuaThaoTac)
```

## 4. Mở lớp và công bố (UC10.1)

Ba lời gọi riêng của Phòng Đào tạo trên trang `/DaoTao`: kiểm tra lịch (không ghi dữ liệu), lưu lớp ở trạng thái `CHO_CONG_BO`, rồi công bố sang `DANG_MO`.

```mermaid
sequenceDiagram
autonumber
actor PDT as Phòng Đào tạo
participant C as DaoTaoController
participant LH as DieuKhienLopHocPhan
participant DM as IDanhMucRepository
participant LR as ILopHocPhanRepository
participant DB as SQL Server

PDT->>C: POST /DaoTao/KiemTraLich {LopNhap}
C->>LH: KiemTraLich(nhap)
LH->>DM: HocKyHienTai()
LH->>DM: Phong()
LH->>LR: DanhSachTheoHocKy(maHK)
Note over LH: kiểm tra trùng buổi trong lớp, trùng phòng (8a), trùng lịch giảng viên (8a), sức chứa phòng (8b, cảnh báo)
LH-->>C: danh sách DongKiemTra (ok, loi, canhbao)
C-->>PDT: Json

PDT->>C: POST /DaoTao/MoLop {LopNhap}
C->>LH: MoLop(nhap, nguoi, ip)
LH->>DM: TatCaHocPhan()
LH->>LH: KiemTraLich(nhap)
alt còn dòng loi
  LH-->>C: KetQuaThaoTac(false)
end
LH->>LR: SinhMaLop(maHP, maHK)
LH->>LR: TaoLop(lop, lich) với trạng thái CHO_CONG_BO
LR->>DB: INSERT LOP_HOC_PHAN, LICH_HOC
LH->>DM: GhiNhatKy(nguoi, "MO_LOP", maLHP, ip)
opt mở theo yêu cầu của sinh viên (MaYC)
  LH->>DM: YeuCau(maYC)
  LH->>DM: CapNhatYeuCau(maYC, "DA_MO_LOP")
  LH->>DM: GuiThongBao([maSV], "Đã mở lớp ...")
end
LH-->>C: KetQuaThaoTac(true, "Đã lưu lớp ... ở trạng thái Chờ công bố")

PDT->>C: POST /DaoTao/ThaoTac {MaLHP, HanhDong = cong-bo}
C->>LH: CongBo(maLHP, nguoi, ip)
LH->>LR: Lay(maLHP)
alt chưa có giảng viên hoặc chưa có lịch (6a)
  LH-->>C: KetQuaThaoTac(false)
end
LH->>LR: DoiTrangThai(maLHP, [CHO_CONG_BO], DANG_MO)
LR->>DB: UPDATE LOP_HOC_PHAN SET TrangThai
LH->>DM: GhiNhatKy(nguoi, "CONG_BO_LOP", maLHP, ip)
LH->>DM: GuiThongBao([maGV], "Lớp ... đã được công bố")
LH-->>C: KetQuaThaoTac(true)
C-->>PDT: Json
```

Ràng buộc `CK_LHP_CongBo` ở CSDL là lớp bảo vệ thứ hai: lớp chưa có `MaGV` không thể ở trạng thái khác `CHO_CONG_BO`, `DA_HUY`.

## 5. Sao lưu và phục hồi cơ sở dữ liệu (UC13)

Trang `/QuanTri/SaoLuu`. Sao lưu gọi `BACKUP DATABASE` ra thư mục sao lưu mặc định của SQL Server (tên tệp có mili giây để hai lần sao lưu trong cùng một giây không ghi đè nhau). Trang liệt kê tối đa 20 bản sao lưu gần nhất lấy từ lịch sử `msdb.dbo.backupset`; người dùng chọn một bản theo mã `backup_set_id` (không gửi đường dẫn tệp). Hệ thống sao lưu an toàn bản hiện tại (hậu tố `_truoc_phuc_hoi`), rồi `SINGLE_USER WITH ROLLBACK IMMEDIATE`, `RESTORE ... WITH REPLACE`. Khối `finally` luôn trả CSDL về `MULTI_USER` và xóa pool kết nối; sau đó chạy lại `DbInitializer.ChayNangCap`.

```mermaid
sequenceDiagram
autonumber
actor QT as Quản trị viên
participant C as QuanTriController
participant QL as DieuKhienQuanTri
participant QR as IQuanTriRepository
participant DM as IDanhMucRepository
participant DB as SQL Server (master, msdb)

QT->>C: POST /QuanTri/ThucHienSaoLuu
C->>QL: SaoLuu(nguoi, ip)
QL->>QR: SaoLuu()
QR->>DB: BACKUP DATABASE tên CSDL TO DISK = tệp .bak
DB-->>QR: (tep, thuMuc)
QL->>DM: GhiNhatKy(nguoi, "SAO_LUU_CSDL", tep, ip)
QL-->>C: KetQuaThaoTac(true, "Đã sao lưu ...")
Note over QL: SqlException được bắt và trả KetQuaThaoTac(false, lý do)

QT->>C: GET /QuanTri/SaoLuu
C->>QL: CacBanSaoLuu()
QL->>QR: CacBanSaoLuu()
QR->>DB: SELECT TOP 20 từ msdb.dbo.backupset của CSDL hiện tại
QL-->>C: (Ds, Loi)
C-->>QT: View(TrangSaoLuu)

QT->>C: POST /QuanTri/PhucHoi {Ma}
C->>QL: PhucHoi(maBanSaoLuu, nguoi, ip)
QL->>QR: CacBanSaoLuu()
alt không thấy bản sao lưu hoặc tệp không còn (TonTai = false)
  QL-->>C: KetQuaThaoTac(false)
end
QL->>QR: SaoLuu("_truoc_phuc_hoi")
Note over QL: nếu bản an toàn lỗi thì dừng, chưa phục hồi
QL->>QR: PhucHoi(maBanSaoLuu)
QR->>DB: ALTER DATABASE SET SINGLE_USER WITH ROLLBACK IMMEDIATE
QR->>DB: RESTORE DATABASE FROM DISK = tệp trong msdb WITH FILE, REPLACE
QR->>DB: finally: SET MULTI_USER (qua master) và ClearAllPools
QR->>QR: DbInitializer.ChayNangCap
QR-->>QL: tên tệp đã phục hồi
QL->>DM: GhiNhatKy(nguoi, "PHUC_HOI_CSDL", tệp và thời điểm, ip)
QL-->>C: KetQuaThaoTac(true)
C-->>QT: Json(KetQuaThaoTac)
```

Dòng nhật ký `PHUC_HOI_CSDL` được ghi sau khi phục hồi nên nằm trong dữ liệu vừa phục hồi; các thao tác ghi sau bản sao lưu được chọn không còn. Nếu `RESTORE` lỗi, `DieuKhienQuanTri` báo lỗi kèm tên tệp bản an toàn.

## 6. Đổi vai trò tài khoản (UC13)

Chỉ đổi giữa `GIANG_VIEN`, `CHUYEN_VIEN`, `QUAN_TRI`. Không đổi tài khoản sinh viên, không đổi sang sinh viên, không tự đổi vai trò của chính mình.

```mermaid
sequenceDiagram
autonumber
actor QT as Quản trị viên
participant C as QuanTriController
participant QL as DieuKhienQuanTri
participant QR as IQuanTriRepository
participant DM as IDanhMucRepository
participant DB as SQL Server

QT->>C: POST /QuanTri/DoiVaiTro {YeuCauDoiVaiTro}
C->>QL: DoiVaiTro(yc, nguoi, ip)
alt tự đổi vai trò của chính mình
  QL-->>C: KetQuaThaoTac(false)
else vai trò mới ngoài ba vai trò cho phép, hoặc thiếu thông tin vai trò mới (khoa, phòng ban)
  QL-->>C: KetQuaThaoTac(false)
end
QL->>QR: DoiVaiTro(yc)
rect rgb(235, 240, 250)
Note over QR,DB: một giao dịch
QR->>DB: SELECT VaiTro FROM NGUOI_DUNG WITH UPDLOCK
alt không tìm thấy, là SINH_VIEN, hoặc đã đúng vai trò mới
  QR-->>QL: KhongTimThay, LaSinhVien hoặc TrungVaiTro
  QL-->>C: KetQuaThaoTac(false)
end
QR->>DB: DELETE dòng bảng con cũ (GIANG_VIEN, CHUYEN_VIEN_DAO_TAO hoặc QUAN_TRI_VIEN)
alt lỗi khóa ngoại 547 (lớp đang dạy, cố vấn lớp ...)
  DB-->>QR: lỗi 547
  QR->>DB: ROLLBACK
  QR-->>QL: VuongDuLieu, VaiTroCu, BangVuong
  QL-->>C: KetQuaThaoTac(false)
end
QR->>DB: INSERT dòng bảng con mới
QR->>DB: UPDATE NGUOI_DUNG SET VaiTro
QR->>DB: COMMIT
QR-->>QL: DaDoi, VaiTroCu
end
QL->>DM: GhiNhatKy(nguoi, "DOI_VAI_TRO", tenDangNhap: cũ → mới, ip)
QL-->>C: KetQuaThaoTac(true)
C-->>QT: Json(KetQuaThaoTac)
Note over C,DB: Lần yêu cầu kế tiếp của người bị đổi, OnValidatePrincipal đọc lại NGUOI_DUNG, thấy vai trò khác nên đăng xuất phiên cũ
```

Ràng buộc khóa ngoại làm lớp bảo vệ cuối: `LOP_SINH_HOAT.MaGVCoVan` và `LOP_HOC_PHAN.MaGV` cùng trỏ tới `GIANG_VIEN`, nên giảng viên còn đang dạy hoặc làm cố vấn không rời vai trò được cho tới khi Phòng Đào tạo phân công lại. Cũng nhờ `OnValidatePrincipal` (trong `Program.cs`), tài khoản bị khóa hoặc đổi vai trò thì phiên đăng nhập đang mở bị đăng xuất ngay ở yêu cầu kế tiếp.
