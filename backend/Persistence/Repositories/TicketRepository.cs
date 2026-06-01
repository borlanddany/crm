using CRM.Application.Interfaces;
using CRM.Application.Mapping;
using CRM.Application.Models;
using CRM.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.Common;

namespace CRM.Persistence.Repositories;

public class TicketRepository : ITicketRepository
{
    private readonly AppDbContext _db;

    public TicketRepository(AppDbContext db) => _db = db;

    public IQueryable<SupportTicketModel> GetAll() =>
        _db.SupportTickets.AsNoTracking().ProjectToTicketModels();

    public async Task<SupportTicketModel?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await _db.SupportTickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
        return entity?.ToModel();
    }

    public async Task<SupportTicketModel> AddAsync(SupportTicketModel ticket, CancellationToken ct = default)
    {
        var conn = _db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
            await _db.Database.OpenConnectionAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO support_tickets ("ClientId", "ProductId", "Subject", "Description", "Status", "AssignedToEmployeeId")
            VALUES (@clientId, @productId, @subject, @description, @status, @empId)
            RETURNING "Id"
            """;
        AddParam(cmd, "clientId", ticket.ClientId);
        AddParam(cmd, "productId", ticket.ProductId);
        AddParam(cmd, "subject", ticket.Subject);
        AddParam(cmd, "description", ticket.Description);
        AddParam(cmd, "status", (int)ticket.Status);
        AddParam(cmd, "empId", ticket.AssignedToEmployeeId);
        ticket.Id = (int)(await cmd.ExecuteScalarAsync(ct))!;
        return ticket;
    }

    public async Task UpdateStatusAsync(int id, TicketStatus status, CancellationToken ct = default)
    {
        await _db.SupportTickets
            .Where(t => t.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, status), ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await _db.SupportTickets
            .Where(t => t.Id == id)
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
