using System.ComponentModel.DataAnnotations;

namespace QuanLyPhongHoc.Models;

/// <summary>
/// Phiếu đặt lịch sử dụng phòng học / phòng thực hành.
/// </summary>
public class Booking
{
    public int Id { get; set; }

    /// <summary>Mã phiếu duy nhất (dạng BK-XXX).</summary>
    [Required, MaxLength(30)]
    public string BookingCode { get; set; } = string.Empty;

    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;

    [Required, MaxLength(100)]
    public string RequesterName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(150)]
    public string RequesterEmail { get; set; } = string.Empty;

    [Required, MaxLength(120)]
    public string DepartmentOrClass { get; set; } = string.Empty;

    [Required, MaxLength(300)]
    public string Purpose { get; set; } = string.Empty;

    public DateOnly BookingDate { get; set; }

    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    [MaxLength(300)]
    public string? AdminNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
