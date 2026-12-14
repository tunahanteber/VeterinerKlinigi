using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Mcp;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Servisler ----------

// Veritabanı bağlantısı (appsettings.json -> ConnectionStrings:DefaultConnection)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity + Roller.
// AddIdentity<Kullanıcı, Rol>: rol desteği gelir; hazır İngilizce sayfalar yerine kendi
// Türkçe Hesap sayfalarımızı (HesapController) kullanıyoruz.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;

        // Ödevde admin şifresi "sau" (3 karakter) istendiği için şifre kurallarını gevşetiyoruz.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        // 5 hatalı girişte hesap 5 dakika kilitlenir.
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkceIdentityHatalari>();

// Giriş yapmamış kullanıcı korumalı sayfaya girerse /Hesap/Giris'e,
// yetkisi yoksa /Hesap/ErisimEngellendi'ye yönlendirilir.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.LogoutPath = "/Hesap/Cikis";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // REST API (/api/...) isteklerinde giriş sayfasına YÖNLENDİRME yapma; doğru HTTP kodunu döndür:
    // giriş yapılmamışsa 401 Unauthorized, yetki yoksa 403 Forbidden.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Servis katmanı: iş kuralları burada. MVC, API ve MCP aynı servisleri kullanır.
// AddScoped: her HTTP isteği için bir nesne oluşturulur (DbContext ile aynı yaşam süresi).
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<IAsiService, AsiService>();
builder.Services.AddScoped<IRaporService, RaporService>();

builder.Services.AddControllersWithViews(options =>
{
    // Model bağlama (sunucu tarafı) hata mesajlarını Türkçeleştiriyoruz.
    // Örn: Ücret alanına "abc" yazılırsa İngilizce yerine Türkçe uyarı çıkar.
    var mesajlar = options.ModelBindingMessageProvider;
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} alanı sayı olmalıdır.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} alanı için geçersiz.");
    mesajlar.SetValueIsInvalidAccessor(deger => $"'{deger}' değeri geçersiz.");
    mesajlar.SetValueMustNotBeNullAccessor(alan => $"{alan} alanı boş bırakılamaz.");
    mesajlar.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
});

// ---------- MCP (Model Context Protocol) sunucusu ----------
// Yapay zekâ asistanları (Claude Desktop, VS Code, MCP Inspector) /mcp adresine bağlanıp
// Mcp/KlinikAraclari.cs içindeki araçları çağırabilir. Araçlar yine aynı servis katmanını kullanır.
builder.Services.AddHttpContextAccessor();

// MCP isteklerinde kimlik: "Authorization: Bearer vk_..." başlığındaki kişisel erişim anahtarı.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulayici>(McpAnahtarDogrulayici.SemaAdi, null);

builder.Services.AddAuthorization(options =>
{
    // MCP ucu SADECE geçerli anahtarı olan Üyeler (hayvan sahipleri) içindir.
    options.AddPolicy(McpAnahtarDogrulayici.PolitikaAdi, politika =>
    {
        politika.AddAuthenticationSchemes(McpAnahtarDogrulayici.SemaAdi);
        politika.RequireAuthenticatedUser();
        politika.RequireRole(Roller.Uye);
    });
});

builder.Services.AddMcpServer()
    .WithHttpTransport()          // Streamable HTTP
    .WithToolsFromAssembly();     // [McpServerToolType] sınıflarını otomatik bulur

// REST API dokümantasyonu ve test sayfası (Swagger): /swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ---------- Başlangıç verileri (roller, admin, veterinerler, örnek üye) ----------
using (var scope = app.Services.CreateScope())
{
    await VeriTohumlama.CalistirAsync(scope.ServiceProvider);
}

// ---------- HTTP istek hattı (middleware) ----------
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();

    // Swagger sadece geliştirme ortamında açık: https://localhost:7138/swagger
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
// API ve MCP dışındaki isteklerde 404/403 için Türkçe hata sayfası göster.
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    dal => dal.UseStatusCodePagesWithReExecute("/Hata/{0}"));

// Çalışma anında yüklenen dosyalar (wwwroot/uploads altındaki hayvan fotoğrafları) için.
// MapStaticAssets sadece derleme anında var olan dosyaları sunar; yüklenen fotoğraflar için bu satır gerekli.
app.UseStaticFiles();

// Türkçe kültür: ondalık ayırıcı virgül (750,50), tarih biçimi gg.aa.yyyy, gün/ay adları Türkçe.
var turkce = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = new[] { turkce },
    SupportedUICultures = new[] { turkce }
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// MCP ucu: https://localhost:7138/mcp  (anahtarsız veya geçersiz anahtarla 401 döner)
app.MapMcp("/mcp").RequireAuthorization(McpAnahtarDogrulayici.PolitikaAdi);

// Area rotası (ör. /Admin/Hizmetler/Edit/3). Varsayılan rotadan ÖNCE tanımlanmalı.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
