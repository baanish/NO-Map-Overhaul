using System.Runtime.CompilerServices;
using NoMapOverhaul.MapTools;
using UnityEngine;
using Vector = System.Numerics.Vector3;

namespace NoMapOverhaul.Tracking;

internal static class TargetTracks
{
    private static readonly ConditionalWeakTable<TrackingInfo, TrackMotion> Motion = new();
    public static readonly ShapeColor StaleYellow = new(255, 214, 0);

    public static TrackEstimate? Read(TrackingInfo? track)
    {
        if (track == null)
        {
            return null;
        }

        var velocity = Vector.Zero;
        var position = track.lastKnownPosition;
        if (track.Observed())
        {
            position = track.GetPosition();
            if (track.TryGetUnit(out var unit) && unit.rb != null)
            {
                var v = unit.rb.linearVelocity;
                velocity = new Vector(v.x, unit is Aircraft or Missile ? v.y : 0f, v.z);
            }
        }

        return Motion.GetOrCreateValue(track).Read(new Vector(position.x, position.y, position.z),
            track.lastSpottedTime, Time.timeSinceLevelLoad, velocity);
    }

    public static Color Tint(Color normal, bool stale)
    {
        if (!stale) return normal;
        Color yellow = StaleYellow.ToColor32();
        yellow.a = normal.a;
        return yellow;
    }

    public static float MissileSeconds(Missile missile, TrackEstimate estimate)
    {
        var p = missile.GlobalPosition();
        var v = missile.rb.linearVelocity;
        return estimate.MissileSeconds(new Vector(p.x, p.y, p.z), new Vector(v.x, v.y, v.z));
    }
}
