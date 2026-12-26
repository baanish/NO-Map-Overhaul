using System.Numerics;
using NoMapOverhaul.Relief;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class ReliefTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("light steps pass north in both directions", Turn),
        ("map opacity rises from a clearer cockpit through the original view to solid", Opacity),
        ("the lit face follows the light and level ground stays level", Slopes),
        ("a missing height cache has no samples", Missing),
        ("a height cache requires the same map, game build and dimensions", Identity),
        ("truncation and changed height bytes invalidate the cache", Damaged),
    };

    private static void Opacity()
    {
        const float original = 230f / 255f;
        Expect(MapOpacity.Alpha(original, 1f) == original, "unchanged at default");
        Expect(Math.Abs(MapOpacity.Alpha(original, 1.5f) - 0.978663f) < 0.000001f, "half the visible cockpit brightness");
        Expect(MapOpacity.Alpha(original, 2f) == 1f, "solid");
        for (var i = 50; i < 200; i++)
            Expect(MapOpacity.Alpha(original, i / 100f) < MapOpacity.Alpha(original, (i + 1) / 100f), "increasing opacity");
    }

    private static void Turn()
    {
        Expect(MapLight.Initial == 315 && MapLight.Step == 15, "bearing and step");
        for (int i = 0; i < 360; i += 15)
        {
            Expect(MapLight.Bearing(i + MapLight.Step) == (i + 15) % 360, "clockwise");
            Expect(MapLight.Bearing(i - MapLight.Step) == (i + 345) % 360, "counterclockwise");
        }
        Expect(MapLight.Bearing(-1) == 0 && MapLight.Bearing(338) == 345, "saved angle snapped");
    }

    private static void Slopes()
    {
        static void ExpectNear(float actual, float expected, string label) =>
            Expect(MathF.Abs(actual - expected) < 0.00001f, $"{label}: expected {expected}, got {actual}");

        var sun = MapLight.Sun(MapLight.Initial);
        ExpectNear(sun.X, -0.6123724f, "west");
        ExpectNear(sun.Y, 0.6123724f, "north");
        var eastFace = Vector3.Normalize(Vector3.UnitX + Vector3.UnitZ);
        ExpectNear(Vector3.Dot(eastFace, MapLight.Sun(90)), 0.9659258f, "lit");
        ExpectNear(Vector3.Dot(eastFace, MapLight.Sun(270)), -0.258819f, "shaded");
        for (int angle = 0; angle < 360; angle += 15)
            ExpectNear(Vector3.Dot(Vector3.UnitZ, MapLight.Sun(angle)), 0.5f, "flat");
    }

    private static void Missing() => WithCache((folder, cache) =>
        Expect(cache.Read() == null, "missing"));

    private static void Identity() => WithCache((folder, cache) =>
    {
        byte[] pixels = { 0, 0, 1, 0, 35, 170, 255, 255 };
        cache.Write(pixels);
        Expect(pixels.SequenceEqual(cache.Read()!), "unchanged heights");
        Expect(new HeightCache(folder, "Inverno", "A", 2, 2).Read() == null, "another map");
        Expect(new HeightCache(folder, "Heartland", "A", 4, 1).Read() == null, "another shape");
        var update = new HeightCache(folder, "Heartland", "B", 2, 2);
        Expect(update.Read() == null, "updated game");
        update.Write(pixels);
        Expect(cache.Read() == null && update.Read() != null, "regenerated");
    });

    private static void Damaged() => WithCache((folder, cache) =>
    {
        cache.Write(new byte[8]);
        string path = Directory.GetFiles(folder).Single();
        var bytes = File.ReadAllBytes(path);
        bytes[^1]++;
        File.WriteAllBytes(path, bytes);
        Expect(cache.Read() == null, "wrong pixel");
        File.WriteAllBytes(path, bytes[..^3]);
        Expect(cache.Read() == null, "short file");
    });

    private static void WithCache(Action<string, HeightCache> check)
    {
        string folder = Directory.CreateTempSubdirectory().FullName;
        try { check(folder, new HeightCache(folder, "Heartland", "A", 2, 2)); }
        finally { Directory.Delete(folder, true); }
    }
}
