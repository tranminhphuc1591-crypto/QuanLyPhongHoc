using System.ComponentModel.DataAnnotations;

namespace QuanLyPhongHoc.Models;

/// <summary>
/// Thông tin phòng học hoặc phòng thực hành.
/// </summary>
public class Room
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã phòng"), MaxLength(20)]
    public string RoomCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên phòng"), MaxLength(120)]
    public string RoomName { get; set; } = string.Empty;

    public RoomType RoomType { get; set; } = RoomType.LyThuyet;

    [Range(1, 500, ErrorMessage = "Sức chứa phải từ 1 đến 500")]
    public int Capacity { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập vị trí"), MaxLength(100)]
    public string Location { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? InstalledSoftware { get; set; }

    public RoomStatus Status { get; set; } = RoomStatus.SanSang;

    public ICollection<Equipment> Equipments { get; set; } = new List<Equipment>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<IncidentReport> IncidentReports { get; set; } = new List<IncidentReport>();
}
