using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PersonelTakip.Api.Dtos;
using PersonelTakip.Api.Services;

namespace PersonelTakip.Api.Controllers;

// CONTROLLER: HTTP isteğini karşılar, servisi çağırır, uygun HTTP cevabını döner.
// İş kuralı içermez; ince tutulur.
[ApiController]                    // otomatik model doğrulama (400) vb. sağlar
[Authorize(Roles = "Admin")]       // bu controller'daki her şey SADECE yöneticiye açık
[Route("api/employees")]           // bu controller'ın adresi
public class EmployeesController : ControllerBase
{
    private readonly IEmployeeService _service;

    public EmployeesController(IEmployeeService service)
    {
        _service = service;
    }

    // GET api/employees  -> tüm personel listesi
    [HttpGet]
    public async Task<ActionResult<List<EmployeeDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());          // 200 OK
    }

    // GET api/employees/5  -> tek personel
    [HttpGet("{id:int}")]
    public async Task<ActionResult<EmployeeDto>> GetById(int id)
    {
        var employee = await _service.GetByIdAsync(id);
        if (employee is null) return NotFound();          // 404
        return Ok(employee);                               // 200
    }

    // POST api/employees  -> personel ekle
    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> Create(EmployeeRequest request)
    {
        try
        {
            var created = await _service.CreateAsync(request);
            // 201 Created + yeni kaydın adresi
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });  // 400
        }
    }

    // PUT api/employees/5  -> personel güncelle
    [HttpPut("{id:int}")]
    public async Task<ActionResult<EmployeeDto>> Update(int id, EmployeeRequest request)
    {
        try
        {
            var updated = await _service.UpdateAsync(id, request);
            if (updated is null) return NotFound();        // 404
            return Ok(updated);                            // 200
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message }); // 400
        }
    }

    // DELETE api/employees/5  -> personel sil
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _service.DeleteAsync(id);
        if (!deleted) return NotFound();                   // 404
        return NoContent();                                // 204
    }
}
