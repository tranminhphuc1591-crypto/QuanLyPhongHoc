using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuanLyPhongHoc.Data;
using QuanLyPhongHoc.Services;

var builder = WebApplication.CreateBuilder(args);

// Cấu hình Entity Framework Core kết nối SQL Server LocalDB
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Cấu hình xác thực Cookie cho khu vực Quản trị viên
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/AdminAuth/Login";
        options.LogoutPath = "/AdminAuth/Logout";
        options.AccessDeniedPath = "/AdminAuth/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// Đăng ký các dịch vụ tầng Services (Dependency Injection)
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IRoomService, RoomService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<IIncidentService, IncidentService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Tự động tạo CSDL và nạp dữ liệu mẫu khi khởi chạy ứng dụng
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DbInitializer.SeedAsync(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
