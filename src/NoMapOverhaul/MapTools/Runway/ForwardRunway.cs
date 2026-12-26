using System;
using System.Numerics;
using NoMapOverhaul.MapTools.Pen;

namespace NoMapOverhaul.MapTools.Runway;

internal sealed class ForwardRunway : PenStroke
{
    internal const int FirstId = 1 << 29;
    internal const int EndId = 1 << 30;

    public ForwardRunway(Vector2 from, Vector2 to, ShapeColor color, int sourceId)
        : base(new[] { from, to }, color)
    {
        Id = sourceId;
        Key = $"\0RWY{sourceId:X8}";
    }

    public string Key { get; }

    public static PenStroke Decode(int id, Vector2[] points, ShapeColor color) =>
        id is >= FirstId and < EndId && points.Length == 2 && points[0] != points[1]
            ? new ForwardRunway(points[0], points[1], color, id)
            : new PenStroke(points, color);

    public static int NewId(ShapeStore store)
    {
        int id;
        do id = FirstId | (Guid.NewGuid().GetHashCode() & (FirstId - 1));
        while (store.InHistory(id));
        return id;
    }

    public override MapShape WithColor(ShapeColor color) => new ForwardRunway(Points[0], Points[1], color, Id);
}
