using HaberPortali.Data;
using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC servislerini ekle
builder.Services.AddControllersWithViews();

// SQL Server ve AppDbContext baðlantýsýný sisteme tanýt
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Generic Repository kaydý
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

// Cookie (Çerez) Bazlý Oturum Açma Yapýlandýrmasý
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";         // Giriþ yapmamýþsa buraya yönlendir
        options.AccessDeniedPath = "/Account/Login";  // Yetkisi yoksa buraya yönlendir
        options.ExpireTimeSpan = TimeSpan.FromHours(2); // Çerez 2 saat geçerli olsun
    });

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// DÝKKAT: Önce kimlik doðrulama (Authentication), sonra yetkilendirme (Authorization) gelir
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Admin}/{action=Index}/{id?}");

app.Run();