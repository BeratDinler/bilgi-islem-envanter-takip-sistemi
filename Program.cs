using BilgiIslemEnvanterV2.Data;
using BilgiIslemEnvanterV2.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// Kullanıcı giriş yaptıktan sonra oturumu tarayıcıdaki cookie ile takip ediyorum.
// Böylece her istekte kullanıcı adı ve rol bilgisi tekrar veritabanından sorulmak zorunda kalmaz.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "BilgiIslemEnvanterV2.Auth";
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Cihaz kodu üretme gibi iş kurallarını controller içine yazmamak için servis olarak ekliyorum.
builder.Services.AddScoped<ICihazKodService, CihazKodService>();
builder.Services.AddScoped<ITeknikOzellikService, TeknikOzellikService>();

var app = builder.Build();

// Uygulama başlarken veritabanını ve başlangıç verilerini hazırlar.
// Bu sayede ilk çalıştırmada admin kullanıcısı ve temel kategoriler otomatik oluşur.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    DbInitializer.Initialize(context);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Cihaz}/{action=Index}/{id?}");

app.Run();
