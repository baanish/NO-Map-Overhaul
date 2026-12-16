using System.Numerics;
using NoMapOverhaul.Hud;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class SupplyPickerTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("supply tags: the two nearest ammo and the two nearest fuel sources within range", TwoOfEachKind),
        ("supply tags: a pile of trucks bunched on screen is one tag with their total stock", BunchedSourcesShareATag),
        ("supply tags: a bunched tag is short only when no one source covers the rearm", BunchShortOnlyWhenNoSourceCovers),
        ("supply tags: ! when a source holds less than a full rearm needs, never for a full aircraft", ShortOfRearm),
        ("supply tags: rearm need counts missing rounds by mass, skipping cargo and massless stations", RearmNeed),
        ("supply tags: text reads distance, ammo and !", Text),
    };

    private static SupplyCandidate Ammo(float meters, float x, float kg = 1000f) => new(SupplyKind.Ammo, meters, new Vector2(x, 500f), kg);
    private static SupplyCandidate Fuel(float meters, float x) => new(SupplyKind.Fuel, meters, new Vector2(x, 500f));

    private static List<SupplyTag> Pick(List<SupplyCandidate> candidates, float need = 0f, int perKind = SupplyPicker.DefaultPerKind)
    {
        var tags = new List<SupplyTag>();
        SupplyPicker.Pick(candidates, SupplyPicker.DefaultRangeKm * 1000f, perKind, need, tags, new List<int>());
        return tags;
    }

    private static void TwoOfEachKind()
    {
        var candidates = new List<SupplyCandidate>
        {
            Ammo(3000f, 100f), Fuel(900f, 300f), Ammo(1200f, 500f), Fuel(4000f, 700f), Ammo(400f, 900f),
            Fuel(2500f, 1100f), Ammo(5001f, 1300f), Fuel(6000f, 1500f), Ammo(4999f, 1700f),
        };
        var tags = Pick(candidates);
        Expect(tags.Count == 4, $"expected 2 + 2 tags, got {tags.Count}");
        Expect(tags[0].Nearest == 4 && tags[1].Nearest == 2, "ammo: 400 m then 1200 m");
        Expect(tags[2].Nearest == 1 && tags[3].Nearest == 5, "fuel: 900 m then 2500 m");
        Expect(Pick(candidates, perKind: 3).Count == 6, "3 per kind gives 6 tags");
        Expect(Pick(new List<SupplyCandidate> { Ammo(5001f, 0f), Fuel(6000f, 400f) }).Count == 0, "nothing past 5 km");
    }

    private static void BunchedSourcesShareATag()
    {
        var candidates = new List<SupplyCandidate>();
        for (var i = 0; i < 12; i++)
        {
            candidates.Add(Ammo(2000f + i * 10f, 600f + i * 3f));
        }

        candidates.Add(Ammo(3000f, 1200f));
        candidates.Add(Ammo(3500f, 1600f));
        var tags = Pick(candidates);
        Expect(tags.Count == 2, $"twelve trucks and one more source make two tags, got {tags.Count}");
        Expect(tags[0].Nearest == 0 && tags[0].AmmoKg == 12000f, $"the pile's tag sits on its nearest truck and holds all 12 trucks' 12000 kg, got {tags[0].AmmoKg}");
        Expect(tags[1].Nearest == 12 && tags[1].AmmoKg == 1000f, "the next source keeps its own tag");

        var apart = Pick(new List<SupplyCandidate> { Ammo(1000f, 0f), Ammo(1100f, SupplyPicker.BunchDistance + 1f) });
        Expect(apart.Count == 2 && apart[0].AmmoKg == 1000f, "sources just over the bunching distance apart get a tag each");
        var mixed = Pick(new List<SupplyCandidate> { Ammo(1000f, 0f), Fuel(1000f, 0f) });
        Expect(mixed.Count == 2, "a fuel source never folds into an ammo tag");
    }

    private static void BunchShortOnlyWhenNoSourceCovers()
    {
        var tags = Pick(new List<SupplyCandidate> { Ammo(1000f, 0f, 50f), Ammo(1100f, 10f, 800f), Ammo(1200f, 20f, 300f) }, need: 600f);
        Expect(tags.Count == 1 && tags[0].AmmoKg == 1150f && !tags[0].ShortOfRearm, "the bunch shows its total, and its fullest truck covers the rearm");
        tags = Pick(new List<SupplyCandidate> { Ammo(1000f, 0f, 50f), Ammo(1100f, 10f, 500f) }, need: 600f);
        Expect(tags[0].AmmoKg == 550f && tags[0].ShortOfRearm, "no truck in the bunch covers the rearm, though together they hold 550 of the 600 kg");
        tags = Pick(new List<SupplyCandidate> { Fuel(1000f, 0f) }, need: 600f);
        Expect(!tags[0].ShortOfRearm, "fuel is never short");
    }

    private static void ShortOfRearm()
    {
        Expect(SupplyPicker.ShortOfRearm(599.9f, 600f), "short by a fraction");
        Expect(!SupplyPicker.ShortOfRearm(600f, 600f), "exactly enough");
        Expect(!SupplyPicker.ShortOfRearm(0f, 0f), "an empty source and a full aircraft");
    }

    private static void RearmNeed()
    {
        var stations = new List<(int Full, int Loaded, float MassPerRound, bool Cargo)>
        {
            (500, 200, 0.5f, false), // gun: 300 rounds missing
            (4, 1, 150f, false),     // missiles: 3 missing
            (2, 0, 900f, true),      // cargo is never rearmed
            (6, 0, 0f, false),       // no mass per round, never rearmed
            (2, 2, 300f, false),     // full
        };
        Expect(SupplyPicker.RearmNeedKg(stations) == 300 * 0.5f + 3 * 150f, $"expected 600 kg, got {SupplyPicker.RearmNeedKg(stations)}");
    }

    private static void Text()
    {
        ExpectText(SupplyText.Line("1.2nm", null, false), "1.2nm");
        ExpectText(SupplyText.Line("2.4nm", "1.8t", false), "2.4nm 1.8t");
        ExpectText(SupplyText.Line("850m", "420kg", true), "850m 420kg !");
    }
}
