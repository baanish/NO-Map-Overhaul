using NoMapOverhaul.MapTools.Track;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// Reading and feeding the Client-Side Renamer's alias list. The samples are in the shape that mod writes: its first-run
/// template, a list with SteamIDs, and files it would refuse or that aren't its list at all.
/// </summary>
internal static class RenamerAliasesTests
{
    private const ulong Pilot = 76561198000000001;
    private const ulong Other = 76561198000000002;

    /// <summary>The template the Renamer writes on first run: two disabled rows keyed by Steam name alone.</summary>
    private const string Template = """
        {
          "schemaVersion": 1,
          "players": [
            {
              "enabled": false,
              "steamId": "",
              "steamName": "ExamplePilot",
              "displayName": "ExamplePilot | Viper 1-1"
            },
            {
              "enabled": false,
              "steamId": "",
              "steamName": "AnotherPilot",
              "displayName": "AnotherPilot | Falcon 2-3"
            }
          ]
        }
        """;

    private const string WithIds = """
        {
          "schemaVersion": 1,
          "players": [
            { "enabled": true, "steamId": "76561198000000001", "steamName": "Baanish", "displayName": "Baanish | Viper 1-1" },
            { "enabled": true, "steamId": "", "steamName": "Baanish", "displayName": "Someone else | Falcon 2-3" }
          ],
          "note": "kept"
        }
        """;

    public static readonly (string Name, Action Test)[] All =
    {
        ("the Renamer's list finds a row by SteamID first, then by Steam name", FindsBySteamIdThenName),
        ("a learned callsign goes into the list as a disabled row, once", AddsDisabledRow),
        ("a list in another shape is read where it can be but never written", OtherShapesReadOnly),
        ("a list the Renamer would refuse is never written", RefusedListsReadOnly),
        ("text that isn't the Renamer's list is ignored", NotAList),
    };

    private static void FindsBySteamIdThenName()
    {
        var aliases = RenamerAliases.Parse(WithIds)!;
        Expect(aliases.TryFind(Pilot, "Baanish", out var display) && display == "Baanish | Viper 1-1", $"expected the SteamID row, got {display}");
        Expect(aliases.TryFind(Other, "Baanish", out display) && display == "Someone else | Falcon 2-3", $"expected the name row, got {display}");
        Expect(!aliases.TryFind(Other, "Nobody", out _), "expected no row for an unknown player");
        Expect(RenamerAliases.Parse(Template)!.TryFind(Other, "ExamplePilot", out display) && display == "ExamplePilot | Viper 1-1",
            "expected a disabled row read too");
    }

    private static void AddsDisabledRow()
    {
        var text = RenamerAliases.Parse(Template)!.WithPlayer(Pilot, "Baanish | Viper 1-1", "Baanish | Viper 1-1");
        Expect(text != null, "expected the template writable");
        var again = RenamerAliases.Parse(text!)!;
        Expect(again.Writable && again.TryFind(Pilot, "anything", out var display) && display == "Baanish | Viper 1-1", "expected the new row by SteamID");
        Expect(text!.Contains("\"enabled\": false", StringComparison.Ordinal) && text.Contains("\"steamId\": \"76561198000000001\"", StringComparison.Ordinal),
            $"expected a disabled row with the SteamID as a string, got {text}");
        Expect(text.Contains("ExamplePilot | Viper 1-1", StringComparison.Ordinal) && text.Contains("AnotherPilot | Falcon 2-3", StringComparison.Ordinal),
            "expected the other rows kept");
        Expect(again.WithPlayer(Pilot, "Baanish | Viper 1-1", "Baanish | Viper 1-1") == null, "expected no second row for the same player");
        Expect(again.WithPlayer(42, "Bot", "Bot | Falcon 2-3") == null, "expected no row for an id that isn't an individual SteamID");
        var kept = RenamerAliases.Parse(WithIds)!.WithPlayer(Other, "Nobody", "Nobody | Falcon 2-4")!;
        Expect(kept.Contains("\"note\": \"kept\"", StringComparison.Ordinal), "expected fields the Renamer doesn't know kept");
    }

    private static void OtherShapesReadOnly()
    {
        var newer = RenamerAliases.Parse(WithIds.Replace("\"schemaVersion\": 1", "\"schemaVersion\": 2", StringComparison.Ordinal))!;
        Expect(!newer.Writable && newer.TryFind(Pilot, "Baanish", out _), "expected a newer schema read but not written");
        Expect(newer.WithPlayer(Other, "Nobody", "Nobody | Falcon 2-4") == null, "expected no write into a newer schema");
        var odd = RenamerAliases.Parse("""{ "schemaVersion": 1, "players": [ { "enabled": "yes", "steamId": 5, "displayName": "X | Y 1-1" } ] }""")!;
        Expect(!odd.Writable && odd.WithPlayer(Other, "Nobody", "Nobody | Falcon 2-4") == null, "expected a row the Renamer would refuse to block writing");
    }

    private static void RefusedListsReadOnly()
    {
        var rows = new[]
        {
            ("an empty display name", """{ "enabled": true, "steamId": "76561198000000003", "steamName": "A", "displayName": " " }"""),
            ("a SteamID that isn't an individual account's", """{ "enabled": true, "steamId": "12345", "steamName": "A", "displayName": "A | B 1-1" }"""),
            ("a SteamID not in canonical form", """{ "enabled": true, "steamId": "076561198000000003", "steamName": "A", "displayName": "A | B 1-1" }"""),
            ("a duplicate SteamID", """{ "enabled": true, "steamId": "76561198000000001", "steamName": "A", "displayName": "A | B 1-1" }"""),
            ("no SteamID and no Steam name", """{ "enabled": true, "steamId": "", "steamName": "", "displayName": "A | B 1-1" }"""),
            ("a duplicate Steam name with no SteamID", """{ "enabled": false, "steamId": "", "steamName": "Baanish", "displayName": "A | B 1-1" }"""),
        };
        foreach (var (what, row) in rows)
        {
            var refused = RenamerAliases.Parse(WithIds.Replace("\"players\": [", "\"players\": [ " + row + ",", StringComparison.Ordinal))!;
            Expect(!refused.Writable && refused.WithPlayer(Other, "Nobody", "Nobody | Falcon 2-4") == null, $"expected no write into a list with {what}");
        }
    }

    private static void NotAList()
    {
        Expect(RenamerAliases.Parse("not json") == null, "expected broken JSON ignored");
        Expect(RenamerAliases.Parse("[1, 2]") == null, "expected an array ignored");
        Expect(RenamerAliases.Parse("""{ "schemaVersion": 1 }""") == null, "expected a file without players ignored");
    }
}
