using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using CRM.Application.Models;
using Microsoft.EntityFrameworkCore;

namespace CRM.Persistence.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly AppDbContext _db;

    public EmployeeRepository(AppDbContext db) => _db = db;

    public IQueryable<EmployeeModel> GetAll() =>
        _db.Employees.AsNoTracking().ProjectToEmployeeModels();

    public async Task<EmployeeModel?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);
        return entity?.ToModel();
    }
}
