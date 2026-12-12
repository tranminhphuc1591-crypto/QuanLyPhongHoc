# Hệ thống Đặt lịch và Quản lý Phòng học, Phòng thực hành Trực tuyến (`QuanLyPhongHoc`)

Đồ án môn **Lập trình Web Nâng Cao** xây dựng theo kiến trúc phân lớp bằng **ASP.NET Core MVC (.NET 9)** và **SQL Server LocalDB** (Entity Framework Core Code-First), kết hợp **Bootstrap 5**, **FullCalendar.js v6** và **Chart.js**.

---

## 1. Ngôn ngữ, Công nghệ & Kiến trúc

* **Ngôn ngữ:** C#, HTML5 / Razor (`.cshtml`), CSS3, JavaScript (ES6+), T-SQL (qua EF Core).
* **Nền tảng & Framework:** **.NET 9 (`net9.0`)**, **ASP.NET Core MVC**, **Entity Framework Core 9** (`Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Tools` bản `9.*`), máy chủ web tích hợp **Kestrel**.
* **Cơ sở dữ liệu:** **SQL Server LocalDB** (`(localdb)\mssqllocaldb`, database `QuanLyPhongHocDb`).
* **Thư viện Frontend (CDN):** Bootstrap 5.3.3, Bootstrap Icons 1.11.3, FullCalendar.js v6.1.15 (`locales-all` tiếng Việt, hiển thị Thứ 2 – Chủ Nhật), Chart.js v4.4.4.
* **Kiến trúc phân lớp:** `Models` → `ViewModels` → `Data` (`AppDbContext`, `DbInitializer`) → `Services` (Interface + Implementation qua Dependency Injection) → `Controllers` (MVC + `CalendarApiController`) → `Views` (tách riêng `_PublicLayout.cshtml` và `_AdminLayout.cshtml`).
* **Bảo mật:** Cookie Authentication, băm mật khẩu bằng `PasswordHasher<AdminAccount>`, bảo vệ route quản trị với `[Authorize]`, chống CSRF với `[ValidateAntiForgeryToken]`, dùng ViewModel chống Over-posting, kiểm soát tranh chấp đồng thời bằng `[Timestamp] RowVersion` và `Database.BeginTransactionAsync(IsolationLevel.Serializable)`.

---

## 2. Cơ sở dữ liệu (5 bảng chính)

1. **`AdminAccounts`**: Tài khoản quản trị viên duy nhất (`Username` Unique, `PasswordHash`, `FullName`, `Email`).
2. **`Rooms`**: Phòng học & phòng thực hành (`RoomCode` Unique, `RoomName`, `RoomType`, `Capacity`, `Location`, `InstalledSoftware`, `Status`).
3. **`Equipments`**: Thiết bị gắn theo từng phòng (`RoomId`, `EquipmentName`, `Quantity`, `Condition`, `LastCheckedAt`).
4. **`Bookings`**: Phiếu đặt phòng (`BookingCode` Unique dạng `BK-XXX`, `RoomId`, thông tin người đăng ký, thời gian, trạng thái, `RowVersion`).
5. **`IncidentReports`**: Phiếu báo hỏng thiết bị (`RoomId`, `ReporterName`, `Description`, `Severity`, `Status`, `ReportedAt`, `ResolvedAt`).

*(Khi khởi chạy ứng dụng lần đầu, `DbInitializer` tự động tạo database `QuanLyPhongHocDb` và nạp sẵn 1 tài khoản Admin, 6 phòng học/phòng máy kèm thiết bị, dữ liệu lịch đặt phòng và phiếu báo hỏng mẫu).*

---

## 3. Chức năng chính

### A. Cổng Công khai (Không cần đăng nhập)
* **Lịch phòng trực quan & Đặt lịch:**
  * Lọc phòng tức thì bằng `fetch` API theo loại phòng, sức chứa tối thiểu và từ khóa.
  * Xem lịch theo Tuần / Tháng / Danh sách trên FullCalendar (từ Thứ 2 đến Chủ Nhật; Xanh ngọc: Đã duyệt, Vàng: Chờ duyệt, Xám: Bảo trì).
  * Bấm trực tiếp vào ô lịch hoặc nút **Đặt phòng** để mở Modal đặt lịch (chọn giờ chuẩn **24h**), tự động kiểm tra trùng lịch qua `/api/calendar/check-availability`, **cảnh báo thiết bị đang gặp sự cố** (nếu có) và trả về mã phiếu ngắn gọn (`BK-XXX`).
* **Tra cứu phiếu & Tự hủy lịch:**
  * Tra cứu linh hoạt bằng **Mã phiếu** hoặc **Email đã đăng ký** (tìm theo Email sẽ hiển thị toàn bộ danh sách phiếu đã đặt).
  * Hỗ trợ in phiếu mượn (`@media print`) và tự hủy lịch khi còn trước giờ bắt đầu tối thiểu 2 tiếng.
* **Báo hỏng thiết bị:** Gửi phiếu báo cáo sự cố theo phòng và mức độ nghiêm trọng.

### B. Khu vực Quản trị (Đăng nhập Admin)
* **Đăng nhập, Đăng xuất & Đổi mật khẩu.**
* **Bảng điều khiển thống kê:** 4 thẻ KPI (Chờ duyệt, Phòng sẵn sàng, Phòng bảo trì, Sự cố chưa xử lý) và 2 biểu đồ Chart.js (Tần suất sử dụng theo phòng & Phân bố lượt đặt theo khung giờ).
* **Duyệt lịch & Tạo lịch cố định lặp tuần:**
  * Danh sách sắp xếp phiếu mới nhất lên đầu trang, mã phiếu tăng tuần tự (`BK-001`, `BK-002`...).
  * Duyệt/Từ chối qua AJAX trong Transaction (chống race condition, tự động từ chối phiếu chờ bị trùng giờ; khi từ chối không bắt buộc nhập lý do).
  * Tạo lịch cố định lặp lại từ 1–15 tuần trong 1 Transaction duy nhất (kiểm tra xung đột toàn bộ các tuần trước khi lưu).
* **Quản lý Phòng, Thiết bị & Xử lý sự cố:**
  * CRUD Phòng và Thiết bị (có nút chỉnh sửa tên, số lượng, tình trạng thiết bị).
  * Cảnh báo các lịch `Đã duyệt` sắp tới bị ảnh hưởng khi chuyển phòng sang `Đang bảo trì`.
  * **Đồng bộ tự động:** Khi chuyển sự cố mức `Cao` sang `Đang xử lý` → phòng tự chuyển sang `Đang bảo trì`; khi chuyển sự cố sang `Đã sửa` (không còn sự cố mở khác) → phòng tự quay lại `Sẵn sàng` và thiết bị hỏng được cập nhật về `Tốt`.
* **Xuất báo cáo CSV:** Lọc theo khoảng ngày/phòng và xuất file `.csv` chuẩn **UTF-8 BOM** hiển thị đúng tiếng Việt trên Excel.

---

## 4. Hướng dẫn cài đặt & chạy dự án

### Yêu cầu môi trường
* [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
* SQL Server LocalDB (`(localdb)\mssqllocaldb`)

### Các bước chạy
1. Mở terminal tại thư mục gốc dự án, khôi phục gói và build:
   ```powershell
   dotnet restore
   dotnet build QuanLyPhongHoc.csproj
   ```
2. Chạy ứng dụng:
   ```powershell
   dotnet run --project QuanLyPhongHoc.csproj --urls http://localhost:5000
   ```
3. Truy cập trên trình duyệt:
   * **Cổng Công khai:** `http://localhost:5000`
   * **Trang Quản trị:** `http://localhost:5000/AdminAuth/Login`

### Tài khoản Quản trị mặc định
* **Tên đăng nhập:** `admin`
* **Mật khẩu:** `Admin@123`
