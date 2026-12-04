using System.Numerics;
using NoMapOverhaul.Hud;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class FormationReadoutTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("formation range, closure and relative altitude come from the offset and both velocities", MeasuresState),
        ("formation range shows feet under a nautical mile, metres under a kilometre, then tenths and whole numbers", FormatsRange),
        ("formation closure and relative altitude are signed, and 0 unsigned", FormatsSignedValues),
        ("formation ETA is range over closure, a dash below 5 kt of closure or from an hour up", PinsEtaPolicy),
        ("formation lines read the same for a pinned closing friendly in both unit families", PinsLines),
    };

    private static void MeasuresState()
    {
        var closing = FormationReadout.Measure(new Vector3(0, 300, 1000), new Vector3(0, 0, 200), new Vector3(0, 0, 150));
        ExpectNear(closing.RangeMeters, 1044.03f, "slant range");
        ExpectNear(closing.ClosureMetersPerSecond, 47.89f, "closing speed along the line of sight");
        ExpectNear(closing.RelativeAltitudeMeters, 300f, "friendly above");

        var opening = FormationReadout.Measure(new Vector3(0, -300, 1000), new Vector3(0, 0, 150), new Vector3(0, 0, 200));
        ExpectNear(opening.ClosureMetersPerSecond, -47.89f, "opening is negative");
        ExpectNear(opening.RelativeAltitudeMeters, -300f, "friendly below");

        var abeam = FormationReadout.Measure(new Vector3(1000, 0, 0), new Vector3(0, 0, 200), new Vector3(0, 0, 200));
        ExpectNear(abeam.ClosureMetersPerSecond, 0f, "parked abeam in formation");

        var crossing = FormationReadout.Measure(new Vector3(1000, 0, 0), new Vector3(0, 0, 200), Vector3.Zero);
        ExpectNear(crossing.ClosureMetersPerSecond, 0f, "flying across the line of sight closes nothing yet");

        var same = FormationReadout.Measure(Vector3.Zero, new Vector3(0, 0, 200), Vector3.Zero);
        ExpectNear(same.RangeMeters, 0f, "zero range");
        ExpectNear(same.ClosureMetersPerSecond, 0f, "zero range has no closure");
    }

    private static void FormatsRange()
    {
        ExpectText(FormationReadout.Range(0f, FormationUnits.Imperial), "0ft");
        ExpectText(FormationReadout.Range(15f, FormationUnits.Imperial), "50ft");
        ExpectText(FormationReadout.Range(1851f, FormationUnits.Imperial), "6070ft");
        ExpectText(FormationReadout.Range(1852f, FormationUnits.Imperial), "1.0nm");
        ExpectText(FormationReadout.Range(18333f, FormationUnits.Imperial), "9.9nm");
        ExpectText(FormationReadout.Range(18450f, FormationUnits.Imperial), "10nm");
        ExpectText(FormationReadout.Range(92600f, FormationUnits.Imperial), "50nm");
        ExpectText(FormationReadout.Range(float.NaN, FormationUnits.Imperial), "0ft");

        ExpectText(FormationReadout.Range(0f, FormationUnits.Metric), "0m");
        ExpectText(FormationReadout.Range(994f, FormationUnits.Metric), "990m");
        ExpectText(FormationReadout.Range(996f, FormationUnits.Metric), "1.0km");
        ExpectText(FormationReadout.Range(4260f, FormationUnits.Metric), "4.3km");
        ExpectText(FormationReadout.Range(9960f, FormationUnits.Metric), "10km");
        ExpectText(FormationReadout.Range(123400f, FormationUnits.Metric), "123km");
    }

    private static void FormatsSignedValues()
    {
        ExpectText(FormationReadout.Closure(0f, FormationUnits.Imperial), "0kt");
        ExpectText(FormationReadout.Closure(-0.2f, FormationUnits.Imperial), "0kt");
        ExpectText(FormationReadout.Closure(51.4444f, FormationUnits.Imperial), "+100kt");
        ExpectText(FormationReadout.Closure(-10f, FormationUnits.Imperial), "-19kt");
        ExpectText(FormationReadout.Closure(10f, FormationUnits.Metric), "+36km/h");
        ExpectText(FormationReadout.Closure(-10f, FormationUnits.Metric), "-36km/h");

        ExpectText(FormationReadout.RelativeAltitude(1f, FormationUnits.Imperial), "0ft");
        ExpectText(FormationReadout.RelativeAltitude(2f, FormationUnits.Imperial), "+10ft");
        ExpectText(FormationReadout.RelativeAltitude(-381f, FormationUnits.Imperial), "-1250ft");
        ExpectText(FormationReadout.RelativeAltitude(3048f, FormationUnits.Imperial), "+10000ft");
        ExpectText(FormationReadout.RelativeAltitude(0.4f, FormationUnits.Metric), "0m");
        ExpectText(FormationReadout.RelativeAltitude(-12.4f, FormationUnits.Metric), "-12m");
    }

    private static void PinsEtaPolicy()
    {
        var floor = FormationReadout.EtaMinClosureKnots * FormationReadout.MetersPerSecondPerKnot;
        ExpectText(FormationReadout.Eta(FormationReadout.EtaSeconds(1000f, floor)), "6:28");
        ExpectText(FormationReadout.Eta(FormationReadout.EtaSeconds(1000f, 2.5f)), "-");
        ExpectText(FormationReadout.Eta(FormationReadout.EtaSeconds(1000f, 0f)), "-");
        ExpectText(FormationReadout.Eta(FormationReadout.EtaSeconds(1000f, -50f)), "-");
        ExpectText(FormationReadout.Eta(FormationReadout.EtaSeconds(1000f, float.NaN)), "-");
        ExpectText(FormationReadout.Eta(FormationReadout.EtaSeconds(1000f, 10f)), "1:40");
        ExpectText(FormationReadout.Eta(FormationReadout.EtaSeconds(0f, 10f)), "0:00");
        ExpectText(FormationReadout.Eta(FormationReadout.EtaSeconds(35999f, 10f)), "59:59");
        ExpectText(FormationReadout.Eta(FormationReadout.EtaSeconds(36000f, 10f)), "-");
        ExpectText(FormationReadout.Eta(5), "0:05");
        ExpectText(FormationReadout.Eta(65), "1:05");
    }

    private static void PinsLines()
    {
        var state = FormationReadout.Measure(new Vector3(0, 300, 1000), new Vector3(0, 0, 200), new Vector3(0, 0, 150));
        ExpectText(FormationReadout.PositionLines(state, FormationUnits.Imperial), "RNG 3430ft\nALT +980ft");
        ExpectText(FormationReadout.RateLines(state, FormationUnits.Imperial), "Vc +93kt\nETA 0:21");
        ExpectText(FormationReadout.PositionLines(state, FormationUnits.Metric), "RNG 1.0km\nALT +300m");
        ExpectText(FormationReadout.RateLines(state, FormationUnits.Metric), "Vc +172km/h\nETA 0:21");

        var opening = FormationReadout.Measure(new Vector3(0, -300, 20000), new Vector3(0, 0, 150), new Vector3(0, 0, 200));
        ExpectText(FormationReadout.PositionLines(opening, FormationUnits.Imperial), "RNG 11nm\nALT -980ft");
        ExpectText(FormationReadout.RateLines(opening, FormationUnits.Imperial), "Vc -97kt\nETA -");
    }

    private static void ExpectNear(float actual, float expected, string what) =>
        Expect(MathF.Abs(actual - expected) < 0.01f, $"{what}: expected {expected}, got {actual}");
}
