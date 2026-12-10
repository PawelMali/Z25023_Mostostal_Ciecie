using System.Linq;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Experimental;

namespace Z25023_Mostostal_Ciecie.Tests.Experimental;

public class CpSatPhaseOptimizerTests
{
    [Fact]
    public void Optimize_PreservesPhasesRequiredByDisplacement()
    {
        var machine = new MachineConfig
        {
            MaxDisplacement = 900,
            ShearMin = 2263.35,
            ShearMax = 2263.35
        };

        var detail = new DetailConfig(895, 420, 420, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail)
            .OrderBy(o => o.PhysicalX).ToArray();

        var available = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var a = available.Single(c => c.PhaseTicks == 45835);
        var b = available.Single(c => c.PhaseTicks == 49165);

        b = b with
        {
            Assignments = b.Assignments.Where(x => x.OperationId == operations[1].Id).ToArray()
        };

        Assert.Equal(2, a.Assignments.Count);
        Assert.Single(b.Assignments);

        var optimizer = new CpSatPhaseOptimizer(machine);
        var result = optimizer.Optimize(detail, operations, new[] { a, b });

        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(2, result.CycleCount);
        Assert.Equal(2, result.AssignedOperationCount);

        var cycles = result.Cycles.OrderBy(c => c.PhaseTicks).ToArray();

        Assert.Single(cycles[0].Assignments);
        Assert.Single(cycles[1].Assignments);

        Assert.Equal(operations[0].Id, cycles[0].Assignments[0].OperationId);
        Assert.Equal(operations[1].Id, cycles[1].Assignments[0].OperationId);

        Assert.True(cycles[0].IsCutActive);
        Assert.False(cycles[1].IsCutActive);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 4)]
    public void Optimize_WhenMatchingFails_UsesReferenceModel(bool allowAlternative, int expectedCycles)
    {
        var machine = new MachineConfig { MaxDisplacement = 350 };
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

        var a = SelectCandidate(13775, 0);
        var b = SelectCandidate(47075, 0);
        var c = SelectCandidate(80375, 1, 2, 3);

        var x = SelectCandidate(30425, 1);
        var y = SelectCandidate(63725, 2);

        var candidates = allowAlternative ? new[] { a, x, b, y, c } : new[] { a, b, c };

        var optimizer = new CpSatPhaseOptimizer(machine);
        var result = optimizer.Optimize(detail, operations, candidates);

        Assert.True(result.ReferenceFallbackUsed);

        Assert.Equal(3, result.TheoreticalMinimumCycles);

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
        Assert.Equal(operations.Length, result.AssignedOperationCount);

        var cycles = result.Cycles.OrderBy(cycle => cycle.PhaseTicks).ToArray();

        Assert.Equal(new[] { 13775L, 30425L, 63725L, 80375L }, cycles.Select(cycle => cycle.PhaseTicks).ToArray());

        long previousPhase = cycles.Last().PhaseTicks - result.PeriodTicks;

        foreach (var cycle in cycles)
        {
            Assert.NotEmpty(cycle.Assignments);
            Assert.InRange(cycle.PhaseTicks - previousPhase, 1L, 35000L);
            previousPhase = cycle.PhaseTicks;
        }
    }

    [Fact]
    public void Optimize_WhenTimeLimitExceeded_UsesReferenceModel()
    {
        var machine = new MachineConfig { EnableSerration = false };
        var detail = new DetailConfig(895, 420, 420, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var optimizer = new CpSatPhaseOptimizer(machine);

        // Wymuszenie natychmiastowego zakończenia modelu fazowego.
        var result = optimizer.Optimize(detail, operations, candidates, maxSeconds: 0);

        Assert.True(result.ReferenceFallbackUsed);
        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(2, result.CycleCount);
        Assert.Empty(new OptimizationResultValidator(machine).ValidateResult(detail, result, out _, out _));
    }
}