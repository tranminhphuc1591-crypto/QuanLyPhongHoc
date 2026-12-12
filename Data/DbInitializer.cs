using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLyPhongHoc.Models;

namespace QuanLyPhongHoc.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context)
    {
        await context.Database.EnsureCreatedAsync();

        // 1. Seed 1 tài khoản Admin duy nhất: admin / Admin@123
        if (!await context.AdminAccounts.AnyAsync())
        {
            var hasher = new PasswordHasher<AdminAccount>();
            var admin = new AdminAccount
            {
                Username = "admin",
                FullName = "Quản trị viên Hệ thống",
                Email = "admin@quanlyphonghoc.edu.vn"
            };
            admin.PasswordHash = hasher.HashPassword(admin, "Admin@123");
            context.AdminAccounts.Add(admin);
            await context.SaveChangesAsync();
        }

        // 2. Seed 6 phòng học & phòng máy mẫu + thiết bị thực tế
        if (!await context.Rooms.AnyAsync())
        {
            var now = DateTime.Now;
            var rooms = new List<Room>
            {
                new()
                {
                    RoomCode = "A101",
                    RoomName = "Phòng Lý thuyết A101",
                    RoomType = RoomType.LyThuyet,
                    Capacity = 60,
                    Location = "Tầng 1 - Nhà A",
                    InstalledSoftware = null,
                    Status = RoomStatus.SanSang,
                    Equipments = new List<Equipment>
                    {
                        new() { EquipmentName = "Máy chiếu Epson Full HD", Quantity = 1, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-5) },
                        new() { EquipmentName = "Điều hòa Daikin 24000BTU", Quantity = 2, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-5) },
                        new() { EquipmentName = "Hệ thống âm thanh & Micro không dây", Quantity = 1, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-5) }
                    }
                },
                new()
                {
                    RoomCode = "A202",
                    RoomName = "Giảng đường lớn A202",
                    RoomType = RoomType.LyThuyet,
                    Capacity = 120,
                    Location = "Tầng 2 - Nhà A",
                    InstalledSoftware = null,
                    Status = RoomStatus.SanSang,
                    Equipments = new List<Equipment>
                    {
                        new() { EquipmentName = "Máy chiếu Laser công suất lớn", Quantity = 2, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-3) },
                        new() { EquipmentName = "Điều hòa trung tâm", Quantity = 4, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-3) },
                        new() { EquipmentName = "Bảng tương tác thông minh", Quantity = 1, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-3) }
                    }
                },
                new()
                {
                    RoomCode = "PM01",
                    RoomName = "Phòng Thực hành Lập trình",
                    RoomType = RoomType.ThucHanh,
                    Capacity = 40,
                    Location = "Tầng 1 - Nhà B",
                    InstalledSoftware = "Visual Studio 2022, SQL Server 2022, VS Code, Git, Node.js",
                    Status = RoomStatus.SanSang,
                    Equipments = new List<Equipment>
                    {
                        new() { EquipmentName = "Máy tính PC Core i5 / 16GB RAM", Quantity = 40, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-2) },
                        new() { EquipmentName = "Máy chiếu Sony", Quantity = 1, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-2) },
                        new() { EquipmentName = "Switch Gigabit 48 Port", Quantity = 1, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-2) }
                    }
                },
                new()
                {
                    RoomCode = "PM02",
                    RoomName = "Phòng Thực hành Mạng & An toàn thông tin",
                    RoomType = RoomType.ThucHanh,
                    Capacity = 35,
                    Location = "Tầng 2 - Nhà B",
                    InstalledSoftware = "Cisco Packet Tracer, Wireshark, VMware Workstation, Kali Linux",
                    Status = RoomStatus.SanSang,
                    Equipments = new List<Equipment>
                    {
                        new() { EquipmentName = "Máy tính PC Core i7 / 32GB RAM", Quantity = 35, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-4) },
                        new() { EquipmentName = "Bộ Router & Switch Cisco Lab", Quantity = 6, Condition = EquipmentCondition.HongMotPhan, LastCheckedAt = now.AddDays(-4) },
                        new() { EquipmentName = "Điều hòa Panasonic", Quantity = 2, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-4) }
                    }
                },
                new()
                {
                    RoomCode = "PM03",
                    RoomName = "Phòng Thực hành Nhúng & Điện tử",
                    RoomType = RoomType.ThucHanh,
                    Capacity = 30,
                    Location = "Tầng 3 - Nhà B",
                    InstalledSoftware = "Proteus 8, Arduino IDE, Keil C, MATLAB",
                    Status = RoomStatus.SanSang,
                    Equipments = new List<Equipment>
                    {
                        new() { EquipmentName = "Máy tính PC thực hành", Quantity = 30, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-7) },
                        new() { EquipmentName = "Máy hiện sóng Oscilloscope", Quantity = 15, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-7) },
                        new() { EquipmentName = "Máy chiếu", Quantity = 1, Condition = EquipmentCondition.HongMotPhan, LastCheckedAt = now.AddDays(-7) }
                    }
                },
                new()
                {
                    RoomCode = "PM04",
                    RoomName = "Phòng Lab AI & Đồ họa (Đang bảo trì)",
                    RoomType = RoomType.ThucHanh,
                    Capacity = 32,
                    Location = "Tầng 4 - Nhà C",
                    InstalledSoftware = "Python, PyTorch, CUDA, Blender, AutoCAD",
                    Status = RoomStatus.BaoTri,
                    Equipments = new List<Equipment>
                    {
                        new() { EquipmentName = "Máy trạm RTX 4070 / 64GB RAM", Quantity = 32, Condition = EquipmentCondition.Tot, LastCheckedAt = now.AddDays(-1) },
                        new() { EquipmentName = "Hệ thống UPS lưu điện", Quantity = 2, Condition = EquipmentCondition.Hong, LastCheckedAt = now.AddDays(-1) }
                    }
                }
            };

            context.Rooms.AddRange(rooms);
            await context.SaveChangesAsync();
        }

        // 3. Seed 10 lịch đặt phòng mẫu trong tuần hiện tại
        if (!await context.Bookings.AnyAsync())
        {
            var rooms = await context.Rooms.ToListAsync();
            var a101 = rooms.First(r => r.RoomCode == "A101");
            var a202 = rooms.First(r => r.RoomCode == "A202");
            var pm01 = rooms.First(r => r.RoomCode == "PM01");
            var pm02 = rooms.First(r => r.RoomCode == "PM02");
            var pm03 = rooms.First(r => r.RoomCode == "PM03");

            var today = DateOnly.FromDateTime(DateTime.Today);
            var diffToMonday = ((int)DateTime.Today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var monday = today.AddDays(-diffToMonday);

            string Code(int seq) => $"BK-{seq:000}";

            var bookings = new List<Booking>
            {
                new() { BookingCode = Code(1), RoomId = pm01.Id, RequesterName = "ThS. Lê Quốc Bảo", RequesterEmail = "bao.lq@school.edu.vn", DepartmentOrClass = "Khoa CNTT - K18.Th.D1", Purpose = "Thực hành Lập trình Web Nâng Cao", BookingDate = monday, StartTime = new TimeSpan(7, 30, 0), EndTime = new TimeSpan(10, 30, 0), Status = BookingStatus.Approved, AdminNote = "Đã duyệt theo TKB" },
                new() { BookingCode = Code(2), RoomId = a101.Id, RequesterName = "ThS. Võ Thị Ngọc Hà", RequesterEmail = "ha.vtn@school.edu.vn", DepartmentOrClass = "Khoa Kinh tế - K19.KT2", Purpose = "Giảng bù môn Nguyên lý Kế toán", BookingDate = monday, StartTime = new TimeSpan(13, 30, 0), EndTime = new TimeSpan(16, 0, 0), Status = BookingStatus.Approved },
                new() { BookingCode = Code(3), RoomId = pm02.Id, RequesterName = "ThS. Lương Tiến Vinh", RequesterEmail = "vinh.lt@school.edu.vn", DepartmentOrClass = "Bộ môn Mạng máy tính", Purpose = "Thực hành Cấu hình Router Cisco", BookingDate = monday.AddDays(1), StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(11, 0, 0), Status = BookingStatus.Approved },
                new() { BookingCode = Code(4), RoomId = a202.Id, RequesterName = "CLB Sinh viên IT", RequesterEmail = "clb.it@school.edu.vn", DepartmentOrClass = "Đoàn Thanh niên", Purpose = "Hội thảo Hướng nghiệp .NET & Cloud", BookingDate = monday.AddDays(1), StartTime = new TimeSpan(14, 0, 0), EndTime = new TimeSpan(17, 0, 0), Status = BookingStatus.Pending },
                new() { BookingCode = Code(5), RoomId = pm01.Id, RequesterName = "Trần Minh Phúc", RequesterEmail = "phuc.tm@school.edu.vn", DepartmentOrClass = "Nhóm Đồ án K18.Th.D1", Purpose = "Ôn tập & chạy thử đồ án Web", BookingDate = monday.AddDays(2), StartTime = new TimeSpan(9, 0, 0), EndTime = new TimeSpan(11, 30, 0), Status = BookingStatus.Pending },
                new() { BookingCode = Code(6), RoomId = pm03.Id, RequesterName = "ThS. Võ Thị Ngọc Hà", RequesterEmail = "ha.vtn@school.edu.vn", DepartmentOrClass = "Khoa Điện - Điện tử", Purpose = "Thí nghiệm Vi điều khiển STM32", BookingDate = monday.AddDays(2), StartTime = new TimeSpan(13, 30, 0), EndTime = new TimeSpan(16, 30, 0), Status = BookingStatus.Approved },
                new() { BookingCode = Code(7), RoomId = pm01.Id, RequesterName = "ThS. Lê Quốc Bảo", RequesterEmail = "bao.lq@school.edu.vn", DepartmentOrClass = "Khoa CNTT - K18.Th.D2", Purpose = "Kiểm tra giữa kỳ môn CSDL", BookingDate = monday.AddDays(3), StartTime = new TimeSpan(7, 30, 0), EndTime = new TimeSpan(9, 30, 0), Status = BookingStatus.Approved },
                new() { BookingCode = Code(8), RoomId = a101.Id, RequesterName = "Nguyễn Hoàng Minh", RequesterEmail = "minh.nh@school.edu.vn", DepartmentOrClass = "Lớp K19.CNTT1", Purpose = "Tổ chức sinh hoạt lớp", BookingDate = monday.AddDays(3), StartTime = new TimeSpan(15, 0, 0), EndTime = new TimeSpan(17, 0, 0), Status = BookingStatus.Rejected, AdminNote = "Trùng lịch bảo trì hệ thống điện tòa A" },
                new() { BookingCode = Code(9), RoomId = pm02.Id, RequesterName = "ThS. Lương Tiến Vinh", RequesterEmail = "vinh.lt@school.edu.vn", DepartmentOrClass = "Đội tuyển Olympic Tin học", Purpose = "Luyện tập An toàn thông tin CTF", BookingDate = monday.AddDays(4), StartTime = new TimeSpan(13, 30, 0), EndTime = new TimeSpan(17, 0, 0), Status = BookingStatus.Approved },
                new() { BookingCode = Code(10), RoomId = a202.Id, RequesterName = "Phòng Đào tạo", RequesterEmail = "daotao@school.edu.vn", DepartmentOrClass = "Phòng Đào tạo", Purpose = "Tập huấn quy chế thi học kỳ", BookingDate = monday.AddDays(5), StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(11, 0, 0), Status = BookingStatus.Pending }
            };

            context.Bookings.AddRange(bookings);
            await context.SaveChangesAsync();
        }

        // 4. Seed 3 phiếu báo hỏng thiết bị mẫu
        if (!await context.IncidentReports.AnyAsync())
        {
            var rooms = await context.Rooms.ToListAsync();
            var pm02 = rooms.First(r => r.RoomCode == "PM02");
            var pm03 = rooms.First(r => r.RoomCode == "PM03");
            var pm04 = rooms.First(r => r.RoomCode == "PM04");

            context.IncidentReports.AddRange(
                new IncidentReport
                {
                    RoomId = pm02.Id,
                    ReporterName = "ThS. Lương Tiến Vinh",
                    Description = "Router Cisco số 3 bị lỗi cổng Console, không nhận kết nối.",
                    Severity = IncidentSeverity.TrungBinh,
                    Status = IncidentStatus.DangXuLy,
                    ReportedAt = DateTime.Now.AddDays(-2)
                },
                new IncidentReport
                {
                    RoomId = pm03.Id,
                    ReporterName = "Sinh viên Trần Minh Phúc",
                    Description = "Máy chiếu bị mờ bóng đèn, khó nhìn ở cuối phòng.",
                    Severity = IncidentSeverity.Thap,
                    Status = IncidentStatus.Moi,
                    ReportedAt = DateTime.Now.AddDays(-1)
                },
                new IncidentReport
                {
                    RoomId = pm04.Id,
                    ReporterName = "Kỹ thuật viên Tòa C",
                    Description = "Hệ thống UPS lưu điện chính báo lỗi quá tải, cần thay bình ắc quy.",
                    Severity = IncidentSeverity.Cao,
                    Status = IncidentStatus.DangXuLy,
                    ReportedAt = DateTime.Now.AddDays(-3)
                }
            );
            await context.SaveChangesAsync();
        }
    }
}
