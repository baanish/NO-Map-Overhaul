using NoMapOverhaul.MapTools;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class ChannelBroadcastersTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("only paired teammates broadcasting on the channel count, sorted by name", CountsLiveBroadcasters),
        ("a teammate the roster can't name reads as a teammate", UnknownName),
        ("with no channel to draw to nobody counts", NoChannel),
    };

    private static IReadOnlyList<string> List(params string[] channels) => channels;

    private static string? Roster(ulong id) => id switch { 1 => "viper", 2 => "Goose", 3 => "Maverick", 4 => "Iceman", 5 => "Hollywood", _ => null };

    private static void CountsLiveBroadcasters()
    {
        var peers = new (ulong, bool, IReadOnlyList<string>)[]
        {
            (1, true, List("alpha", "bravo")),
            (2, true, List("alpha")),
            (3, false, List("alpha")),
            (4, true, List("bravo")),
            (5, true, List()),
        };
        var names = ChannelBroadcasters.On("alpha", peers, Roster);
        ExpectText(string.Join(",", names), "Goose,viper");
        ExpectText(string.Join(",", ChannelBroadcasters.On("bravo", peers, Roster)), "Iceman,viper");
        ExpectText(string.Join(",", ChannelBroadcasters.On("charlie", peers, Roster)), "");
    }

    private static void UnknownName()
    {
        var peers = new (ulong, bool, IReadOnlyList<string>)[] { (9, true, List("alpha")), (2, true, List("alpha")) };
        ExpectText(string.Join(",", ChannelBroadcasters.On("alpha", peers, Roster)), "Goose," + DrawingAuthor.UnknownName);
        ExpectText(string.Join(",", ChannelBroadcasters.On("alpha", peers, _ => "")), DrawingAuthor.UnknownName + "," + DrawingAuthor.UnknownName);
    }

    private static void NoChannel()
    {
        var peers = new (ulong, bool, IReadOnlyList<string>)[] { (1, true, List("alpha")) };
        Expect(ChannelBroadcasters.On("", peers, Roster).Count == 0, "expected nobody without a channel");
    }
}
