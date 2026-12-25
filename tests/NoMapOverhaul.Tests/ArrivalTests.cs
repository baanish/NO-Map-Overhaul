using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.Runways;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>The ATC arrivals panel: the controller's order for each runway end, what it suggests, and where its panel sits.</summary>
internal static class ArrivalTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("the arrivals panel suggests aircraft for the end shown and queues none itself", Suggest),
        ("a runway pick keeps no arrival time from another end", PickOnAnotherEnd),
        ("the arrivals panel adds, moves and removes on one end without touching another", Edit),
        ("a queued aircraft keeps its place until a sweep loses it or its runway", Lose),
        ("the arrivals panel never shows an end of a runway this player's map leaves out", LeftOut),
        ("an aircraft joins only the end the player pressed on", PressedEnd),
        ("the arrivals panel shows one end until nothing uses it, then the runway's other end", Show),
        ("the arrivals panel sits beside the map, clear of the game's HUD, at every menu scale", Placement),
    };

    private static readonly object Strip = new();
    private static readonly object Other = new();

    private static void Suggest()
    {
        var board = new ArrivalBoard<object>();
        board.BeginSweep();
        board.AddEnd(Strip, false);
        board.AddTrack(1);
        board.AddPick(2, Strip, false, null);
        board.AddTrack(3, Strip, false, 40);
        board.AddPick(4, Strip, false, (Strip, false, 1, 30));
        board.AddTrack(5, Strip, true, 20);
        board.EndSweep(new[] { Strip });
        ExpectRows(board, false, 0, 4, 3, 2);
        ExpectRows(board, true, 0, 5, 4, 3, 1, 2);
        Expect(board.Queue.Count == 0, "suggestions join nothing");
        Expect(board.Expected(4, 3.5f) == "~0:27", $"time left rounds up, got {board.Expected(4, 3.5f)}");
        Expect(board.Expected(2, 0) == "PICK" && board.Expected(1, 0) == "" && board.Expected(5, 0) == "", "a pick, no end and the other end");
    }

    private static void PickOnAnotherEnd()
    {
        var board = new ArrivalBoard<object>();
        board.BeginSweep();
        board.AddPick(1, Strip, false, (Strip, true, 1, 20));
        board.AddPick(2, Strip, false, (Other, false, 1, 30));
        board.AddTrack(3, Strip, false, 40);
        board.EndSweep(new[] { Strip, Other });
        ExpectRows(board, false, 0, 3, 1, 2);
        Expect(board.Expected(1, 0) == "PICK" && board.Expected(2, 0) == "PICK", "neither estimate is for the picked end");
    }

    private static void Edit()
    {
        var board = new ArrivalBoard<object>();
        Sweep(board, 1, 2, 3, 4);
        board.Join(1, board.Shown);
        board.Join(2, board.Shown);
        board.Join(3, board.Shown);
        board.StepShown(1);
        Expect(board.Shown == (Strip, true), "the other end shows");
        board.Join(4, board.Shown);
        board.Join(1, board.Shown);
        ExpectRows(board, false, 1, 4);
        ExpectRows(board, true, 0);
        board.StepShown(1);
        board.Move(1, 3);
        ExpectRows(board, false, 3, 2, 3, 1);
        board.Move(1, 2);
        ExpectRows(board, false, 3, 1, 2, 3);
        board.Move(1, 4);
        board.Leave(2);
        ExpectRows(board, false, 2, 1, 3);
        ExpectRows(board, true, 0, 2);
    }

    private static void Lose()
    {
        var board = new ArrivalBoard<object>();
        Sweep(board, 1, 2);
        board.Join(1, board.Shown);
        board.Join(2, board.Shown);
        Sweep(board, 2, 3);
        board.Join(3, board.Shown);
        board.Move(1, 3);
        board.Move(3, 1);
        ExpectRows(board, false, 2, 2, 3); // a drag of an aircraft lost meanwhile, and a drop on one
        board.Leave(3);
        board.Join(1, board.Shown);
        Sweep(board, 2);
        ExpectRows(board, false, 1, 2);
        board.BeginSweep();
        board.AddTrack(2);
        board.EndSweep(new[] { Other });
        Expect(board.Queue.Count == 0 && board.Shown == null, "a lost runway takes its queue");
    }

    /// <summary>Such as a deck a pilot picked while Carrier approach is off here.</summary>
    private static void LeftOut()
    {
        var board = new ArrivalBoard<object>();
        board.BeginSweep();
        board.AddTrack(1, Other);
        board.EndSweep(new[] { Strip });
        Expect(board.Shown == null && board.Ends.Count == 0, "its end isn't offered");
        board.BeginSweep();
        board.AddTrack(1, Other);
        board.AddEnd(Strip, false);
        board.EndSweep(new[] { Strip });
        ExpectRows(board, false, 0);
        ExpectRows(board, true, 0, 1); // the aircraft can still be added by hand elsewhere
    }

    private static void PressedEnd()
    {
        var board = new ArrivalBoard<object>();
        Sweep(board, 1);
        var pressed = board.Shown;
        board.StepShown(1);
        board.Join(1, pressed);
        Expect(board.Queue.Count == 0, "an end that changed before the release takes no aircraft");
        board.Join(1, board.Shown);
        ExpectRows(board, false, 1, 1);
    }

    private static void Show()
    {
        var board = new ArrivalBoard<object>();
        void Use(params (object, bool)[] ends)
        {
            board.BeginSweep();
            board.AddTrack(1);
            foreach (var (strip, reverse) in ends)
            {
                board.AddEnd(strip, reverse);
            }

            board.EndSweep(new[] { Strip, Other });
        }

        Use((Other, false), (Strip, false));
        Expect(board.Shown == (Other, false), "the first end in use shows first");
        board.StepShown(-1);
        Use((Other, false), (Strip, false));
        Expect(board.Shown == (Strip, false), "a chosen end stays");
        Use((Other, false), (Strip, true));
        Expect(board.Shown == (Strip, true), "turning the runway round shows its other end");
        board.Join(1, board.Shown);
        Use((Other, false), (Strip, false));
        Expect(board.Shown == (Strip, true), "an end with a queue stays");
        board.Leave(1);
        Use((Other, false));
        Expect(board.Shown == (Other, false), "an end nothing uses gives way");
    }

    private static void Placement()
    {
        foreach (var height in new[] { 720f, 1080f, 1440f })
        {
            foreach (var scale in new[] { MenuPlan.MinScale, 1f, 1.25f, MenuPlan.MaxScale })
            {
                var pixels = height / 1080f;
                var width = 1920f * pixels;
                var map = PixelBox.Around(width / 2f, height / 2f, 900f * pixels, 900f * pixels);
                var place = MenuPlan.ArrivalPlace(map, pixels, scale);
                var box = new PixelBox(map.X + place.X * pixels, map.Y + place.Y * pixels, MenuPlan.ArrivalWidth * scale * pixels,
                    (MenuPlan.ArrivalHeader + MenuPlan.ArrivalRowHeight * MenuPlan.ArrivalRows + MenuPlan.ArrivalFooter) * scale * pixels);
                Expect(place.Outside && box.X >= map.Right && box.Right <= width && box.Y >= 0f && box.Bottom <= height, $"off screen: {box}");
                Expect(!MenuLayout.GameHud(width, height, pixels).Any(box.Overlaps), $"on the HUD: {box}");
            }
        }

        var narrow = PixelBox.Around(640f, 512f, 900f, 900f);
        var inside = MenuPlan.ArrivalPlace(narrow, 1f, MenuPlan.MaxScale);
        var menu = MenuPlan.Place(narrow, 1f, MenuPlan.MaxScale, ToolboxLayout.Left);
        Expect(!inside.Outside && inside.X > menu.X + MenuPlan.HR * MenuPlan.MaxScale, "on a narrow screen it sits inside the map, clear of the menu");
        foreach (var (scale, rows) in new[] { (MenuPlan.MinScale, 9), (1.25f, 9), (MenuPlan.MaxScale, 7) })
        {
            var shown = MenuPlan.ArrivalRowsShown(outside: false, scale);
            var bottom = MenuPlan.InsideY + (MenuPlan.ArrivalHeader + MenuPlan.ArrivalRowHeight * shown + MenuPlan.ArrivalFooter) * scale;
            Expect(shown == rows && bottom <= MenuPlan.CompassTop, $"{shown} rows at {scale}, down to {bottom}, over the light compass");
        }
    }

    private static void Sweep(ArrivalBoard<object> board, params uint[] ids)
    {
        board.BeginSweep();
        board.AddEnd(Strip, false);
        board.AddEnd(Strip, true);
        foreach (var id in ids)
        {
            board.AddTrack(id);
        }

        board.EndSweep(new[] { Strip });
    }

    private static void ExpectRows(ArrivalBoard<object> board, bool adding, int queued, params uint[] ids)
    {
        var rows = board.Rows(adding);
        Expect(rows.SequenceEqual(ids) && board.QueuedCount == queued, $"expected {string.Join(",", ids)} with {queued} queued, got {string.Join(",", rows)} with {board.QueuedCount}");
    }
}
