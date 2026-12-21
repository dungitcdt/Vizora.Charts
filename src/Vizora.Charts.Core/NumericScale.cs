using System;

namespace Vizora.Charts;

public enum BravoNumericScaleUnitEnum : byte
{
    None,
    Thousand,
    TenThousand,
    HundredThousand,
    Million,
    TenMillion,
    HundredMillion,
    Billion,
    TenBillion,
    HundredBillion,
    Trillion
}

public static class NumericScale
{
    // Keep persisted enum values independent of the display factors.
    public static double GetDivisor(this BravoNumericScaleUnitEnum unit)
    {
        return unit switch
        {
            BravoNumericScaleUnitEnum.None => 1,
            BravoNumericScaleUnitEnum.Thousand => 1_000,
            BravoNumericScaleUnitEnum.TenThousand => 10_000,
            BravoNumericScaleUnitEnum.HundredThousand => 100_000,
            BravoNumericScaleUnitEnum.Million => 1_000_000,
            BravoNumericScaleUnitEnum.TenMillion => 10_000_000,
            BravoNumericScaleUnitEnum.HundredMillion => 100_000_000,
            BravoNumericScaleUnitEnum.Billion => 1_000_000_000,
            BravoNumericScaleUnitEnum.TenBillion => 10_000_000_000,
            BravoNumericScaleUnitEnum.HundredBillion => 100_000_000_000,
            BravoNumericScaleUnitEnum.Trillion => 1_000_000_000_000,
            _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null)
        };
    }
}

public sealed partial class ChartModel
{
    private BravoNumericScaleUnitEnum numericScaleUnit;
    private BravoNumericScaleUnitEnum? secondaryNumericScaleUnit;

    /// <summary>Divides displayed values before formatting. Source values stay unchanged.</summary>
    public BravoNumericScaleUnitEnum NumericScaleUnit
    {
        get => numericScaleUnit;
        set
        {
            _ = value.GetDivisor();
            Set(ref numericScaleUnit, value);
        }
    }

    /// <summary>Null inherits NumericScaleUnit. Use None for an unscaled secondary axis.</summary>
    public BravoNumericScaleUnitEnum? SecondaryNumericScaleUnit
    {
        get => secondaryNumericScaleUnit;
        set
        {
            _ = value?.GetDivisor();
            Set(ref secondaryNumericScaleUnit, value);
        }
    }

    public string FormatValue(double value, ValueAxis axis = ValueAxis.Primary, string format = "G10")
    {
        var secondary = axis == ValueAxis.Secondary;
        var unit = secondary ? SecondaryNumericScaleUnit ?? NumericScaleUnit : NumericScaleUnit;
        var formatter = secondary ? SecondaryValueFormatter : ValueFormatter;
        var scaled = value / unit.GetDivisor();
        return formatter?.Invoke(scaled) ?? scaled.ToString(format);
    }
}
