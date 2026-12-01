using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonelTakip.Api.Auth;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Services;

namespace PersonelTakip.Api.Controllers;

// Maaş hesabı uç noktaları
[ApiController]
[Route("api/payroll")]
[Authorize]
public class PayrollController : ControllerBase
{
    private readonly IPayrollService _service;

    public PayrollController(IPayrollService service)
    {
        _service = service;
    }

    // GET api/payroll?year=2026&month=11  -> tüm personelin maaş hesabı (sadece yönetici)
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<PayrollDto>>> Get([FromQuery] int year, [FromQuery] int month)
        => Ok(await _service.CalculateAsync(year, month));

    // GET api/payroll/me?year=2026&month=11  -> giriş yapan personelin kendi maaşı
    [HttpGet("me")]
    public async Task<ActionResult<List<PayrollDto>>> GetMine([FromQuery] int year, [FromQuery] int month)
        => Ok(await _service.CalculateAsync(year, month, User.RequireEmployeeId()));
}
