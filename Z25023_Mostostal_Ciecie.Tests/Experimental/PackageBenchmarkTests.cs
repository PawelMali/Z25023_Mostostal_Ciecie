using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Experimental;

namespace Z25023_Mostostal_Ciecie.Tests.Experimental;

public class PackageBenchmarkTests
{
    [Fact]
    public void RunPackageBenchmarks()
    {
        RunBenchmark(false);
        RunBenchmark(true);
    }

    [Fact]
    public void RunPhasePackageBenchmarks()
    {
        foreach (var layout in Enum.GetValues<SerrationModuleLayout>())
        {
            foreach (var mode in Enum.GetValues<PhaseBalanceMode>())
                RunBenchmark(true, layout, mode);
        }
    }


    private static void RunBenchmark(bool enableSerration, SerrationModuleLayout layout = SerrationModuleLayout.SerSerStdStd, PhaseBalanceMode? phaseBalanceMode = null)
    {
        var machine = new MachineConfig
        {
            EnableSerration = enableSerration,
            ToolLayout = layout
        };

        string mode = enableSerration ? "SER" : "STD";
        string benchmarkMode = phaseBalanceMode.HasValue ? "PhasePackages" : "Packages";

        var startedAt = DateTimeOffset.Now;

        string fileName = phaseBalanceMode.HasValue
            ? $"PhasePackageBenchmark_{mode}_L{(int)layout}_{phaseBalanceMode}_{startedAt:yyyyMMdd_HHmmss_fff}.csv"
            : $"PackageBenchmark_{mode}_{startedAt:yyyyMMdd_HHmmss_fff}.csv";

        string reportPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), fileName);

        var assembly = typeof(OptimizationBenchmark).Assembly;
        string? configuration = assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration;

        Assert.Equal("Release", configuration);

        var metadata = new
        {
            ReportSchemaVersion = 3,
            ForceModel = "UnitPunchForce",
            IncludeKnifeForce = false,
            StartedAt = startedAt,
            BenchmarkMode = benchmarkMode,
            Mode = mode,
            PhaseBalanceMode = phaseBalanceMode?.ToString(),
            OptimizePackages = !phaseBalanceMode.HasValue,
            ApplicationVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
            BuildConfiguration = configuration,
            RuntimeVersion = Environment.Version.ToString(),
            ProcessorCount = Environment.ProcessorCount,
            MachineConfig = machine
        };

        File.WriteAllText(reportPath + ".json", JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }));

        var benchmark = new OptimizationBenchmark(machine);
        string summary = benchmark.RunBaseline(reportPath, optimizePackages: true, phaseBalanceMode: phaseBalanceMode);

        Debug.WriteLine(summary);

        Assert.True(File.Exists(reportPath));

        // Sprawdzenie rzeczywistych wyników benchmarku.
        var rows = File.ReadAllLines(reportPath).Skip(1).ToArray();

        Assert.Equal(109, rows.Length);
        Assert.All(rows, row => Assert.Equal("\"OK\"", row.Split(';')[18]));
    }
}