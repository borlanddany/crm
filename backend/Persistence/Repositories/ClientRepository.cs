using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using CRM.Application.Models;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.Common;

namespace CRM.Persistence.Repositories;

public class ClientRepository : IClientRepository
{
    private readonly AppDbContext _db;

    public ClientRepository(AppDbContext db) => _db = db;

    public IQueryable<ClientModel> GetAll() =>
        _db.Clients.AsNoTracking().ProjectToClientModels();

    public async Task<ClientModel?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.Clients.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        return entity?.ToModel();
    }

    public async Task<ClientModel> AddAsync(ClientModel client, CancellationToken ct = default)
    {
        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await _db.Database.OpenConnectionAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO clients ("Name", "Email", "Phone", "Company", "DepartmentId")
            VALUES (@name, @email, @phone, @company, @deptId)
            RETURNING "Id"
            """;
        AddParam(cmd, "name", client.Name);
        AddParam(cmd, "email", client.Email);
        AddParam(cmd, "phone", client.Phone);
        AddParam(cmd, "company", client.Company);
        AddParam(cmd, "deptId", client.DepartmentId);
        client.Id = (int)(await cmd.ExecuteScalarAsync(ct))!;
        return client;
    }

    public async Task UpdateAsync(ClientModel client, CancellationToken ct = default)
    {
        await _db.Clients
            .Where(c => c.Id == client.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.Name, client.Name)
                .SetProperty(c => c.Email, client.Email)
                .SetProperty(c => c.Phone, client.Phone)
                .SetProperty(c => c.Company, client.Company)
                .SetProperty(c => c.DepartmentId, client.DepartmentId),
                ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await _db.Clients
            .Where(c => c.Id == id)
            .ExecuteDeleteAsync(ct);
    }

    private static void AddParam(DbCommand cmd, string name, object? value)
    {
        var p = cmd.CreateParameter();
        p.ParameterName = name;
        p.Value = value ?? DBNull.Value;
        cmd.Parameters.Add(p);
    }
}
