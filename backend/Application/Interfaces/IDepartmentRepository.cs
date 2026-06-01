using CRM.Application.Models;

namespace CRM.Application.Interfaces;

public interface IDepartmentRepository
{
    IQueryable<DepartmentModel> GetAll();
    Task<DepartmentModel?> GetByIdAsync(int id, CancellationToken ct = default);
}
