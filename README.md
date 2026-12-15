# Viet Travel Hub — Hệ Thống Đặt Vé Đa Phương Thức (HUIT Nhóm 2)

Website đặt vé **Máy Bay nội địa**, **Tàu Hỏa Thống Nhất** và **Xe Khách / Limousine Cabin** trực tuyến, xây dựng bằng **ASP.NET MVC 5 (.NET Framework 4.7.2)**, **Entity Framework 6** và **SQL Server**.

## Tính Năng Chính

- **Tìm kiếm & lọc đa phương thức**: Lọc theo tuyến đường (63 tỉnh thành), hãng vận chuyển, mức giá và sắp xếp linh hoạt không tải lại trang.
- **Sơ đồ chỗ ngồi tương tác 1:1**:
  - Máy bay (Airbus A320, A321, A350, Boeing 787-9/10, Embraer E190) với cánh, mũi, đuôi tàu bay và phân hạng Thương gia / Phổ thông.
  - Tàu hỏa (SE Thống Nhất, Hoa Phượng Đỏ, Sapa VIP) phân tách toa ngồi mềm, khoang 4 & khoang 6 giường nằm.
  - Xe khách (Giường nằm 40 chỗ, Limousine 34 giường, Cabin Royal 22/24 phòng, Limousine 11/20 ghế).
- **Giỏ vé, khuyến mãi & hóa đơn điện tử**: Áp dụng mã ưu đãi, chiết khấu phương thức thanh toán (VNPAY QR, MoMo, ZaloPay, Visa/Mastercard), giữ chỗ theo giao dịch `Serializable`, tra cứu hóa đơn có che dữ liệu nhạy cảm.
- **Quản trị hệ thống (`/Admin`)**: Điều phối tuyến đường, chuyến đi, trạng thái hóa đơn, người dùng, mã khuyến mãi và hộp thư liên hệ.

## Bảo Mật & An Toàn Dữ Liệu

- Băm mật khẩu chuẩn **PBKDF2-SHA256** (100.000 vòng lặp, salt ngẫu nhiên 16 byte, tự động nâng cấp mật khẩu cũ khi đăng nhập).
- Chống **CSRF** với `[HttpPost]` và `[ValidateAntiForgeryToken]` trên mọi thao tác thay đổi dữ liệu và đăng xuất / cập nhật giỏ hàng.
- Kiểm soát quyền truy cập hóa đơn (**chống IDOR**): che số điện thoại, email, CCCD đối với khách vãng lai; không gộp đơn khách vãng lai theo email chưa xác thực.
- Khóa chỗ nguyên tử trong giao dịch `IsolationLevel.Serializable` và tính lại đơn giá, tỷ lệ khuyến mãi trực tiếp từ CSDL khi thanh toán.
- Cấu hình bảo mật `Web.config`: `httpOnlyCookies="true"`, `cookieSameSite="Lax"`, `customErrors mode="RemoteOnly"`, ẩn version header và thêm `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`.

## Cài Đặt Chạy Local

1. Mở **SQL Server Management Studio (SSMS)** và chạy file `CSDL_QLBanVePTDL.sql` để khởi tạo cơ sở dữ liệu `QLBanVePTDL`.
2. Chạy tiếp `CSDL_ThanhToan_ALTER.sql` để thêm bảng và cột cho thanh toán VNPAY, hoàn tiền, soát vé. Script này chạy **một lần** trên mỗi CSDL; CSDL đã chạy rồi mà chạy lại sẽ báo lỗi cột đã tồn tại. Máy nào đã có CSDL cũ thì chỉ cần chạy script này, không phải dựng lại.
3. Mở `LTWeb-Nhom_2-QLBanVePTDL.sln` bằng **Visual Studio** (NuGet sẽ tự khôi phục các gói trong `packages.config`).
4. Kiểm tra chuỗi kết nối `QLBanVePTDLEntities` trong `LTWeb-Nhom_2-QLBanVePTDL/Web.config` (tham khảo mẫu `Web.config.example`), thay `data source=.\MSSQLSERVER2025` bằng tên SQL Server instance trên máy của bạn (mặc định dùng Windows Authentication `integrated security=True`). Đừng commit dòng này nếu đã đổi.
5. Thanh toán VNPAY: chép `LTWeb-Nhom_2-QLBanVePTDL/Vnpay.secret.config.example` thành `Vnpay.secret.config` cùng thư mục rồi điền `VnpTmnCode`, `VnpHashSecret` của tài khoản sandbox. File này nằm trong `.gitignore`, không commit. Thiếu file thì web vẫn chạy, chỉ nút thanh toán báo thiếu cấu hình.
6. Nhấn **F5** hoặc chạy qua IIS Express để truy cập trang web.
7. (Tuỳ chọn) Chạy test: `powershell -ExecutionPolicy Bypass -File tools\kiem-tra.ps1 -ResetDb`. Script chỉ dùng `(localdb)\MSSQLLocalDB`, không đụng CSDL trong `Web.config`.

## Lưu Ý Về Hosting & GitHub Pages

- **Không thể chạy trực tiếp trên GitHub Pages**: GitHub Pages chỉ hỗ trợ lưu trữ file tĩnh (HTML/CSS/JS), không có môi trường chạy **.NET Framework 4.7.2 / IIS**, **Razor (`.cshtml`)**, **C# Controllers** hay **SQL Server**.
- Để triển khai trực tuyến, cần sử dụng hosting hỗ trợ ASP.NET Framework + SQL Server như **Windows Server IIS**, **Azure App Service (Windows)**, **SmarterASP.NET** hoặc **MonsterASP.NET**.

