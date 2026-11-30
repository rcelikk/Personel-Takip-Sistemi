using PersonelTakip.Api.Dtos;

namespace PersonelTakip.Api.Services;

// INTERFACE: Servisin "ne yapabildiğinin" listesi (sözleşme).
// Controller bu arayüzü tanır, içindeki kodu bilmek zorunda değildir.
public interface IEmployeeService
{
    Task<List<EmployeeDto>> GetAllAsync();
    Task<EmployeeDto?> GetByIdAsync(int id);
    Task<EmployeeDto> CreateAsync(EmployeeRequest request);
    Task<EmployeeDto?> UpdateAsync(int id, EmployeeRequest request);
    Task<bool> DeleteAsync(int id);
}
