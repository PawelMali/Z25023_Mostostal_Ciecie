using System.Collections.Generic;
using System.Linq;

namespace Z25023_Mostostal_Cięcie.Core.Optimization;

/// <summary>
/// Dokładne minimum pokrycia operacji z uwzględnieniem cięcia.
/// </summary>
public record ArcCoverResult(IReadOnlyList<ArcGroupResult> Groups, long CutPhaseTicks, long KnifePositionTicks)
{
    public int MinimumCycles => Groups.Sum(g => g.MinimumCycles);
}