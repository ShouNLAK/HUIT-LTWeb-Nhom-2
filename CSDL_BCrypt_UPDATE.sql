-- Chuyển đổi mật khẩu mẫu trong tblNguoiDung sang mã hóa BCrypt (cost 11, 60 ký tự).
-- An toàn chạy lại nhiều lần (chỉ cập nhật các dòng chưa dùng định dạng BCrypt $2a$/$2b$/$2y$).
-- Mật khẩu gốc các tài khoản mẫu: admin=admin123, nguyenvanan=user123, nhân viên=staff123, khách 6..50=123456.
USE QLBanVePTDL;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$yLXosJfmRFG8xGA9X7KAj.4MLy/rwds2J3GYMopFN.meGZFpCQkd2' WHERE TenDangNhap = N'admin' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$932RYH3xKtUW5sWZvW/lJuSl3XhuOWJcWMRv99cN/BszfrCVOdqpG' WHERE TenDangNhap = N'nguyenvanan' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$QY5Izhq79bdJ39m4x1uXR.bhoRL6xmCFwOXMgupEtKMiy54ZAEjVu' WHERE TenDangNhap = N'tranminhtuan' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$Nme7zthSShUFi5sJjJhiR.JVhBhGW1hTo1PB08nxbTwDZhb0bMSyS' WHERE TenDangNhap = N'lephuongthao' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$PZFz66OjfP3zfqXX4d4Pc.jGsAoCIylnrQYpTGEWyppL1Pb6bmlMi' WHERE TenDangNhap = N'nguyenhoangnam' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$OuoHAeSRZY2NdF0BjTjP..O8LlqZz22AT2k8iMHaDfNFm.ev8/fOa' WHERE TenDangNhap = N'nguyenvanan1' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$PtrrbOVfzmgiz1znrL6b2eUzV087XUazK5tUnI8kQ4I/ET8Vrwzci' WHERE TenDangNhap = N'tranthibao' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$gY/j3YNnzO4mbQI89bUpo.MvSKJGK6IIeLDWeU978stZaMs9JbPSW' WHERE TenDangNhap = N'lehoangcuong' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$EmAedP0x7WfsxkTe4E/u2eyyoTEkvQ/bVKWrJyD4mJ6FOk47amkli' WHERE TenDangNhap = N'phamthidung' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$5kl.Z8hh8Sf/ti6XuRCQz.gO30HtQMn.KKf4m4w57dzsyyecnVAr2' WHERE TenDangNhap = N'hoangminhduc' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$JRgu9hiqxdHyVaMYstsFsOEFUTHZvEuHNJOGc7OpHuqXsfgeM.YLi' WHERE TenDangNhap = N'vuthilan' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$HicQyXjt04qs/gZF8/mPR.d83i01zUSbuO02G2nr/wguSn6NfPmgC' WHERE TenDangNhap = N'dangquocphong' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$5aZcFUFy0oFD20SMjXjUEuJUaVTRX7Q9/RH27IM9bg8kZe1LOqY4S' WHERE TenDangNhap = N'buithigiang' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$pa73wC35qYpdSAKzEHtMWO1MNDPiLN/7BNDdPEcgglSJk715Y6r6m' WHERE TenDangNhap = N'ngothanhhai' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$W1oRcoWh92Gneo0i23srOODkijIL3FVv7g4ma3WGUFg5A3WoPIE26' WHERE TenDangNhap = N'lythihoa' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$VAlLeE3FBu7o5VlsY95y2Oz5Jto77QANilSqOAjYB4lBaAdapXVoa' WHERE TenDangNhap = N'trinhvankhai' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$szOkMizMs11j15xBtpFMxeOf/LOOncfyR8YsyBnoXezI1XnIIUTGu' WHERE TenDangNhap = N'dinhthinh' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$jlU0XXcHPEuWOKxCnrfMceCkvmKde7.AcysYnQWL2s2zjCnQK1kW6' WHERE TenDangNhap = N'phanvanminh' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$pS8W.fxEKqPrqPizA5CJfuBz.GH5bzDr.IyQuIF7abmq8Snz6HzrK' WHERE TenDangNhap = N'nguyenthinoc' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$vySq86oe2uWRpfyZX/U4me.5OIQk6b6O0QilZZ4FOfS8D6CWOaMM6' WHERE TenDangNhap = N'caovanphu' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$CkYydbKdJtYUJnlGNZZTGOO1YkL/SbCz1ynyx3C7otl7VnFVnMpJu' WHERE TenDangNhap = N'hathiquynh' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$HalOjz9VePi3rZkPGwWxOuMR0.k8baIttKKQLWOhGSFyohVLR0QJK' WHERE TenDangNhap = N'tovansang' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$K.0BH1gQic5ny10K/dQIMOZ7J0yb5fWY86pu.7uJLyuUH3KnmVBpe' WHERE TenDangNhap = N'lethithuy' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$9PMFZaMF5fnKpUdnORlclefH..a1k22qEGEVspSRlRUqM4JXFK2bS' WHERE TenDangNhap = N'tranquanguyen' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$nz9x7O7upm8hwaVb68Fd0etiOXq0KCX0lQF7W9RFcrNdOaOOBevsG' WHERE TenDangNhap = N'dovanvinh' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$JtQoAhoEhtQPJMV7xFjJT.2Dvo6hAHqhWjxKbtSwYsWgYaDxn3k26' WHERE TenDangNhap = N'nguyenhoangxuan' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$O6n8BQULUfwHH7d3Cx02i.V/1xFN/MMj84qwuWnFNBTtqKUnytM.y' WHERE TenDangNhap = N'phamthiyen' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$s.wBokzTHWD09N1jKaDw1uywjkkaeQPTYOfzXR/tx0J7hgoV8wJ/W' WHERE TenDangNhap = N'vuongvandung' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$ReHBpn7nj2CTrR2UM6wsPeUNae.wm.BT3SDIKwslATRZqpq45nZJe' WHERE TenDangNhap = N'lamthichau' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$DCf9ic/R6ED5bGoSMc41du1kvEjd.tj1eUb9cTwig6ZyubgDbuC.2' WHERE TenDangNhap = N'bachvandiep' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$JH/WjZrn/1tbsIchbYXiC.STchFRqhmWkJJ0.nbD4XAy3mOithMt6' WHERE TenDangNhap = N'kieutaphuong' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$dXPZQzz1yVOMX0ybRcZMxOr0r1.1UCVTjrmiQ801tHieIebDREo4K' WHERE TenDangNhap = N'maivanquang' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$Jk1p9oz1MfAogn1MNMPgvuNs2Vh97yIZAFWXhMWld1iyuppESBlQu' WHERE TenDangNhap = N'nguyenthrang' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$ye/8kuXHhsDymGe8UFui2.p0JyAUwe3dTKOU/ggBj/YMf59hD9npa' WHERE TenDangNhap = N'tranvanson' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$vovxdMV1Ly4WWUrC7eZGgOJ1I97o4aI/AuyqVevy4fe.L3QGMfFWm' WHERE TenDangNhap = N'huathituyet' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$A5SwNZ2CEEXaqgE7r6B1xOLkLSbk2q8Cn1fUCIj4exJ.NrHTya6am' WHERE TenDangNhap = N'vietpq' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$EDG4/.dr/AwpCTOKa8eBauKLav2.HOGPXA6YoxjJ.66nYhzhWB8Yy' WHERE TenDangNhap = N'vanlk' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$Zdsl.bWtyKiZV4eRRRdjse5e2EntQlM6gAOo3dEXKoPng.2TEKHay' WHERE TenDangNhap = N'tuanta' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$ZvPBTSktkckV45QEoi8j9O3IpYtW5FHc7CDUrzC7OlQX.Z8y5JjU.' WHERE TenDangNhap = N'thunm' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$4koHvTRCTyKDyjSaWdyWzOfNA9U7Kwt9HlaSbnnLE8YFR57sAmg9G' WHERE TenDangNhap = N'baodg' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$eYdDFgsqeh0KSgp5mx500.Hpz6kfOq6M51g78aYxDs.b1jrGSxD/i' WHERE TenDangNhap = N'myph' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$Wd9smvbvmNr586zqrSebe.G/NQRDx0BMEJqyZRJNqLwz2.Ju8IW3O' WHERE TenDangNhap = N'namnh' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$iLN43.ecmjC/S32KamHLxeKYQCn6MUhp5I5QqS9l32YlCeYlpwByy' WHERE TenDangNhap = N'linhln' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$3rbDUyjKg2oG7oMVLMBBZeuYmTDou4YbHXkzSQeaoPMlUcLENqjB6' WHERE TenDangNhap = N'datvt' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$BvmNGeuNZM9is36d/D3XQOWahVvDZXXUJkyh2emAYwm2gz4iTMjSO' WHERE TenDangNhap = N'thaoht' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$wW3xTNWvQaLx0eSG.uDpnObcY1ZCiPF1rQVBTdKPLx65AoWN17st.' WHERE TenDangNhap = N'vinhtt' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$2q5BWbvT/O1KaFXHuHGOUuJVfMO4P/Kf/7vl7YGyr/huuhbN7.ya2' WHERE TenDangNhap = N'khanhlq' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$DLMTYj9NyUVmgWi5LoNEAeKo9Q6Q7oEQVw0RnUfYgcrVbUdKq/KLO' WHERE TenDangNhap = N'anhpq' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$nBAjE1RQcgrTNiqcHiGQc.9vVyOTM0rb.tqF8d8.5EXzTRoz.bW0C' WHERE TenDangNhap = N'quandm' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
UPDATE dbo.tblNguoiDung SET MatKhau = N'$2a$11$mnIhEfp/PzB60/qT1Klgm.EjHWEgKy8DRHsuHKDNdO3QcLRngdYwW' WHERE TenDangNhap = N'maibt' AND LEFT(MatKhau, 4) NOT IN ('$2a$', '$2b$', '$2y$');
GO
SELECT COUNT(*) AS TotalUsers, SUM(CASE WHEN LEFT(MatKhau, 4) IN ('$2a$', '$2b$', '$2y$') AND LEN(MatKhau) = 60 THEN 1 ELSE 0 END) AS BcryptUsers FROM dbo.tblNguoiDung;
GO
