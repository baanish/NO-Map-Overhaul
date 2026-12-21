using System;
using System.Collections.Generic;
using NoMapOverhaul.MapTools;
using FlatVector = System.Numerics.Vector2;

namespace NoMapOverhaul.Runways;

/// <summary>
/// Which aircraft keep an automatic ATC track when more could have one than Most tracks allows: those on approach
/// first, then the nearest to a friendly airbase. Any change to the tracks redraws every drawing on the map, so the
/// choice is made once a second, a tracked aircraft gives its place up only to one clearly nearer, and the tracks stay
/// in the game's order whatever their rank. Up to the limit it does nothing.
/// </summary>
internal sealed class AtcTrackLimit
{
    /// <summary>How often the choice is made again while over the limit. An aircraft just in range waits at most this long.</summary>
    public const float ChoiceSeconds = 1f;

    /// <summary>One nautical mile: how much nearer an untracked aircraft has to be than a tracked one to take its place.</summary>
    public const float SlackMeters = 1852f;

    /// <summary>A tracked aircraft that strays off final still ranks as on approach for this long.</summary>
    public const float ApproachHoldSeconds = 10f;

    private static readonly Comparison<Candidate> ByRank = (a, b) =>
        a.OnApproach != b.OnApproach ? (a.OnApproach ? -1 : 1) :
        a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Index.CompareTo(b.Index);

    /// <summary>The aircraft chosen while over the limit, by unit ID, and when each was last seen on approach. Empty up to the limit.</summary>
    private readonly Dictionary<uint, float> _chosen = new();
    private readonly List<Candidate> _ranked = new();
    private int _limit;
    private float _nextChoice;

    /// <summary>True when every aircraft in range is wanted for <see cref="Choose"/>. In between, only those that <see cref="IsChosen"/> are.</summary>
    public bool ChoiceDue(int limit, float now) => _chosen.Count == 0 || limit != _limit || now >= _nextChoice;

    public bool IsChosen(uint unitId) => _chosen.ContainsKey(unitId);

    public void Reset() => _chosen.Clear();

    /// <summary>Cuts <paramref name="tracks"/>, every aircraft in range, down to <paramref name="limit"/>, keeping their order.</summary>
    /// <param name="onApproach">Whether the aircraft at an index in <paramref name="tracks"/> is on approach, asked only over the limit.</param>
    public void Choose(List<(uint UnitId, FlatVector Position, ShapeColor Color)> tracks, IReadOnlyList<FlatVector> airbases, int limit, float now,
        Func<int, bool> onApproach)
    {
        if (tracks.Count <= limit)
        {
            _chosen.Clear();
            return;
        }

        _ranked.Clear();
        for (var i = 0; i < tracks.Count; i++)
        {
            var distance = AtcView.NearestAirbase(tracks[i].Position, airbases) is { } nearest
                ? FlatVector.Distance(tracks[i].Position, airbases[nearest])
                : float.MaxValue;
            var approachAt = onApproach(i) ? now : float.NegativeInfinity;
            if (_chosen.TryGetValue(tracks[i].UnitId, out var lastApproach))
            {
                distance -= SlackMeters;
                approachAt = Math.Max(approachAt, lastApproach);
            }

            _ranked.Add(new Candidate(i, distance, approachAt, now - approachAt < ApproachHoldSeconds));
        }

        _ranked.Sort(ByRank);
        _chosen.Clear();
        for (var i = 0; i < limit; i++)
        {
            _chosen[tracks[_ranked[i].Index].UnitId] = _ranked[i].ApproachAt;
        }

        var kept = 0;
        for (var i = 0; i < tracks.Count; i++)
        {
            if (_chosen.ContainsKey(tracks[i].UnitId))
            {
                tracks[kept++] = tracks[i];
            }
        }

        tracks.RemoveRange(kept, tracks.Count - kept);
        _limit = limit;
        _nextChoice = now + ChoiceSeconds;
    }

    private readonly struct Candidate
    {
        public Candidate(int index, float distance, float approachAt, bool onApproach)
        {
            Index = index;
            Distance = distance;
            ApproachAt = approachAt;
            OnApproach = onApproach;
        }

        public int Index { get; }
        public float Distance { get; }
        public float ApproachAt { get; }
        public bool OnApproach { get; }
    }
}
