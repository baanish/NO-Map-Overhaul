using System.Collections.Generic;
using NoMapOverhaul.MapTools;
using NoMapOverhaul.MapTools.Runway;
using UnityEngine;
using FlatVector = System.Numerics.Vector2;

namespace NoMapOverhaul.Runways;

internal sealed class ForwardStrip : Airbase.Runway
{
    public ForwardRunway Drawing { get; private set; }
    public bool? InUse;
    public bool? ReceivedEnd;

    public ForwardStrip(ForwardRunway drawing, MapToolContext context)
    {
        Drawing = drawing;
        Start = new GameObject("RunwayStart").transform;
        End = new GameObject("RunwayEnd").transform;
        Start.SetParent(Datum.origin, false);
        End.SetParent(Datum.origin, false);
        Landing = Reversable = true;
        Place(drawing, context);
    }

    public void Place(ForwardRunway drawing, MapToolContext context)
    {
        Drawing = drawing;
        Start.position = Threshold(drawing.Points[0]);
        End.position = Threshold(drawing.Points[1]);
        Setup(null, byte.MaxValue);

        Vector3 Threshold(FlatVector at) => new GlobalPosition(at.X, context.GroundElevation(at), at.Y).ToLocalPosition();
    }

    public void Remove()
    {
        if (Start != null) Object.Destroy(Start.gameObject);
        if (End != null) Object.Destroy(End.gameObject);
    }
}

internal sealed class ForwardStrips
{
    private readonly Dictionary<string, ForwardStrip> _strips = new();
    private readonly HashSet<string> _missing = new();
    private (int Local, int Received) _version = (-1, -1);

    public Dictionary<string, ForwardStrip>.ValueCollection All => _strips.Values;

    public bool TryGet(string key, int index, out ForwardStrip strip)
    {
        strip = null!;
        return index == byte.MaxValue && _strips.TryGetValue(key, out strip) && strip.Drawing.Channel.Length != 0;
    }

    public void Sync(MapToolHost host, ApproachRunways approaches)
    {
        var store = host.Context.Shapes;
        var version = (store.Version, host.VisibleReceivedVersion);
        if (_version == version) return;
        _version = version;
        foreach (var key in _strips.Keys) _missing.Add(key);
        Collect(store.Shapes);
        Collect(host.VisibleReceived);
        foreach (var key in _missing)
        {
            _strips[key].Remove();
            _strips.Remove(key);
        }
        _missing.Clear();

        void Collect(IReadOnlyList<MapShape> shapes)
        {
            for (var i = 0; i < shapes.Count; i++)
            {
                if (shapes[i] is not ForwardRunway drawing || drawing.Color.A == 0) continue;
                if (!_strips.TryGetValue(drawing.Key, out var strip))
                    _strips.Add(drawing.Key, new ForwardStrip(drawing, host.Context));
                else if (_missing.Remove(drawing.Key) && strip.Drawing != drawing)
                {
                    strip.Place(drawing, host.Context);
                    approaches.Moved(strip);
                }
            }
        }
    }

    public void Clear()
    {
        if (_version == (-1, -1)) return;
        foreach (var strip in All) strip.Remove();
        _strips.Clear();
        _version = (-1, -1);
    }
}
