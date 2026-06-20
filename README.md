# DuAnWeb / OrderQR

## Chạy trong Visual Studio và truy cập bằng điện thoại

Yêu cầu trên máy chạy server:

- Windows và Visual Studio có ASP.NET Core workload.
- .NET 8 SDK (hoặc SDK mới hơn hỗ trợ chạy ứng dụng .NET 8).
- SQL Server Express LocalDB.
- Máy tính và điện thoại kết nối cùng một Wi-Fi/LAN không bật client isolation.

Các bước:

1. Mở `DuAnWeb.slnx` bằng Visual Studio.
2. Chọn launch profile `http` và chạy dự án.
3. Lần đầu trên mỗi máy, mở PowerShell bằng quyền Administrator tại thư mục dự án và chạy:

   ```powershell
   .\scripts\Enable-LanAccess.ps1
   ```

4. Đăng nhập trang quản trị, mở **Bàn và QR**. Dòng **Địa chỉ QR trên mạng hiện tại** phải có dạng `http://192.168.x.x:5026` hoặc `http://10.x.x.x:5026`.
5. Dùng trình duyệt điện thoại mở địa chỉ đó để kiểm tra, sau đó quét QR bàn.

Khi đổi Wi-Fi, địa chỉ IP của máy chạy server có thể thay đổi. Tải lại trang **Bàn và QR** để ứng dụng tạo QR theo IP mới. QR đã in hoặc lưu từ mạng cũ phải được tạo lại.

Mỗi máy đang dùng LocalDB riêng, vì vậy dữ liệu không tự đồng bộ giữa nhiều máy chạy server. Nếu cần nhiều máy cùng dùng một dữ liệu, hãy cấu hình một SQL Server dùng chung.
