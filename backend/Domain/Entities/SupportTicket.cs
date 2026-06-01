using CRM.Domain.Enums;

namespace CRM.Domain.Entities;

public class SupportTicket
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public int? ProductId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public int? AssignedToEmployeeId { get; set; }

    // Navigation
    public Client? Client { get; set; }
    public Product? Product { get; set; }
    public Employee? AssignedToEmployee { get; set; }
}
