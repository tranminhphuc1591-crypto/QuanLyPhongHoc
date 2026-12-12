using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using QuanLyPhongHoc.Models;
using QuanLyPhongHoc.Services;

namespace QuanLyPhongHoc.Controllers;

/// <summary>
/// Điều khiển trang chủ Cổng Công khai (Lịch & Đặt phòng).
/// </summary>
public class HomeController : Controller
{
    private readonly IRoomService _roomService;

    public HomeController(IRoomService roomService)
    {
        _roomService = roomService;
    }

    public async Task<IActionResult> Index()
    {
        var rooms = await _roomService.GetAllRoomsWithEquipmentsAsync();
        return View(rooms);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
