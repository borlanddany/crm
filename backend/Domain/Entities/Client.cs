namespace CRM.Domain.Entities;

public class Client
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Company { get; set; }
    public int DepartmentId { get; set; }

    // Navigation
    public Department? Department { get; set; }
    public ICollection<Product> Products { get; set; } = new List<Product>();
    public ICollection<SupportTicket> SupportTickets { get; set; } = new List<SupportTicket>();
}
