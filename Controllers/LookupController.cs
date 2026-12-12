using Microsoft.AspNetCore.Mvc;
using QuanLyPhongHoc.Services;
using QuanLyPhongHoc.ViewModels;

namespace QuanLyPhongHoc.Controllers;

/// <summary>
/// Điều khiển trang Tra cứu phiếu, In phiếu và Tự hủy lịch công khai.
/// </summary>
public class LookupController : Controller
{
    private readonly IBookingService _bookingService;

    public LookupController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? bookingCode, string? requesterEmail)
    {
        if (!string.IsNullOrWhiteSpace(bookingCode) || !string.IsNullOrWhiteSpace(requesterEmail))
        {
            var vm = await _bookingService.LookupBookingAsync(bookingCode, requesterEmail);
            return View(vm);
        }
        return View(new BookingLookupVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(BookingLookupVm vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var result = await _bookingService.LookupBookingAsync(vm.BookingCode, vm.RequesterEmail);
        return View(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(string bookingCode, string requesterEmail)
    {
        var res = await _bookingService.CancelByUserAsync(bookingCode, requesterEmail);
        if (res.Success)
            TempData["SuccessMessage"] = res.Message;
        else
            TempData["ErrorMessage"] = res.Message;

        return RedirectToAction(nameof(Index), new { bookingCode, requesterEmail });
    }
}
