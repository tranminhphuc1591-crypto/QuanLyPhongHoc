using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLyPhongHoc.Data;
using QuanLyPhongHoc.Models;
using QuanLyPhongHoc.ViewModels;

namespace QuanLyPhongHoc.Services;

public interface IAuthService
{
    Task<AdminAccount?> ValidateLoginAsync(string username, string password);
    Task<ServiceResult> ChangePasswordAsync(string username, string currentPassword, string newPassword);
}

/// <summary>
/// Dịch vụ xác thực và đổi mật khẩu cho Quản trị viên.
/// </summary>
public class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly PasswordHasher<AdminAccount> _hasher = new();

    public AuthService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>Kiểm tra tên đăng nhập và mật khẩu đã băm.</summary>
    public async Task<AdminAccount?> ValidateLoginAsync(string username, string password)
    {
        var admin = await _context.AdminAccounts.FirstOrDefaultAsync(a => a.Username == username);
        if (admin == null) return null;

        var result = _hasher.VerifyHashedPassword(admin, admin.PasswordHash, password);
        return result == PasswordVerificationResult.Success ? admin : null;
    }

    public async Task<ServiceResult> ChangePasswordAsync(string username, string currentPassword, string newPassword)
    {
        var admin = await _context.AdminAccounts.FirstOrDefaultAsync(a => a.Username == username);
        if (admin == null)
            return ServiceResult.Fail("Không tìm thấy tài khoản quản trị.");

        var verify = _hasher.VerifyHashedPassword(admin, admin.PasswordHash, currentPassword);
        if (verify != PasswordVerificationResult.Success)
            return ServiceResult.Fail("Mật khẩu hiện tại không chính xác.");

        admin.PasswordHash = _hasher.HashPassword(admin, newPassword);
        await _context.SaveChangesAsync();
        return ServiceResult.Ok("Đổi mật khẩu thành công.");
    }
}
