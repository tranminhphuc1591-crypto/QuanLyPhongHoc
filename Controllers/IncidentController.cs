using Microsoft.AspNetCore.Mvc;
using QuanLyPhongHoc.Services;
using QuanLyPhongHoc.ViewModels;

namespace QuanLyPhongHoc.Controllers;

/// <summary>
/// Điều khiển trang Báo hỏng thiết bị công khai.
/// </summary>
public class IncidentController : Controller
{
    private readonly IIncidentService _incidentService;
    private readonly IRoomService _roomService;

    public IncidentController(IIncidentService incidentService, IRoomService roomService)
    {
        _incidentService = incidentService;
        _roomService = roomService;
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Rooms = await _roomService.GetAllRoomsWithEquipmentsAsync();
        return View(new PublicIncidentCreateVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PublicIncidentCreateVm vm)
    {
        ViewBag.Rooms = await _roomService.GetAllRoomsWithEquipmentsAsync();
        if (!ModelState.IsValid)
            return View(vm);

        var result = await _incidentService.CreatePublicReportAsync(vm);
        if (result.Success)
        {
            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Create));
        }

        ModelState.AddModelError(string.Empty, result.Message);
        return View(vm);
    }
}
