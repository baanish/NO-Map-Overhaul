using UnityEngine;

namespace NoMapOverhaul.Runways;

/// <summary>One runway end ATC mode draws with its traffic pattern, in its own colour.</summary>
internal readonly struct AtcPattern
{
    public AtcPattern(Airbase.Runway.RunwayUsage usage, bool patternLeft, bool carrier, int slot, Color color)
    {
        Usage = usage;
        PatternLeft = patternLeft;
        Carrier = carrier;
        Slot = slot;
        Color = color;
    }

    public Airbase.Runway.RunwayUsage Usage { get; }
    public bool PatternLeft { get; }
    public bool Carrier { get; }
    public int Slot { get; }
    public Color Color { get; }
}
