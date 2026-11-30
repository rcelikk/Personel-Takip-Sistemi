using Microsoft.AspNetCore.Mvc;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Services;

namespace PersonelTakip.Api.Controllers;

// Giriş-çıkış (mesai) uç noktaları
// Hatalar (ArgumentException -> 400, KeyNotFoundException -> 404) middleware'de yakalanır.
[ApiController]
[Route("api/attendance")]
public class AttendanceController : ControllerBase
{
    private readonly IAttendanceService _service;

    public AttendanceController(IAttendanceService service)
    {
        _service = service;
    }

    // GET api/attendance?date=2026-11-30  -> o günün kayıtları (tarih yoksa bugün)
    [HttpGet]
    public async Task<ActionResult<List<AttendanceDto>>> GetByDate([FromQuery] DateOnly? date)
        => Ok(await _service.GetByDateAsync(date));

    // GET api/attendance/employee/5?year=2026&month=11  -> personelin aylık kayıtları
    [HttpGet("employee/{employeeId:int}")]
    public async Task<ActionResult<List<AttendanceDto>>> GetByEmployee(int employeeId, [FromQuery] int year, [FromQuery] int month)
        => Ok(await _service.GetByEmployeeAsync(employeeId, year, month));

    // POST api/attendance/5/check-in  -> "İşe başladım"
    [HttpPost("{employeeId:int}/check-in")]
    public async Task<ActionResult<AttendanceDto>> CheckIn(int employeeId)
        => Ok(await _service.CheckInAsync(employeeId));

    // POST api/attendance/5/check-out  -> "İşi bitirdim"
    [HttpPost("{employeeId:int}/check-out")]
    public async Task<ActionResult<AttendanceDto>> CheckOut(int employeeId)
        => Ok(await _service.CheckOutAsync(employeeId));

    // POST api/attendance/manual  -> geçmiş gün için elle kayıt
    [HttpPost("manual")]
    public async Task<ActionResult<AttendanceDto>> AddManual(ManualAttendanceRequest request)
        => Ok(await _service.AddManualAsync(request));

    // DELETE api/attendance/10
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
        => await _service.DeleteAsync(id) ? NoContent() : NotFound();
}
