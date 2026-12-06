using NoMapOverhaul.MapTools;
using NoMapOverhaul.Wind;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class WindReadoutTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("wind arrow points downwind and the label gives the bearing the wind blows from", PointsDownwind),
        ("wind label reads the from bearing and speed in the map's units", PinsLabels),
        ("wind under 1 kt reads CALM, 1 kt and up shows its bearing", PinsCalmThreshold),
    };

    private static void PointsDownwind()
    {
        var eastward = WindReadout.From(6f, 0f);
        ExpectNear(eastward.DownwindDegrees, 90f, "blowing east");
        ExpectNear(eastward.FromDegrees, 270f, "a westerly");
        ExpectNear(eastward.SpeedMetersPerSecond, 6f, "speed");

        var southwestward = WindReadout.From(-10f, -10f);
        ExpectNear(southwestward.DownwindDegrees, 225f, "blowing south-west");
        ExpectNear(southwestward.FromDegrees, 45f, "a north-easterly");

        var southward = WindReadout.From(0f, -5f);
        ExpectNear(southward.DownwindDegrees, 180f, "blowing south");
        ExpectNear(southward.FromDegrees, 0f, "a northerly");
    }

    private static void PinsLabels()
    {
        ExpectText(WindReadout.From(6.17333f, 0f).Text(DistanceUnit.NauticalMiles), "270° 12kt");
        ExpectText(WindReadout.From(-10f, -10f).Text(DistanceUnit.NauticalMiles), "045° 27kt");
        ExpectText(WindReadout.From(-10f, -10f).Text(DistanceUnit.Kilometres), "045° 51km/h");
        ExpectText(WindReadout.From(0f, -5f).Text(DistanceUnit.NauticalMiles), "000° 10kt");
        ExpectText(WindReadout.From(0f, 5f).Text(DistanceUnit.StatuteMiles), "180° 11mph");
    }

    private static void PinsCalmThreshold()
    {
        Expect(WindReadout.From(0f, 0f).Calm, "no wind is calm");
        ExpectText(WindReadout.From(0f, 0f).Text(DistanceUnit.NauticalMiles), "CALM");
        ExpectText(WindReadout.From(0.3f, 0.3f).Text(DistanceUnit.Kilometres), "CALM");
        Expect(!WindReadout.From(0f, 0.515f).Calm, "1 kt is not calm");
        ExpectText(WindReadout.From(0f, 0.515f).Text(DistanceUnit.NauticalMiles), "180° 1kt");
    }

    private static void ExpectNear(float actual, float expected, string what) =>
        Expect(MathF.Abs(actual - expected) < 0.01f, $"{what}: expected {expected}, got {actual}");
}
