# Biểu đồ lớp mức thiết kế

Các sơ đồ dưới đây vẽ đúng các lớp có trong mã `QLDKHP.Web/` (không thêm lớp nào chưa có). Quy ước:

- Tên lớp, thuộc tính, phương thức lấy nguyên văn từ mã C#; kiểu viết theo cú pháp Mermaid (`+string MaSV`).
- Thuộc tính cho phép rỗng (`string?`, `short?`...) được viết như kiểu thường để sơ đồ gọn; xem `Models/` khi cần chính xác.
- Chỉ liệt kê phương thức công khai chính. Mỗi sơ đồ có bản PlantUML tương đương trong thư mục [`plantuml/`](plantuml/).
- Khác với Hình 4.2 của GĐ4 (20 lớp thực thể có phương thức), mã chỉ cài lớp dữ liệu cho phần lớn thực thể; logic nghiệp vụ nằm ở lớp điều khiển (`Services/DieuKhien*.cs`). Chỉ `DotDangKy`, `LopHocPhan`, `LichHoc`, `DieuKienHocPhan` giữ phương thức nghiệp vụ. `ChuyenVienDaoTao`, `QuanTriVien`, `Khoa`, `GiangVien` (thực thể) không có lớp riêng: bảng tương ứng được đọc bằng các lớp `GiangVienInfo`, `KhoaInfo`, `HoSoCaNhan`, `TaiKhoanDong`.

Mục lục: [1. Thực thể người dùng và danh mục](#1-thực-thể-người-dùng-và-danh-mục-đào-tạo) · [2. Thực thể đăng ký](#2-thực-thể-học-kỳ-đợt-lớp-học-phần-đăng-ký) · [3. Điều khiển UC04](#3-lớp-điều-khiển-uc04-và-repository) · [4. Điều khiển Phòng Đào tạo, duyệt hủy](#4-lớp-điều-khiển-phòng-đào-tạo-cố-vấn-uc08-uc10-uc11) · [5. Điều khiển còn lại](#5-lớp-điều-khiển-còn-lại) · [6. Lớp dữ liệu hiển thị](#6-lớp-dữ-liệu-dùng-cho-màn-hình)

## 1. Thực thể người dùng và danh mục đào tạo

```mermaid
classDiagram
direction LR
class NguoiDung {
  +string TenDangNhap
  +string MatKhauBam
  +string HoTen
  +string Email
  +string VaiTro
  +bool DangHoatDong
}
class SinhVien {
  +string MaSV
  +string HoTen
  +short KhoaHoc
  +bool BiKhoaDangKy
  +string MaLopSH
  +string MaCTDT
}
class GiangVienInfo {
  +string MaGV
  +string HoTen
  +string HocVi
  +string MaKhoa
}
class LopSinhHoat {
  +string MaLopSH
  +string TenLop
  +short KhoaHoc
  +string MaGVCoVan
}
class CTDTInfo {
  +string MaCTDT
  +string TenNganh
  +short KhoaApDung
  +short TongTinChi
}
class KhoaInfo {
  +string MaKhoa
  +string TenKhoa
}
class HocPhan {
  +string MaHP
  +string TenHP
  +byte SoTinChi
  +string LoaiHP
  +string MaKhoa
}
class HocPhanTrongCTDT {
  +bool BatBuoc
  +byte HocKyGoiY
}
class DieuKienHocPhan {
  +string MaHP
  +string MaHPDieuKien
  +string LoaiDieuKien
  +decimal DiemToiThieu
  +ThoaMan(kq) bool
}
class KetQuaHocTap {
  +string MaHP
  +decimal DiemTongKet
  +bool DaDat
}
class VaiTro {
  <<static>>
  +SinhVien
  +GiangVien
  +ChuyenVien
  +QuanTri
}
SinhVien --> NguoiDung : MaSV = TenDangNhap
GiangVienInfo --> NguoiDung : MaGV = TenDangNhap
SinhVien --> LopSinhHoat : MaLopSH
SinhVien --> CTDTInfo : MaCTDT
LopSinhHoat --> GiangVienInfo : co van MaGVCoVan
GiangVienInfo --> KhoaInfo
HocPhan --> KhoaInfo
HocPhanTrongCTDT --|> HocPhan
CTDTInfo "1" -- "*" HocPhanTrongCTDT : CTDT_HOC_PHAN
DieuKienHocPhan --> HocPhan : MaHP va MaHPDieuKien
DieuKienHocPhan ..> KetQuaHocTap : ThoaMan
KetQuaHocTap --> HocPhan
NguoiDung ..> VaiTro
```

`VaiTro` là lớp tĩnh chứa bốn hằng `SINH_VIEN`, `GIANG_VIEN`, `CHUYEN_VIEN`, `QUAN_TRI` (cột `NGUOI_DUNG.VaiTro`). `HocPhanTrongCTDT` (trong `Data/Repositories.cs`) là học phần kèm thông tin `CTDT_HOC_PHAN`.

## 2. Thực thể học kỳ, đợt, lớp học phần, đăng ký

```mermaid
classDiagram
class HocKyInfo {
  +string MaHK
  +string NamHoc
  +string LoaiHK
  +DateTime NgayBatDau
  +DateTime NgayKetThuc
}
class DotDangKy {
  +int MaDot
  +string MaHK
  +short KhoaApDung
  +DateTime ThoiGianMo
  +DateTime ThoiGianDong
  +DateTime HanDieuChinh
  +byte TinChiToiThieu
  +byte TinChiToiDa
  +string TrangThai
  +DangMo(khoaHoc, luc) bool
  +KiemTraTinChi(tongHienTai, them) bool
  +ConHanDieuChinh(luc) bool
  +DangDieuChinh(luc) bool
}
class LopHocPhan {
  +string MaLHP
  +string MaHP
  +string MaHK
  +string MaGV
  +short SiSoToiDa
  +short SiSoToiThieu
  +short SiSoHienTai
  +string TrangThai
  +string MaLHPGhepVao
  +ConCho() bool
  +ThieuSiSo bool
  +TrungLich(ds) LopHocPhan
}
class LichHoc {
  +int MaLich
  +string MaLHP
  +string MaPhong
  +byte Thu
  +byte TietBatDau
  +byte SoTiet
  +byte TuanBatDau
  +byte TuanKetThuc
  +TrungVoi(khac) bool
}
class PhongHoc {
  +string MaPhong
  +short SucChua
  +string LoaiPhong
}
class DangKy {
  +long MaDK
  +string MaSV
  +string MaLHP
  +DateTime ThoiDiemDangKy
  +string TrangThai
}
class DangKyCuaSV {
  +long MaDK
  +string TrangThai
  +DateTime ThoiDiemDangKy
}
class YeuCauMoLop {
  +int MaYC
  +string MaSV
  +string MaHP
  +DateTime NgayGui
  +string LyDo
}
class YeuCauHuy {
  +long MaDK
  +string MaSV
  +string MaLHP
  +string LyDoHuy
  +int TongTinChi
  +TinChiSauHuy int
}
class ThongBao {
  +long MaTB
  +string TieuDe
  +string NoiDung
  +DateTime ThoiDiemGui
  +bool DaDoc
}
class NhatKyDong {
  +long MaNK
  +string TenDangNhap
  +DateTime ThoiDiem
  +string HanhDong
  +string DoiTuong
  +string DiaChiIP
}
class KetQuaDangKy {
  +bool ThanhCong
  +LyDoTuChoi LyDo
  +string TieuDe
  +string ChiTiet
  +Ok(tieuDe, chiTiet) KetQuaDangKy
  +TuChoi(lyDo, tieuDe, chiTiet) KetQuaDangKy
}
class LyDoTuChoi {
  <<enumeration>>
  NgoaiThoiGian
  TaiKhoanBiKhoa
  DaCoLopCungHP
  ChuaDatTienQuyet
  TrungLich
  LopDay
  VuotTinChi
  DaDangKy
  KhongHopLe
}
class TrangThaiLHP {
  <<static>>
  CHO_CONG_BO
  DANG_MO
  DONG_DANG_KY
  DA_CHOT
  DANG_GIANG_DAY
  DA_KET_THUC
  DA_HUY
  DA_GHEP
}
class TrangThaiDangKy {
  <<static>>
  DA_DANG_KY
  CHO_DUYET_HUY
  DA_HUY
}
class SinhVien
class HocPhan
class NguoiDung
DotDangKy --> HocKyInfo : MaHK
LopHocPhan --> HocKyInfo : MaHK
LopHocPhan --> HocPhan : MaHP
LopHocPhan "0..1" --> "0..1" LopHocPhan : ghep vao
LopHocPhan "1" *-- "*" LichHoc
LichHoc --> PhongHoc : MaPhong
DangKy --> SinhVien : MaSV
DangKy --> LopHocPhan : MaLHP
DangKyCuaSV "1" --> "1" LopHocPhan : Lop
YeuCauMoLop --> SinhVien
YeuCauMoLop --> HocPhan
YeuCauHuy ..> DangKy : CHO_DUYET_HUY
ThongBao --> NguoiDung
NhatKyDong --> NguoiDung
KetQuaDangKy --> LyDoTuChoi
LopHocPhan ..> TrangThaiLHP
DangKy ..> TrangThaiDangKy
```

Ghi chú: `DangKyCuaSV` (đọc từ `DangKyRepository.CuaSinhVien`) là bản đăng ký còn hiệu lực kèm `LopHocPhan` và lịch; `YeuCauHuy` là dòng hiển thị ở trang duyệt hủy (`DuyetHuyRepository`). `LopHocPhan.TrungLich(ds)` so từng buổi bằng `LichHoc.TrungVoi` (cùng thứ, giao tiết, giao tuần).

## 3. Lớp điều khiển UC04 và repository

```mermaid
classDiagram
class SinhVienController {
  <<bien>>
  +Index(hp)
  +DangKy(yc)
  +Huy(yc)
  +YeuCauMoLop(yc)
}
class DieuKhienDangKy {
  <<dieu_khien>>
  +NapTrang(maSV, maHPChon) TrangDangKy
  +DangKy(maSV, maLHP, ip, maLHPCu) KetQuaDangKy
  +HuyDangKy(maSV, maDK, ip, guiYeuCau, lyDo) KetQuaDangKy
}
class IKetNoiKHTC {
  <<interface>>
  +TinhHocPhi(maSV, tongTinChi) decimal
}
class KetNoiKHTCGiaLap {
  +DonGiaTinChi = 450000
}
class ILopHocPhanRepository {
  <<interface>>
  +DanhSachTheoHocKy(maHK)
  +Lay(maLHP)
  +LopCuaGiangVien(maGV, maHK)
  +SinhMaLop(maHP, maHK)
  +TaoLop(lop, lich)
  +DoiTrangThai(maLHP, tuTrangThai, trangThaiMoi)
  +HuyLop(maLHP, lyDo)
  +GhepLop(maNguon, maDich)
}
class IDangKyRepository {
  <<interface>>
  +GiuChoVaDangKy(maSV, maLHP, ip) int
  +HuyDangKy(maDK, lyDo, ip) int
  +GuiYeuCauHuy(maDK, maSV, lyDo) int
  +CuaSinhVien(maSV, maHK)
  +DanhSachLop(maLHP)
}
class IDanhMucRepository {
  <<interface>>
  +NguoiDung(tenDangNhap)
  +SinhVien(maSV)
  +HocKyHienTai()
  +DotCuaKhoa(khoaHoc)
  +CacDot(maHK)
  +HocPhanCuaCTDT(maCTDT)
  +DieuKien(maHP)
  +TatCaDieuKien()
  +KetQua(maSV)
  +GuiThongBao(nguoiNhan, tieuDe, noiDung)
  +GhiNhatKy(tenDangNhap, hanhDong, doiTuong, ip)
  +GuiYeuCauMoLop(maSV, maHP, lyDo)
}
class LopHocPhanRepository
class DangKyRepository
class DanhMucRepository
SinhVienController --> DieuKhienDangKy
SinhVienController --> IDanhMucRepository
DieuKhienDangKy --> IDanhMucRepository
DieuKhienDangKy --> ILopHocPhanRepository
DieuKhienDangKy --> IDangKyRepository
DieuKhienDangKy --> IKetNoiKHTC
KetNoiKHTCGiaLap ..|> IKetNoiKHTC
LopHocPhanRepository ..|> ILopHocPhanRepository
DangKyRepository ..|> IDangKyRepository
DanhMucRepository ..|> IDanhMucRepository
```

`DangKyRepository.GiuChoVaDangKy` gọi thủ tục `sp_GiuChoVaDangKy` (trả 0 thành công, 1 lớp đầy hoặc không còn mở, 2 đã đăng ký); `HuyDangKy` gọi `sp_HuyDangKy`. Mọi repository dùng `IDbConnectionFactory` (Dapper). Khác GĐ4: không có `IDonViGiaoDich` (tính nguyên tử nằm trong thủ tục lưu trữ) và cài đặt giả lập là `KetNoiKHTCGiaLap` (không phải `KetNoiKHTCApi`).

## 4. Lớp điều khiển Phòng Đào tạo, cố vấn (UC08, UC10, UC11)

```mermaid
classDiagram
class DaoTaoController {
  <<bien>>
  +Index()
  +KiemTraLich(nhap)
  +MoLop(nhap)
  +ThaoTac(yc)
  +XemGhep(yc)
  +Ghep(yc)
  +Dot(yc)
  +KiemTraSua(nhap)
  +SuaLop(nhap)
  +TuChoiYeuCau(yc)
}
class DotDangKyController {
  <<bien>>
  +Index()
  +Luu(nhap)
  +Xoa(yc)
  +TrangThai(yc)
}
class DuyetHuyController {
  <<bien>>
  +Index()
  +XuLy(yc)
}
class DieuKhienLopHocPhan {
  <<dieu_khien>>
  +NapTrang() TrangQuanLyLop
  +KiemTraLich(nhap) List~DongKiemTra~
  +MoLop(nhap, nguoiThucHien, ip) KetQuaThaoTac
  +CongBo(maLHP, nguoi, ip)
  +DongDangKy(maLHP, nguoi, ip)
  +ChotDanhSach(maLHP, duyTri, nguoi, ip)
  +HuyLop(maLHP, nguoi, ip)
  +XemGhep(maNguon)
  +GhepLop(maNguon, maDich, nguoi, ip)
  +DoiTrangThaiDot(maDot, mo, nguoi, ip)
  +TuChoiYeuCau(maYC, nguoi, ip)
}
class DieuKhienSuaLop {
  <<dieu_khien>>
  +KiemTra(nhap) List~DongKiemTra~
  +Luu(nhap, nguoi, ip) KetQuaThaoTac
}
class DieuKhienDotDangKy {
  <<dieu_khien>>
  +NapTrang() TrangDotDangKy
  +Luu(nhap, nguoi, ip)
  +Xoa(maDot, nguoi, ip)
  +DoiTrangThai(maDot, mo, nguoi, ip)
}
class DieuKhienDuyetHuy {
  <<dieu_khien>>
  +PhamVi(tenDangNhap, vaiTro)
  +NapTrang(tenDangNhap, vaiTro) TrangDuyetHuy
  +Duyet(maDK, nguoi, vaiTro, ip) KetQuaThaoTac
  +TuChoi(maDK, lyDoTuChoi, nguoi, vaiTro, ip) KetQuaThaoTac
}
class ISuaLopRepository {
  <<interface>>
  +CapNhat(maLHP, trangThaiChoPhep, maGV, siSoToiDa, siSoToiThieu, ghiChu, lichMoi) bool
}
class IDotDangKyRepository {
  <<interface>>
  +HocKy()
  +CacKhoaHoc()
  +TatCa()
  +Lay(maDot)
  +TrungKhoa(maHK, khoa, boQuaMaDot)
  +Tao(d)
  +CapNhat(d)
  +Xoa(maDot)
  +SinhVienCuaKhoa(khoa)
}
class IDuyetHuyRepository {
  <<interface>>
  +LopCoVan(maGV)
  +DangCho(maHK, lopSH)
  +DemDangCho(maHK, lopSH)
  +Lay(maDK, maHK)
  +TuChoi(maDK) int
}
class ILopHocPhanRepository {
  <<interface>>
}
class IDangKyRepository {
  <<interface>>
}
class IDanhMucRepository {
  <<interface>>
}
DaoTaoController --> DieuKhienLopHocPhan
DaoTaoController --> DieuKhienSuaLop
DaoTaoController --> DieuKhienDotDangKy
DotDangKyController --> DieuKhienDotDangKy
DuyetHuyController --> DieuKhienDuyetHuy
DieuKhienLopHocPhan --> IDanhMucRepository
DieuKhienLopHocPhan --> ILopHocPhanRepository
DieuKhienLopHocPhan --> IDangKyRepository
DieuKhienSuaLop --> DieuKhienLopHocPhan : KiemTraLich
DieuKhienSuaLop --> ILopHocPhanRepository
DieuKhienSuaLop --> IDangKyRepository
DieuKhienSuaLop --> IDanhMucRepository
DieuKhienSuaLop --> ISuaLopRepository
DieuKhienDotDangKy --> IDotDangKyRepository
DieuKhienDotDangKy --> IDanhMucRepository
DieuKhienDuyetHuy --> IDuyetHuyRepository
DieuKhienDuyetHuy --> IDangKyRepository : HuyDangKy
DieuKhienDuyetHuy --> IDanhMucRepository
```

`DieuKhienDuyetHuy.PhamVi` trả `null` (xem mọi lớp sinh hoạt) cho `CHUYEN_VIEN` và `QUAN_TRI`, danh sách `MaLopSH` do giảng viên cố vấn cho `GIANG_VIEN`, danh sách rỗng (không có quyền) cho vai trò khác.

## 5. Lớp điều khiển còn lại

```mermaid
classDiagram
class TaiKhoanController {
  <<bien>>
}
class CoVanController {
  <<bien>>
}
class HocPhanController {
  <<bien>>
}
class QuanTriController {
  <<bien>>
  +Index()
  +TaiKhoan(vaiTro, tuKhoa)
  +TaoTaiKhoan(t)
  +Khoa(yc)
  +DatLaiMatKhau(yc)
  +NhatKy(loc)
  +SaoLuu()
  +ThucHienSaoLuu()
  +PhucHoi(yc YeuCauPhucHoi)
  +DoiVaiTro(yc YeuCauDoiVaiTro)
}
class ThongKeController {
  <<bien>>
}
class TraCuuController {
  <<bien>>
}
class ThoiKhoaBieuController {
  <<bien>>
}
class InAnController {
  <<bien>>
}
class DieuKhienTaiKhoan {
  +HoSo(tenDangNhap)
  +DoiEmail(tenDangNhap, email, ip)
  +DoiMatKhau(tenDangNhap, cu, moi, nhapLai, ip)
}
class DieuKhienCoVan {
  +NapTrang(maGV, maLopSH) TrangCoVan
  +ChiTiet(maGV, maSV)
  +NhacNho(maGV, maLopSH, chon, loiNhan, ip)
}
class DieuKhienHocPhan {
  +Tim(tuKhoa, maKhoa)
  +LuuHocPhan(hp, nguoi, ip)
  +XoaHocPhan(maHP, nguoi, ip)
  +ThemDieuKien(dk, nguoi, ip)
  +XoaDieuKien(maHP, maHPDieuKien, nguoi, ip)
  +LuuHocPhanVaoCTDT(n, nguoi, ip)
  +BoKhoiCTDT(maCTDT, maHP, nguoi, ip)
  +NhapCSV(luong, nguoi, ip)
}
class DieuKhienThongKe {
  +NapTrang(trangThai, khoa) TrangThongKe
  +CsvLop(t)
  +CsvHocPhan(t)
  +CsvSinhVienThieu(t)
  +CsvSoLieuTong(t)
}
class DieuKhienThoiKhoaBieu {
  +TkbSinhVien(maSV, tuan)
  +TkbGiangVien(maGV, tenGV, tuan)
  +PhieuDangKy(maSV)
  +Csv(t)
  +Ics(t)
}
class DieuKhienTraCuu {
  +Tim(tuKhoa, caChuaMoLop)
  +ChiTiet(maHP)
}
class DieuKhienQuanTri {
  +ThongKeVaiTro()
  +DanhSachTaiKhoan(vaiTro, tuKhoa)
  +NhatKy(loc)
  +TaoTaiKhoan(t, nguoi, ip)
  +DatKhoa(tenDangNhap, khoa, nguoi, ip)
  +DatLaiMatKhau(tenDangNhap, matKhau, nguoi, ip)
  +SaoLuu(nguoi, ip)
  +CacBanSaoLuu() Ds, Loi
  +PhucHoi(maBanSaoLuu, nguoi, ip)
  +DoiVaiTro(yc, nguoi, ip)
}
class ITaiKhoanRepository {
  <<interface>>
}
class ICoVanRepository {
  <<interface>>
}
class IHocPhanQuanLyRepository {
  <<interface>>
}
class IThongKeRepository {
  <<interface>>
}
class ITraCuuRepository {
  <<interface>>
}
class IQuanTriRepository {
  <<interface>>
  +ThongKeVaiTro()
  +DanhSachTaiKhoan(vaiTro, tuKhoa)
  +TaoTaiKhoan(t, matKhauBam)
  +DatHoatDong(tenDangNhap, hoatDong)
  +DatMatKhau(tenDangNhap, matKhauBam)
  +NhatKy(loc, coTrang)
  +SaoLuu(hauTo) Tep, ThuMuc
  +CacBanSaoLuu() List~BanSaoLuu~
  +PhucHoi(maBanSaoLuu) tep
  +DoiVaiTro(yc) KetQua, VaiTroCu, BangVuong
}
class IDanhMucRepository {
  <<interface>>
}
TaiKhoanController --> DieuKhienTaiKhoan
CoVanController --> DieuKhienCoVan
HocPhanController --> DieuKhienHocPhan
ThongKeController --> DieuKhienThongKe
TraCuuController --> DieuKhienTraCuu
ThoiKhoaBieuController --> DieuKhienThoiKhoaBieu
InAnController --> DieuKhienThoiKhoaBieu
QuanTriController --> DieuKhienQuanTri
DieuKhienTaiKhoan --> ITaiKhoanRepository
DieuKhienCoVan --> ICoVanRepository
DieuKhienHocPhan --> IHocPhanQuanLyRepository
DieuKhienThongKe --> IThongKeRepository
DieuKhienTraCuu --> ITraCuuRepository
DieuKhienTraCuu --> IThongKeRepository
DieuKhienQuanTri --> IQuanTriRepository
DieuKhienQuanTri --> IDanhMucRepository
DieuKhienTaiKhoan --> IDanhMucRepository
DieuKhienCoVan --> IDanhMucRepository
DieuKhienHocPhan --> IDanhMucRepository
DieuKhienThongKe --> IDanhMucRepository
DieuKhienThoiKhoaBieu --> IDanhMucRepository
class BanSaoLuu {
  +int Ma
  +string Tep
  +DateTime ThoiGian
  +decimal KichThuoc
  +int ViTri
  +bool TonTai
}
class YeuCauDoiVaiTro {
  +string TenDangNhap
  +string VaiTro
  +string MaKhoa
  +string HocVi
  +string PhongBan
}
class KetQuaDoiVaiTro {
  <<enumeration>>
  DaDoi
  KhongTimThay
  LaSinhVien
  TrungVaiTro
  VuongDuLieu
}
class YeuCauPhucHoi {
  +int Ma
}
IQuanTriRepository ..> BanSaoLuu
IQuanTriRepository ..> YeuCauDoiVaiTro
IQuanTriRepository ..> KetQuaDoiVaiTro
QuanTriController ..> YeuCauPhucHoi
```

Chữ ký thật của UC13 (đợt bổ sung thứ tư): `DieuKhienQuanTri.CacBanSaoLuu()` trả `(List<BanSaoLuu> Ds, string Loi)`; `PhucHoi(int maBanSaoLuu, nguoi, ip)` chọn theo mã `backup_set_id` trong msdb, không nhận đường dẫn tệp; `DoiVaiTro(YeuCauDoiVaiTro yc, nguoi, ip)`. `IQuanTriRepository.SaoLuu(string hauTo = null)` (tên tệp có mili giây, bản an toàn có hậu tố `_truoc_phuc_hoi`), `CacBanSaoLuu()`, `PhucHoi(int maBanSaoLuu)` trả tên tệp, `DoiVaiTro(YeuCauDoiVaiTro)` trả `(KetQuaDoiVaiTro, VaiTroCu, BangVuong)`. Action: `QuanTriController.SaoLuu` (GET, trả `TrangSaoLuu`), `PhucHoi([FromBody] YeuCauPhucHoi)` với `YeuCauPhucHoi(int Ma)`, `DoiVaiTro([FromBody] YeuCauDoiVaiTro)`. Ngoài ra `Program.cs` có `OnValidatePrincipal`: mỗi yêu cầu kiểm tra lại `NGUOI_DUNG`, tài khoản bị khóa hoặc đổi vai trò thì phiên cũ bị đăng xuất ngay.

Nơi đăng ký phụ thuộc: `Program.cs` (đợt gốc) và `Services/MoRong/DichVuDot1/2/3.cs` (`ThemDot1`, `ThemDot2`, `ThemDot3`) khai báo mỗi repository và lớp điều khiển dạng `AddScoped`; `IDbConnectionFactory` và `IKetNoiKHTC` là singleton.

## 6. Lớp dữ liệu dùng cho màn hình

Không vẽ thành sơ đồ vì chỉ là túi dữ liệu truyền từ lớp điều khiển ra giao diện (view): `TrangDangKy`, `TrangQuanLyLop`, `LopNhap`/`LichNhap` (dữ liệu mở và sửa lớp), `LuaChonGhep`, `TrangDotDangKy`/`DotNhap`, `TrangDuyetHuy`, `TrangCoVan`/`SVTheoDoi`, `TrangThongKe` (và `SoLieuTong`, `DongThongKeLop`, `DongThongKeHocPhan`, `NhomLopSH`, `SinhVienThieuTinChi`), `TrangThoiKhoaBieu`/`BuoiHoc`, `TrangPhieuDangKy`, `TrangTraCuu`/`TrangChiTietHocPhan`, `HoSoCaNhan`, `TaiKhoanDong`/`TaiKhoanMoi`, `LocNhatKy`, `KetQuaPhanTrang~T~`, `KetQuaThaoTac` và `DongKiemTra` (kết quả thao tác và kiểm tra lịch ở trang Phòng Đào tạo).
