using System.Diagnostics;

namespace PersonelTakip.Api.Middleware;

// MIDDLEWARE: Her HTTP isteği controller'a ulaşmadan önce ve cevap dönerken buradan geçer.
// 1) Her isteği süresiyle birlikte loglar -> Docker Desktop > Logs'ta görünür
// 2) Servislerden fırlatılan hataları uygun HTTP cevabına çevirir (merkezi hata yönetimi)
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(context);   // isteği zincirdeki bir sonraki adıma (sonunda controller'a) ilet
        }
        catch (ArgumentException ex)
        {
            // İş kuralı ihlali (örn. "zaten işe başladı") -> 400 Bad Request
            _logger.LogWarning("İş kuralı hatası: {Message}", ex.Message);
            await WriteError(context, StatusCodes.Status400BadRequest, ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            // Yetkisiz işlem (örn. başkasının iznini silmek) -> 403 Forbidden
            _logger.LogWarning("Yetkisiz işlem: {Message}", ex.Message);
            await WriteError(context, StatusCodes.Status403Forbidden, ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            // Kayıt bulunamadı -> 404 Not Found
            _logger.LogWarning("Bulunamadı: {Message}", ex.Message);
            await WriteError(context, StatusCodes.Status404NotFound, ex.Message);
        }
        catch (Exception ex)
        {
            // Beklenmeyen hata -> 500, ayrıntıyı logla ama kullanıcıya gösterme
            _logger.LogError(ex, "Beklenmeyen hata: {Method} {Path}",
                context.Request.Method, context.Request.Path);
            await WriteError(context, StatusCodes.Status500InternalServerError, "Sunucu hatası oluştu.");
        }
        finally
        {
            stopwatch.Stop();
            // İsteği kim yaptı? (giriş yapılmışsa token'daki e-posta, yoksa "anonim")
            var who = context.User.Identity?.IsAuthenticated == true
                ? context.User.FindFirst("email")?.Value
                : "anonim";
            _logger.LogInformation("HTTP {Method} {Path} -> {StatusCode} ({ElapsedMs} ms) [{User}]",
                context.Request.Method, context.Request.Path,
                context.Response.StatusCode, stopwatch.ElapsedMilliseconds, who);
        }
    }

    private static async Task WriteError(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(new { error = message });
    }
}
