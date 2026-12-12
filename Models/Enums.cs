using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace QuanLyPhongHoc.Models;

public static class EnumExtensions
{
    public static string GetDisplayName(this Enum value)
    {
        var field = value.GetType().GetField(value.ToString());
        var attr = field?.GetCustomAttribute<DisplayAttribute>();
        return attr?.Name ?? value.ToString();
    }
}

public enum RoomType
{
    [Display(Name = "Phòng Lý thuyết")]
    LyThuyet = 0,
    [Display(Name = "Phòng Thực hành")]
    ThucHanh = 1
}

public enum RoomStatus
{
    [Display(Name = "Sẵn sàng")]
    SanSang = 0,
    [Display(Name = "Đang bảo trì")]
    BaoTri = 1
}

public enum EquipmentCondition
{
    [Display(Name = "Tốt")]
    Tot = 0,
    [Display(Name = "Hỏng một phần")]
    HongMotPhan = 1,
    [Display(Name = "Hỏng")]
    Hong = 2
}

public enum BookingStatus
{
    [Display(Name = "Chờ duyệt")]
    Pending = 0,
    [Display(Name = "Đã duyệt")]
    Approved = 1,
    [Display(Name = "Từ chối")]
    Rejected = 2,
    [Display(Name = "Đã hủy")]
    Cancelled = 3
}

public enum IncidentSeverity
{
    [Display(Name = "Thấp")]
    Thap = 0,
    [Display(Name = "Trung bình")]
    TrungBinh = 1,
    [Display(Name = "Cao")]
    Cao = 2
}

public enum IncidentStatus
{
    [Display(Name = "Mới")]
    Moi = 0,
    [Display(Name = "Đang xử lý")]
    DangXuLy = 1,
    [Display(Name = "Đã sửa")]
    DaSua = 2
}
