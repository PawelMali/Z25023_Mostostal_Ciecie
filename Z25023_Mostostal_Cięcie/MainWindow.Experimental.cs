using System.Globalization;
using System.Reflection;
using System.Windows;
using Google.OrTools.Sat;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Experimental;

namespace Z25023_Mostostal_Cięcie;

public partial class MainWindow
{
    private async void RunFuzzTestButton_Click(object sender, RoutedEventArgs e)
    {
        var button = sender as System.Windows.Controls.Button;

        if (button != null)
            button.IsEnabled = false;

        try
        {
            var culture = CultureInfo.GetCultureInfo("pl-PL");

            var machineConfig = MachineConfig.Load() with
            {
                ShearMin = double.Parse(txtShearMin.Text, culture),
                ShearMax = double.Parse(txtShearMax.Text, culture),
                EnableSerration = chkEnableSerration.IsChecked == true
            };

            // Parametry wybranego trybu benchmarku.
            string benchmarkMode = cmbBenchmarkMode.SelectedValue as string ?? "Phase";

            bool arcCover = benchmarkMode == "ArcCover";
            bool hybrid = benchmarkMode == "Hybrid";
            bool phaseOnly = !arcCover && !hybrid && benchmarkMode != "Reference" && benchmarkMode != "ReferenceBalance";
            bool balanceFixedPhases = benchmarkMode is "FixedBalance" or "GlobalBalance" or "Unlimited";
            bool refineGlobalBalance = benchmarkMode is "GlobalBalance" or "Unlimited";
            bool unlimited = benchmarkMode == "Unlimited";
            bool balanceReference = benchmarkMode == "ReferenceBalance";


            string mode = machineConfig.EnableSerration ? "SER" : "STD";
            var startedAt = DateTimeOffset.Now;

            string reportPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), $"{benchmarkMode}Benchmark_{mode}_{startedAt:yyyyMMdd_HHmmss_fff}.csv");

            // Identyfikacja wersji aplikacji i środowiska.
            var assembly = typeof(OptimizationBenchmark).Assembly;

            var metadata = new
            {
                ReportSchemaVersion = arcCover ? 1 : 4,
                StartedAt = startedAt,
                BenchmarkMode = benchmarkMode,
                Mode = mode,
                PhaseOnly = phaseOnly,
                BalanceFixedPhases = balanceFixedPhases,
                RefineGlobalBalance = refineGlobalBalance,
                Unlimited = unlimited,
                BalanceReference = balanceReference,
                ApplicationVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
                BuildConfiguration = assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration,
                OrToolsVersion = typeof(CpSolver).Assembly.GetName().Version?.ToString(),
                RuntimeVersion = Environment.Version.ToString(),
                ProcessorCount = Environment.ProcessorCount,
                MachineConfig = machineConfig,
                Hybrid = hybrid
            };

            // Zapis pełnej konfiguracji uruchomienia benchmarku.
            System.IO.File.WriteAllText(reportPath + ".json", System.Text.Json.JsonSerializer.Serialize(metadata, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

            var benchmark = new OptimizationBenchmark(machineConfig);

            string summary = await System.Threading.Tasks.Task.Run(() => arcCover
                ? benchmark.RunArcCover(reportPath)
                : benchmark.Run(reportPath, phaseOnly: phaseOnly, balanceFixedPhases: balanceFixedPhases, refineGlobalBalance: refineGlobalBalance, unlimited: unlimited, balanceReference: balanceReference, hybrid: hybrid));

            MessageBox.Show(summary, "Benchmark optymalizatora");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Błąd benchmarku");
        }
        finally
        {
            if (button != null)
                button.IsEnabled = true;
        }
    }
}