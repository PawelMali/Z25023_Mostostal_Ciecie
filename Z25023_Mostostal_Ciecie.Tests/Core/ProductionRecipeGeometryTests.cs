using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Ciecie.Tests.Core;

public class ProductionRecipeGeometryTests
{
    // Oczekiwane współrzędne zapisane niezależnie od generatora, w tickach 0,01 mm.
    [Theory]
    [InlineData(true, CuttingType.T, 32600, 3040, 8880, 11800, 3, 2365, 26)]
    [InlineData(true, CuttingType.P, 32600, 3040, 8880, 11800, 3, 1255, 28)]
    [InlineData(true, CuttingType.T, 32700, 3040, 2220, 5240, 12, 2465, 26)]
    [InlineData(true, CuttingType.P, 32700, 3040, 1110, 4130, 24, 1355, 28)]
    [InlineData(false, CuttingType.T, 36050, 3040, 9990, 3040, 4, 0, 0)]
    [InlineData(true, CuttingType.T, 36050, 3040, 9990, 3040, 4, 2485, 29)]
    [InlineData(true, CuttingType.P, 31970, 1000, 9990, 1000, 4, 445, 29)]
    [InlineData(true, CuttingType.T, 34070, 2050, 9990, 2050, 4, 1495, 29)]
    [InlineData(false, CuttingType.T, 250000, 3040, 1110, 3870, 220, 0, 0)]
    [InlineData(true, CuttingType.P, 250000, 3040, 1110, 3870, 220, 1095, 224)]
    [InlineData(true, CuttingType.T, 250000, 3040, 1110, 3870, 220, 2205, 222)]
    public void Recipe_ReconstructsPhysicalGeometry(
        bool enableSerration, CuttingType type, int length, int margin, int pitch,
        int firstStd, int stdCount, int firstSer, int serCount)
    {
        var machine = new MachineConfig
        {
            EnableSerration = enableSerration,
            ToolLayout = SerrationModuleLayout.SerSerStdStd,
            SerrationToolOffsetX = 5.55
        };

        var detail = new DetailConfig(length / 100.0, margin / 100.0, margin / 100.0, pitch / 100.0, type);

        var logic = new ProductionLogic(machine);
        var (_, steps) = logic.GenerateProductionRecipe(detail);

        Assert.NotEmpty(steps);

        const int bladeWidth = 600;
        const int halfBlade = 300;
        const int maxDisplacement = 90000;
        const int serrationPitch = 1110;

        int period = length + bladeWidth;
        int knife = ToTicks(steps[0].CutTargetX);

        Assert.InRange(knife, 190600, 279000);

        // Stan materiału bezpośrednio po poprzednim cięciu.
        int materialPosition = knife - halfBlade;
        int totalDisplacement = 0;
        int cutCount = 0;

        var actualStd = new List<int>();
        var actualSer = new List<int>();

        for (int k = 0; k < steps.Count; k++)
        {
            var step = steps[k];

            int displacement = ToTicks(step.StepDisplacement);

            Assert.InRange(displacement, 1, maxDisplacement);
            Assert.NotEqual(0u, step.PunchesMask);
            Assert.Equal(knife, ToTicks(step.CutTargetX));

            materialPosition += displacement;
            totalDisplacement += displacement;

            // Niezależna kontrola fazy absolutnej zapisanej przez generator.
            Assert.Equal(Mod(materialPosition, period), Mod(ToTicks(step.Delta), period));

            // Odtworzenie wszystkich otworów na podstawie fizycznych bitów maski.
            for (int i = 0; i < 32; i++)
            {
                if ((step.PunchesMask & (1u << i)) == 0)
                    continue;

                bool isSerPunch = enableSerration && i < 16;

                int punchX = i * 3330 - 51615;

                if (isSerPunch)
                    punchX += 555;

                int holeX = Mod(materialPosition - punchX, period);

                // Otwór nie może wypaść w rzazie gilotyny.
                Assert.InRange(holeX, 0, length);

                if (isSerPunch)
                {
                    Assert.InRange(holeX, 350, length - 350);
                    actualSer.Add(holeX);
                }
                else
                {
                    actualStd.Add(holeX);
                }
            }

            if (step.IsCutActive)
            {
                cutCount++;

                Assert.Equal(steps.Count - 1, k);
                Assert.Equal(0, Mod(materialPosition - knife + halfBlade, period));
            }
        }

        // Kontrola kompletności okresu.
        Assert.Equal(period, totalDisplacement);
        Assert.Equal(1, cutCount);
        Assert.True(steps[^1].IsCutActive);

        // Niezależna geometria referencyjna.
        var expectedStd = Enumerable.Range(0, stdCount).Select(i => firstStd + i * pitch).ToArray();
        var expectedSer = Enumerable.Range(0, serCount).Select(i => firstSer + i * serrationPitch).ToArray();

        // Porównanie wszystkich współrzędnych wraz z ich licznością.
        Assert.Equal(expectedStd, actualStd.OrderBy(x => x).ToArray());
        Assert.Equal(expectedSer, actualSer.OrderBy(x => x).ToArray());
    }

    private static int ToTicks(double millimeters)
    {
        double scaled = millimeters * 100;
        int ticks = (int)Math.Round(scaled, MidpointRounding.AwayFromZero);

        Assert.InRange(Math.Abs(scaled - ticks), 0.0, 0.000001);

        return ticks;
    }

    private static int Mod(int value, int period)
    {
        return ((value % period) + period) % period;
    }
}