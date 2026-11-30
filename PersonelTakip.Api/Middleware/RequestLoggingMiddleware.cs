using System.Diagnostics;

namespace PersonelTakip.Api.Middleware;

// MIDDLEWARE: Her HTTP isteği controller'a ulaşmadan önce ve cevap dönerken buradan geçer.
// Burada her isteği süresiyle birlikte logluyoruz -> Docker Desktop > Logs'ta görünür.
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
        catch (Exception ex)
        {
            // Beklenmeyen bir hata olursa hem logla hem 500 dön
            _logger.LogError(ex, "Beklenmeyen hata: {Method} {Path}",
                context.Request.Method, context.Request.Path);
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new { error = "Sunucu hatası oluştu." });
        }
        finally
        {
            stopwatch.Stop();
            _logger.LogInformation("HTTP {Method} {Path} -> {StatusCode} ({ElapsedMs} ms)",
                context.Request.Method, context.Request.Path,
                context.Response.StatusCode, stopwatch.ElapsedMilliseconds);
        }
    }
}
