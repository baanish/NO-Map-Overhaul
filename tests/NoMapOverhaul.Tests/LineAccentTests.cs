using NoMapOverhaul.MapTools;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>Finding the line of a label's text that draws in a colour of its own.</summary>
internal static class LineAccentTests
{
    private static readonly ShapeColor Red = new(255, 64, 64);

    public static readonly (string Name, Action Test)[] All =
    {
        ("an accent finds the line holding its text", FindsTheLine),
        ("an accent takes the last of the matching lines", TakesTheLast),
        ("no line, no colour, or no matching line finds no accent", FindsNothing),
    };

    private static void FindsTheLine()
    {
        var accent = LineAccent.Find("420kt 270\u00b0\nMAYDAY\nZ3", "MAYDAY", Red);
        Expect(accent is { Line: 1, Color: var color } && color == Red, $"expected line 1 in red, got {accent}");
    }

    private static void TakesTheLast()
    {
        var accent = LineAccent.Find("MAYDAY\nZ3\nMAYDAY", "MAYDAY", Red);
        Expect(accent is { Line: 2 }, $"expected the last of the matching lines, got {accent}");
    }

    private static void FindsNothing()
    {
        Expect(LineAccent.Find("MAYDAY\nZ3", null, Red) == null, "expected no accent without a line");
        Expect(LineAccent.Find("MAYDAY\nZ3", "MAYDAY", null) == null, "expected no accent without a colour");
        Expect(LineAccent.Find("MAYDAY\nZ3", "PAN PAN", Red) == null, "expected no accent when no line matches");
        Expect(LineAccent.Find("MAYDAY\nZ3", "MAY", Red) == null, "expected no accent on part of a line");
    }
}
