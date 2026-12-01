using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PersonelTakip.Api.Auth;
using PersonelTakip.Api.Data;
using PersonelTakip.Api.Entities;
using PersonelTakip.Api.Middleware;
using PersonelTakip.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------- 1) SERVİSLERİ KAYDET (Dependency Injection) ----------------

// Loglar konsola tek satır ve saatli yazılsın (Docker bu konsol çıktısını toplar)
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(o =>
{
    o.SingleLine = true;
    o.TimestampFormat = "HH:mm:ss ";
});

// Veritabanı bağlantısı: bağlantı cümlesi appsettings.json'dan
// (Docker'da ise docker-compose.yml'deki ortam değişkeninden) okunur
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// "Biri IEmployeeService isterse ona EmployeeService ver" (her HTTP isteği için yeni bir tane)
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<ILeaveService, LeaveService>();
builder.Services.AddScoped<IPayrollService, PayrollService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// Saat bilgisi tüm uygulamada tek: Singleton (uygulama boyunca tek nesne)
builder.Services.AddSingleton<ICompanyClock, CompanyClock>();

// Şifre hash'leme aracı (ASP.NET Core Identity'nin hazır, güvenli PasswordHasher'ı)
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

// ---- AUTHENTICATION: "Bu isteği kim gönderdi?" ----
// Her istekteki "Authorization: Bearer <token>" başlığını okur, token'ın imzasını,
// süresini, kimin ürettiğini kontrol eder. Geçerliyse kullanıcıyı tanır (User nesnesi).
var jwt = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;   // claim adlarını olduğu gibi bırak ("role", "email"...)
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
            ValidateLifetime = true,                    // süresi dolan token kabul edilmez
            ClockSkew = TimeSpan.FromMinutes(1),
            RoleClaimType = CurrentUser.RoleClaim,      // [Authorize(Roles = "Admin")] bu claim'e bakar
            NameClaimType = CurrentUser.NameClaim
        };
    });

// ---- AUTHORIZATION: "Bu kişi bu işi yapabilir mi?" ----
// Controller'lardaki [Authorize] ve [Authorize(Roles = "Admin")] etiketlerini uygular.
builder.Services.AddAuthorization();

// Enum'lar JSON'da sayı yerine metin olarak gitsin: "Paid" / "Unpaid", "Admin" / "Employee"
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Swagger: API'yi tarayıcıdan deneyebileceğimiz test arayüzü
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ---------------- 2) UYGULAMA AÇILIRKEN VERİTABANINI HAZIRLA ----------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

    db.Database.Migrate();            // bekleyen migration'ları uygula (tabloları oluştur)
    logger.LogInformation("Veritabanı migration'ları uygulandı");

    SeedData.Seed(db, hasher, logger); // boşsa örnek veri ve kullanıcı hesapları ekle
}

// ---------------- 3) İSTEK HATTI (Middleware pipeline) ----------------
// Her istek bu sırayla geçer:
app.UseMiddleware<RequestLoggingMiddleware>();   // a) logla, hataları yakala

app.UseSwagger();                                // b) Swagger (MVP olduğu için her ortamda açık)
app.UseSwaggerUI();

app.UseAuthentication();                         // c) token'ı oku: kim bu?
app.UseAuthorization();                          // d) yetkisi var mı? yoksa 401 / 403

app.MapControllers();                            // e) isteği doğru controller'a yönlendir

app.Logger.LogInformation("PersonelTakip API başladı");
app.Run();
