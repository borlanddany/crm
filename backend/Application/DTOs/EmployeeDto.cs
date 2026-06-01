using System.Diagnostics.CodeAnalysis;

namespace CRM.Application.DTOs;

[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
public class EmployeeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string Role { get; set; } = string.Empty;
}
