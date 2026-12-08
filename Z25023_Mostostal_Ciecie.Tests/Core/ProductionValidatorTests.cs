using Xunit;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Ciecie.Tests.Core;

public class ProductionValidatorTests
{
    [Theory]
    [InlineData(900.00, false)]
    [InlineData(900.01, true)]
    [InlineData(950.00, true)]
    public void ValidateDisplacements_CyclicDisplacement_RespectsLimit(double limit, bool expectedValid)
    {
        var machine = new MachineConfig { MaxDisplacement = limit };
        var validator = new ProductionValidator(machine);
        var detail = new DetailConfig(927.31, 440.01, 450.00, 33.30, CuttingType.T);

        var steps = new[]
        {
            new SimulationStep(1, 470.65, 900.01, 0, 1u << 16, false, 2373.57, ""),
            new SimulationStep(2, 503.95, 33.30, 0, 1u << 16, true, 2373.57, "")
        };

        Assert.Empty(validator.ValidatePeriod(detail, steps));
        Assert.Empty(validator.ValidateKnife(detail, steps));

        var errors = validator.ValidateDisplacements(detail, steps);

        if (expectedValid)
        {
            Assert.Empty(errors);
        }
        else
        {
            Assert.Single(errors);
            Assert.Contains("Takt 1:", errors[0]);
        }
    }

    [Theory]
    [InlineData(32, 0x80000000u, 970.15, 2773.15, true)]
    [InlineData(31, 0xC0000000u, 936.85, 2739.85, false)]
    public void ValidatePeriod_HighestBit_RespectsPunchCount(int maxPunches, uint mask, double delta, double knife, bool expectedValid)
    {
        var machine = new MachineConfig { MaxPunches = maxPunches };
        var validator = new ProductionValidator(machine);
        var detail = new DetailConfig(894, 440, 440, 33.3, CuttingType.T);

        var steps = new[]
        {
        new SimulationStep(1, delta, 900, 0, mask, true, knife, "")
    };

        Assert.Empty(validator.ValidateDisplacements(detail, steps));
        Assert.Empty(validator.ValidateKnife(detail, steps));

        var errors = validator.ValidatePeriod(detail, steps);

        if (expectedValid)
        {
            Assert.Empty(errors);
        }
        else
        {
            Assert.Single(errors);
            Assert.Contains("0x80000000", errors[0]);
        }
    }

    [Fact]
    public void ValidatePeriod_All32Punches_AcceptsSchedule()
    {
        var validator = new ProductionValidator(new MachineConfig());
        var detail = new DetailConfig(1125.60, 30, 30, 33.30, CuttingType.T);

        var steps = new[]
        {
        new SimulationStep(1, 546.15, 565.50, 0, uint.MaxValue, false, 2246.85, ""),
        new SimulationStep(2, 1112.25, 566.10, 0, 1u << 16, true, 2246.85, "")
    };

        Assert.Empty(validator.ValidatePeriod(detail, steps));
        Assert.Empty(validator.ValidateDisplacements(detail, steps));
        Assert.Empty(validator.ValidateKnife(detail, steps));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ValidatePeriod_EmptyCycle_RejectsSchedule(bool cutOnly)
    {
        var machine = new MachineConfig { MaxDisplacement = 950 };
        var validator = new ProductionValidator(machine);
        var detail = new DetailConfig(927.31, 440.01, 450, 33.30, CuttingType.T);

        double knife = cutOnly ? 2356.92 : 2373.57;

        var steps = new[]
        {
        new SimulationStep(1, 470.65, 900.01, 0, 1u << 16, false, knife, ""),
        new SimulationStep(2, 487.30, 16.65, 0, 0u, cutOnly, knife, ""),
        new SimulationStep(3, 503.95, 16.65, 0, 1u << 16, !cutOnly, knife, "")
    };

        Assert.Empty(validator.ValidateDisplacements(detail, steps));

        var errors = validator.ValidatePeriod(detail, steps);

        Assert.Single(errors);
        Assert.Contains(cutOnly ? "cięcie bez aktywnych stempli" : "pusty takt", errors[0]);
    }

    [Theory]
    [InlineData(894.00, 970.15, 900.00, 2773.15, true)]
    [InlineData(894.01, 970.16, 900.01, 2773.18, false)]
    public void ValidateDisplacements_SingleCycle_RespectsLimit(double length, double delta, double displacement, double knife, bool expectedValid)
    {
        var validator = new ProductionValidator(new MachineConfig());
        var detail = new DetailConfig(length, 440, 440, 33.30, CuttingType.T);

        var steps = new[]
        {
        new SimulationStep(1, delta, displacement, 0, 1u << 31, true, knife, "")
    };

        Assert.Empty(validator.ValidatePeriod(detail, steps));
        Assert.Empty(validator.ValidateKnife(detail, steps));

        var errors = validator.ValidateDisplacements(detail, steps);

        Assert.Equal(expectedValid, errors.Count == 0);
    }

    [Theory]
    [InlineData(0u, "Brakujące:")]
    [InlineData(0x00030000u, "Nieplanowane:")]
    [InlineData(0x00018000u, "Powielone:")]
    public void ValidatePeriod_InvalidOperations_ReportsErrors(uint mask, string expectedError)
    {
        var validator = new ProductionValidator(new MachineConfig());
        var detail = new DetailConfig(927.31, 440.01, 450, 33.30, CuttingType.T);

        var steps = new[]
        {
        new SimulationStep(1, 470.65, 900.01, 0, mask, false, 2373.57, ""),
        new SimulationStep(2, 503.95, 33.30, 0, 1u << 16, true, 2373.57, "")
    };

        var errors = validator.ValidatePeriod(detail, steps);

        Assert.Contains(errors, error => error.StartsWith(expectedError));
    }

    [Theory]
    [InlineData(0.00, 33.30, "niedodatni przesuw")]
    [InlineData(-0.01, 33.30, "niedodatni przesuw")]
    [InlineData(900.00, 33.31, "oczekiwano")]
    [InlineData(900.01, 33.31, "Nieprawidłowa suma przesuwów")]
    public void ValidateDisplacements_InvalidDisplacements_ReportsErrors(double first, double second, string expectedError)
    {
        var machine = new MachineConfig { MaxDisplacement = 950 };
        var validator = new ProductionValidator(machine);
        var detail = new DetailConfig(927.31, 440.01, 450, 33.30, CuttingType.T);

        var steps = new[]
        {
        new SimulationStep(1, 470.65, first, 0, 1u << 16, false, 2373.57, ""),
        new SimulationStep(2, 503.95, second, 0, 1u << 16, true, 2373.57, "")
    };

        var errors = validator.ValidateDisplacements(detail, steps);

        Assert.Contains(errors, error => error.Contains(expectedError));
    }

    [Theory]
    [InlineData(false, false, 2373.57, 2373.57, "Nieprawidłowa liczba cięć")]
    [InlineData(true, true, 2373.57, 2373.57, "Nieprawidłowa liczba cięć")]
    [InlineData(false, true, 2373.58, 2373.58, "nieprawidłowa pozycja cięcia")]
    [InlineData(false, true, 2373.56, 2373.57, "zmiana pozycji gilotyny")]
    [InlineData(false, true, 1440.26, 1440.26, "Pozycja gilotyny poza zakresem")]
    public void ValidateKnife_InvalidCut_ReportsErrors(bool firstCut, bool secondCut, double firstKnife, double secondKnife, string expectedError)
    {
        var validator = new ProductionValidator(new MachineConfig());
        var detail = new DetailConfig(927.31, 440.01, 450, 33.30, CuttingType.T);

        var steps = new[]
        {
        new SimulationStep(1, 470.65, 900.01, 0, 1u << 16, firstCut, firstKnife, ""),
        new SimulationStep(2, 503.95, 33.30, 0, 1u << 16, secondCut, secondKnife, "")
    };

        var errors = validator.ValidateKnife(detail, steps);

        Assert.Contains(errors, error => error.Contains(expectedError));
    }
}