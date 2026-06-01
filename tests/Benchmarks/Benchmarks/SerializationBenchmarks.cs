using System.Text.Json;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using CRM.Infrastructure.Json;

namespace CRM.Benchmarks.Benchmarks;

/// <summary>
/// Compares STJ source-generated serialization (AOT-safe, no reflection) against
/// the default reflection-based path for <c>List&lt;string&gt;</c> permission lists.
/// </summary>
[MemoryDiagnoser]
[RankColumn]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class SerializationBenchmarks
{
    private List<string> _permissions = null!;
    private string _json = null!;

    [GlobalSetup]
    public void Setup()
    {
        _permissions =
        [
            "perm:clients.read", "perm:clients.write",
            "perm:tickets.manage", "perm:tickets.read",
            "perm:employees.view", "perm:products.read",
        ];
        _json = JsonSerializer.Serialize(_permissions, CrmJsonContext.Default.ListString);
    }

    [Benchmark(Baseline = true)]
    public string Serialize_Reflection()
        => JsonSerializer.Serialize(_permissions);

    [Benchmark]
    public string Serialize_SourceGen()
        => JsonSerializer.Serialize(_permissions, CrmJsonContext.Default.ListString);

    [Benchmark]
    public List<string>? Deserialize_Reflection()
        => JsonSerializer.Deserialize<List<string>>(_json);

    [Benchmark]
    public List<string>? Deserialize_SourceGen()
        => JsonSerializer.Deserialize(_json, CrmJsonContext.Default.ListString);
}
