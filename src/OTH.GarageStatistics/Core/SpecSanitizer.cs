using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// Makes a spec safe for the stats (spec 6.9): a non-finite required field becomes 0, a non-finite optional one
/// unknown, the torque curve keeps its finite points sorted by rpm, and the max rpm is made usable. Each fix is
/// described so the game layer can warn once per cause.
/// </summary>
internal static class SpecSanitizer
{
    /// <summary>Above this the max rpm is taken as a reading error, and clamped.</summary>
    public const double MaxRpmCeiling = 100_000;

    public static CarSpec Sanitize(CarSpec spec, ICollection<string> fixes)
    {
        string id = spec.Id;
        TorquePoint[] curve = [.. spec.TorqueCurve
            .Where(point => double.IsFinite(point.Rpm) && double.IsFinite(point.TorqueNm))
            .OrderBy(point => point.Rpm)];
        int droppedPoints = spec.TorqueCurve.Count - curve.Length;
        if (droppedPoints > 0)
        {
            fixes.Add(Describe(id, $"torque curve: {droppedPoints} point(s) with a non-finite value dropped"));
        }

        double[] gears = [.. spec.ForwardGearRatios.Where(ratio => double.IsFinite(ratio) && ratio > 0)];
        int droppedGears = spec.ForwardGearRatios.Count - gears.Length;
        if (droppedGears > 0)
        {
            fixes.Add(Describe(id, $"{droppedGears} forward gear ratio(s) not finite or not positive dropped"));
        }

        return spec with
        {
            MassKg = Required(spec.MassKg, "mass", id, fixes),
            TorqueCurve = curve,
            MaxRpm = UsableMaxRpm(spec.MaxRpm, curve, id, fixes),
            SpeedLimitKmh = Optional(spec.SpeedLimitKmh, "speed limit", id, fixes),
            ForwardGearRatios = gears,
            FinalDrive = Required(spec.FinalDrive, "final drive", id, fixes),
            HighRangeRatio = Required(spec.HighRangeRatio, "high range ratio", id, fixes),
            LowRangeRatio = Optional(spec.LowRangeRatio, "low range ratio", id, fixes),
            DrivelineEfficiency = Required(spec.DrivelineEfficiency, "driveline efficiency", id, fixes),
            WheelRadiusM = Required(spec.WheelRadiusM, "wheel radius", id, fixes),
            TireWidthM = Optional(spec.TireWidthM, "tire width", id, fixes),
            TireLateralGrip = Required(spec.TireLateralGrip, "lateral grip", id, fixes),
            TireLongitudinalGrip = Required(spec.TireLongitudinalGrip, "longitudinal grip", id, fixes),
            WheelbaseM = Required(spec.WheelbaseM, "wheelbase", id, fixes),
            TrackWidthM = Required(spec.TrackWidthM, "track width", id, fixes),
            CogHeightM = Required(spec.CogHeightM, "CoG height", id, fixes),
            CogToRearAxleM = Required(spec.CogToRearAxleM, "CoG to rear axle", id, fixes),
            GroundClearanceM = Required(spec.GroundClearanceM, "ground clearance", id, fixes),
            SuspensionTravelM = Required(spec.SuspensionTravelM, "suspension travel", id, fixes),
            MaxSteerAngleDeg = Required(spec.MaxSteerAngleDeg, "max steer angle", id, fixes),
            WinchMaxTensionN = Required(spec.WinchMaxTensionN, "winch max tension", id, fixes),
            WinchRangeM = Optional(spec.WinchRangeM, "winch range", id, fixes),
        };
    }

    private static double UsableMaxRpm(double maxRpm, TorquePoint[] curve, string id, ICollection<string> fixes)
    {
        if (!double.IsFinite(maxRpm) || maxRpm <= 0)
        {
            double fallback = curve.Length > 0 ? curve[^1].Rpm : 1;
            fixes.Add(Describe(id, $"max rpm {Number(maxRpm)} not usable, {Number(fallback)} used"));
            return fallback;
        }

        if (maxRpm > MaxRpmCeiling)
        {
            fixes.Add(Describe(id, $"max rpm {Number(maxRpm)} clamped to {Number(MaxRpmCeiling)}"));
            return MaxRpmCeiling;
        }

        return maxRpm;
    }

    private static double Required(double value, string field, string id, ICollection<string> fixes)
    {
        if (double.IsFinite(value))
        {
            return value;
        }

        fixes.Add(Describe(id, $"{field} {Number(value)}, 0 used"));
        return 0;
    }

    private static double? Optional(double? value, string field, string id, ICollection<string> fixes)
    {
        if (value is not { } known || double.IsFinite(known))
        {
            return value;
        }

        fixes.Add(Describe(id, $"{field} {Number(known)}, taken as unknown"));
        return null;
    }

    private static string Describe(string id, string fix) => $"{id}: {fix}";

    private static string Number(double value) => value.ToString(CultureInfo.InvariantCulture);
}
