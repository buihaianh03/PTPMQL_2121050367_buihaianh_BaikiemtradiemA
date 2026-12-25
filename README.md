# Quản lý kết quả thi chuẩn đầu ra ngoại ngữ HUMG

Ứng dụng ASP.NET Core MVC trên .NET 10, EF Core và SQLite. Dữ liệu demo không được tạo tự động; dashboard và danh sách chỉ hiển thị dữ liệu đã nhập.

## Chạy ứng dụng

Yêu cầu .NET 10 SDK.

```powershell
dotnet restore .\DemoMVC\DemoMVC.csproj
dotnet run --project .\DemoMVC\DemoMVC.csproj
```

Mở URL được in trong terminal. Ở lần chạy đầu, chọn **Thiết lập tài khoản quản trị** để tạo tài khoản đầu tiên. Trang thiết lập tự khóa sau khi tài khoản được tạo; chỉ tài khoản thuộc vai trò quản trị mới truy cập dashboard và các phân hệ quản lý. Mật khẩu yêu cầu tối thiểu 10 ký tự, có chữ hoa, chữ thường, chữ số và ký tự đặc biệt.

Ứng dụng lưu SQLite tại `DemoMVC\app.db` và tự áp dụng các EF Core migration còn thiếu khi khởi động. Không xóa database để cập nhật cấu trúc; migration mới được thêm tại `Data\Migrations`.

## Luồng nghiệp vụ

1. Tạo sinh viên.
2. Tạo kỳ thi; nhập loại hình, lịch, thời lượng, địa điểm, thang điểm và ngưỡng đạt theo quy định được đơn vị phụ trách xác nhận.
3. Chọn sinh viên vào danh sách dự thi.
4. Nhập kết quả. Hệ thống cấp số lần thi, từ đó hỗ trợ thi lại; mỗi lần được lưu riêng.
5. Tra cứu ở Kết quả thi hoặc mở hồ sơ sinh viên để xem lịch sử.

Không có thang điểm hay ngưỡng đạt HUMG được gán sẵn. Trạng thái đạt được tính theo điểm của lần thi so với ngưỡng hiện cấu hình ở kỳ thi; cập nhật ngưỡng sẽ ảnh hưởng cách hiển thị cả kết quả cũ. Dashboard đếm lượt đã nhập điểm; tỷ lệ đạt tính trên kết quả đã nhập.

## Lưu ý vận hành

- Mã sinh viên, mã kỳ thi và cặp kỳ thi–sinh viên được ràng buộc duy nhất trong database.
- Không thể xóa sinh viên/kỳ thi đã được liên kết với lịch sử dự thi; cần lưu giữ để tránh mất quan hệ và kết quả.
- Không có đăng ký người dùng công khai sau khi khởi tạo. Hiện tại có một vai trò quản trị; cần bổ sung quy trình cấp tài khoản nhân sự nếu triển khai nhiều người dùng.
- Database và thư mục build bị loại khỏi Git bằng `.gitignore`; sao lưu `app.db` theo quy trình vận hành trước khi triển khai thực tế.
