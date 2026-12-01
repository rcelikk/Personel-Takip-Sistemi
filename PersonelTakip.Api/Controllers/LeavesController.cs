using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonelTakip.Api.Auth;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Entities;
using PersonelTakip.Api.Services;

namespace PersonelTakip.Api.Controllers;

// İzin uç noktaları
[ApiController]
[Route("api/leaves")]
[Authorize]
public class LeavesController : ControllerBase
{
    private readonly ILeaveService _service;

    public LeavesController(ILeaveService service)
    {
        _service = service;
    }

    // GET api/leaves  -> yönetici tüm izinleri, personel sadece kendi izinlerini görür
    [HttpGet]
    public async Task<ActionResult<List<LeaveDto>>> GetAll()
    {
        int? onlyEmployee = User.IsAdmin() ? null : User.RequireEmployeeId();
        return Ok(await _service.GetAllAsync(onlyEmployee));
    }

    // POST api/leaves
    //  - Yönetici: istediği personele izin ekler, izin doğrudan ONAYLI olur
    //  - Personel: kendisi için izin TALEP eder, ONAY BEKLER
    [HttpPost]
    public async Task<ActionResult<LeaveDto>> Create(LeaveRequest request)
    {
        if (User.IsAdmin())
            return Ok(await _service.CreateByAdminAsync(request));
        return Ok(await _service.RequestByEmployeeAsync(User.RequireEmployeeId(), request));
    }

    // PUT api/leaves/3/approve  (sadece yönetici)
    [HttpPut("{id:int}/approve")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<LeaveDto>> Approve(int id)
        => Ok(await _service.SetStatusAsync(id, LeaveStatus.Approved));

    // PUT api/leaves/3/reject  (sadece yönetici)
    [HttpPut("{id:int}/reject")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<LeaveDto>> Reject(int id)
        => Ok(await _service.SetStatusAsync(id, LeaveStatus.Rejected));

    // DELETE api/leaves/3
    //  - Yönetici her izni silebilir
    //  - Personel sadece kendi, onay bekleyen talebini geri çekebilir
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        int? requester = User.IsAdmin() ? null : User.RequireEmployeeId();
        return await _service.DeleteAsync(id, requester) ? NoContent() : NotFound();
    }
}
