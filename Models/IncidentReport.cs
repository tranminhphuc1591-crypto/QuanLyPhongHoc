using System.ComponentModel.DataAnnotations;

namespace QuanLyPhongHoc.Models;

/// <summary>
/// Phiếu báo hỏng thiết bị hoặc sự cố tại phòng học.
/// </summary>
public class IncidentReport
{
    public int Id { get; set; }

    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;

    [Required, MaxLength(100)]
    public string ReporterName { get; set; } = string.Empty;

    [Required, MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public IncidentSeverity Severity { get; set; } = IncidentSeverity.TrungBinh;

    public IncidentStatus Status { get; set; } = IncidentStatus.Moi;

    public DateTime ReportedAt { get; set; } = DateTime.Now;

    public DateTime? ResolvedAt { get; set; }
}
