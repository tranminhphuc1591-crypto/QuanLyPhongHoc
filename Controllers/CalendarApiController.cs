using Microsoft.AspNetCore.Mvc;
using QuanLyPhongHoc.Models;
using QuanLyPhongHoc.Services;
using QuanLyPhongHoc.ViewModels;

namespace QuanLyPhongHoc.Controllers;

/// <summary>
/// API JSON nội bộ phục vụ bộ lọc phòng, FullCalendar và kiểm tra trùng lịch qua fetch.
/// </summary>
[ApiController]
[Route("api/calendar")]
public class CalendarApiController : ControllerBase
{
    private readonly IRoomService _roomService;
    private readonly IBookingService _bookingService;
    private readonly IIncidentService _incidentService;

    public CalendarApiController(IRoomService roomService, IBookingService bookingService, IIncidentService incidentService)
    {
        _roomService = roomService;
        _bookingService = bookingService;
        _incidentService = incidentService;
    }

    [HttpGet("rooms")]
    public async Task<IActionResult> GetRooms([FromQuery] RoomType? roomType, [FromQuery] int? minCapacity, [FromQuery] string? keyword)
    {
        var rooms = await _roomService.GetFilteredRoomsAsync(roomType, minCapacity, keyword);
        var data = rooms.Select(r => new
        {
            r.Id,
            r.RoomCode,
            r.RoomName,
            RoomType = r.RoomType == RoomType.LyThuyet ? "Lý thuyết" : "Thực hành",
            RoomTypeRaw = r.RoomType.ToString(),
            r.Capacity,
            r.Location,
            r.InstalledSoftware,
            Status = r.Status == RoomStatus.SanSang ? "Sẵn sàng" : "Bảo trì",
            IsMaintenance = r.Status == RoomStatus.BaoTri,
            OpenIncidentsCount = r.IncidentReports.Count(i => i.Status != IncidentStatus.DaSua),
            Equipments = r.Equipments.Select(e => new { e.EquipmentName, e.Quantity, Condition = e.Condition.GetDisplayName() })
        });
        return Ok(data);
    }

    [HttpGet("events")]
    public async Task<IActionResult> GetEvents([FromQuery] DateTime start, [FromQuery] DateTime end, [FromQuery] int? roomId)
    {
        var startDate = DateOnly.FromDateTime(start);
        var endDate = DateOnly.FromDateTime(end);
        var bookings = await _bookingService.GetCalendarBookingsAsync(startDate, endDate, roomId);

        var events = bookings.Select(b =>
        {
            var isMaint = b.Room.Status == RoomStatus.BaoTri;
            var color = isMaint
                ? "#64748b"
                : b.Status == BookingStatus.Approved ? "#10b981" : "#f59e0b";
            var textColor = (!isMaint && b.Status == BookingStatus.Pending) ? "#1e293b" : "#ffffff";

            var startDt = b.BookingDate.ToDateTime(TimeOnly.FromTimeSpan(b.StartTime));
            var endDt = b.BookingDate.ToDateTime(TimeOnly.FromTimeSpan(b.EndTime));

            return new
            {
                id = b.Id,
                title = $"[{b.Room.RoomCode}] {b.Purpose}",
                start = startDt.ToString("yyyy-MM-ddTHH:mm:ss"),
                end = endDt.ToString("yyyy-MM-ddTHH:mm:ss"),
                backgroundColor = color,
                borderColor = color,
                textColor = textColor,
                extendedProps = new
                {
                    bookingCode = b.BookingCode,
                    roomCode = b.Room.RoomCode,
                    roomName = b.Room.RoomName,
                    requester = b.RequesterName,
                    department = b.DepartmentOrClass,
                    status = b.Status.GetDisplayName()
                }
            };
        });

        return Ok(events);
    }

    [HttpGet("check-availability")]
    public async Task<IActionResult> CheckAvailability(
        [FromQuery] int roomId,
        [FromQuery] DateOnly date,
        [FromQuery] TimeSpan startTime,
        [FromQuery] TimeSpan endTime)
    {
        var (isAvailable, message) = await _bookingService.CheckAvailabilityAsync(roomId, date, startTime, endTime);
        var openIncidents = await _incidentService.GetOpenIncidentsByRoomAsync(roomId);
        var incidents = openIncidents.Select(i => new
        {
            i.Description,
            Severity = i.Severity.GetDisplayName(),
            Status = i.Status.GetDisplayName()
        });
        return Ok(new { isAvailable, message, incidents });
    }

    [HttpPost("book")]
    public async Task<IActionResult> CreateBooking([FromBody] PublicBookingCreateVm vm)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "Dữ liệu không hợp lệ.";
            return BadRequest(new { success = false, message = firstError });
        }

        var result = await _bookingService.CreatePublicBookingAsync(vm);
        if (!result.Success)
            return BadRequest(new { success = false, message = result.Message });

        return Ok(new { success = true, message = result.Message, data = result.Data });
    }
}
