using NoMapOverhaul.Drawing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>When a line's mesh may be kept for a drawing that has only moved.</summary>
internal static class StrokeReuseTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("a short segment turning round inside the point tolerance rebuilds the line", ShortSegmentTurningRebuilds),
        ("a panned line keeps its mesh through float rounding", PannedLineKeepsMesh),
        ("a line doubling back rebuilds even when its segments hold", DoublingBackRebuilds),
    };

    private static void ShortSegmentTurningRebuilds()
    {
        (float X, float Y)[] then = { (-10f, 0f), (0f, 0f), (0f, 0.004f) };
        (float X, float Y)[] now = { (-10f, 0f), (0f, 0f), (0f, -0.004f) };
        var moved = Math.Abs(now[2].Y - then[2].Y);
        Expect(moved <= 0.01f, $"the end moved {moved}, expected it inside a half width of 1's tolerance");
        Expect(Held(now, then, 0), "the long segment did not change");
        Expect(!Held(now, then, 1), "the short segment turned round, so its join changes and the mesh must rebuild");
    }

    private static void PannedLineKeepsMesh()
    {
        (float X, float Y)[] then = { (1830.17f, 912.43f), (1841.06f, 917.88f), (1846.51f, 928.77f) };
        var now = then.Select(p => (X: p.X - 211.37f, Y: p.Y + 97.91f)).ToArray();
        Expect(Held(now, then, 0) && Held(now, then, 1), "a pure pan changed a segment beyond float rounding");
    }

    private static void DoublingBackRebuilds()
    {
        (float X, float Y)[] then = { (-1f, 0f), (0f, 0f), (-1f, 0f) };
        (float X, float Y)[] now = { (-1f, 0f), (0f, 0f), (-1f, 0.002f) };
        Expect(Held(now, then, 0) && Held(now, then, 1), "both segments held to a hundredth of their length");
        Expect(StrokeReuse.NearReversal(1f, 0f, -1f, 0.002f), "a turn just short of a reversal must rebuild");
        Expect(StrokeReuse.NearReversal(1f, 0f, -1f, 0f), "a full reversal must rebuild");
        Expect(!StrokeReuse.NearReversal(1f, 0f, -1f, 0.2f), "a turn of about 169 degrees has a stable mitre");
        Expect(!StrokeReuse.NearReversal(1f, 0f, 0f, 0f), "a zero-length segment is no reversal");
    }

    private static bool Held((float X, float Y)[] now, (float X, float Y)[] then, int from) =>
        StrokeReuse.SegmentHeld(now[from + 1].X - now[from].X, now[from + 1].Y - now[from].Y,
            then[from + 1].X - then[from].X, then[from + 1].Y - then[from].Y);
}
