using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.NoEmit;
using CRM.Benchmarks.Benchmarks;

namespace CRM.Benchmarks;

public class BenchmarkSmokeTests
{
    // Job.Dry: 1 warmup + 1 target iteration, in-process — seconds instead of minutes.
    private static readonly IConfig SmokeConfig = ManualConfig.CreateEmpty()
        .WithOptions(ConfigOptions.DisableOptimizationsValidator)
        .AddLogger(ConsoleLogger.Default)
        .AddColumnProvider(DefaultColumnProviders.Instance)
        .AddJob(Job.Dry.WithToolchain(InProcessNoEmitToolchain.Instance));

    [Test] public void MappingBenchmarks_Smoke()       => BenchmarkRunner.Run<MappingBenchmarks>(SmokeConfig);
    [Test] public void ProjectionBenchmarks_Smoke()    => BenchmarkRunner.Run<ProjectionBenchmarks>(SmokeConfig);
    [Test] public void SerializationBenchmarks_Smoke() => BenchmarkRunner.Run<SerializationBenchmarks>(SmokeConfig);
    [Test] public void PermissionBenchmarks_Smoke()    => BenchmarkRunner.Run<PermissionBenchmarks>(SmokeConfig);
    [Test] public void RepositoryBenchmarks_Smoke()    => BenchmarkRunner.Run<RepositoryBenchmarks>(SmokeConfig);
}
