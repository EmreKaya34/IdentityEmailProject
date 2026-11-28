using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcedemy_IdentitiyEmailProject.Context;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Services;

var builder = WebApplication.CreateBuilder(args);

// Veritabanı context'ini DI'a kaydet (bağlantı dizesi: appsettings.json → ConnectionStrings:DefaultConnection)
builder.Services.AddDbContext<EmailContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity ayarları
builder.Services.AddIdentity<AppUser, IdentityRole>(options =>
{
    // E-posta doğrulanmadan giriş yapılamaz (ConfirmMail sayfası)
    options.SignIn.RequireConfirmedEmail = true;

    // 5 hatalı denemede hesap 5 dakika kilitlenir
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
    .AddEntityFrameworkStores<EmailContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkishIdentityErrorDescriber>();

// Şifre sıfırlama bağlantıları 1 saat geçerlidir.
// Şifre değişince güvenlik damgası (SecurityStamp) yenilendiği için bağlantı tek kullanımlıktır.
builder.Services.Configure<DataProtectionTokenProviderOptions>(options =>
{
    options.TokenLifespan = TimeSpan.FromHours(1);
});

builder.Services.AddControllersWithViews(options =>
{
    // Tüm POST isteklerinde AntiForgery token kontrolü (CSRF koruması)
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// SMTP ayarları: appsettings.json "MailSettings" + User Secrets (şifre koda yazılmaz)
builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));
builder.Services.AddScoped<MailService>();
builder.Services.AddScoped<MessageService>();
builder.Services.AddScoped<AttachmentService>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Login/SignIn";
    options.LogoutPath = "/Login/Logout";
    options.AccessDeniedPath = "/ErrorPages/Page403";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;

    // fetch/AJAX isteklerinde giriş sayfasına yönlendirmek yerine 401 / 403 döndür
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Headers.XRequestedWith == "XMLHttpRequest")
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Headers.XRequestedWith == "XMLHttpRequest")
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// 401, 403, 404 gibi durum kodlarında ilgili hata sayfasını göster
app.UseStatusCodePagesWithReExecute("/ErrorPages/Status/{0}");

app.UseHttpsRedirection();

// Çalışma anında yüklenen profil fotoğrafları (wwwroot/uploads) için
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication(); // Giriş yapan kullanıcıyı tanımak için (UseAuthorization'dan önce olmalı)
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
