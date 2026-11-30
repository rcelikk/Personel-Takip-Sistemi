using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PersonelTakip.Api.Data;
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

// Saat bilgisi tüm uygulamada tek: Singleton (uygulama boyunca tek nesne)
builder.Services.AddSingleton<ICompanyClock, CompanyClock>();

// Enum'lar JSON'da sayı yerine metin olarak gitsin: "Paid" / "Unpaid"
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

    db.Database.Migrate();            // bekleyen migration'ları uygula (tabloları oluştur)
    logger.LogInformation("Veritabanı migration'ları uygulandı");

    SeedData.Seed(db, logger);        // boşsa örnek veri ekle
}

// ---------------- 3) İSTEK HATTI (Middleware pipeline) ----------------
// Her istek bu sırayla geçer:
app.UseMiddleware<RequestLoggingMiddleware>();   // a) logla

app.UseSwagger();                                // b) Swagger (MVP olduğu için her ortamda açık)
app.UseSwaggerUI();

app.MapControllers();                            // c) isteği doğru controller'a yönlendir

app.Logger.LogInformation("PersonelTakip API başladı");
app.Run();
