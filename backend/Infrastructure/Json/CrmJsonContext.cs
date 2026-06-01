using System.Text.Json.Serialization;

namespace CRM.Infrastructure.Json;

[JsonSerializable(typeof(List<string>))]
[JsonSourceGenerationOptions(WriteIndented = false)]
public partial class CrmJsonContext : JsonSerializerContext { }
