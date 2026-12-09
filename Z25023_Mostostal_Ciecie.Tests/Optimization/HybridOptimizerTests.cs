using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;
using Z25023_Mostostal_Cięcie.Optimization.Reference;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class HybridOptimizerTests
{
    [Theory]
    [InlineData(894.00, 440, 1, true)]
    [InlineData(894.01, 440, 0, false)]
    [InlineData(895.00, 420, 2, false)]
    [InlineData(895.00, 440, 0, false)]
    public void Optimize_ReturnsCorrectResult(double length, double margin, int expectedCycles, bool expectedArcSolutionUsed)
    {
        var machine = new MachineConfig { EnableSerration = false, MaxDisplacement = 900 };
        var detail = new DetailConfig(length, margin, margin, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var optimizer = new HybridOptimizer(machine);
        var result = optimizer.Optimize(detail, operations, candidates, out int? arcMinimumCycles, out bool arcSolutionUsed);

        Assert.Equal(1, arcMinimumCycles);
        Assert.Equal(expectedArcSolutionUsed, arcSolutionUsed);

        if (expectedCycles == 0)
        {
            Assert.Equal(OptimizationStatus.Infeasible, result.Status);
            Assert.False(result.HasSolution);
            Assert.False(result.CycleCountOptimal);
            return;
        }

        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(expectedCycles, result.CycleCount);
        Assert.Equal(operations.Count, result.AssignedOperationCount);
    }

    [Fact]
    public void Optimize_UsesStrongerArcLowerBound()
    {
        var machine = new MachineConfig { EnableSerration = false, MaxDisplacement = 900 };
        var detail = new DetailConfig(1193, 30.4, 30.4, 44.4, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var optimizer = new HybridOptimizer(machine);
        var result = optimizer.Optimize(detail, operations, candidates, out int? arcMinimumCycles, out bool arcSolutionUsed);

        Assert.Equal(5, arcMinimumCycles);
        Assert.False(arcSolutionUsed);

        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(5, result.CycleCount);
        Assert.Equal(5, result.TheoreticalMinimumCycles);

        // Sprawdzenie wykorzystania granicy również w pełnym modelu.
        var referenceOptimizer = new CpSatReferenceOptimizer(machine);
        var referenceResult = referenceOptimizer.Optimize(detail, operations, candidates, balance: false, arcMinimumCycles: arcMinimumCycles);

        Assert.True(referenceResult.HasSolution);
        Assert.True(referenceResult.CycleCountOptimal);
        Assert.Equal(5, referenceResult.CycleCount);
        Assert.Equal(5, referenceResult.TheoreticalMinimumCycles);
    }

    [Theory]
    [InlineData(300, 30.4, 25.5, 11.1, CuttingType.P, false)]
    [InlineData(993, 30.3, 30.3, 33.3, CuttingType.T, false)]
    [InlineData(994, 25.5, 40.2, 22.2, CuttingType.P, false)]
    [InlineData(1193, 30.4, 30.4, 77.7, CuttingType.T, false)]
    [InlineData(2500, 30.4, 30.4, 55.5, CuttingType.T, false)]
    [InlineData(300, 30.4, 25.5, 11.1, CuttingType.P, true)]
    [InlineData(993, 30.3, 30.3, 33.3, CuttingType.T, true)]
    [InlineData(994, 25.5, 40.2, 22.2, CuttingType.P, true)]
    [InlineData(1193, 30.4, 30.4, 77.7, CuttingType.T, true)]
    [InlineData(2500, 30.4, 30.4, 55.5, CuttingType.T, true)]
    public void Optimize_MatchesIndependentReference(double length, double marginLeft, double marginRight, double pitch, CuttingType type, bool enableSerration)
    {
        var machine = new MachineConfig { EnableSerration = enableSerration, MaxDisplacement = 900 };
        var detail = new DetailConfig(length, marginLeft, marginRight, pitch, type);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var hybrid = new HybridOptimizer(machine);
        var reference = new CpSatReferenceOptimizer(machine);
        var validator = new ProductionValidator(machine);

        var hybridResult = hybrid.Optimize(detail, operations, candidates, out _, out _);

        // Niezależny pełny model bez granicy łukowej i bez balansu.
        var referenceResult = reference.Optimize(detail, operations, candidates, balance: false, maxCycleSeconds: 60);

        Assert.True(hybridResult.HasSolution, $"Hybrid: {hybridResult.Status}");
        Assert.True(referenceResult.HasSolution, $"Reference: {referenceResult.Status}");

        Assert.True(hybridResult.CycleCountOptimal, "Hybrid nie udowodnił minimum.");
        Assert.True(referenceResult.CycleCountOptimal, "Reference nie udowodnił minimum.");

        Assert.Equal(referenceResult.CycleCount, hybridResult.CycleCount);

        Assert.Empty(validator.ValidateResult(detail, hybridResult, out _, out _));
        Assert.Empty(validator.ValidateResult(detail, referenceResult, out _, out _));

        Assert.Equal(operations.Count, hybridResult.AssignedOperationCount);
        Assert.Equal(operations.Count, referenceResult.AssignedOperationCount);
    }

    [Theory]
    [InlineData(false, 50)]
    [InlineData(true, 50)]
    public void Optimize_RandomGeometry_MatchesIndependentReference(bool enableSerration, int caseCount)
    {
        var random = new Random(25023);

        for (int i = 0; i < caseCount; i++)
        {
            double length = random.Next(30000, 250001) / 100.0;
            double marginLeft = random.Next(1000, 10001) / 100.0;
            double marginRight = random.Next(1000, 10001) / 100.0;
            double pitch = random.Next(1, 10) * 1110 / 100.0;
            var type = random.Next(2) == 0 ? CuttingType.P : CuttingType.T;

            try
            {
                Optimize_MatchesIndependentReference(length, marginLeft, marginRight, pitch, type, enableSerration);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Przypadek {i + 1}/{caseCount}: L={length}, ML={marginLeft}, MP={marginRight}, P={pitch}, Typ={type}, SER={enableSerration}", ex);
            }
        }
    }

    [Theory]
    [InlineData(894.00, 440, 440, 33.3)]
    [InlineData(894.01, 440, 440, 33.3)]
    [InlineData(895.00, 420, 420, 33.3)]
    [InlineData(993.00, 450, 470, 33.3)]
    [InlineData(1800.00, 850, 870, 33.3)]
    [InlineData(2500.00, 1200, 1230, 33.3)]
    public void Optimize_MatchesExhaustiveSearch(double length, double marginLeft, double marginRight, double pitch)
    {
        var machine = new MachineConfig { EnableSerration = false };
        var detail = new DetailConfig(length, marginLeft, marginRight, pitch, CuttingType.T);

        // Niezależne obliczenie geometrii STD w tickach.
        long l = (long)Math.Round(length * 100);
        long ml = (long)Math.Round(marginLeft * 100);
        long mr = (long)Math.Round(marginRight * 100);
        long p = (long)Math.Round(pitch * 100);
        long period = l + 600;

        int count = (int)((l - ml - mr) / p) + 1;
        Assert.InRange(count, 1, 3);

        var phases = new long[count];
        var punches = new int[count];
        int best = int.MaxValue;

        long Mod(long value) => (value % period + period) % period;

        void Search(int depth)
        {
            if (depth == count)
            {
                var selected = phases.Distinct().OrderBy(x => x).ToArray();

                if (selected.Length >= best)
                    return;

                // Kontrola przesuwu przez granicę okresu.
                if (selected[0] + period - selected[^1] > 90000)
                    return;

                for (int i = 1; i < selected.Length; i++)
                {
                    if (selected[i] - selected[i - 1] > 90000)
                        return;
                }

                // Czy którakolwiek faza umożliwia cięcie?
                if (!selected.Any(f => 190600 + Mod(f + 300 - 190600) <= 279000))
                    return;

                best = selected.Length;
                return;
            }

            long operationX = l - ml - depth * p;

            for (int punch = 0; punch < 32; punch++)
            {
                long punchX = (2L * punch - 31) * 1665;
                long phase = Mod(operationX + punchX);

                if (Enumerable.Range(0, depth).Any(i => phases[i] == phase && punches[i] == punch))
                    continue;

                phases[depth] = phase;
                punches[depth] = punch;

                Search(depth + 1);
            }
        }

        Search(0);

        // Porównanie z właściwym optymalizatorem.
        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);
        var result = new HybridOptimizer(machine).Optimize(detail, operations, candidates, out _, out _);

        Assert.Equal(count, operations.Count);

        if (best == int.MaxValue)
        {
            Assert.Equal(OptimizationStatus.Infeasible, result.Status);
            Assert.False(result.HasSolution);
            return;
        }

        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(best, result.CycleCount);
        Assert.Empty(new ProductionValidator(machine).ValidateResult(detail, result, out _, out _));
    }
}