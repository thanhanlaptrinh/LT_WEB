using LTW09.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Khi chạy Docker/Render, giữ khóa cookie/anti-forgery trên cùng persistent disk với SQLite.
var dataProtectionKeysPath = Environment.GetEnvironmentVariable("DATA_PROTECTION_KEYS_PATH");
if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    var keysDirectory = new DirectoryInfo(Path.GetFullPath(dataProtectionKeysPath, builder.Environment.ContentRootPath));
    keysDirectory.Create();
    builder.Services.AddDataProtection()
        .SetApplicationName("LTW09")
        .PersistKeysToFileSystem(keysDirectory);
}

var connectionString = builder.Configuration.GetConnectionString("FlowerShop")
    ?? throw new InvalidOperationException("Thiếu connection string 'FlowerShop'.");

// Giữ đường dẫn database cố định theo thư mục dự án, kể cả khi chạy từ thư mục khác.
var sqliteConnection = new SqliteConnectionStringBuilder(connectionString);
if (!string.IsNullOrWhiteSpace(sqliteConnection.DataSource) && sqliteConnection.DataSource != ":memory:")
{
    sqliteConnection.DataSource = Path.GetFullPath(sqliteConnection.DataSource, builder.Environment.ContentRootPath);
    Directory.CreateDirectory(Path.GetDirectoryName(sqliteConnection.DataSource)!);
}
sqliteConnection.ForeignKeys = true;
connectionString = sqliteConnection.ToString();

// Hai context dùng chung một file. FlowerShopDbContext chứa cả bảng nghiệp vụ và Identity.
// Chỉ FlowerShopDbContext khởi tạo schema, tránh EnsureCreated bỏ sót bảng ở context thứ hai.
// DbContext nghiệp vụ cửa hàng hoa tươi
builder.Services.AddDbContext<FlowerShopDbContext>(options =>
    options.UseSqlite(connectionString));

// DbContext riêng cho Identity
builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseSqlite(connectionString));

// Cấu hình Identity: xác thực + phân quyền 3 vai trò (Admin, Nhân viên, Khách hàng)
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireDigit = false;
    options.User.RequireUniqueEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<AuthDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

// Tự kiểm tra anti-forgery cho các form POST của MVC. Razor Pages bật sẵn.
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));
// Đổi vai trò sẽ khiến phiên cũ được kiểm tra lại ngay ở request tiếp theo.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);
builder.Services.AddRazorPages();

var app = builder.Build();

// Tự động kiểm tra & Seed roles, tài khoản mẫu và dữ liệu hoa khi ứng dụng khởi động
// Dừng và báo lỗi rõ ràng nếu khởi tạo thất bại; không âm thầm chạy giao diện thiếu CSDL.
await DbSeeder.SeedAsync(app.Services);

if (args.Contains("--verify-logic"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<FlowerShopDbContext>();
    var result = await LTW09.Tests.LogicVerification.RunVerificationAsync(db);
    Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(result, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    return;
}

// Pipeline xử lý yêu cầu HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

if (!app.Environment.IsDevelopment())
{
    // Health probe nội bộ của Render dùng HTTP; các trang người dùng vẫn chuyển HTTPS.
    app.UseWhen(context => context.Request.Path != "/healthz", branch => branch.UseHttpsRedirection());
}
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();
// Startup đã hoàn tất khởi tạo SQLite trước khi server nhận health check.
app.MapGet("/healthz", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapGet("/test/verify-logic", async (FlowerShopDbContext db) =>
{
    var result = await LTW09.Tests.LogicVerification.RunVerificationAsync(db);
    return Results.Ok(result);
}).AllowAnonymous();

app.Run();
