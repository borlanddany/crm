using CRM.Application.Models;

namespace CRM.Application.Interfaces;

public interface IProductRepository
{
    IQueryable<ProductModel> GetAll();
    Task<ProductModel?> GetByIdAsync(int id, CancellationToken ct = default);
}
