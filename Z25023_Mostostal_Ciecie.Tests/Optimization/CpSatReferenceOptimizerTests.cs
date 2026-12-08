using System.Linq;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;
using Z25023_Mostostal_Cięcie.Optimization.Reference;
using System.Diagnostics;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class CpSatReferenceOptimizerTests
{
    [Theory]
    [InlineData(894.00, 440.00, 1, 1, 1)]
    [InlineData(894.01, 440.00, 1, 2, 0)]
    [InlineData(895.00, 420.00, 2, 2, 2)]
    [InlineData(895.00, 440.00, 1, 2, 0)]
    public void Optimize_MaxDisplacement_RespectsProductionConstraints(
        double length, double margin, int expectedOperations, int expectedMinimum, int expectedCycles)
    {
        var machine = new MachineConfig { EnableSerration = false, MaxDisplacement = 900 };
        var detail = new DetailConfig(length, margin, margin, 33.3, CuttingType.T);

        var logic = new ProductionLogic(machine);
        var operations = logic.BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var optimizer = new CpSatReferenceOptimizer(machine);
        var result = optimizer.Optimize(detail, operations, candidates);

        Assert.Equal(expectedOperations, operations.Count);
        Assert.Equal(expectedMinimum, result.TheoreticalMinimumCycles);

        // Brak rozwiązania musi być udowodniony przez solver.
        if (expectedCycles == 0)
        {
            Assert.Equal(OptimizationStatus.Infeasible, result.Status);
            Assert.False(result.HasSolution);
            Assert.Empty(result.Cycles);
            return;
        }

        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(expectedCycles, result.CycleCount);
        Assert.NotNull(result.KnifePosition);

        var cycles = result.Cycles.OrderBy(c => c.PhaseTicks).ToArray();
        long previousDelta = cycles.Last().PhaseTicks - result.PeriodTicks;

        // Odtwarzamy harmonogram przekazywany do walidatora.
        var steps = cycles.Select((cycle, i) =>
        {
            long displacement = cycle.PhaseTicks - previousDelta;
            previousDelta = cycle.PhaseTicks;

            return new SimulationStep(
                i + 1,
                PositionMath.ToMillimeters(cycle.PhaseTicks),
                PositionMath.ToMillimeters(displacement),
                0, cycle.PunchesMask, cycle.IsCutActive,
                result.KnifePosition.Value, "CP-SAT");
        }).ToArray();

        var validator = new ProductionValidator(machine);

        Assert.Empty(validator.ValidatePeriod(detail, steps));
        Assert.Empty(validator.ValidateDisplacements(detail, steps));
        Assert.Empty(validator.ValidateKnife(detail, steps));
    }

    [Theory]
    [InlineData(901.0, 0, false)]
    [InlineData(900.0, 0, true)]
    [InlineData(900.0, 10, true)]
    public void RefineBalance_RespectsMaxDisplacement(double initialLimit, double timeBudget, bool expectedValid)
    {
        var initialMachine = new MachineConfig { MaxDisplacement = initialLimit };
        var machine = initialMachine with { MaxDisplacement = 900 };

        var detail = new DetailConfig(895, 420, 420, 33.3, CuttingType.T);
        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var initialOptimizer = new CpSatReferenceOptimizer(initialMachine);
        var incumbent = initialOptimizer.Optimize(detail, operations, candidates, balance: false);

        Assert.True(incumbent.HasSolution);
        Assert.True(incumbent.CycleCountOptimal);
        Assert.Equal(expectedValid ? 2 : 1, incumbent.CycleCount);

        var optimizer = new CpSatReferenceOptimizer(machine);
        var result = optimizer.RefineBalance(incumbent, operations, candidates, Stopwatch.StartNew(), timeBudget);

        if (!expectedValid)
        {
            Assert.Equal(OptimizationStatus.Unknown, result.Status);
            Assert.False(result.HasSolution);
            Assert.False(result.CycleCountOptimal);
            Assert.Empty(result.Cycles);
            return;
        }

        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(incumbent.CycleCount, result.CycleCount);
        Assert.True(result.BalanceScore <= incumbent.BalanceScore);

        var cycles = result.Cycles.OrderBy(c => c.PhaseTicks).ToArray();
        long previousPhase = cycles.Last().PhaseTicks - result.PeriodTicks;

        foreach (var cycle in cycles)
        {
            Assert.InRange(cycle.PhaseTicks - previousPhase, 1L, 90000L);
            Assert.NotEmpty(cycle.Assignments);
            previousPhase = cycle.PhaseTicks;
        }
    }

    [Theory]
    [InlineData(47065L, 50395L, 900.00, false)]
    [InlineData(47065L, 50395L, 900.01, true)]
    [InlineData(445L, 90446L, 900.00, false)]
    [InlineData(445L, 90446L, 900.01, true)]
    public void Optimize_RestrictedPhases_RespectsCyclicDisplacement(long firstPhase, long secondPhase, double limit, bool expectedFeasible)
    {
        var machine = new MachineConfig { MaxDisplacement = limit };
        var detail = new DetailConfig(927.31, 440.01, 450, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations)
            .Where(c => c.PhaseTicks == firstPhase || c.PhaseTicks == secondPhase).ToArray();

        Assert.Equal(2, operations.Count);
        Assert.Equal(2, candidates.Length);

        var optimizer = new CpSatReferenceOptimizer(machine);
        var result = optimizer.Optimize(detail, operations, candidates, balance: false);

        Assert.Equal(2, result.TheoreticalMinimumCycles);

        if (expectedFeasible)
        {
            Assert.True(result.HasSolution);
            Assert.True(result.CycleCountOptimal);
            Assert.Equal(2, result.CycleCount);
            Assert.Equal(2, result.AssignedOperationCount);
        }
        else
        {
            Assert.Equal(OptimizationStatus.Infeasible, result.Status);
            Assert.False(result.HasSolution);
        }
    }

    [Fact]
    public void RefineBalance_DoesNotImproveBalanceAtCostOfDisplacement()
    {
        var machine = new MachineConfig { MaxDisplacement = 600 };
        var detail = new DetailConfig(994, 440, 440, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail)
            .OrderBy(o => o.PhysicalX).ToArray();

        Assert.Equal(4, operations.Length);

        var available = new CycleCandidateGenerator(machine).Generate(detail, operations);

        CycleCandidate SelectCandidate(long phase, params int[] operationIndices)
        {
            var candidate = available.Single(c => c.PhaseTicks == phase);
            var ids = operationIndices.Select(i => operations[i].Id).ToHashSet();

            return candidate with
            {
                Assignments = candidate.Assignments.Where(a => ids.Contains(a.OperationId)).ToArray()
            };
        }

        var a = SelectCandidate(47075, 0, 1, 2);
        var b = SelectCandidate(97025, 3);
        var c = SelectCandidate(50405, 2, 3);

        var candidates = new[] { a, c, b };
        var optimizer = new CpSatReferenceOptimizer(machine);

        var incumbent = optimizer.Optimize(detail, operations, new[] { a, b }, balance: false);

        Assert.True(incumbent.HasSolution);
        Assert.True(incumbent.CycleCountOptimal);
        Assert.Equal(2, incumbent.CycleCount);

        // Przy zniesionym ograniczeniu istnieje lepiej zbalansowany harmonogram.
        var relaxedOptimizer = new CpSatReferenceOptimizer(machine with { MaxDisplacement = 1000 });
        var relaxed = relaxedOptimizer.RefineBalance(incumbent, operations, candidates, Stopwatch.StartNew(), 10);

        Assert.True(relaxed.BalanceScore < incumbent.BalanceScore);
        Assert.Equal(new[] { 47075L, 50405L }, relaxed.Cycles.Select(x => x.PhaseTicks).ToArray());

        // Przy właściwym limicie solver musi zachować dopuszczalny harmonogram.
        var result = optimizer.RefineBalance(incumbent, operations, candidates, Stopwatch.StartNew(), 10);

        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(incumbent.BalanceScore, result.BalanceScore);
        Assert.Equal(new[] { 47075L, 97025L }, result.Cycles.Select(x => x.PhaseTicks).ToArray());
    }
}