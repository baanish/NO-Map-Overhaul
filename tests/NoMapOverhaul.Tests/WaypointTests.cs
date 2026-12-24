using System.Numerics;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Eraser;
using NoMapOverhaul.MapTools.Waypoint;
using NoMapOverhaul.Sharing;
using static
 NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>
/// The waypoint route: when a waypoint counts as reached, how progress follows undo and the eraser, the numbered
/// drawing, and the 3D label text. Positions are meters, X east and Y north; the aircraft flies north unless a test
/// says otherwise, with NOAutopilot's default distances, 2.5 km to reach and 10 km once passed.
/// </summary>
internal static class WaypointTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("a waypoint within reach is reached", WaypointWithinReachIsReached),
        ("a waypoint behind within the passed distance is reached", WaypointBehindIsPassed),
        ("a waypoint ahead or far behind stays next", WaypointAheadOrFarBehindStaysNext),
        ("the route advances one waypoint at a time", RouteAdvancesOneAtATime),
        ("a restart doesn't pass waypoints already behind", RestartKeepsWaypointsBehindUntilSeenAhead),
        ("undo takes back waypoints but not progress", UndoTakesBackWaypointsNotProgress),
        ("a redone waypoint behind isn't passed until seen ahead", RedoneWaypointBehindStaysNext),
        ("undoing an erase keeps the route's progress", UndoingEraseKeepsProgress),
        ("progress saved around the perf test's own route comes back", SavedProgressComesBack),
        ("a new route starts at its first waypoint", NewRouteStartsAtFirstWaypoint),
        ("undoing back to an older route keeps its progress", UndoBackToOlderRouteKeepsProgress),
        ("the route draws numbered markers on one line", RouteDrawsNumberedMarkers),
        ("the eraser takes the whole route", EraserTakesWholeRoute),
        ("a destroyed unit's waypoints leave the route, which joins up with the same waypoint next", KilledWaypointsLeaveRoute),
        ("no undo or redo brings a destroyed unit's waypoint back, and a route left empty goes", KilledWaypointsStayGone),
        ("a route erased or replaced before the kill keeps the same waypoint next when undo brings it back", KilledWaypointsRemapErasedRoutes),
        ("the 3D label re-formats only when its text changes, and says lost", CalloutReformatsOnlyOnChange),
        ("the 3D label shows time to go when given one", CalloutShowsTimeToGo),
        ("a route of plain clicks goes to its channel in the bytes 0.7.6 sends, and a teammate flies it", PlainClickRouteReachesChannel),
        ("a teammate's route flies while the player has none, keeping its place as it grows", TeammateRouteFliesWithoutOwn),
        ("erasing a personal route resumes the teammate's next waypoint", ResumeTeammateRoute),
        ("a teammate's route that loses waypoints keeps the player heading for the same one", ShorterTeammateRouteKeepsDestination),
        ("reusing a received drawing ID never transfers progress to a new route", ReusedRouteId),
        ("a teammate's route that comes back after sharing restarts keeps its next waypoint", ReturningTeammateRoute),
        ("the teammate route flown is the one sent or changed last, never a blocked teammate's", TeammateRoutePicksLastChanged),
        ("erasing the newest teammate route flies the one sent or changed last before it", ErasedTeammateRouteFallsBack),
    };

    private const float Reach = 2500f;
    private const float Passed = 10000f;
    private static readonly Vector2 North = new(0, 1);
    private static readonly ShapeColor White = new(255, 255, 255);

    private static void WaypointWithinReachIsReached()
    {
        Expect(RouteProgress.IsReached(Vector2.Zero, North, new Vector2(2000, 1000), Reach, Passed), "expected 2.2 km off to the side to count");
        Expect(!RouteProgress.IsReached(Vector2.Zero, North, new Vector2(0, 2600), Reach, Passed), "expected 2.6 km ahead not to count");
    }

    private static void WaypointBehindIsPassed() =>
        Expect(RouteProgress.IsReached(Vector2.Zero, North, new Vector2(3000, -8000), Reach, Passed), "expected a waypoint 8.5 km behind to count as passed");

    private static void WaypointAheadOrFarBehindStaysNext()
    {
        Expect(!RouteProgress.IsReached(Vector2.Zero, North, new Vector2(3000, 5000), Reach, Passed), "expected a waypoint ahead to stay next");
        Expect(!RouteProgress.IsReached(Vector2.Zero, North, new Vector2(0, -11000), Reach, Passed), "expected a waypoint 11 km behind to stay next");
        Expect(!RouteProgress.IsReached(Vector2.Zero, North, new Vector2(0, -5000), Reach, 0f), "expected a passed distance of 0 to turn passing off");
    }

    private static void RouteAdvancesOneAtATime()
    {
        var context = new FakeContext();
        var progress = new RouteProgress();
        AddRoute(context.Shapes, new Vector2(0, 1000), new Vector2(0, 2000), new Vector2(0, 30000));
        progress.Refresh(context.Shapes);
        Expect(progress.Advance(context, Vector2.Zero, North, Reach, Passed), "expected the first waypoint to be reached");
        Expect(progress.Next == 1, $"expected waypoint 2 next, got {progress.Next + 1}");
        Expect(progress.Advance(context, Vector2.Zero, North, Reach, Passed), "expected the second waypoint on the next call");
        Expect(!progress.Advance(context, Vector2.Zero, North, Reach, Passed) && progress.Next == 2, "expected the far waypoint to stay next");
        progress.Skip();
        Expect(!progress.HasNext && progress.Next == 3, "expected skipping the last waypoint to finish the route");
        Expect(!progress.Advance(context, Vector2.Zero, North, Reach, Passed), "expected nothing to advance on a flown route");
        progress.Restart();
        Expect(progress.Next == 0, "expected restart to go back to the first waypoint");
    }

    /// <summary>Restarting past the route's start: its first waypoints sit behind, inside the passed distance.</summary>
    private static void RestartKeepsWaypointsBehindUntilSeenAhead()
    {
        var context = new FakeContext();
        var progress = new RouteProgress();
        AddRoute(context.Shapes, new Vector2(0, -6000), new Vector2(0, -3000), new Vector2(0, 30000));
        progress.Refresh(context.Shapes);
        progress.Restart();
        Expect(!progress.Advance(context, Vector2.Zero, North, Reach, Passed) && progress.Next == 0, "expected waypoint 1 behind to stay next after a restart");
        var south = new Vector2(0, -1);
        Expect(!progress.Advance(context, Vector2.Zero, south, Reach, Passed), "expected waypoint 1 ahead after turning round to stay next");
        Expect(progress.Advance(context, Vector2.Zero, North, Reach, Passed), "expected waypoint 1 seen ahead, then behind, to count as passed");
        Expect(!progress.Advance(context, Vector2.Zero, North, Reach, Passed) && progress.Next == 1, "expected waypoint 2, never seen ahead, to stay next");
    }

    private static void UndoTakesBackWaypointsNotProgress()
    {
        var context = new FakeContext();
        var progress = new RouteProgress();
        AddRoute(context.Shapes, new Vector2(0, 1000), new Vector2(0, 2000), new Vector2(0, 3000));
        progress.Refresh(context.Shapes);
        progress.Skip();
        progress.Skip();
        context.Shapes.Undo();
        progress.Refresh(context.Shapes);
        Expect(progress.Route!.Count == 2 && progress.Next == 2, $"expected 2 waypoints, both flown, got {progress.Route.Count} with {progress.Next} flown");
        context.Shapes.Undo();
        progress.Refresh(context.Shapes);
        Expect(progress.Route!.Count == 1 && progress.Next == 1, "expected progress to shrink with the route");
        context.Shapes.Redo();
        progress.Refresh(context.Shapes);
        Expect(progress.Route!.Count == 2 && progress.Next == 1, "expected a redone waypoint to be unflown");
    }

    /// <summary>Waypoint 3 was seen ahead before undo took it and waypoint 2 back; the redone waypoint 2 sits behind.</summary>
    private static void RedoneWaypointBehindStaysNext()
    {
        var context = new FakeContext();
        var progress = new RouteProgress();
        AddRoute(context.Shapes, new Vector2(0, 1000), new Vector2(0, -6000), new Vector2(0, 30000));
        progress.Refresh(context.Shapes);
        progress.Skip();
        progress.Skip();
        Expect(!progress.Advance(context, Vector2.Zero, North, Reach, Passed) && progress.Next == 2, "expected waypoint 3 ahead to stay next");
        context.Shapes.Undo();
        context.Shapes.Undo();
        progress.Refresh(context.Shapes);
        Expect(progress.Route!.Count == 1 && progress.Next == 1, "expected progress to shrink with the route");
        context.Shapes.Redo();
        progress.Refresh(context.Shapes);
        Expect(!progress.Advance(context, Vector2.Zero, North, Reach, Passed) && progress.Next == 1, "expected the redone waypoint 2, never seen ahead, to stay next");
    }

    private static void UndoingEraseKeepsProgress()
    {
        var context = new FakeContext();
        var progress = new RouteProgress();
        var route = AddRoute(context.Shapes, new Vector2(0, 1000), new Vector2(0, 2000));
        progress.Refresh(context.Shapes);
        progress.Skip();
        context.Shapes.Remove(route);
        progress.Refresh(context.Shapes);
        Expect(progress.Route is null && !progress.HasNext, "expected no route once erased");
        context.Shapes.Undo();
        progress.Refresh(context.Shapes);
        Expect(ReferenceEquals(progress.Route, route) && progress.Next == 1, "expected the route back with waypoint 2 next");
    }

    /// <summary>The perf test swaps the store for its own route and back; the player's route must not restart.</summary>
    private static void SavedProgressComesBack()
    {
        var context = new FakeContext();
        var progress = new RouteProgress();
        var route = AddRoute(context.Shapes, new Vector2(0, 1000), new Vector2(0, 2000), new Vector2(0, 3000));
        progress.Refresh(context.Shapes);
        progress.Skip();
        progress.Skip();
        var savedShapes = context.Shapes.Save();
        var saved = progress.Save();
        context.Shapes.Reset();
        AddRoute(context.Shapes, new Vector2(5000, 0), new Vector2(6000, 0));
        progress.Refresh(context.Shapes);
        Expect(progress.Next == 0, "the test's route starts at its first waypoint");
        context.Shapes.Restore(savedShapes);
        progress.Restore(saved);
        progress.Refresh(context.Shapes);
        Expect(ReferenceEquals(progress.Route, route) && progress.Next == 2, $"expected the player's route back at waypoint 3, got {progress.Next + 1}");
    }

    private static void NewRouteStartsAtFirstWaypoint()
    {
        var context = new FakeContext();
        var progress = new RouteProgress();
        var old = AddRoute(context.Shapes, new Vector2(0, 1000), new Vector2(0, 2000));
        progress.Refresh(context.Shapes);
        progress.Skip();
        context.Shapes.Remove(old);
        AddRoute(context.Shapes, new Vector2(5000, 0), new Vector2(6000, 0));
        progress.Refresh(context.Shapes);
        Expect(progress.Route is { Count: 2 } && progress.Next == 0, $"expected the new route from waypoint 1, got {progress.Next + 1}");
    }

    private static void UndoBackToOlderRouteKeepsProgress()
    {
        var context = new FakeContext();
        var progress = new RouteProgress();
        var old = AddRoute(context.Shapes, new Vector2(0, 1000), new Vector2(0, 2000), new Vector2(0, 3000));
        progress.Refresh(context.Shapes);
        progress.Skip();
        progress.Skip();
        context.Shapes.Remove(old);
        AddRoute(context.Shapes, new Vector2(5000, 0), new Vector2(6000, 0));
        progress.Refresh(context.Shapes);
        progress.Skip();
        for (var i = 0; i < 3; i++)
        {
            context.Shapes.Undo();
            progress.Refresh(context.Shapes);
        }

        Expect(ReferenceEquals(progress.Route, old) && progress.Next == 2, $"expected the old route back with waypoint 3 next, got {progress.Next + 1}");
        for (var i = 0; i < 3; i++)
        {
            context.Shapes.Redo();
            progress.Refresh(context.Shapes);
        }

        Expect(progress.Route is { Count: 2 } && progress.Next == 1, $"expected the redone route back with waypoint 2 next, got {progress.Next + 1}");
    }

    private static void RouteDrawsNumberedMarkers()
    {
        var route = new WaypointRoute(White, Fixed(0, 0)).With(Fixed(0, 1000)).With(Fixed(1000, 1000));
        var canvas = new RecordingCanvas();
        route.Draw(canvas);
        Expect(canvas.Markers == 3 && canvas.Polylines == 1 && canvas.PolylinePoints == 3, "expected three markers on one three-point line");
        Expect(string.Join(",", canvas.Labels) == "1,2,3", $"expected labels 1,2,3, got {string.Join(",", canvas.Labels)}");
    }

    private static void EraserTakesWholeRoute()
    {
        var context = new FakeContext();
        var route = AddRoute(context.Shapes, new Vector2(0, 0), new Vector2(0, 5000), new Vector2(5000, 5000));
        new EraserTool(context).OnClick(new MapPointer(new Vector2(2500, 5030), null));
        Expect(context.Shapes.Shapes.Count == 0, "expected a click on the last leg to erase the route");
        context.Shapes.Undo();
        Expect(context.Shapes.Shapes.Count == 1 && ReferenceEquals(context.Shapes.Shapes[0], route), "expected undo to bring the whole route back");
    }

    private static void CalloutReformatsOnlyOnChange()
    {
        var callout = new WaypointCallout();
        var first = callout.Text(2, Vector2.Zero, new Vector2(0, NavFormat.MetersPerNauticalMile * 4.21f), DistanceUnit.NauticalMiles, lost: false);
        ExpectText(first, "WP2 4.2nm 000°");
        var same = callout.Text(2, new Vector2(0, 20), new Vector2(0, NavFormat.MetersPerNauticalMile * 4.21f), DistanceUnit.NauticalMiles, lost: false);
        Expect(ReferenceEquals(first, same), "expected the same text object while the text reads the same");
        ExpectText(callout.Text(3, Vector2.Zero, new Vector2(12000, 0), DistanceUnit.Kilometres, lost: false), "WP3 12km 090°");
        ExpectText(callout.Text(3, Vector2.Zero, new Vector2(12000, 0), DistanceUnit.Kilometres, lost: true), "WP3 12km 090° lost");
    }

    private static void CalloutShowsTimeToGo()
    {
        var callout = new WaypointCallout();
        var waypoint = new Vector2(0, NavFormat.MetersPerNauticalMile * 4.21f);
        ExpectText(callout.Text(2, Vector2.Zero, waypoint, DistanceUnit.NauticalMiles, lost: false, seconds: 96), "WP2 4.2nm 000° 1:36");
        ExpectText(callout.Text(2, Vector2.Zero, waypoint, DistanceUnit.NauticalMiles, lost: true, seconds: 3599), "WP2 4.2nm 000° 59:59 lost");
        ExpectText(callout.Text(2, Vector2.Zero, waypoint, DistanceUnit.NauticalMiles, lost: false, seconds: null), "WP2 4.2nm 000°");
    }

    /// <summary>
    /// The bytes are a 0.7.6 snapshot of a Shift+clicked route: a route carries no shared flag on the wire, so an older
    /// teammate reads a route of plain clicks as the routes it already flies.
    /// </summary>
    private static void PlainClickRouteReachesChannel()
    {
        const string Wire = "4E4D4F440B032500000000000000004A93400700000067452301AB89EFCD0123456789ABCDEF98BADCFE54761032FEDCBA98765432105B000000010005010000000500616C706861FFFFFFFF02000000000000007A4400000000000000000000FA4400803B450000000000000000";
        var route = new WaypointRoute(White, Fixed(0, 1000)).With(Fixed(2000, 3000));
        route.Id = 1;
        route.Channel = "alpha";
        Expect(SharedShapeVisibility.CanShare(route), "expected a route of plain clicks to share");
        var packet = new DrawingPacket(DrawingPacketKind.Snapshot, new SharedMissionEpoch(37, 1234.5, 7),
            new Guid("01234567-89ab-cdef-0123-456789abcdef"), new Guid("fedcba98-7654-3210-fedc-ba9876543210"), 91,
            Array.Empty<string>(), new MapShape[] { route });
        Expect(DrawingProtocol.TryEncode(packet, out var bytes), "expected the route to encode");
        ExpectText(Convert.ToHexString(bytes), Wire);
        Expect(DrawingProtocol.TryDecode(Convert.FromHexString(Wire), out var decoded) && decoded != null, "expected the snapshot to decode");
        var received = new ReceivedDrawings();
        Expect(received.TryReplace(5, decoded!.Shapes), "expected the teammate to accept the route");
        var teammate = (WaypointRoute)received.Shapes[0];
        Expect(teammate.Channel == "alpha" && teammate.SameWaypoints(route), "expected the route on its channel, waypoints in order");
        var progress = new RouteProgress();
        progress.Refresh(new FakeContext().Shapes, teammate);
        Expect(ReferenceEquals(progress.Route, teammate) && progress.Next == 0, "expected the teammate to fly it from WP1");
    }

    private static void TeammateRouteFliesWithoutOwn()
    {
        var context = new FakeContext();
        var progress = new RouteProgress();
        var received = new ReceivedDrawings();
        var sent = Sent(1, Fixed(0, 1000), Fixed(0, 2000), Fixed(0, 30000));
        Expect(received.TryReplace(5, new MapShape[] { sent }), "expected the teammate's route to arrive");
        var teammate = (WaypointRoute)received.Shapes[0];
        progress.Refresh(context.Shapes, teammate);
        Expect(ReferenceEquals(progress.Route, teammate), "expected the teammate's route to fly");
        progress.Advance(context, Vector2.Zero, North, Reach, Passed);
        Expect(received.TryReplace(5, new MapShape[] { Sent(1, Fixed(0, 1000), Fixed(0, 2000), Fixed(0, 30000), Fixed(0, 40000)) }),
            "expected the longer route to arrive");
        var longer = (WaypointRoute)received.Shapes[0];
        progress.Refresh(context.Shapes, longer);
        Expect(ReferenceEquals(progress.Route, longer) && progress.Next == 1, $"expected WP2 still next on the longer route, got WP{progress.Next + 1}");
        var own = AddRoute(context.Shapes, new Vector2(5000, 0));
        progress.Refresh(context.Shapes, longer);
        Expect(ReferenceEquals(progress.Route, own) && progress.Next == 0, "expected the player's own route to fly in place of the teammate's");
        context.Shapes.Remove(own);
        progress.Refresh(context.Shapes, null);
        Expect(progress.Route == null, "expected no route once the teammate's route is gone or turned off");
    }

    private static void ResumeTeammateRoute()
    {
        var context = new FakeContext();
        var progress = new RouteProgress();
        var received = new ReceivedDrawings();
        Expect(received.TryReplace(5, new[] { Sent(1, Fixed(0, 1000), Fixed(0, 30000)) }), "receive the route");
        var teammate = (WaypointRoute)received.Shapes[0];
        progress.Refresh(context.Shapes, teammate);
        progress.Advance(context, Vector2.Zero, North, Reach, Passed);
        Expect(progress.Next == 1, "fly to WP2");
        var own = AddRoute(context.Shapes, new Vector2(5000, 0));
        progress.Refresh(context.Shapes, teammate);
        Expect(progress.Route == own && progress.Next == 0, "the personal route takes over");
        context.Shapes.Remove(own);
        progress.Refresh(context.Shapes, teammate);
        Expect(progress.Route == teammate && progress.Next == 1, "resume at WP2");
        Expect(received.TryReplace(6, new[] { Sent(1, Fixed(0, 4000)) }), "receive a second teammate's route");
        progress.Refresh(context.Shapes, (WaypointRoute)received.Shapes[1]);
        Expect(progress.Next == 0, "the second teammate starts at WP1");
        progress.Refresh(context.Shapes, teammate);
        Expect(progress.Next == 1, "switching teammates and back also resumes at WP2");
    }

    /// <summary>
    /// WP1 and WP3 of a teammate's route on unit 7, flown up to each place in turn. The owner's game drops both when the
    /// unit is destroyed, and the shorter route arrives while the player flies it or while a route of their own is up.
    /// </summary>
    private static void ShorterTeammateRouteKeepsDestination()
    {
        foreach (var ownRoute in new[] { false, true })
        {
            foreach (var (flown, next) in new[] { (0, 0), (1, 0), (2, 1), (3, 1), (4, 2) })
            {
                var store = new ShapeStore();
                var progress = new RouteProgress();
                var received = new ReceivedDrawings();
                Expect(received.TryReplace(5, new[] { Sent(1, OnUnit(7, 0, 0), Fixed(0, 2000), OnUnit(7, 0, 0), Fixed(0, 4000)) }), "receive the route");
                progress.Refresh(store, (WaypointRoute)received.Shapes[0]);
                for (var i = 0; i < flown; i++)
                {
                    progress.Skip();
                }

                var own = ownRoute ? AddRoute(store, new Vector2(5000, 0)) : null;
                progress.Refresh(store, (WaypointRoute)received.Shapes[0]);
                UnitDeath.ForgetDrawings(store, progress, 7);
                Expect(received.TryReplace(5, new[] { Sent(1, Fixed(0, 2000), Fixed(0, 4000)) }), "receive the shorter route");
                progress.Refresh(store, (WaypointRoute)received.Shapes[0]);
                if (own != null)
                {
                    store.Remove(own);
                    progress.Refresh(store, (WaypointRoute)received.Shapes[0]);
                }

                UnitDeath.ForgetDrawings(store, progress, 7);
                progress.Refresh(store, (WaypointRoute)received.Shapes[0]);
                Expect(progress.Route is { Count: 2 } && progress.Next == next,
                    $"expected WP{next + 1} next after flying {flown} (own route {ownRoute}), got WP{progress.Next + 1}");
            }
        }
    }

    private static void ReusedRouteId()
    {
        foreach (var interrupted in new[] { false, true })
        {
            var store = new ShapeStore();
            var progress = new RouteProgress();
            var received = new ReceivedDrawings();
            Expect(received.TryReplace(5, new[] { Sent(1, Fixed(0, 1000), Fixed(0, 30000)) }), "receive the first route");
            var first = (WaypointRoute)received.Shapes[0];
            progress.Refresh(store, first);
            progress.Skip();
            if (interrupted)
            {
                var own = AddRoute(store, new Vector2(5000, 0));
                progress.Refresh(store, first);
                store.Remove(own);
            }
            received.Remove(5);
            Expect(received.TryReplace(6, new[] { Sent(1, Fixed(0, 4000), Fixed(0, 5000)) }), "receive a different route");
            var second = (WaypointRoute)received.Shapes[0];
            Expect(second.Id == first.Id, "the render ID was reused");
            progress.Refresh(store, second);
            Expect(progress.Route == second && progress.Next == 0, "the new route starts at WP1");
        }
    }

    /// <summary>Teammate 5's route on WP3 while sharing restarts, or only their connection does, and 6 pairs again first.</summary>
    private static void ReturningTeammateRoute()
    {
        foreach (var restart in new Action<ReceivedDrawings>[] { all => all.Clear(), all => { all.Remove(5); all.Remove(6); } })
        {
            var store = new ShapeStore();
            var progress = new RouteProgress();
            var received = new ReceivedDrawings();
            Expect(received.TryReplace(5, new[] { Sent(1, Fixed(0, 1000), Fixed(0, 2000), Fixed(0, 30000)) }), "receive the route");
            var first = (WaypointRoute)received.Shapes[0];
            progress.Refresh(store, first);
            progress.Skip();
            progress.Skip();

            restart(received);
            progress.Refresh(store, null);
            Expect(received.TryReplace(6, new[] { Sent(1, Fixed(9000, 0)) }), "another teammate's route comes first");
            progress.Refresh(store, (WaypointRoute)received.Shapes[0]);
            Expect(progress.Next == 0, "the other teammate's route starts at WP1");
            Expect(received.TryReplace(5, new[] { Sent(1, Fixed(0, 1000), Fixed(0, 2000), Fixed(0, 30000), Fixed(0, 40000)) }),
                "the route comes back with a waypoint added");
            var back = (WaypointRoute)received.Shapes[1];
            Expect(back.Id != first.Id, "the render ID changed");
            progress.Refresh(store, back);
            Expect(progress.Next == 2, $"expected WP3 still next, got WP{progress.Next + 1}");

            restart(received);
            Expect(received.TryReplace(5, new[] { Sent(1, Fixed(0, 4000), Fixed(0, 5000), Fixed(0, 6000)) }), "receive a different route under the same ID");
            progress.Refresh(store, (WaypointRoute)received.Shapes[0]);
            Expect(progress.Next == 0, "the different route starts at WP1");
            progress.Skip();

            received.Forget();
            Expect(received.TryReplace(5, new[] { Sent(1, Fixed(0, 4000), Fixed(0, 5000), Fixed(0, 6000)) }), "receive it after a side change");
            progress.Refresh(store, (WaypointRoute)received.Shapes[0]);
            Expect(progress.Next == 0, "a new side starts at WP1");
        }
    }

    private static void TeammateRoutePicksLastChanged()
    {
        var received = new ReceivedDrawings();
        var routes = new TeammateRoutes();
        received.TryReplace(5, new MapShape[] { Sent(1, Fixed(0, 1000)) });
        received.TryReplace(6, new MapShape[] { Sent(1, Fixed(9000, 0)) });
        routes.Update(received.Shapes);
        Expect(routes.Current is { } second && second[0].Point.Position.X == 9000, "expected the route that arrived last to fly");
        received.TryReplace(5, new MapShape[] { Sent(1, Fixed(0, 1000)) });
        routes.Update(received.Shapes);
        Expect(routes.Current![0].Point.Position.X == 9000, "expected a heartbeat of the other route to change nothing");
        received.TryReplace(5, new MapShape[] { Sent(1, Fixed(0, 1000), Fixed(0, 2000)) });
        routes.Update(received.Shapes);
        Expect(routes.Current is { Count: 2 }, "expected a replanned route to take over");
        received.SetBlocked(new ulong[] { 5 });
        routes.Update(received.Shapes);
        Expect(routes.Current is { Count: 1 } kept && kept[0].Point.Position.X == 9000, "expected a blocked teammate's route never to fly");
        received.Clear();
        routes.Update(received.Shapes);
        Expect(routes.Current == null, "expected no teammate route once the drawings clear");
    }

    /// <summary>Teammate 5 sends first, 6 second, then 5 changes theirs, so 5's is next in line once 7's newer route is erased.</summary>
    private static void ErasedTeammateRouteFallsBack()
    {
        var received = new ReceivedDrawings();
        var routes = new TeammateRoutes();
        foreach (var (sender, route) in new[]
        {
            (5ul, Sent(1, Fixed(5000, 0))), (6ul, Sent(1, Fixed(6000, 0))), (5ul, Sent(1, Fixed(5000, 0), Fixed(5000, 1000))), (7ul, Sent(1, Fixed(7000, 0))),
        })
        {
            Expect(received.TryReplace(sender, new MapShape[] { route }), "expected the route to arrive");
            routes.Update(received.Shapes);
            Expect(routes.Current!.SameWaypoints(route), "expected the route just sent to fly");
        }

        foreach (var (erased, flown) in new[] { (7ul, 5000f), (5ul, 6000f) })
        {
            Expect(received.TryReplace(erased, Array.Empty<MapShape>()), "expected the erase to arrive");
            routes.Update(received.Shapes);
            Expect(routes.Current![0].Point.Position.X == flown, $"expected the route at {flown} after {erased}'s went, got {routes.Current[0].Point.Position.X}");
        }
    }

    /// <summary>A teammate's route as the decoder makes it, under the sender's ID.</summary>
    private static WaypointRoute Sent(int id, params RouteWaypoint[] waypoints)
    {
        var route = WaypointRoute.Of(White, waypoints);
        route.Id = id;
        route.Channel = "a";
        return route;
    }

    /// <summary>
    /// WP1 and WP3 fixed, WP2 and WP4 on unit 7, with the route flown up to each place in turn. Each dropped waypoint
    /// before the next one moves it up a place, a dropped next waypoint passes to the one after it, and a flown route
    /// stays flown.
    /// </summary>
    private static void KilledWaypointsLeaveRoute()
    {
        foreach (var (flown, next) in new[] { (0, 0), (1, 1), (2, 1), (3, 2), (4, 2) })
        {
            var context = new FakeContext();
            var progress = new RouteProgress();
            var id = AddRoute(context.Shapes, Fixed(0, 1000), OnUnit(7, 0, 2000), Fixed(0, 3000), OnUnit(7, 0, 4000)).Id;
            progress.Refresh(context.Shapes);
            for (var i = 0; i < flown; i++)
            {
                progress.Skip();
            }

            UnitDeath.ForgetDrawings(context.Shapes, progress, 7);
            progress.Refresh(context.Shapes);
            Expect(progress.Route is { Count: 2 } route && route.Id == id && route[0].Point.Position == new Vector2(0, 1000) &&
                route[1].Point.Position == new Vector2(0, 3000), "expected WP1 and WP3 left, joined up as WP1 and WP2");
            Expect(progress.Next == next, $"expected WP{next + 1} next after flying {flown}, got WP{progress.Next + 1}");
        }
    }

    /// <summary>
    /// WP1 on unit 7 and WP2 next, then the route erased, or erased and a new one drawn, before the kill. Undo brings the
    /// route back as WP1 alone, the old WP2, still next.
    /// </summary>
    private static void KilledWaypointsRemapErasedRoutes()
    {
        foreach (var replaced in new[] { false, true })
        {
            var context = new FakeContext();
            var progress = new RouteProgress();
            var route = AddRoute(context.Shapes, OnUnit(7, 0, 1000), Fixed(0, 2000), Fixed(0, 3000));
            progress.Refresh(context.Shapes);
            progress.Skip();
            context.Shapes.Remove(route);
            progress.Refresh(context.Shapes);
            if (replaced)
            {
                AddRoute(context.Shapes, Fixed(5000, 0));
                progress.Refresh(context.Shapes);
            }

            UnitDeath.ForgetDrawings(context.Shapes, progress, 7);
            while (progress.Route?.Id != route.Id && context.Shapes.Undo())
            {
                progress.Refresh(context.Shapes);
            }

            Expect(progress.Route is { Count: 2 } back && back[0].Point.Position == new Vector2(0, 2000) && progress.Next == 0,
                $"expected the old WP2 next as WP1 after undo (replaced {replaced}), got WP{progress.Next + 1}");
        }
    }

    /// <summary>Each step that only added a dropped waypoint merges into the one before it.</summary>
    private static void KilledWaypointsStayGone()
    {
        var context = new FakeContext();
        AddRoute(context.Shapes, Fixed(0, 1000), OnUnit(7, 0, 2000), Fixed(0, 3000), OnUnit(7, 0, 4000));
        UnitDeath.ForgetDrawings(context.Shapes, null, 7);
        var undos = 0;
        while (context.Shapes.Undo())
        {
            undos++;
            Expect(!OnUnit7(context.Shapes), "expected no undo step to hold a waypoint on unit 7");
        }

        Expect(undos == 2, $"expected an undo for WP3 and one for WP1, got {undos}");
        while (context.Shapes.Redo())
        {
            Expect(!OnUnit7(context.Shapes), "expected no redo step to hold a waypoint on unit 7");
        }

        context = new FakeContext();
        AddRoute(context.Shapes, OnUnit(7, 0, 2000), OnUnit(7, 0, 4000));
        UnitDeath.ForgetDrawings(context.Shapes, null, 7);
        Expect(context.Shapes.Shapes.Count == 0 && !context.Shapes.CanUndo && !context.Shapes.CanRedo,
            "expected a route of only unit 7's waypoints to go, with no undo left");

        static bool OnUnit7(ShapeStore store)
        {
            foreach (var shape in store.Shapes)
            {
                if (shape is WaypointRoute route)
                {
                    for (var i = 0; i < route.Count; i++)
                    {
                        if (route[i].Point.UnitId == 7) return true;
                    }
                }
            }

            return false;
        }
    }

    /// <summary>Adds a route one waypoint at a time, as the tool does: one Add, then a Replace per waypoint.</summary>
    private static WaypointRoute AddRoute(ShapeStore store, params Vector2[] points) =>
        AddRoute(store, System.Array.ConvertAll(points, point => Fixed(point.X, point.Y)));

    private static WaypointRoute AddRoute(ShapeStore store, params RouteWaypoint[] waypoints)
    {
        var route = new WaypointRoute(White, waypoints[0]);
        store.Add(route);
        for (var i = 1; i < waypoints.Length; i++)
        {
            var longer = route.With(waypoints[i]);
            store.Replace(route, longer);
            route = longer;
        }

        return route;
    }

    private static RouteWaypoint OnUnit(uint unit, float x, float y) => new(new MapPoint(new Vector2(x, y), unit), 0f);

    private static RouteWaypoint Fixed(float x, float y) => new(new MapPoint(new Vector2(x, y)), 0f);

    private sealed class RecordingCanvas : IMapCanvas
    {
        public List<string> Labels { get; } = new();
        public int Markers { get; private set; }
        public int Polylines { get; private set; }
        public int PolylinePoints { get; private set; }

        public DistanceUnit Units => DistanceUnit.NauticalMiles;
        public float MetersPerIconUnit => 10f;
        public float TextSize => 10f;
        public MapPoint? OwnAircraft => null;

        public bool TryResolve(MapPoint point, out Vector2 position)
        {
            position = point.Position;
            return true;
        }

        public bool TryResolveWorld(MapPoint point, out Vector3 position)
        {
            position = new Vector3(point.Position.X, 0f, point.Position.Y);
            return true;
        }

        public void Line(Vector2 from, Vector2 to, ShapeColor color)
        {
        }

        public void Arrow(Vector2 from, Vector2 to, ShapeColor color)
        {
        }

        public void Polyline(IReadOnlyList<Vector2> points, ShapeColor color)
        {
            Polylines++;
            PolylinePoints += points.Count;
        }

        public void Circle(Vector2 center, float radius, ShapeColor color)
        {
        }

        public void Marker(Vector2 position, ShapeColor color) => Markers++;

        public void Label(LabelAnchor anchor, string text, ShapeColor color, NoMapOverhaul.Runways.GlideScale? glide = null, LineAccent? accent = null, float textScale = 1f) => Labels.Add(text);
    }

    private sealed class FakeContext : IMapToolContext
    {
        public ShapeStore Shapes { get; } = new();
        public ShapeColor Color => White;
        public float LineWidth => 1.5f;
        public DistanceUnit Units => DistanceUnit.NauticalMiles;
        public float MetersPerIconUnit => 10f;
        public float TextSize => 10f;
        public MapPoint? OwnAircraft => null;

        public bool TryResolve(MapPoint point, out Vector2 position)
        {
            position = point.Position;
            return true;
        }

        public bool TryResolveWorld(MapPoint point, out Vector3 position)
        {
            position = new Vector3(point.Position.X, 0f, point.Position.Y);
            return true;
        }

        public float GroundElevation(Vector2 position) => 0f;
    }
}
