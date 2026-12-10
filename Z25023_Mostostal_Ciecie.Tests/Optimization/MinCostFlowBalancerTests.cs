using Google.OrTools.Sat;
using System.Linq;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;
using Z25023_Mostostal_Cięcie.Optimization.Reference;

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

    private static void VerifyBalance(DetailConfig detail, bool enableSerration, long[] phases, long cutPhase, long knifePosition, int[] standardLoads, int[] serrationLoads, long expectedInitialCost, long expectedFinalCost, long expectedLowerBound, bool expectedGlobalOptimal)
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

    [Fact]
    public void Balance_MatchesExhaustiveEnumeration()
    {
        var machine = new MachineConfig();
        var detail = new DetailConfig(993, 430, 430, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        Assert.Equal(4, operations.Count);

        var first = candidates.Single(c => c.PhaseTicks == 1355);
        var second = candidates.Single(c => c.PhaseTicks == 11345);

        var cycles = new[]
        {
        new OptimizedCycle(first.PhaseTicks,
            operations.Skip(1).Select(o => first.Assignments.First(a => a.OperationId == o.Id)).ToArray(), true),

        new OptimizedCycle(second.PhaseTicks,
            [second.Assignments.First(a => a.OperationId == operations[0].Id)], false)
        };

        var incumbent = new OptimizationResult(OptimizationStatus.Feasible, 99900, 201455, cycles, operations.Count, 2, 0)
        {
            CycleCountOptimal = true
        };

        var validator = new ProductionValidator(machine);

        Assert.Empty(validator.ValidateResult(detail, incumbent, out _, out _));
        Assert.Equal(10L, MinCostFlowBalancer.CalculateBalanceCost(cycles));

        long exhaustiveCost = EnumerateMinimumCost(operations, [first, second]);

        var balancer = new MinCostFlowBalancer(machine);
        var balance = balancer.Balance(detail, incumbent, operations, candidates, double.PositiveInfinity);

        Assert.Equal(8L, exhaustiveCost);
        Assert.True(balance.Status == MinCostFlowBalanceStatus.Optimal, balance.Error);
        Assert.Equal(exhaustiveCost, balance.FinalCost);
        Assert.True(balance.FixedPhaseOptimal);
        Assert.True(balance.GlobalOptimal);
        Assert.True(balance.Result.CycleCountOptimal);

        Assert.Empty(validator.ValidateResult(detail, balance.Result, out _, out _));

        Assert.All(balance.Result.Cycles, cycle =>
        {
            var candidate = candidates.Single(c => c.PhaseTicks == cycle.PhaseTicks);
            Assert.All(cycle.Assignments, assignment => Assert.Contains(assignment, candidate.Assignments));
        });

        // Ponowne balansowanie harmonogramu osiągającego globalną dolną granicę.
        var repeated = balancer.Balance(detail, balance.Result, operations, candidates, double.PositiveInfinity);

        Assert.Equal(MinCostFlowBalanceStatus.LowerBoundReached, repeated.Status);
        Assert.True(repeated.FixedPhaseOptimal);
        Assert.True(repeated.GlobalOptimal);
        Assert.Equal(8L, repeated.FinalCost);
        Assert.Same(balance.Result, repeated.Result);

        // Brak dostępnego budżetu czasu.
        var timeout = balancer.Balance(detail, incumbent, operations, candidates, 0);

        Assert.Equal(MinCostFlowBalanceStatus.BudgetExceeded, timeout.Status);
        Assert.False(timeout.FixedPhaseOptimal);
        Assert.False(timeout.GlobalOptimal);
        Assert.Equal(10L, timeout.FinalCost);
        Assert.Same(incumbent, timeout.Result);

        VerifyCpSatAgreement(machine, detail, incumbent, operations, candidates, balance);
    }

    private static long EnumerateMinimumCost(IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> phases)
    {
        var occupied = phases.Select(_ => new HashSet<int>()).ToArray();
        long bestCost = long.MaxValue;

        void Search(int operationIndex)
        {
            if (operationIndex == operations.Count)
            {
                // Każdy takt musi zawierać co najmniej jedną operację.
                if (occupied.Any(slots => slots.Count == 0))
                    return;

                long cost = occupied.Sum(slots => (long)slots.Count * slots.Count);
                bestCost = Math.Min(bestCost, cost);

                return;
            }

            int operationId = operations[operationIndex].Id;

            for (int i = 0; i < phases.Count; i++)
            {
                foreach (var assignment in phases[i].Assignments.Where(a => a.OperationId == operationId))
                {
                    // Fizyczny stempel może być wykorzystany tylko raz w takcie.
                    if (!occupied[i].Add(assignment.PunchIndex))
                        continue;

                    Search(operationIndex + 1);

                    occupied[i].Remove(assignment.PunchIndex);
                }
            }
        }

        Search(0);

        return bestCost;
    }

    [Fact]
    public void Balance_RespectsPhysicalSlotCapacity()
    {
        var machine = new MachineConfig();
        var detail = new DetailConfig(993, 396.7, 396.7, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        Assert.Equal(6, operations.Count);

        var first = candidates.Single(c => c.PhaseTicks == 1355);
        var second = candidates.Single(c => c.PhaseTicks == 11345);

        // Zawężenie przypisań w wybranych fazach.
        first = first with
        {
            Assignments = first.Assignments.Where(a => a.OperationId is 2 or 4).ToArray()
        };

        second = second with
        {
            Assignments = second.Assignments.Where(a => a.OperationId is not (2 or 4)).ToArray()
        };

        // Sztuczny konflikt dwóch operacji korzystających z tego samego stempla.
        var occupiedSlot = first.Assignments.Single(a => a.OperationId == 4);
        var conflictingAssignment = occupiedSlot with { OperationId = 0 };

        first = first with
        {
            Assignments = first.Assignments.Append(conflictingAssignment).ToArray()
        };

        var modifiedCandidates = candidates.Select(c => c.PhaseTicks == first.PhaseTicks ? first : c.PhaseTicks == second.PhaseTicks ? second : c).ToArray();

        var cycles = new[]
        {
            new OptimizedCycle(first.PhaseTicks, first.Assignments.Where(a => a.OperationId != 0).DistinctBy(a => a.OperationId).ToArray(), true),

            new OptimizedCycle(second.PhaseTicks, second.Assignments.DistinctBy(a => a.OperationId).ToArray(), false)
        };

        var incumbent = new OptimizationResult(OptimizationStatus.Feasible, 99900, 201455, cycles, operations.Count, 2, 0)
        {
            CycleCountOptimal = true
        };

        var validator = new ProductionValidator(machine);

        Assert.Empty(validator.ValidateResult(detail, incumbent, out _, out _));
        Assert.Equal(20L, MinCostFlowBalancer.CalculateBalanceCost(cycles));

        long exhaustiveCost = EnumerateMinimumCost(operations, [first, second]);

        var balancer = new MinCostFlowBalancer(machine);
        var balance = balancer.Balance(detail, incumbent, operations, modifiedCandidates, double.PositiveInfinity);

        Assert.True(balance.Status == MinCostFlowBalanceStatus.Optimal, balance.Error);
        Assert.Equal(20L, exhaustiveCost);
        Assert.Equal(exhaustiveCost, balance.FinalCost);
        Assert.True(balance.FixedPhaseOptimal);

        Assert.DoesNotContain(conflictingAssignment, balance.Result.Cycles[0].Assignments);
        Assert.Empty(validator.ValidateResult(detail, balance.Result, out _, out _));

        VerifyCpSatAgreement(machine, detail, incumbent, operations, modifiedCandidates, balance);
    }

    private static void VerifyCpSatAgreement(MachineConfig machine, DetailConfig detail, OptimizationResult incumbent,
    IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, MinCostFlowBalanceResult mcf)
    {
        var balancer = new CpSatFixedPhaseBalancer(machine);
        var cpSat = balancer.Balance(detail, incumbent, operations, candidates, double.PositiveInfinity);

        // Oba solwery muszą udowodnić optimum ustalonych faz.
        Assert.True(cpSat.Status == CpSatFixedPhaseBalanceStatus.Optimal, cpSat.Error);
        Assert.Equal(CpSolverStatus.Optimal, cpSat.SolverStatus);
        Assert.True(cpSat.FixedPhaseOptimal);
        Assert.True(mcf.FixedPhaseOptimal);

        // Zgodność kosztów i dowodów optymalności.
        Assert.Equal(mcf.InitialCost, cpSat.InitialCost);
        Assert.Equal(mcf.FinalCost, cpSat.FinalCost);
        Assert.Equal(mcf.GeometricLowerBound, cpSat.GeometricLowerBound);
        Assert.Equal(mcf.GlobalOptimal, cpSat.GlobalOptimal);

        // Zachowanie parametrów harmonogramu.
        var result = cpSat.Result;

        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(incumbent.CycleCount, result.CycleCount);
        Assert.Equal(incumbent.PeriodTicks, result.PeriodTicks);
        Assert.Equal(incumbent.KnifePositionTicks, result.KnifePositionTicks);

        Assert.Equal(incumbent.Cycles.Select(c => (c.PhaseTicks, c.IsCutActive)),
            result.Cycles.Select(c => (c.PhaseTicks, c.IsCutActive)));

        // Kompletność i poprawność przypisań.
        Assert.Equal(operations.Select(o => o.Id).OrderBy(id => id).ToArray(),
            result.Cycles.SelectMany(c => c.Assignments).Select(a => a.OperationId).OrderBy(id => id).ToArray());

        Assert.All(result.Cycles, cycle =>
        {
            Assert.NotEmpty(cycle.Assignments);

            var candidate = candidates.Single(c => c.PhaseTicks == cycle.PhaseTicks);

            Assert.All(cycle.Assignments, assignment => Assert.Contains(assignment, candidate.Assignments));
        });

        Assert.Equal(cpSat.FinalCost, MinCostFlowBalancer.CalculateBalanceCost(result.Cycles));
        Assert.Empty(new ProductionValidator(machine).ValidateResult(detail, result, out _, out _));
    }
}