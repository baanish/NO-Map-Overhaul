using System.Numerics;
using NoMapOverhaul.Hud;

namespace NoMapOverhaul.Tracking;

internal readonly struct TrackEstimate
{
    public TrackEstimate(Vector3 position, Vector3 velocity, bool stale)
    {
        Position = position;
        Velocity = velocity;
        Stale = stale;
    }

    public Vector3 Position { get; }
    public Vector3 Velocity { get; }
    public bool Stale { get; }

    public FormationState RelativeTo(Vector3 from, Vector3 velocity) =>
        FormationReadout.Measure(Position - from, velocity, Velocity);

    public float MissileSeconds(Vector3 from, Vector3 velocity)
    {
        var state = RelativeTo(from, velocity);
        var seconds = state.RangeMeters / state.ClosureMetersPerSecond;
        return seconds >= 0f && seconds <= MissileFlight.MaxSeconds ? seconds : float.NaN;
    }
}

internal sealed class TrackMotion
{
    public const float LiveSeconds = 4f;
    private const float MaxDriftSeconds = 30f;
    private Vector3 _velocity;
    private float _lastLive = float.NegativeInfinity;

    public TrackEstimate Read(Vector3 known, float spotted, float now, Vector3 liveVelocity)
    {
        var age = now - spotted;
        if (age < LiveSeconds)
        {
            _lastLive = now;
            _velocity = liveVelocity;
            return new TrackEstimate(known, liveVelocity, false);
        }

        var drift = age - LiveSeconds;
        var velocity = _lastLive >= spotted ? _velocity : Vector3.Zero;
        var limit = MaxDriftSeconds;
        if (velocity.Y < 0f)
        {
            limit = System.Math.Clamp(known.Y / -velocity.Y, 0f, limit);
        }

        return drift < limit
            ? new TrackEstimate(known + velocity * drift, velocity, true)
            : new TrackEstimate(known + velocity * limit, Vector3.Zero, true);
    }
}
