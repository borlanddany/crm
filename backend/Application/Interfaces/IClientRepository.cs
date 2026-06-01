using CRM.Application.Models;

namespace CRM.Application.Interfaces;

public interface IClientRepository
{
    IQueryable<ClientModel> GetAll();
    Task<ClientModel?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ClientModel> AddAsync(ClientModel client, CancellationToken ct = default);
    Task UpdateAsync(ClientModel client, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
