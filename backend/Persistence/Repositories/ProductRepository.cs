using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using CRM.Application.Models;
using Microsoft.EntityFrameworkCore;

namespace CRM.Persistence.Repositories;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _db;

    public ProductRepository(AppDbContext db) => _db = db;

    public IQueryable<ProductModel> GetAll() =>
        _db.Products.AsNoTracking().ProjectToProductModels();

    public async Task<ProductModel?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        return entity?.ToModel();
    }
}
