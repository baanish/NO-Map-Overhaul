using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Track;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class EmergencyStatusTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("min fuel starts at 15% of capacity", MinFuelThreshold),
        ("an engine damaged or failed with another running is pan pan, every engine failed is mayday", Engines),
        ("any part off is pan pan, more than 12% of parts off is mayday", Structure),
        ("mayday outranks pan pan, which outranks min fuel, and landing clears every status", Precedence),
        ("the data block names each status, and none adds no line", BlockLines),
        ("persistent low fuel stays quiet with map tools off", ToolsOff),
        ("mayday and pan pan draw red, min fuel amber, and none no colour", LineColors),
    };

    private static AircraftCondition Condition(float fuel = 0.5f, int engines = 2, int failed = 0, int damaged = 0, float detached = 0f,
        bool landed = false) => new(fuel, engines, failed, damaged, detached, landed);

    private static void MinFuelThreshold()
    {
        Expect(EmergencyRules.Infer(Condition(fuel: 0.15f)) == Emergency.MinFuel, "15% is min fuel");
        Expect(EmergencyRules.Infer(Condition(fuel: 0.151f)) == Emergency.None, "just over 15% is nothing");
        Expect(EmergencyRules.Infer(Condition(fuel: 0f)) == Emergency.MinFuel, "empty tanks are min fuel");
    }

    private static void Engines()
    {
        Expect(EmergencyRules.Infer(Condition(damaged: 1)) == Emergency.PanPan, "a damaged engine is pan pan");
        Expect(EmergencyRules.Infer(Condition(failed: 1, damaged: 1)) == Emergency.PanPan, "one of two engines failed is pan pan");
        Expect(EmergencyRules.Infer(Condition(failed: 2, damaged: 2)) == Emergency.Mayday, "both engines failed is mayday");
        Expect(EmergencyRules.Infer(Condition(engines: 1, damaged: 1)) == Emergency.PanPan, "a single engine damaged and running is pan pan");
        Expect(EmergencyRules.Infer(Condition(engines: 1, failed: 1, damaged: 1)) == Emergency.Mayday, "a single engine failed is mayday");
        Expect(EmergencyRules.Infer(Condition(engines: 0)) == Emergency.None, "an aircraft with no engines the game reports on is nothing");
    }

    private static void Structure()
    {
        Expect(EmergencyRules.Infer(Condition(detached: 0.01f)) == Emergency.PanPan, "one part off is pan pan");
        Expect(EmergencyRules.Infer(Condition(detached: 0.12f)) == Emergency.PanPan, "12% off is still pan pan");
        Expect(EmergencyRules.Infer(Condition(detached: 0.121f)) == Emergency.Mayday, "past 12% off is mayday");
    }

    private static void Precedence()
    {
        Expect(EmergencyRules.Infer(Condition(fuel: 0.05f, damaged: 1)) == Emergency.PanPan, "pan pan outranks min fuel");
        Expect(EmergencyRules.Infer(Condition(fuel: 0.05f, failed: 2, damaged: 2, detached: 0.05f)) == Emergency.Mayday, "mayday outranks the rest");
        Expect(EmergencyRules.Infer(Condition(fuel: 0.05f, failed: 2, damaged: 2, detached: 0.3f, landed: true)) == Emergency.None,
            "landed clears every status");
    }

    private static void BlockLines()
    {
        Expect(EmergencyRules.BlockLine(Emergency.Mayday) == "MAYDAY" && EmergencyRules.BlockLine(Emergency.PanPan) == "PAN PAN" &&
            EmergencyRules.BlockLine(Emergency.MinFuel) == "MIN FUEL" && EmergencyRules.BlockLine(Emergency.None) == null, "block lines");
    }

    private static void ToolsOff()
    {
        for (var refresh = 0; refresh < 3; refresh++)
        {
            var status = EmergencyStatus.Update(null, false, 42, Emergency.MinFuel, default, out var log);
            Expect(log == null && status == null, $"refresh {refresh}: {log}");
        }

        var active = EmergencyStatus.Update(null, true, 42, Emergency.MinFuel, default, out var change);
        Expect(active != null && change == "Emergency MIN FUEL active for unit 42.", "report the condition, not delivery");
        var same = EmergencyStatus.Update(active, true, 42, Emergency.MinFuel, default, out var repeat);
        Expect(ReferenceEquals(active, same) && repeat == null, "unchanged status stays quiet");
    }

    private static void LineColors()
    {
        var red = new ShapeColor(255, 64, 64);
        var amber = new ShapeColor(255, 191, 0);
        Expect(EmergencyRules.LineColor(Emergency.Mayday) == red && EmergencyRules.LineColor(Emergency.PanPan) == red, "mayday and pan pan are red");
        Expect(EmergencyRules.LineColor(Emergency.MinFuel) == amber, "min fuel is amber");
        Expect(EmergencyRules.LineColor(Emergency.None) == null, "no emergency is no colour");
    }
}
