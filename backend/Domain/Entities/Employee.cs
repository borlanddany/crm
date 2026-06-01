namespace CRM.Domain.Entities;

public class Employee
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string Role { get; set; } = string.Empty;

    // Navigation
    public Department? Department { get; set; }
    public ICollection<SupportTicket> AssignedTickets { get; set; } = new List<SupportTicket>();
}
