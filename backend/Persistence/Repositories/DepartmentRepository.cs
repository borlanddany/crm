using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using CRM.Application.Models;
using Microsoft.EntityFrameworkCore;

namespace CRM.Persistence.Repositories;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly AppDbContext _db;

    public DepartmentRepository(AppDbContext db) => _db = db;

    public IQueryable<DepartmentModel> GetAll() =>
        _db.Departments.AsNoTracking().ProjectToDepartmentModels();

    public async Task<DepartmentModel?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct);
        return entity?.ToModel();
    }
}
