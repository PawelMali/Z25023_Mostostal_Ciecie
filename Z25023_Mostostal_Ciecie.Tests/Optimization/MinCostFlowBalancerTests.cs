using System.Linq;
using Google.OrTools.Sat;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class MinCostFlowBalancerTests
{
    [Fact]
    public void Balance_STD993_ReachesGlobalOptimum()
    {
        VerifyBalance(
            new DetailConfig(993, 30.3, 30.3, 33.3, CuttingType.T), false,
            [4695, 14685], 4695, 204795,
            [28, 1], [0, 0],
            785, 421, 421, true);
    }

    [Fact]
    public void Balance_STD1193_ReachesFixedPhaseOptimum()
    {
        VerifyBalance(
            new DetailConfig(1193, 30.4, 30.4, 33.3, CuttingType.T), false,
            [1355, 38005], 1355, 241455,
            [14, 21], [0, 0],
            637, 625, 613, false);
    }

    [Fact]
    public void Balance_SER300_ReachesGlobalOptimum()
    {
        VerifyBalance(
            new DetailConfig(300, 30.4, 30.4, 11.1, CuttingType.P), true,
            [875, 1985, 26405, 27515, 28625, 30365], 1985, 216485,
            [0, 0, 7, 7, 8, 0], [8, 8, 0, 1, 0, 9],
            386, 384, 384, true);
    }

    private static void VerifyBalance(DetailConfig detail, bool enableSerration,
        long[] phases, long cutPhase, long knifePosition,
        int[] standardLoads, int[] serrationLoads,
        long expectedInitialCost, long expectedFinalCost,
        long expectedLowerBound, bool expectedGlobalOptimal)
    {
        var machine = new MachineConfig { EnableSerration = enableSerration };
        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        // 1. Niezależne potwierdzenie minimalnej liczby taktów.
        var minimum = new HybridOptimizer(machine).Optimize(detail, operations, candidates, out _, out _);

        Assert.True(minimum.HasSolution);
        Assert.True(minimum.CycleCountOptimal);
        Assert.Equal(phases.Length, minimum.CycleCount);

        // 2. Odtworzenie harmonogramu o archiwalnych fazach i obciążeniach.
        var model = new CpModel();

        var decisions = phases.Select((phase, i) =>
            candidates.Single(c => c.PhaseTicks == phase).Assignments
                .Select((a, j) => (Assignment: a, Selected: model.NewBoolVar($"a_{i}_{j}")))
                .ToArray()).ToArray();

        foreach (var group in decisions.SelectMany(d => d).GroupBy(d => d.Assignment.OperationId))
            model.AddExactlyOne(group.Select(d => (ILiteral)d.Selected));

        for (int i = 0; i < phases.Length; i++)
        {
            foreach (var group in decisions[i].GroupBy(d => d.Assignment.PunchIndex))
                model.AddAtMostOne(group.Select(d => (ILiteral)d.Selected));

            model.Add(LinearExpr.Sum(decisions[i].Where(d => d.Assignment.Kind == OperationKind.Standard)
                .Select(d => d.Selected)) == standardLoads[i]);

            model.Add(LinearExpr.Sum(decisions[i].Where(d => d.Assignment.Kind == OperationKind.Serration)
                .Select(d => d.Selected)) == serrationLoads[i]);
        }

        var solver = new CpSolver();
        var status = solver.Solve(model);

        Assert.True(status is CpSolverStatus.Optimal or CpSolverStatus.Feasible);

        var cycles = phases.Select((phase, i) => new OptimizedCycle(
            phase,
            decisions[i].Where(d => solver.Value(d.Selected) == 1)
                .Select(d => d.Assignment).OrderBy(a => a.PunchIndex).ToArray(),
            phase == cutPhase)).ToArray();

        var incumbent = new OptimizationResult(OptimizationStatus.Feasible,
            minimum.PeriodTicks, knifePosition, cycles, operations.Count,
            minimum.TheoreticalMinimumCycles, 0)
        {
            CycleCountOptimal = true
        };

        // 3. Weryfikacja odtworzonego harmonogramu.
        var validator = new ProductionValidator(machine);

        Assert.Empty(validator.ValidateResult(detail, incumbent, out _, out _));
        Assert.Equal(expectedInitialCost, MinCostFlowBalancer.CalculateBalanceCost(cycles));

        Assert.Equal(operations.Select(o => o.Id).OrderBy(id => id).ToArray(),
            cycles.SelectMany(c => c.Assignments).Select(a => a.OperationId).OrderBy(id => id).ToArray());

        // 4. Właściwe balansowanie MCF.
        var balancer = new MinCostFlowBalancer(machine);
        var balance = balancer.Balance(detail, incumbent, operations, candidates, double.PositiveInfinity);
        var result = balance.Result;

        // 5. Weryfikacja kosztu i dowodów optymalności.
        Assert.True(balance.Status == MinCostFlowBalanceStatus.Optimal, balance.Error);
        Assert.Equal(expectedInitialCost, balance.InitialCost);
        Assert.Equal(expectedFinalCost, balance.FinalCost);
        Assert.Equal<long?>(expectedLowerBound, balance.GeometricLowerBound);
        Assert.True(balance.FixedPhaseOptimal);
        Assert.Equal(expectedGlobalOptimal, balance.GlobalOptimal);

        // 6. Zachowanie P0/P1, faz, noża i kompletności operacji.
        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(incumbent.CycleCount, result.CycleCount);
        Assert.Equal(incumbent.PeriodTicks, result.PeriodTicks);
        Assert.Equal(incumbent.KnifePositionTicks, result.KnifePositionTicks);
        Assert.Equal(phases, result.Cycles.Select(c => c.PhaseTicks).ToArray());
        Assert.Equal(cutPhase, result.Cycles.Single(c => c.IsCutActive).PhaseTicks);

        Assert.Equal(operations.Select(o => o.Id).OrderBy(id => id).ToArray(),
            result.Cycles.SelectMany(c => c.Assignments).Select(a => a.OperationId).OrderBy(id => id).ToArray());

        Assert.Empty(validator.ValidateResult(detail, result, out _, out _));
        Assert.Equal(expectedFinalCost, MinCostFlowBalancer.CalculateBalanceCost(result.Cycles));
    }
}