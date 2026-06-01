namespace CRM.Domain.Entities;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int OwnerClientId { get; set; }

    // Navigation
    public Client? OwnerClient { get; set; }
    public ICollection<SupportTicket> SupportTickets { get; set; } = new List<SupportTicket>();
}
