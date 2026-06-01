namespace CRM.Application.Models;

public class EmployeeModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string Role { get; set; } = string.Empty;
}
