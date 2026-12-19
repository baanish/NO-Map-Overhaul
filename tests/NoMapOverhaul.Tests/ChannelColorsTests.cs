using NoMapOverhaul.MapTools;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>The per-channel drawing colours' saved list: finding a channel's colour, and setting one.</summary>
internal static class ChannelColorsTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("legacy channel lists keep their slots and colours on first load", LegacyLists),
        ("adding a channel never evicts a current channel's colour", ActiveColorSurvives),
        ("a channel's saved colour is found by its exact name", SavedColorFound),
        ("a channel with no entry, or the local channel, has no colour", NoEntryNoColor),
        ("malformed entries are skipped", MalformedEntriesSkipped),
        ("setting a channel's colour puts it first, opaque, replacing its old one", SettingReplacesAndMovesFirst),
        ("the oldest entries drop past the cap", OldestDropPastCap),
        ("the local channel saves no colour", LocalChannelSavesNothing),
    };

    private static void ActiveColorSurvives()
    {
        var colors = "lead=#4080FF";
        for (var i = 1; i < ChannelColors.Max; i++)
            colors = ChannelColors.With(colors, "old" + i, new ShapeColor(0, 0, 0));
        colors = ChannelColors.With(colors, "viper", new ShapeColor(51, 255, 51), new[] { "lead", "viper" });
        Expect(ChannelColors.TryFind(colors, "lead", out var lead) && lead == new ShapeColor(64, 128, 255), colors);
        Expect(!ChannelColors.TryFind(colors, "old1", out _), colors);
    }

    private static void LegacyLists()
    {
        var broadcast = new DrawingChannels();
        var receive = new DrawingChannels();
        Expect(DrawingChannels.TryConfigurePair(broadcast, receive, " Viper, LEAD ,viper, Cobra ", " Command, tac ",
            out var error), error);
        ExpectText(string.Join(",", broadcast.Names), "viper,lead,cobra");
        ExpectText(string.Join(",", receive.Names), "command,tac");
        var colors = ChannelColors.Migrate(broadcast.Names, "lead=#4080FF,old=#FF4040", new ShapeColor(51, 255, 51));
        ExpectText(colors, "viper=#33FF33,lead=#4080FF,cobra=#33FF33,old=#FF4040");
        ExpectText(ChannelColors.Migrate(broadcast.Names, colors, new ShapeColor(255, 255, 255)), colors);
    }

    private static void SavedColorFound()
    {
        const string text = "mon1=#4080FF, monsoon = #ffffff ,mon2=#FF4040";
        Expect(ChannelColors.TryFind(text, "mon1", out var blue) && blue == new ShapeColor(64, 128, 255), "expected mon1 blue");
        Expect(ChannelColors.TryFind(text, "monsoon", out var white) && white == new ShapeColor(255, 255, 255),
            "expected monsoon white, spaces and lower-case hex allowed");
        Expect(ChannelColors.TryFind(text, "mon2", out var red) && red == new ShapeColor(255, 64, 64), "expected mon2 red");
    }

    private static void NoEntryNoColor()
    {
        Expect(!ChannelColors.TryFind("mon1=#4080FF", "mon3", out _), "expected no colour for a channel not listed");
        Expect(!ChannelColors.TryFind("mon1=#4080FF", "mon", out _), "expected a prefix not to match");
        Expect(!ChannelColors.TryFind("=#4080FF", string.Empty, out _), "expected no colour for the local channel");
        Expect(!ChannelColors.TryFind(string.Empty, "mon1", out _), "expected no colour from an empty setting");
    }

    private static void MalformedEntriesSkipped()
    {
        const string text = "Mon1=#000001,mon1,mon1=#00000,mon1=red,=#000002,mon1=#000003";
        Expect(ChannelColors.TryFind(text, "mon1", out var color) && color == new ShapeColor(0, 0, 3),
            "expected the first well-formed entry");
        ExpectText(ChannelColors.With(text, "mon2", new ShapeColor(0, 0, 4)), "mon2=#000004,mon1=#000003");
    }

    private static void SettingReplacesAndMovesFirst()
    {
        var text = ChannelColors.With(string.Empty, "mon1", new ShapeColor(64, 128, 255, 100));
        ExpectText(text, "mon1=#4080FF");
        text = ChannelColors.With(text, "monsoon", new ShapeColor(255, 255, 255));
        ExpectText(text, "monsoon=#FFFFFF,mon1=#4080FF");
        text = ChannelColors.With(text, "mon1", new ShapeColor(255, 64, 64));
        ExpectText(text, "mon1=#FF4040,monsoon=#FFFFFF");
        Expect(ChannelColors.TryFind(text, "mon1", out var red) && red == new ShapeColor(255, 64, 64), "expected the new colour found");
    }

    private static void OldestDropPastCap()
    {
        var text = string.Empty;
        for (var i = 0; i <= ChannelColors.Max; i++)
        {
            text = ChannelColors.With(text, "c" + i, new ShapeColor((byte)i, 0, 0));
        }

        Expect(text.Split(',').Length == ChannelColors.Max, $"expected {ChannelColors.Max} entries, got {text}");
        Expect(!ChannelColors.TryFind(text, "c0", out _), "expected the oldest dropped");
        Expect(ChannelColors.TryFind(text, "c1", out _) && text.StartsWith("c20=", StringComparison.Ordinal),
            "expected the rest kept, newest first");
    }

    private static void LocalChannelSavesNothing()
    {
        ExpectText(ChannelColors.With("mon1=#4080FF", string.Empty, new ShapeColor(1, 2, 3)), "mon1=#4080FF");
    }
}
