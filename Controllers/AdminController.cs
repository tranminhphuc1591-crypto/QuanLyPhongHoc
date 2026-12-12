using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyPhongHoc.Models;
using QuanLyPhongHoc.Services;
using QuanLyPhongHoc.ViewModels;

namespace QuanLyPhongHoc.Controllers;

/// <summary>
/// Khu vực Quản trị viên (bảo vệ bằng [Authorize]): Dashboard, Duyệt lịch, Phòng/Thiết bị, Sự cố.
/// </summary>
[Authorize]
public class AdminController : Controller
{
    private readonly IBookingService _bookingService;
    private readonly IRoomService _roomService;
    private readonly IIncidentService _incidentService;

    public AdminController(IBookingService bookingService, IRoomService roomService, IIncidentService incidentService)
    {
        _bookingService = bookingService;
        _roomService = roomService;
        _incidentService = incidentService;
    }

    public async Task<IActionResult> Dashboard()
    {
        var vm = await _bookingService.GetDashboardStatsAsync();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Bookings(BookingStatus? status, int? roomId, DateOnly? fromDate, DateOnly? toDate)
    {
        ViewBag.Rooms = await _roomService.GetAllRoomsWithEquipmentsAsync();
        ViewBag.FilterStatus = status;
        ViewBag.FilterRoomId = roomId;
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

        var list = await _bookingService.GetBookingsAsync(status, roomId, fromDate, toDate);
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveAjax(int id, string? adminNote)
    {
        var res = await _bookingService.ApproveBookingAsync(id, adminNote);
        return Json(new { success = res.Success, message = res.Message });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectAjax(int id, string? adminNote)
    {
        var res = await _bookingService.RejectBookingAsync(id, adminNote);
        return Json(new { success = res.Success, message = res.Message });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRecurring(RecurringBookingVm vm)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Dữ liệu tạo lịch lặp không hợp lệ.";
            return RedirectToAction(nameof(Bookings));
        }

        var res = await _bookingService.CreateRecurringBookingsAsync(vm);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(Bookings));
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(DateOnly? fromDate, DateOnly? toDate, int? roomId)
    {
        var bytes = await _bookingService.ExportBookingsCsvAsync(fromDate, toDate, roomId);
        var fileName = $"BaoCao_DatPhong_{DateTime.Now:yyyyMMdd_HHmm}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    [HttpGet]
    public async Task<IActionResult> Rooms()
    {
        var rooms = await _roomService.GetAllRoomsWithEquipmentsAsync();
        return View(rooms);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRoom(Room room)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ thông tin phòng hợp lệ.";
            return RedirectToAction(nameof(Rooms));
        }

        var res = await _roomService.CreateRoomAsync(room);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRoom(Room room)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Thông tin cập nhật phòng không hợp lệ.";
            return RedirectToAction(nameof(Rooms));
        }

        var (res, affected) = await _roomService.UpdateRoomAsync(room);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        if (affected.Count > 0)
        {
            TempData["AffectedBookings"] = string.Join(" | ",
                affected.Select(b => $"{b.BookingCode} ({b.BookingDate:dd/MM/yyyy} {b.StartTime:hh\\:mm}-{b.EndTime:hh\\:mm} - {b.RequesterName})"));
        }
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRoom(int id)
    {
        var res = await _roomService.DeleteRoomAsync(id);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddEquipment(Equipment equipment)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Thông tin thiết bị không hợp lệ.";
            return RedirectToAction(nameof(Rooms));
        }

        var res = await _roomService.AddEquipmentAsync(equipment);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateEquipment(int equipmentId, string? equipmentName, EquipmentCondition condition, int quantity)
    {
        var res = await _roomService.UpdateEquipmentConditionAsync(equipmentId, equipmentName, condition, quantity);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEquipment(int equipmentId)
    {
        var res = await _roomService.DeleteEquipmentAsync(equipmentId);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(Rooms));
    }

    [HttpGet]
    public async Task<IActionResult> Incidents(IncidentStatus? status)
    {
        ViewBag.FilterStatus = status;
        var list = await _incidentService.GetAllIncidentsAsync(status);
        return View(list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateIncidentStatus(int id, IncidentStatus status)
    {
        var res = await _incidentService.UpdateStatusAsync(id, status);
        TempData[res.Success ? "SuccessMessage" : "ErrorMessage"] = res.Message;
        return RedirectToAction(nameof(Incidents));
    }
}
