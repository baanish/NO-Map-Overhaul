using UnityEngine;

namespace NoMapOverhaul.Runways;

/// <summary>One runway end ATC mode draws with its traffic pattern, in its own colour.</summary>
internal readonly struct AtcPattern
{
    public AtcPattern(Airbase.Runway.RunwayUsage usage, bool patternLeft, bool carrier, bool orbit, bool vtol, int slot, Color color, bool queued = false, string? landingOrder = null)
    {
        Usage = usage;
        PatternLeft = patternLeft;
        Carrier = carrier;
        Orbit = orbit;
        Vtol = vtol;
        Slot = slot;
        Color = color;
        Queued = queued;
        LandingOrder = landingOrder;
    }

    public Airbase.Runway.RunwayUsage Usage { get; }
    public bool PatternLeft { get; }
    public bool Carrier { get; }
    public bool Orbit { get; }
    public bool Vtol { get; }
    public int Slot { get; }
    public Color Color { get; }

    /// <summary>The pilot's slot is from the landing queue, so it moves their break and not their base turn (<see cref="ApproachPattern.LaterBreak"/>).</summary>
    public bool Queued { get; }

    /// <summary>The landing queue at this end, or null; see <see cref="Runways.LandingOrder"/>.</summary>
    public string? LandingOrder { get; }
}
