using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonelTakip.Api.Auth;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Services;

namespace PersonelTakip.Api.Controllers;

// Giriş-çıkış (mesai) uç noktaları
// Hatalar (ArgumentException -> 400, KeyNotFoundException -> 404, UnauthorizedAccessException -> 403)
// middleware'de yakalanır.
[ApiController]
[Route("api/attendance")]
[Authorize]                       // hepsi giriş yapmış kullanıcı ister
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _service;

    public AttendanceController(IAttendanceService service)
    {
        _service = service;
    }

    // GET api/attendance?date=2026-11-30  -> o günün kayıtları (tarih yoksa bugün)
    // Yönetici herkesi, personel sadece kendini görür.
    [HttpGet]
    public async Task<ActionResult<List<AttendanceDto>>> GetByDate([FromQuery] DateOnly? date)
    {
        int? onlyEmployee = User.IsAdmin() ? null : User.RequireEmployeeId();
        return Ok(await _service.GetByDateAsync(date, onlyEmployee));
    }

    // GET api/attendance/me?year=2026&month=11  -> giriş yapan personelin aylık kayıtları
    [HttpGet("me")]
    public async Task<ActionResult<List<AttendanceDto>>> GetMine([FromQuery] int year, [FromQuery] int month)
        => Ok(await _service.GetByEmployeeAsync(User.RequireEmployeeId(), year, month));

    // GET api/attendance/employee/5?year=2026&month=11  -> herhangi bir personelin kayıtları (yönetici)
    [HttpGet("employee/{employeeId:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<AttendanceDto>>> GetByEmployee(int employeeId, [FromQuery] int year, [FromQuery] int month)
        => Ok(await _service.GetByEmployeeAsync(employeeId, year, month));

    // POST api/attendance/check-in  -> "İşe başladım"
    // Personel id'si adresten DEĞİL token'dan alınır: kimse başkası adına giriş yapamaz.
    [HttpPost("check-in")]
    public async Task<ActionResult<AttendanceDto>> CheckIn()
        => Ok(await _service.CheckInAsync(User.RequireEmployeeId()));

    // POST api/attendance/check-out  -> "İşi bitirdim" (yine sadece kendisi için)
    [HttpPost("check-out")]
    public async Task<ActionResult<AttendanceDto>> CheckOut()
        => Ok(await _service.CheckOutAsync(User.RequireEmployeeId()));

    // POST api/attendance/manual  -> geçmiş gün için düzeltme kaydı (sadece yönetici)
    [HttpPost("manual")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<AttendanceDto>> AddManual(ManualAttendanceRequest request)
        => Ok(await _service.AddManualAsync(request));

    // DELETE api/attendance/10  (sadece yönetici)
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
        => await _service.DeleteAsync(id) ? NoContent() : NotFound();
}
