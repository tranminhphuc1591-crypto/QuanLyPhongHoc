using System.ComponentModel.DataAnnotations;
using QuanLyPhongHoc.Models;

namespace QuanLyPhongHoc.ViewModels;

public class PublicBookingCreateVm
{
    [Required(ErrorMessage = "Vui lòng chọn phòng học")]
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên"), MaxLength(100)]
    public string RequesterName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập email"), EmailAddress(ErrorMessage = "Email không hợp lệ"), MaxLength(150)]
    public string RequesterEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập Khoa/Lớp/Đơn vị"), MaxLength(120)]
    public string DepartmentOrClass { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mục đích sử dụng"), MaxLength(300)]
    public string Purpose { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn ngày đặt")]
    public DateOnly BookingDate { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn giờ bắt đầu")]
    public TimeSpan StartTime { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn giờ kết thúc")]
    public TimeSpan EndTime { get; set; }
}

public class BookingLookupVm
{
    public string? BookingCode { get; set; }

    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    public string? RequesterEmail { get; set; }

    public Booking? Booking { get; set; }
    public List<Booking> Results { get; set; } = new();
    public bool CanCancel { get; set; }
    public string? Message { get; set; }
}

public class PublicIncidentCreateVm
{
    [Required(ErrorMessage = "Vui lòng chọn phòng")]
    public int RoomId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên người báo cáo"), MaxLength(100)]
    public string ReporterName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng mô tả sự cố"), MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public IncidentSeverity Severity { get; set; } = IncidentSeverity.TrungBinh;
}

public class AdminLoginVm
{
    [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public class ChangePasswordVm
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới"), MinLength(6, ErrorMessage = "Tối thiểu 6 ký tự")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới")]
    [Compare(nameof(NewPassword), ErrorMessage = "Mật khẩu xác nhận không khớp")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class RecurringBookingVm
{
    [Required]
    public int RoomId { get; set; }

    [Required, MaxLength(100)]
    public string RequesterName { get; set; } = "Ban Quản lý Đào tạo";

    [Required, EmailAddress, MaxLength(150)]
    public string RequesterEmail { get; set; } = "daotao@quanlyphonghoc.edu.vn";

    [Required, MaxLength(120)]
    public string DepartmentOrClass { get; set; } = string.Empty;

    [Required, MaxLength(300)]
    public string Purpose { get; set; } = string.Empty;

    [Required]
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required]
    public TimeSpan StartTime { get; set; } = new(7, 30, 0);

    [Required]
    public TimeSpan EndTime { get; set; } = new(10, 30, 0);

    [Range(1, 15, ErrorMessage = "Số tuần lặp từ 1 đến 15 tuần")]
    public int RepeatWeeks { get; set; } = 4;
}

public class DashboardVm
{
    public int PendingBookingsCount { get; set; }
    public int ReadyRoomsCount { get; set; }
    public int MaintenanceRoomsCount { get; set; }
    public int OpenIncidentsCount { get; set; }

    public List<string> RoomLabels { get; set; } = new();
    public List<int> RoomBookingCounts { get; set; } = new();

    public List<string> TimeSlotLabels { get; set; } = new();
    public List<int> TimeSlotCounts { get; set; } = new();

    public List<Booking> RecentPendingBookings { get; set; } = new();
}

public class ServiceResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public object? Data { get; set; }

    public static ServiceResult Ok(string message = "", object? data = null) => new() { Success = true, Message = message, Data = data };
    public static ServiceResult Fail(string message, object? data = null) => new() { Success = false, Message = message, Data = data };
}
