using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyPhongHoc.Services;
using QuanLyPhongHoc.ViewModels;

namespace QuanLyPhongHoc.Controllers;

/// <summary>
/// Điều khiển Đăng nhập, Đăng xuất và Đổi mật khẩu cho Quản trị viên (Cookie Authentication).
/// </summary>
public class AdminAuthController : Controller
{
    private readonly IAuthService _authService;

    public AdminAuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Dashboard", "Admin");

        ViewBag.ReturnUrl = returnUrl;
        return View(new AdminLoginVm());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(AdminLoginVm vm, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var admin = await _authService.ValidateLoginAsync(vm.Username, vm.Password);
        if (admin == null)
        {
            ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không chính xác.");
            return View(vm);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, admin.Id.ToString()),
            new(ClaimTypes.Name, admin.Username),
            new("FullName", admin.FullName),
            new(ClaimTypes.Email, admin.Email),
            new(ClaimTypes.Role, "Admin")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = vm.RememberMe });

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Dashboard", "Admin");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordVm());

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordVm vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var username = User.Identity?.Name ?? "admin";
        var res = await _authService.ChangePasswordAsync(username, vm.CurrentPassword, vm.NewPassword);
        if (!res.Success)
        {
            ModelState.AddModelError(string.Empty, res.Message);
            return View(vm);
        }

        TempData["SuccessMessage"] = res.Message;
        return RedirectToAction(nameof(ChangePassword));
    }
}
