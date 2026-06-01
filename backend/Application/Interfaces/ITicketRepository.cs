using CRM.Application.Models;
using CRM.Domain.Enums;

namespace CRM.Application.Interfaces;

public interface ITicketRepository
{
    IQueryable<SupportTicketModel> GetAll();
    Task<SupportTicketModel?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<SupportTicketModel> AddAsync(SupportTicketModel ticket, CancellationToken ct = default);
    Task UpdateStatusAsync(int id, TicketStatus status, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
}
