using System.Diagnostics.CodeAnalysis;

namespace CRM.Application.DTOs;

[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int OwnerClientId { get; set; }
}
