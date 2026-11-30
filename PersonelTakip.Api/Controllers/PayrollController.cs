using Microsoft.AspNetCore.Mvc;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Services;

namespace PersonelTakip.Api.Controllers;

// Maaş hesabı uç noktası
[ApiController]
[Route("api/payroll")]
public class PayrollController : ControllerBase
{
    private readonly IPayrollService _service;

    public PayrollController(IPayrollService service)
    {
        _service = service;
    }

    // GET api/payroll?year=2026&month=11  -> o ay için tüm personelin maaş hesabı
    [HttpGet]
    public async Task<ActionResult<List<PayrollDto>>> Get([FromQuery] int year, [FromQuery] int month)
        => Ok(await _service.CalculateAsync(year, month));
}
