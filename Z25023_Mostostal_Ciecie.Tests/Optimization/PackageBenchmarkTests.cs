using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class PackageBenchmarkTests
{
    [Fact]
    public void RunPackageBenchmarks()
    {
        RunBenchmark(false);
        RunBenchmark(true);
    }

    private static void RunBenchmark(bool enableSerration)
    {
        var machine = new MachineConfig
        {
            EnableSerration = enableSerration
        };

        string mode = enableSerration ? "SER" : "STD";
        var startedAt = DateTimeOffset.Now;

        string reportPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            $"PackageBenchmark_{mode}_{startedAt:yyyyMMdd_HHmmss_fff}.csv");

        var assembly = typeof(OptimizationBenchmark).Assembly;
        string? configuration = assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration;

        Assert.Equal("Release", configuration);

        // Zapis konfiguracji i środowiska benchmarku.
        var metadata = new
        {
            ReportSchemaVersion = 2,
            StartedAt = startedAt,
            BenchmarkMode = "Packages",
            Mode = mode,
            OptimizePackages = true,
            ApplicationVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
            BuildConfiguration = configuration,
            RuntimeVersion = Environment.Version.ToString(),
            ProcessorCount = Environment.ProcessorCount,
            MachineConfig = machine
        };

        File.WriteAllText(reportPath + ".json", JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }));

        var benchmark = new OptimizationBenchmark(machine);
        string summary = benchmark.RunBaseline(reportPath, optimizePackages: true);

        Debug.WriteLine(summary);

        Assert.True(File.Exists(reportPath));
    }
}