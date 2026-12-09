using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.UI;
using Z25023_Mostostal_Cięcie.Core.Optimization;
using Google.OrTools.Sat;
using System.Reflection;

namespace Z25023_Mostostal_Cięcie
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            var culture = new CultureInfo("pl-PL");
            this.Language = System.Windows.Markup.XmlLanguage.GetLanguage("pl-PL");

            try
            {
                // Ładowanie fizycznych parametrów gilotyny z zewnętrznego pliku JSON
                var machineConfig = MachineConfig.Load();

                //Wpisanie domyślnych wartości do pól interfejsu (z użyciem przecinka)
                txtShearMin.Text = machineConfig.ShearMin.ToString("F2", culture);
                txtShearMax.Text = machineConfig.ShearMax.ToString("F2", culture);
            }
            catch
            {
                var machineConfig = new MachineConfig();
                txtShearMin.Text = machineConfig.ShearMin.ToString("F2", culture);
                txtShearMax.Text = machineConfig.ShearMax.ToString("F2", culture);
            }
        }

        // Nowy konstruktor przyjmujący parametry z zewnątrz (z projektu głównego)
        public MainWindow(double length, double pitch, double marginLeft, double marginRight, bool isSerration, int cuttingType) : this()
        {
            var culture = new CultureInfo("pl-PL");

            // Wypełniamy formularz (wymuszając InvariantCulture dla kropek w ułamkach)
            txtLength.Text = length.ToString(culture);
            txtMarginLeft.Text = marginLeft.ToString(culture);
            txtMarginRight.Text = marginRight.ToString(culture);

            chkEnableSerration.IsChecked = isSerration;

            //Przypisanie odebranego typu bezpośrednio do UI

            cmbCuttingType.SelectedIndex =
                (cuttingType == 1 || cuttingType == 3 || cuttingType == 4 || cuttingType == 5)
                ? 0
                : 1;


            // Zabezpieczenie (Best Practice): Szukamy podziałki w ComboBoxie. 
            // Jeśli PLC przyśle niestandardową (np. 15.5), dodamy ją dynamicznie, by nie wywalić aplikacji.
            string pitchStr = pitch.ToString(culture);
            bool pitchFound = false;
            foreach (ComboBoxItem item in cmbPitch.Items)
            {
                if (item.Content.ToString() == pitchStr)
                {
                    cmbPitch.SelectedItem = item;
                    pitchFound = true;
                    break;
                }
            }

            if (!pitchFound)
            {
                cmbPitch.Items.Add(new ComboBoxItem { Content = pitchStr, IsSelected = true });
            }

            // Automatyczny start symulacji DOPIERO gdy UI będzie w pełni narysowane.
            // Unikamy problemów z rysowaniem po Canvasie zanim ten zostanie wyliczony przez WPF.
            RoutedEventHandler onLoaded = null;
            onLoaded = (s, e) =>
            {
                this.Loaded -= onLoaded; // WAŻNE: Odpinamy event natychmiast po pierwszym uruchomieniu!
                RunSimulationButton_Click(this, new RoutedEventArgs());
            };
            this.Loaded += onLoaded;
        }

        private void RunSimulationButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 0. Bezpieczne odpięcie danych przed nową symulacją, aby zapobiec błędom WPF
                ResultsDataGrid.ItemsSource = null;
                LoopSequenceDataGrid.ItemsSource = null;
                VisualizationItemsControl.ItemsSource = null;
                VisualizationItemsControl.Items.Clear();
                CadVisualizer.DrawingCanvas.Children.Clear(); 

                // 1. Bezpieczne parsowanie parametrów wejściowych (wymuszamy kropkę jako separator dziesiętny)
                var culture = new CultureInfo("pl-PL");

                double length = double.Parse(txtLength.Text, culture);
                double marginLeft = double.Parse(txtMarginLeft.Text, culture);
                double marginRight = double.Parse(txtMarginRight.Text, culture);

                double shearMin = double.Parse(txtShearMin.Text, culture);
                double shearMax = double.Parse(txtShearMax.Text, culture);

                // Pobranie skoku (Pitch) z ComboBoxa
                var selectedPitchItem = (ComboBoxItem)cmbPitch.SelectedItem;
                double pitch = double.Parse(selectedPitchItem.Content.ToString()!, culture);

                // Pobranie wybranego typu cięcia z kontrolki ComboBox
                var selectedTypeItem = (ComboBoxItem)cmbCuttingType.SelectedItem;
                CuttingType cuttingType = selectedTypeItem.Tag.ToString() == "P" ? CuttingType.P : CuttingType.T;

                // 2. Inicjalizacja konfiguracji (Z uwzględnieniem trybu Progresywnego / Seratacji)
                // Pobranie stanu seratacji z nowego CheckBoxa na HMI
                bool isSerrationEnabled = chkEnableSerration.IsChecked ?? false;

                // 2. Inicjalizacja konfiguracji (Z uwzględnieniem CheckBoxa)
                var machineConfig = MachineConfig.Load() with
                {
                    ShearMin = shearMin,
                    ShearMax = shearMax,
                    EnableSerration = isSerrationEnabled
                };
                var detailConfig = new DetailConfig(length, marginLeft, marginRight, pitch, cuttingType);

                var logic = new ProductionLogic(machineConfig);

                int optimalChunks;
                double optimalKnifePosition = logic.CalculateOptimalKnifePosition(detailConfig, out optimalChunks);

                // Wywołujemy raz dla 4 detali, aby maszyna weszła w "Stan Ustalony" (Steady State)
                var allSteps = logic.GenerateProductionSteps(detailConfig, 4, optimalKnifePosition, optimalChunks, optimizePackages: true);

                int totalHoles = allSteps.Sum(s => System.Numerics.BitOperations.PopCount(s.PunchesMask));

                // ==========================================
                // DYNAMICZNE WYCIĄGANIE PĘTLI PLC (Rozpoznawanie wzorca)
                // ==========================================
                var cutIndices = new List<int>();
                for (int i = 0; i < allSteps.Count; i++)
                {
                    if (allSteps[i].IsCutActive) cutIndices.Add(i);
                }

                List<SimulationStep> steadyStateSteps = null;

                // Szukamy idealnego cyklu między 2 a 3 odcięciem płaskownika
                if (cutIndices.Count >= 3)
                {
                    int startIndex = cutIndices[1] + 1; // Start tuż po 2 cięciu
                    int endIndex = cutIndices[2];       // Koniec na 3 cięciu
                    steadyStateSteps = allSteps.GetRange(startIndex, endIndex - startIndex + 1);
                }
                else if (cutIndices.Count == 2)
                {
                    int startIndex = cutIndices[0] + 1;
                    int endIndex = cutIndices[1];
                    steadyStateSteps = allSteps.GetRange(startIndex, endIndex - startIndex + 1);
                }

                // Tymczasowa diagnostyka geometrii produkcyjnej.
                if (steadyStateSteps != null)
                {
                    var validator = new ProductionValidator(machineConfig);

                    var validationErrors = validator.ValidatePeriod(
                        detailConfig,
                        steadyStateSteps);

                    System.Diagnostics.Debug.WriteLine(
                        "===== WALIDACJA GEOMETRII =====");

                    System.Diagnostics.Debug.WriteLine(
                        $"Liczba taktów: {steadyStateSteps.Count}");

                    System.Diagnostics.Debug.WriteLine(
                        $"Liczba uderzeń: {steadyStateSteps.Sum(s =>
                            System.Numerics.BitOperations.PopCount(s.PunchesMask))}");

                    System.Diagnostics.Debug.WriteLine(
                        $"Wymagane operacje: " +
                        $"{logic.BuildRequiredOperations(detailConfig).Count}");

                    System.Diagnostics.Debug.WriteLine(
                        $"Liczba błędów: {validationErrors.Count}");

                    foreach (var error in validationErrors)
                    {
                        System.Diagnostics.Debug.WriteLine(error);
                    }

                    System.Diagnostics.Debug.WriteLine(
                        validationErrors.Count == 0
                            ? "GEOMETRIA OK"
                            : "BŁĄD GEOMETRII");

                    System.Diagnostics.Debug.WriteLine(
                        "==============================");

                    var displacementErrors = validator.ValidateDisplacements(detailConfig, steadyStateSteps);

                    System.Diagnostics.Debug.WriteLine(
                        "===== WALIDACJA PRZESUWÓW =====");

                    System.Diagnostics.Debug.WriteLine(
                        $"Suma przesuwów: " +
                        $"{steadyStateSteps.Sum(s => s.StepDisplacement):F2} mm");

                    System.Diagnostics.Debug.WriteLine(
                        $"Oczekiwana suma: " +
                        $"{detailConfig.Length + machineConfig.BladeWidth:F2} mm");

                    System.Diagnostics.Debug.WriteLine(
                        $"Najmniejszy przesuw: " +
                        $"{steadyStateSteps.Min(s => s.StepDisplacement):F2} mm");

                    System.Diagnostics.Debug.WriteLine(
                        $"Największy przesuw: " +
                        $"{steadyStateSteps.Max(s => s.StepDisplacement):F2} mm");

                    System.Diagnostics.Debug.WriteLine(
                        $"Liczba błędów: {displacementErrors.Count}");

                    foreach (var error in displacementErrors)
                    {
                        System.Diagnostics.Debug.WriteLine(error);
                    }

                    System.Diagnostics.Debug.WriteLine(
                        displacementErrors.Count == 0
                            ? "PRZESUWY OK"
                            : "BŁĄD PRZESUWÓW");

                    System.Diagnostics.Debug.WriteLine(
                        "==============================");


                    var knifeErrors = validator.ValidateKnife(detailConfig, steadyStateSteps);

                    System.Diagnostics.Debug.WriteLine(
                        "===== WALIDACJA GILOTYNY =====");

                    System.Diagnostics.Debug.WriteLine(
                        $"Pozycja gilotyny: " +
                        $"{steadyStateSteps[0].CutTargetX:F2} mm");

                    System.Diagnostics.Debug.WriteLine(
                        $"Zakres gilotyny: " +
                        $"{machineConfig.ShearMin:F2} - " +
                        $"{machineConfig.ShearMax:F2} mm");

                    System.Diagnostics.Debug.WriteLine(
                        $"Liczba cięć: " +
                        $"{steadyStateSteps.Count(s => s.IsCutActive)}");

                    System.Diagnostics.Debug.WriteLine(
                        $"Liczba błędów: {knifeErrors.Count}");

                    foreach (var error in knifeErrors)
                    {
                        System.Diagnostics.Debug.WriteLine(error);
                    }

                    System.Diagnostics.Debug.WriteLine(
                        knifeErrors.Count == 0
                            ? "GILOTYNA OK"
                            : "BŁĄD GILOTYNY");

                    System.Diagnostics.Debug.WriteLine(
                        "==============================");


                }
                else
                {
                    System.Diagnostics.Debug.WriteLine(
                        "WALIDACJA NIEMOŻLIWA: brak pełnego okresu produkcyjnego.");
                }

                // Generowanie widoku dla Zgeneralizowanej Pętli
                if (steadyStateSteps != null)
                {
                    var loopSequence = new List<GeneralizedStep>();
                    for (int j = 0; j < steadyStateSteps.Count; j++)
                    {
                        var step = steadyStateSteps[j];
                        double stdDisp = step.StepDisplacement;
                        double startDisp = (j == 0) ? 0.0 : stdDisp;

                        loopSequence.Add(new GeneralizedStep(
                            LoopIndex: j + 1,
                            StandardDisplacement: stdDisp,
                            StartupDisplacement: startDisp,
                            IsCutActive: step.IsCutActive,
                            PunchesMask: step.PunchesMask,
                            CutTargetX: step.CutTargetX,
                            Info: step.Info
                        ));
                    }
                    LoopSequenceDataGrid.ItemsSource = loopSequence;
                }

                // 4. Aktualizacja interfejsu użytkownika (UI)
                ResultsDataGrid.ItemsSource = allSteps;

                uint serrationZoneMask = logic.GetSerrationZoneMask();

                // Analizujemy stan ustalony, a jeśli nie został znaleziony,
                // wszystkie kroki wygenerowanej symulacji.
                var analyzedSteps = steadyStateSteps ?? allSteps;

                int standardOnlyCycles = analyzedSteps.Count(s =>
                    (s.PunchesMask & ~serrationZoneMask) != 0 &&
                    (s.PunchesMask & serrationZoneMask) == 0);

                int serrationOnlyCycles = analyzedSteps.Count(s =>
                    (s.PunchesMask & serrationZoneMask) != 0 &&
                    (s.PunchesMask & ~serrationZoneMask) == 0);

                int combinedCycles = analyzedSteps.Count(s =>
                    (s.PunchesMask & serrationZoneMask) != 0 &&
                    (s.PunchesMask & ~serrationZoneMask) != 0);

                double estimatedSavedTime =
                    combinedCycles * machineConfig.CycleTimeSeconds;

                string analysisScope = steadyStateSteps != null
                    ? "Pętla produkcyjna"
                    : "Cała symulacja";

                SummaryTextBlock.Text =
                    $"Symulacja zakończona sukcesem. " +
                    $"Przetworzono 4 płaskowniki.\n" +
                    $"Łączna liczba otworów (stępli): {totalHoles}\n" +
                    $"{analysisScope}: {analyzedSteps.Count} taktów | " +
                    $"Wykrawanie: {standardOnlyCycles} | " +
                    $"Seratacja: {serrationOnlyCycles} | " +
                    $"Wspólne: {combinedCycles}\n" +
                    $"Szacowana oszczędność czasu: {estimatedSavedTime:F2} s";

                // Rysowanie kolejnych kroków
                foreach (var step in allSteps)
                {
                    var stepControl = new StepVisualizerControl();
                    stepControl.RenderStep(step, allSteps, machineConfig, detailConfig);

                    stepControl.BindZoom(ZoomSlider);
                    VisualizationItemsControl.Items.Add(stepControl);
                }


                // ==========================================
                // 5. RYSOWANIE ZWYMIAROWANEGO DETALU (CAD)
                // ==========================================

                // Wyliczamy czyste współrzędne dla pojedynczego detalu używając naszej zaufanej matematyki
                List<double> stdHoles = logic.CalculateHolePositions(detailConfig);
                List<double> serrHoles = new List<double>();

                if (machineConfig.EnableSerration)
                {
                    serrHoles = logic.CalculateSerrationPositions(detailConfig, stdHoles);
                }

                // Inteligentne określenie liczby kroków dla JEDNEGO detalu
                // Wykorzystujemy wielkość zgeneralizowanej pętli ustalonej. 
                // Jeśli jej brak, dzielimy całkowitą liczbę kroków przez liczbę zasymulowanych sztuk (4).
                int stepsPerDetail = steadyStateSteps != null ? steadyStateSteps.Count : (allSteps.Count / 4);

                // Przekazujemy to do kontrolki umieszczonej w nowej zakładce
                CadVisualizer.RenderCAD(detailConfig, machineConfig, stdHoles, serrHoles, stepsPerDetail);

            }
            catch (FormatException)
            {
                MessageBox.Show("Błąd formatu danych. Upewnij się, że używasz wartości liczbowych (np. z przecinkiem dziesiętnym).",
                                "Błąd Walidacji", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Wystąpił nieoczekiwany błąd podczas symulacji:\n{ex.Message}",
                                "Błąd Krytyczny", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RunLegacyFuzzTestButton_Click(object sender, RoutedEventArgs e)
        {
            var errors = new List<string>();
            double[] testPitches = { 11.1, 22.2, 33.3, 44.4, 55.5, 66.6, 77.7, 88.8, 99.9 };

            // Pobieramy marginesy z interfejsu (lub ustawiamy na sztywno)
            double marginL = 29.55;
            double marginR = 29.55;

            var culture = CultureInfo.GetCultureInfo("pl-PL");

            if (!double.TryParse(txtShearMin.Text, culture, out double shearMin) || !double.TryParse(txtShearMax.Text, culture, out double shearMax))
            {
                MessageBox.Show("Nieprawidłowy zakres gilotyny.");
                return;
            }

            var machineConfig = MachineConfig.Load() with
            {
                ShearMin = shearMin,
                ShearMax = shearMax,
                EnableSerration = true
            };
            var logic = new ProductionLogic(machineConfig);

            int counter = 0;

            // Skanujemy długości detalów co 1 mm (np. od 1000 do 1200)
            for (int len = 300; len <= 2500; len++)
            {
                foreach (var pitch in testPitches)
                {
                    try
                    {
                        var detailConfig = new DetailConfig(len, marginL, marginR, pitch, CuttingType.P);

                        int optimalChunks;
                        double knifePos = logic.CalculateOptimalKnifePosition(detailConfig, out optimalChunks);
                        counter++;
                        // Symulujemy pełną produkcję 4 sztuk
                        var steps = logic.GenerateProductionSteps(detailConfig, 4, knifePos, optimalChunks);

                        // Prosta walidacja: czy w ogóle cokolwiek wygenerowano?
                        if (steps == null || steps.Count == 0)
                        {
                            throw new Exception("Zwrócono 0 kroków!");
                        }
                    }
                    catch (Exception ex)
                    {
                        // Złapaliśmy crash! Zapisujemy sprawcę
                        errors.Add($"Długość: {len} mm, Skok: {pitch} -> {ex.Message}");
                    }
                }
            }

            // Podsumowanie testu
            if (errors.Count > 0)
            {
                // Wyświetlamy max 15 pierwszych błędów, żeby nie zablokować okienka
                string errorReport = string.Join("\n", errors.Take(15));
                if (errors.Count > 15) errorReport += $"\n...i {errors.Count - 15} więcej.";

                MessageBox.Show($"ZNALEZIONO BŁĘDY ({errors.Count}):\n\n{errorReport}",
                                "Raport ze Skanera", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else
            {
                MessageBox.Show($"Skaner zakończył pracę. Brak błędów!\nPrzetestowano {counter} kombinacji.",
                                "Raport ze Skanera", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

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

        protected override void OnClosed(EventArgs e)
        {
            // 1. Zrywamy Data Bindingi - zwalniamy pamięć tabel
            ResultsDataGrid.ItemsSource = null;
            LoopSequenceDataGrid.ItemsSource = null;

            // 2. Brutalnie czyścimy tysiące wygenerowanych wektorów WPF
            VisualizationItemsControl.ItemsSource = null;
            VisualizationItemsControl.Items.Clear(); // Niszczy wszystkie StepVisualizerControl

            // Czyszczenie głównego rysunku CAD detalu
            if (CadVisualizer?.DrawingCanvas != null)
            {
                CadVisualizer.DrawingCanvas.Children.Clear();
            }

            // Wywołujemy standardowe zamknięcie WPF
            base.OnClosed(e);

            // 3. Agresywne wymuszenie odśmiecenia (GC)
            // W normalnych apkach tego unikamy, ale w systemach inżynieryjnych / HMI 
            // z tak ogromną ilością wektorów to jedyny sposób na "płaski" wykres użycia RAM-u.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }
}