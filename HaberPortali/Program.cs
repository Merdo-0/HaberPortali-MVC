using System.Globalization;
using HaberPortali.Data;
using HaberPortali.Hubs;
using HaberPortali.Localization;
using HaberPortali.Mapping;
using HaberPortali.Models.Entities;
using HaberPortali.Repositories;
using HaberPortali.SeedData;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Yerelleþtirme (TR kültür ayarý)
builder.Services.AddLocalization();

// 2. MVC Controller ve View desteði
builder.Services.AddControllersWithViews();

// 3. SQL Server Veritabaný Baðlantýsý
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 4. ASP.NET Core Identity + Türkçe Hata Mesajlarý
builder.Services.AddIdentity<AppUser, AppRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;

    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedAccount = false;

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders()
.AddErrorDescriber<TurkishIdentityErrorDescriber>();

// 5. Identity Cookie Ayarlarý (Vizedeki AccessDeniedPath -> Login hatasý düzeltildi!)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.LogoutPath = "/Account/Logout";
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.Name = "HaberPortali.Auth";
});

// 6. Yeni Repository Kayýtlarý (IRepository olmadan doðrudan sýnýflar)
builder.Services.AddScoped(typeof(GenericRepository<>));
builder.Services.AddScoped<CategoryRepository>();
builder.Services.AddScoped<NewsRepository>();
builder.Services.AddScoped<CommentRepository>();
builder.Services.AddScoped<ToDoRepository>();
builder.Services.AddScoped<BookmarkRepository>();

// 7. AutoMapper Profili
builder.Services.AddAutoMapper(typeof(MapProfile));

// 8. SignalR (Canlý ziyaretçi, bildirim ve Son Dakika bandý)
builder.Services.AddSignalR();

var app = builder.Build();

// Türkçe Kültür Yapýlandýrmasý
var supportedCultures = new[] { new CultureInfo("tr-TR") };
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("tr-TR"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// ÖNCE kimlik doðrulama, SONRA yetkilendirme (sýra kritik!)
app.UseAuthentication();
app.UseAuthorization();

// SignalR Hub Rotasý
app.MapHub<NewsHub>("/newsHub");

// Varsayýlan MVC Rotasý
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Ýlk açýlýþta Migration ve SeedData çalýþtýr
await DbInitializer.SeedAsync(app.Services);

app.Run();