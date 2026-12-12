using NoMapOverhaul.MapTools;
using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class PlayerRosterTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("the roster lists paired teammates, drawing channel broadcasters first, blocked last", Order),
        ("each row says what the teammate does on this side's channels", Details),
        ("a teammate the game can't name reads as a teammate", UnknownName),
        ("the roster pages six rows at a time", Pages),
        ("a block list keeps distinct non-zero Steam IDs", ParseBlocks),
        ("block and unblock add and take out one Steam ID", ToggleBlocks),
    };

    private static IReadOnlyList<string> List(params string[] channels) => channels;

    private static string? Name(ulong id) => id switch { 1 => "viper", 2 => "Goose", 3 => "Maverick", 4 => "Iceman", 5 => "Hollywood", _ => null };

    private static List<RosterRow> Rows(string channel, Func<ulong, bool> blocked, params (ulong, bool, IReadOnlyList<string>, IReadOnlyList<string>)[] peers) =>
        PlayerRoster.Rows(channel, List("alpha", "bravo"), List("guard"), peers, Name, blocked);

    private static string Names(IEnumerable<RosterRow> rows) => string.Join(",", rows.Select(row => row.Name));

    private static void Order()
    {
        var labelled = PlayerRoster.Rows("", List(), List(), new[] {
            (1UL, true, List(), List()), (2UL, true, List(), List()), (3UL, true, List(), List())
        }, Name, id => id == 2, _ => "Same");
        ExpectText(Names(labelled), "Maverick,viper,Goose");
        Expect(labelled[0].Label == "Same" && labelled[1].Label == "Same" && labelled[2].Label == null,
            "duplicate labels preserve personas and blocks follow Steam IDs");

        var rows = Rows("alpha", id => id == 2,
            (1, true, List("bravo"), List()),
            (2, true, List("alpha"), List()),
            (3, false, List("alpha"), List()),
            (4, true, List("alpha"), List()),
            (5, true, List(), List("alpha")));
        ExpectText(Names(rows), "Iceman,Hollywood,viper,Goose");
        Expect(rows[3].Blocked && rows[3].Id == 2 && rows.Take(3).All(row => !row.Blocked), "expected only Goose blocked");
        ExpectText(Names(Rows(string.Empty, _ => false, (1, true, List("alpha"), List()), (4, true, List("alpha"), List()))), "Iceman,viper");
    }

    private static void Details()
    {
        var rows = Rows("alpha", id => id == 5,
            (1, true, List("alpha", "charlie", "guard"), List()),
            (2, true, List("charlie"), List("bravo", "guard")),
            (3, true, List("charlie"), List("charlie")),
            (5, true, List("alpha"), List()));
        ExpectText(rows.Single(row => row.Id == 1).Detail, "broadcasts alpha, guard");
        ExpectText(rows.Single(row => row.Id == 2).Detail, "receive only: bravo");
        ExpectText(rows.Single(row => row.Id == 3).Detail, "on none of your channels");
        ExpectText(rows.Single(row => row.Id == 5).Detail, PlayerRoster.BlockedDetail);
    }

    private static void UnknownName()
    {
        var rows = PlayerRoster.Rows("alpha", List("alpha"), List(), new (ulong, bool, IReadOnlyList<string>, IReadOnlyList<string>)[]
            { (9, true, List("alpha"), List()), (8, true, List("alpha"), List()) }, _ => "", _ => false);
        ExpectText(Names(rows), DrawingAuthor.UnknownName + "," + DrawingAuthor.UnknownName);
        Expect(rows[0].Id == 8, "expected namesakes kept in Steam ID order");
    }

    private static void Pages()
    {
        Expect(PlayerRoster.PageSize == 6, "six rows a page");
        Expect(PlayerRoster.Pages(0) == 1 && PlayerRoster.Pages(6) == 1 && PlayerRoster.Pages(7) == 2 && PlayerRoster.Pages(13) == 3,
            "expected one page for none and a new page every six rows");
    }

    private static void ParseBlocks()
    {
        var ids = PlayerBlocks.Parse(" 76561198000000001,abc,,0,76561198000000001, -5 ,42");
        Expect(ids.SetEquals(new ulong[] { 76561198000000001, 42 }), $"got {string.Join(",", ids)}");
        Expect(PlayerBlocks.Parse(string.Empty).Count == 0, "expected nobody blocked by default");
    }

    private static void ToggleBlocks()
    {
        var text = PlayerBlocks.Toggle(string.Empty, 76561198000000001);
        ExpectText(text, "76561198000000001");
        text = PlayerBlocks.Toggle(text, 42);
        ExpectText(text, "76561198000000001,42");
        ExpectText(PlayerBlocks.Toggle(text, 76561198000000001), "42");
        ExpectText(PlayerBlocks.Toggle("42,junk,42", 42), string.Empty);
    }
}
