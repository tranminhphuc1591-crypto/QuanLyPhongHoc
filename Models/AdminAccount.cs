using System.ComponentModel.DataAnnotations;

namespace QuanLyPhongHoc.Models;

/// <summary>
/// Tài khoản Quản trị viên duy nhất của hệ thống.
/// </summary>
public class AdminAccount
{
    public int Id { get; set; }

    /// <summary>Tên đăng nhập (duy nhất).</summary>
    [Required, MaxLength(50)]
    public string Username { get; set; } = string.Empty;

    /// <summary>Mật khẩu đã băm bằng PasswordHasher.</summary>
    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(150)]
    public string Email { get; set; } = string.Empty;
}
