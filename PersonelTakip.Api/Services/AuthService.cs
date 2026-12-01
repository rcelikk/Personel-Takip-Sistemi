using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using PersonelTakip.Api.Auth;
using PersonelTakip.Api.Data;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Services;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request);
    Task<UserDto?> GetUserAsync(int userId);
}

// GİRİŞ (authentication):
// 1) E-posta ile kullanıcıyı bul
// 2) Girilen şifreyi veritabanındaki hash ile karşılaştır
// 3) Doğruysa içinde kim olduğu ve rolü yazan, imzalı bir JWT token üret
// Sonraki isteklerde tarayıcı bu token'ı gönderir; API de imzayı kontrol ederek kişiyi tanır.
public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly ICompanyClock _clock;
    private readonly IPasswordHasher<User> _hasher;
    private readonly ILogger<AuthService> _logger;

    public AuthService(AppDbContext db, IConfiguration config, ICompanyClock clock,
        IPasswordHasher<User> hasher, ILogger<AuthService> logger)
    {
        _db = db;
        _config = config;
        _clock = clock;
        _hasher = hasher;
        _logger = logger;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .Include(u => u.Employee)
            .FirstOrDefaultAsync(u => u.Email == email);

        // Kullanıcı yoksa da şifre yanlışsa da AYNI cevabı veriyoruz:
        // böylece dışarıdan "bu e-posta sistemde var mı" anlaşılamaz.
        if (user is null ||
            _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
        {
            _logger.LogWarning("Başarısız giriş denemesi: {Email}", email);   // şifre asla loglanmaz
            return null;
        }

        // İşten ayrılmış personel giriş yapamaz
        if (user.Employee?.TerminationDate is not null && user.Employee.TerminationDate < _clock.Today)
        {
            _logger.LogWarning("İşten ayrılmış personel giriş denedi: {Email}", email);
            return null;
        }

        var expiresAt = DateTime.UtcNow.AddHours(_config.GetValue("Jwt:ExpiresHours", 8));
        var token = CreateToken(user, expiresAt);

        _logger.LogInformation("Giriş yapıldı: {UserId} {Email} ({Role})", user.Id, user.Email, user.Role);
        return new LoginResponse(token, expiresAt, user.ToDto());
    }

    public async Task<UserDto?> GetUserAsync(int userId)
    {
        var user = await _db.Users.FindAsync(userId);
        return user?.ToDto();
    }

    // JWT token üretimi
    private string CreateToken(User user, DateTime expiresAtUtc)
    {
        // Token'ın içine yazılan bilgiler (claim). Token şifrelenmez, sadece İMZALANIR:
        // içi okunabilir ama değiştirilirse imza bozulur ve API kabul etmez. Bu yüzden içine şifre vb. konmaz.
        var claims = new Dictionary<string, object>
        {
            [CurrentUser.UserIdClaim] = user.Id.ToString(),
            [CurrentUser.EmailClaim] = user.Email,
            [CurrentUser.NameClaim] = user.DisplayName,
            [CurrentUser.RoleClaim] = user.Role.ToString(),
        };
        if (user.EmployeeId is not null)
            claims[CurrentUser.EmployeeIdClaim] = user.EmployeeId.Value.ToString();

        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _config["Jwt:Issuer"],
            Audience = _config["Jwt:Audience"],
            Claims = claims,
            Expires = expiresAtUtc,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
