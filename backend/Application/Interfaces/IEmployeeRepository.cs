using CRM.Application.Models;

namespace CRM.Application.Interfaces;

public interface IEmployeeRepository
{
    IQueryable<EmployeeModel> GetAll();
    Task<EmployeeModel?> GetByIdAsync(int id, CancellationToken ct = default);
}
