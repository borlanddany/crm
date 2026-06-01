using CRM.Domain.Enums;

namespace CRM.Application.Models;

public class SupportTicketModel
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int? ProductId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketStatus Status { get; set; }
    public int? AssignedToEmployeeId { get; set; }
}
