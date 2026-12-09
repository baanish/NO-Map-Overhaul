using NoMapOverhaul.Hud;
using NoMapOverhaul.MapTools;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class FormationRangeTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("formation range includes the limit itself and excludes an aircraft beyond it", FiltersBySlantRange),
        ("unlimited formation range includes distances beyond 50 nautical miles", NoDistanceLimit),
        ("formation range slider gives finer steps near ownship and ends at Unlimited", PinsSliderValues),
        ("formation range slider steps round-trip without duplicate distances", RoundTripsSliderValues),
        ("formation range labels convert the same physical distance to the selected unit", FormatsSliderValues),
    };

    private static void FiltersBySlantRange()
    {
        Expect(FormationRange.Includes(185.2f, FormationRange.MinNauticalMiles), "0.1 nm includes 185.2 m");
        Expect(!FormationRange.Includes(186f, FormationRange.MinNauticalMiles), "0.1 nm excludes 186 m");
        Expect(FormationRange.Includes(9260f, FormationRange.DefaultNauticalMiles), "5 nm includes 9260 m");
        Expect(!FormationRange.Includes(9261f, FormationRange.DefaultNauticalMiles), "5 nm excludes 9261 m");
    }

    private static void NoDistanceLimit()
    {
        Expect(!FormationRange.Includes(200_000f, FormationRange.MaxNauticalMiles), "50 nm is finite");
        Expect(FormationRange.Includes(200_000f, FormationRange.UnlimitedNauticalMiles), "Unlimited includes 200 km");
    }

    private static void PinsSliderValues()
    {
        Expect(FormationRange.NauticalMilesAtStep(0) == 0.1f, "left end is 0.1 nm");
        Expect(FormationRange.NauticalMilesAtStep(1) == 0.2f, "first step is 0.1 nm");
        Expect(FormationRange.NauticalMilesAtStep(9) == 1f, "1 nm is the tenth position");
        Expect(FormationRange.NauticalMilesAtStep(10) == 1.5f, "step after 1 nm is 0.5 nm");
        Expect(FormationRange.NauticalMilesAtStep(17) == 5f, "the default is an exact slider value");
        Expect(FormationRange.NauticalMilesAtStep(27) == 10f, "10 nm is an exact slider value");
        Expect(FormationRange.NauticalMilesAtStep(28) == 12f, "step after 10 nm is 2 nm");
        Expect(FormationRange.NauticalMilesAtStep(47) == 50f, "50 nm is the last finite value");
        Expect(FormationRange.NauticalMilesAtStep(48) == FormationRange.UnlimitedNauticalMiles, "right end is Unlimited");
    }

    private static void RoundTripsSliderValues()
    {
        var previous = 0f;
        for (var step = 0; step <= FormationRange.LastSliderStep; step++)
        {
            var miles = FormationRange.NauticalMilesAtStep(step);
            Expect(miles > previous, $"step {step} should increase the range");
            Expect(FormationRange.SliderStepAt(miles) == step, $"step {step} should round-trip");
            previous = miles;
        }

        Expect(FormationRange.SliderStepAt(0.21f) == 1, "a manually entered value maps to the nearest step");
        Expect(FormationRange.SliderStepAt(49.9f) == 47, "a finite value stays off Unlimited");
    }

    private static void FormatsSliderValues()
    {
        Expect(FormationRange.FormatLimit(5f, DistanceUnit.NauticalMiles) == "5 nm", "nautical miles");
        Expect(FormationRange.FormatLimit(5f, DistanceUnit.Kilometres) == "9.26 km", "kilometres");
        Expect(FormationRange.FormatLimit(5f, DistanceUnit.StatuteMiles) == "5.75 mi", "statute miles");
        Expect(FormationRange.FormatLimit(0.1f, DistanceUnit.Kilometres) == "0.19 km", "sub-kilometre limit");
        Expect(FormationRange.FormatLimit(51f, DistanceUnit.StatuteMiles) == "Unlimited", "Unlimited has no unit");
    }
}
