Script nâng cấp CSDL chạy sau script GĐ4 mỗi lần khởi động (DbInitializer.ChayNangCap), theo thứ tự tên file.
Mỗi script phải chạy lại nhiều lần không lỗi (dùng IF NOT EXISTS / IF COL_LENGTH(...) IS NULL ...), có thể tách batch bằng GO.
Đặt tên theo đợt để không đụng nhau: Dot1_*.sql, Dot2_*.sql, Dot3_*.sql. Dữ liệu demo bổ sung cũng để ở đây (idempotent).
