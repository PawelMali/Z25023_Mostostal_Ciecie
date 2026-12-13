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
                LoadVisualizer.Clear();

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

                if (ShouldUsePhasePackagePlanner(machineConfig))
                {
                    RunPhasePackagePreview(machineConfig, detailConfig);
                    return;
                }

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

                    var errors = validationErrors.Concat(displacementErrors).Concat(knifeErrors).ToList();

                    if (errors.Count > 0)
                        throw new InvalidOperationException("Niepoprawny harmonogram produkcyjny:\n" + string.Join("\n", errors));
                }
                else
                {
                    throw new InvalidOperationException("Nie znaleziono pełnego okresu produkcyjnego.");
                }

                LoadVisualizer.RenderPeriod(steadyStateSteps, machineConfig);

                // Generowanie widoku dla Zgeneralizowanej Pętli
                RenderLoopSequence(steadyStateSteps);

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

                // Rekonstrukcja wizualizacji z materiałem rozruchowym.
                var planner = new PhasePackagePlanner(machineConfig);
                var visualizationSteps = planner.ExpandPeriod(detailConfig, steadyStateSteps, 4, out int startupDetailCount);

                foreach (var step in visualizationSteps)
                {
                    var stepControl = new StepVisualizerControl();
                    stepControl.RenderStep(step, visualizationSteps, machineConfig, detailConfig, startupDetailCount);
                    stepControl.BindZoom(ZoomSlider);

                    VisualizationItemsControl.Items.Add(stepControl);
                }

                SummaryTextBlock.Text =
                    $"Symulacja zakończona sukcesem. " +
                    $"Przetworzono 4 płaskowniki.\n" +
                    $"Łączna liczba otworów (stępli): {totalHoles}\n" +
                    $"{analysisScope}: {analyzedSteps.Count} taktów | " +
                    $"Wykrawanie: {standardOnlyCycles} | " +
                    $"Seratacja: {serrationOnlyCycles} | " +
                    $"Rozruchowe: {startupDetailCount} | " +
                    $"Wspólne: {combinedCycles}\n" +
                    $"Szacowana oszczędność czasu: {estimatedSavedTime:F2} s";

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

        private async void RunLegacyFuzzTestButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button != null)
                button.IsEnabled = false;

            try
            {
                var culture = CultureInfo.GetCultureInfo("pl-PL");

                var machine = MachineConfig.Load() with
                {
                    ShearMin = double.Parse(txtShearMin.Text, culture),
                    ShearMax = double.Parse(txtShearMax.Text, culture),
                    EnableSerration = chkEnableSerration.IsChecked == true
                };

                double marginL = double.Parse(txtMarginLeft.Text, culture);
                double marginR = double.Parse(txtMarginRight.Text, culture);

                var cuttingType = ((ComboBoxItem)cmbCuttingType.SelectedItem).Tag.ToString() == "P" ? CuttingType.P : CuttingType.T;
                var balanceMode = Enum.Parse<PhaseBalanceMode>(((ComboBoxItem)cmbPhaseBalanceMode.SelectedItem).Tag.ToString()!);

                bool useV3 = ShouldUsePhasePackagePlanner(machine);
                bool useBalanced = machine.EnableSerration && cmbSerrationGenerator.SelectedValue as string == "Balanced";

                var lengths = useBalanced
                    ? Enumerable.Range(0, 89).Select(i => 300.0 + 25 * i)
                        .Concat(new double[] { 993, 994, 1104, 1193, 1492.5 }).Distinct().OrderBy(x => x).ToArray()
                    : Enumerable.Range(300, 2201).Select(i => (double)i).ToArray();

                var errors = new List<string>();

                int counter = 0;
                int validPeriods = 0;
                int missingPeak = 0;
                int missingGuarded = 0;

                var watch = System.Diagnostics.Stopwatch.StartNew();

                await System.Threading.Tasks.Task.Run(() =>
                {
                    var logic = new ProductionLogic(machine);
                    var planner = new PhasePackagePlanner(machine);
                    var balancedPlanner = new BalancedPhasePlanner(machine);
                    var validator = new ProductionValidator(machine);

                    foreach (double len in lengths)
                    {
                        for (int p = 1; p <= 9; p++)
                        {
                            counter++;
                            double pitch = Math.Round(p * 11.1, 2);

                            try
                            {
                                var detail = new DetailConfig(len, marginL, marginR, pitch, cuttingType);

                                if (useBalanced)
                                {
                                    var candidates = balancedPlanner.GenerateCandidates(detail, 3);

                                    if (candidates.Count != 4)
                                        throw new InvalidOperationException("Niepoprawna liczba budżetów taktów.");

                                    int k0 = candidates[0].Cycles;

                                    for (int i = 0; i < candidates.Count; i++)
                                    {
                                        var candidate = candidates[i];

                                        if (candidate.Cycles != k0 + i)
                                            throw new InvalidOperationException("Niepoprawny budżet taktów.");

                                        CheckCandidate("Peak", candidate.Peak, candidate.Cycles, i);
                                        CheckCandidate("Guarded", candidate.Guarded, candidate.Cycles, i);
                                    }
                                }
                                else
                                {
                                    List<SimulationStep> steps;

                                    if (useV3)
                                    {
                                        steps = planner.GeneratePeriod(detail, balanceMode);
                                    }
                                    else
                                    {
                                        double knife = logic.CalculateOptimalKnifePosition(detail, out int chunks);
                                        var allSteps = logic.GenerateProductionSteps(detail, 4, knife, chunks, optimizePackages: true);

                                        var cuts = Enumerable.Range(0, allSteps.Count).Where(i => allSteps[i].IsCutActive).ToArray();

                                        if (cuts.Length < 2)
                                            throw new InvalidOperationException("Brak pełnego okresu.");

                                        int start = cuts.Length >= 3 ? cuts[1] + 1 : cuts[0] + 1;
                                        int end = cuts.Length >= 3 ? cuts[2] : cuts[1];

                                        steps = allSteps.GetRange(start, end - start + 1);
                                    }

                                    ValidateSteps(detail, steps);
                                }

                                void CheckCandidate(string mode, List<SimulationStep>? steps, int expectedCycles, int extra)
                                {
                                    if (steps == null)
                                    {
                                        if (extra == 0)
                                            throw new InvalidOperationException($"Brak bazowego okresu {mode}.");

                                        if (mode == "Peak")
                                            missingPeak++;
                                        else
                                            missingGuarded++;

                                        return;
                                    }

                                    if (steps.Count != expectedCycles)
                                        throw new InvalidOperationException($"{mode} K+{extra}: niepoprawna liczba taktów.");

                                    try
                                    {
                                        ValidateSteps(detail, steps);
                                    }
                                    catch (Exception ex)
                                    {
                                        throw new InvalidOperationException($"{mode} K+{extra}: {ex.Message}");
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                errors.Add($"L={len}, P={pitch:F1}: {ex.Message}");
                            }
                        }

                        System.Diagnostics.Debug.WriteLine($"Fuzz: {counter}/{lengths.Length * 9}, błędy: {errors.Count}");
                    }

                    void ValidateSteps(DetailConfig detail, IReadOnlyList<SimulationStep> steps)
                    {
                        var validationErrors = validator.ValidatePeriod(detail, steps)
                            .Concat(validator.ValidateDisplacements(detail, steps))
                            .Concat(validator.ValidateKnife(detail, steps)).ToList();

                        if (steps.Count == 0 || !steps[^1].IsCutActive || steps.Count(s => s.IsCutActive) != 1)
                            validationErrors.Add("Niepoprawna synchronizacja cięcia.");

                        if (validationErrors.Count > 0)
                            throw new InvalidOperationException(string.Join(" | ", validationErrors));

                        validPeriods++;
                    }
                });

                watch.Stop();

                string generator = useBalanced ? "Balanced / Peak + Guarded / K...K+3"
                    : useV3 ? $"V3 / {balanceMode}" : "Pakietowy";

                string report =
                    $"Generator: {generator}\n" +
                    $"Układ: {(int)machine.ToolLayout}\n" +
                    $"Seratacja: {machine.EnableSerration}\n" +
                    $"Typ: {cuttingType}\n" +
                    $"Przetestowano geometrii: {counter}\n" +
                    $"Poprawne geometrie: {counter - errors.Count}\n" +
                    $"Poprawne harmonogramy: {validPeriods}\n" +
                    $"Błędy: {errors.Count}\n";

                if (useBalanced)
                {
                    report +=
                        $"Brak wariantu Peak: {missingPeak}\n" +
                        $"Brak wariantu Guarded: {missingGuarded}\n";
                }

                report += $"Czas: {watch.Elapsed.TotalSeconds:F2} s";

                if (errors.Count > 0)
                {
                    report += "\n\n" + string.Join("\n", errors.Take(15));

                    if (errors.Count > 15)
                        report += $"\n... i {errors.Count - 15} więcej.";
                }

                MessageBox.Show(report, "Raport ze skanera", MessageBoxButton.OK,
                    errors.Count == 0 ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Błąd skanera");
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

            LoadVisualizer.Clear();

            // Wywołujemy standardowe zamknięcie WPF
            base.OnClosed(e);

            // 3. Agresywne wymuszenie odśmiecenia (GC)
            // W normalnych apkach tego unikamy, ale w systemach inżynieryjnych / HMI 
            // z tak ogromną ilością wektorów to jedyny sposób na "płaski" wykres użycia RAM-u.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        private void RunPhasePackagePreview(MachineConfig machine, DetailConfig detail)
        {
            var planner = new PhasePackagePlanner(machine);
            var watch = System.Diagnostics.Stopwatch.StartNew();

            List<SimulationStep> steps;
            string generator;

            if (cmbSerrationGenerator.SelectedValue as string == "Balanced")
            {
                string mode = (string)cmbBalancedMode.SelectedValue;
                var balancedPlanner = new BalancedPhasePlanner(machine);

                if (mode == "AutoTarget")
                {
                    var culture = CultureInfo.GetCultureInfo("pl-PL");
                    double target = double.Parse(txtTargetMaxMoment.Text, culture);

                    if (!double.IsFinite(target) || target < 0)
                        throw new ArgumentException("Niepoprawna wartość docelowego momentu.");

                    long targetTicks = PositionMath.ToTicks(target);

                    var candidates = balancedPlanner.GenerateCandidates(detail, 3);
                    var recipe = balancedPlanner.SelectRecipe(candidates, targetTicks);

                    if (recipe == null)
                        throw new InvalidOperationException("Nie znaleziono harmonogramu Balanced.");

                    double achieved = PositionMath.ToMillimeters(recipe.PeakMomentTicks);

                    if (!recipe.TargetReached)
                    {
                        SummaryTextBlock.Text = "Nie osiągnięto docelowego momentu.";

                        throw new InvalidOperationException(
                            $"Nie osiągnięto docelowego momentu {target:F2}.\n" +
                            $"Najlepszy znaleziony moment: {achieved:F2}.\n" +
                            $"Budżet: K+{recipe.ExtraCycles}.\n" +
                            $"Zmień próg lub wybierz tryb ręczny.");
                    }

                    steps = recipe.Steps;

                    generator = $"Balanced / Auto ({recipe.Mode}) | K+{recipe.ExtraCycles}\n" +
                        $"Moment docelowy: {target:F2} | Uzyskany: {achieved:F2}";
                }
                else
                {
                    int extraCycles = cmbBalancedExtraCycles.SelectedIndex;
                    var candidates = balancedPlanner.GenerateCandidates(detail, extraCycles);

                    var candidate = candidates[^1];
                    var selected = mode == "Guarded" ? candidate.Guarded : candidate.Peak;

                    if (selected == null)
                        throw new InvalidOperationException($"Nie znaleziono harmonogramu Balanced / {mode} dla K+{extraCycles}.");

                    steps = selected;
                    generator = $"Balanced / {mode} | K+{extraCycles} ({candidates[0].Cycles}+{extraCycles})";
                }
            }
            else
            {
                var selectedMode = (ComboBoxItem)cmbPhaseBalanceMode.SelectedItem;
                var balanceMode = Enum.Parse<PhaseBalanceMode>(selectedMode.Tag.ToString()!);

                steps = planner.GeneratePeriod(detail, balanceMode);
                generator = $"V3 / {balanceMode}";
            }

            watch.Stop();

            var allSteps = planner.ExpandPeriod(detail, steps, 4, out int startupDetailCount);

            foreach (var step in allSteps)
            {
                var stepControl = new StepVisualizerControl();
                stepControl.RenderStep(step, allSteps, machine, detail, startupDetailCount);
                stepControl.BindZoom(ZoomSlider);

                VisualizationItemsControl.Items.Add(stepControl);
            }

            var analyzer = new ToolLoadAnalyzer(machine);
            var load = analyzer.AnalyzePeriod(steps);

            ResultsDataGrid.ItemsSource = allSteps;
            LoadVisualizer.RenderPeriod(steps, machine);
            RenderLoopSequence(steps);

            var logic = new ProductionLogic(machine);
            var standardHoles = logic.CalculateHolePositions(detail);
            var serrationHoles = logic.CalculateSerrationPositions(detail, standardHoles);

            CadVisualizer.RenderCAD(detail, machine, standardHoles, serrationHoles, steps.Count);

            SummaryTextBlock.Text =
                $"Generator: {generator} | Układ {(int)machine.ToolLayout}\n" +
                $"Okres produkcyjny: {steps.Count} taktów | Operacje: {load.TotalPunches}\n" +
                $"Gilotyna: {steps[0].CutTargetX:F2} mm | Czas okresu: {steps.Count * machine.CycleTimeSeconds:F2} s\n" +
                $"Płaskowniki rozruchowe: {startupDetailCount} | Obliczenia: {watch.Elapsed.TotalMilliseconds:F1} ms\n" +
                $"Podgląd okresu ustalonego – bez rozruchu PLC.";
        }

        private void RenderLoopSequence(IReadOnlyList<SimulationStep> steps)
        {
            var loopSequence = steps.Select((step, index) => new GeneralizedStep(
                LoopIndex: index + 1,
                StandardDisplacement: step.StepDisplacement,
                StartupDisplacement: step.StepDisplacement,
                IsCutActive: step.IsCutActive,
                PunchesMask: step.PunchesMask,
                CutTargetX: step.CutTargetX,
                Info: step.Info)).ToList();

            LoopSequenceDataGrid.ItemsSource = loopSequence;
        }

        private bool ShouldUsePhasePackagePlanner(MachineConfig machine)
        {
            string? generator = cmbSerrationGenerator.SelectedValue as string;

            return machine.EnableSerration &&
                (machine.ToolLayout != SerrationModuleLayout.SerSerStdStd || generator == "V3" || generator == "Balanced");
        }

    }
}