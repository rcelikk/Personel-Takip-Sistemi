using Microsoft.AspNetCore.Mvc;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Services;

namespace PersonelTakip.Api.Controllers;

// İzin uç noktaları
[ApiController]
[Route("api/leaves")]
public class LeavesController : ControllerBase
{
    private readonly ILeaveService _service;

    public LeavesController(ILeaveService service)
    {
        _service = service;
    }

    // GET api/leaves  veya  GET api/leaves?employeeId=2
    [HttpGet]
    public async Task<ActionResult<List<LeaveDto>>> GetAll([FromQuery] int? employeeId)
        => Ok(await _service.GetAllAsync(employeeId));

    // POST api/leaves
    [HttpPost]
    public async Task<ActionResult<LeaveDto>> Create(LeaveRequest request)
        => Ok(await _service.CreateAsync(request));

    // DELETE api/leaves/3
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
        => await _service.DeleteAsync(id) ? NoContent() : NotFound();
}
