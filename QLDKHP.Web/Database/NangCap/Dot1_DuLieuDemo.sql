/* Đợt 1 – dữ liệu demo cho màn hình Duyệt yêu cầu hủy (UC08).
   Chạy một lần (đánh dấu bằng dòng nhật ký DEMO_DOT1): chuyển 3 bản đăng ký của sinh viên mẫu sang "Chờ duyệt hủy",
   2 em lớp D24CNTT04 (cố vấn gv01) và 1 em lớp D24CNTT05 (cố vấn gv03). Không đụng 5 tài khoản của nhóm. */
IF OBJECT_ID('dbo.DANG_KY') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM NHAT_KY_THAO_TAC WHERE HanhDong = 'DEMO_DOT1')
   AND EXISTS (SELECT 1 FROM NGUOI_DUNG WHERE TenDangNhap = 'pdt01')
BEGIN
    ;WITH ChonDK AS (
        SELECT dk.MaDK, sv.MaLopSH,
               ROW_NUMBER() OVER (PARTITION BY sv.MaLopSH ORDER BY dk.MaSV, dk.MaDK) AS STT
        FROM DANG_KY dk
        JOIN SINH_VIEN sv ON sv.MaSV = dk.MaSV
        JOIN LOP_HOC_PHAN l ON l.MaLHP = dk.MaLHP
        WHERE dk.TrangThai = 'DA_DANG_KY' AND dk.MaSV LIKE '2424802019%' AND l.TrangThai = 'DANG_MO'
          AND sv.MaLopSH IN ('D24CNTT04', 'D24CNTT05')
    )
    UPDATE dk
    SET TrangThai = 'CHO_DUYET_HUY',
        LyDoHuy = CASE c.STT WHEN 1 THEN N'Em đi làm thêm buổi tối, không theo kịp lịch học của lớp này.'
                             ELSE N'Em muốn giảm tải để tập trung cho đồ án, chấp nhận học bù kỳ sau.' END
    FROM DANG_KY dk
    JOIN ChonDK c ON c.MaDK = dk.MaDK
    WHERE (c.MaLopSH = 'D24CNTT04' AND c.STT <= 2) OR (c.MaLopSH = 'D24CNTT05' AND c.STT = 1);

    INSERT INTO NHAT_KY_THAO_TAC (TenDangNhap, HanhDong, DoiTuong) VALUES ('pdt01', 'DEMO_DOT1', 'Dot1_DuLieuDemo.sql');
END;
