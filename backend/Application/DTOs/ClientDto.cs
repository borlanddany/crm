using System.Diagnostics.CodeAnalysis;

namespace CRM.Application.DTOs;

[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
public class ClientDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Company { get; set; }
    public int DepartmentId { get; set; }
}
