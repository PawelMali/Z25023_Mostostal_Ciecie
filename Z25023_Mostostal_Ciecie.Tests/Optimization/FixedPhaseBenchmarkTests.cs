using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Google.OrTools.Sat;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class FixedPhaseBenchmarkTests
{
    [Fact(Skip = "Benchmark wydajnościowy uruchamiany ręcznie w konfiguracji Release.")]
    public void RunFixedPhaseBenchmarks()
    {
        RunBenchmark(false, double.PositiveInfinity);
        RunBenchmark(true, double.PositiveInfinity);

        RunBenchmark(false, 0.1);
        RunBenchmark(true, 0.1);
    }

    private static void RunBenchmark(bool enableSerration, double maxSeconds)
    {
        var machine = new MachineConfig
        {
            EnableSerration = enableSerration
        };

        string mode = enableSerration ? "SER" : "STD";
        string budget = double.IsPositiveInfinity(maxSeconds) ? "Unlimited" : "100ms";

        var startedAt = DateTimeOffset.Now;

        string reportPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            $"FixedPhaseBenchmark_{mode}_{budget}_{startedAt:yyyyMMdd_HHmmss_fff}.csv");

        var assembly = typeof(OptimizationBenchmark).Assembly;

        string? configuration = assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration;

        Assert.Equal("Release", configuration);

        // Zapis konfiguracji i środowiska benchmarku.
        var metadata = new
        {
            ReportSchemaVersion = 1,
            StartedAt = startedAt,
            BenchmarkMode = "FixedPhaseComparison",
            Mode = mode,
            Budget = budget,
            MaxSeconds = double.IsPositiveInfinity(maxSeconds) ? (double?)null : maxSeconds,
            CpSatWorkers = 1,
            ApplicationVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
            BuildConfiguration = configuration,
            OrToolsVersion = typeof(CpSolver).Assembly.GetName().Version?.ToString(),
            RuntimeVersion = Environment.Version.ToString(),
            ProcessorCount = Environment.ProcessorCount,
            MachineConfig = machine
        };

        File.WriteAllText(reportPath + ".json", JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }));

        // Uruchomienie benchmarku porównawczego.
        var benchmark = new OptimizationBenchmark(machine);
        string summary = benchmark.RunFixedPhaseComparison(reportPath, maxSeconds);

        Debug.WriteLine(summary);

        Assert.True(File.Exists(reportPath));
    }
}