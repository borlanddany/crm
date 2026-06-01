using System.Diagnostics.CodeAnalysis;

namespace CRM.Application.DTOs;

[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
public class DepartmentDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
