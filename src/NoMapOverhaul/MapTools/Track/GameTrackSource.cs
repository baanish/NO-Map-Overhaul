using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using NoMapOverhaul.Runways;
using FlatVector = System.Numerics.Vector2;
using WorldVector = System.Numerics.Vector3;

namespace NoMapOverhaul.MapTools.Track;

/// <summary>
/// The game side of <see cref="TrackTool"/>. It reads a tracked aircraft only while the game's own map tooltip shows
/// its speed, altitude and heading (<c>MapToolTip.RefreshAirUnitTooltip</c>): an aircraft on the player's side, any
/// aircraft with no side, or an enemy while <c>FactionHQ.IsTargetPositionAccurate(unit, 20f)</c>. It reads the same
/// <c>Unit.speed</c> and heading of <c>unit.transform</c>, and the player's name the tooltip's title shows for any
/// aircraft (<c>UnitMapIcon.GetInfoText</c>). Callsigns also come from the Client-Side Renamer's alias list when it's
/// there, and callsigns read from players' names go back into it (<see cref="RenamerAliases"/>).
/// </summary>
internal sealed class GameTrackSource : ITrackSource
{
    private const string RenamerGuid = "com.baanish.nuclearoption.clientsiderenamer";
    private const string RenamerDefaultFile = "ClientSideRenamer/aliases.json";

    /// <summary>How often the alias list's file is checked for changes, in seconds of real time.</summary>
    private const float RenamerCheckSeconds = 5f;

    private readonly ModSettings _settings;
    private readonly ApproachRunways _runways;
    private readonly IReadOnlyDictionary<uint, Emergency> _emergencies;
    private (Airbase.Runway? Runway, bool Reverse, bool Painted) _runwayKey;
    private string _runwayName = string.Empty;
    private readonly ManualLogSource _log = Logger.CreateLogSource("NO Map Overhaul Track");

    /// <summary>Each player's split name by SteamID64, kept until the name the game gives changes.</summary>
    private readonly Dictionary<ulong, (string Raw, string Name, string? Callsign)> _pilots = new();

    /// <summary>Players already offered to the alias list this session, so each is written at most once.</summary>
    private readonly HashSet<ulong> _offered = new();

    private RenamerAliases? _aliases;
    private string? _aliasPath;
    private DateTime _aliasWritten;
    private float _aliasCheckedAt = float.NegativeInfinity;

    public GameTrackSource(ModSettings settings, ApproachRunways runways, IReadOnlyDictionary<uint, Emergency> emergencies)
    {
        _settings = settings;
        _runways = runways;
        _emergencies = emergencies;
    }

    public float Time => UnityEngine.Time.time;

    public int MaxTracks => _settings.MapToolMaxTracks.Value;

    public bool ShowInHud => _settings.MapToolTracksInHud.Value;

    public uint FormationUnitId => Hud.FormationHover.ShownUnitId;

    public void Log(string message) => _log.LogInfo(message);

    public bool CanTrack(uint unitId) => Trackable(unitId) != null;

    public bool TryRead(uint unitId, out AircraftReading reading)
    {
        reading = default;
        if (Trackable(unitId) is not { } aircraft)
        {
            return false;
        }

        string? name = null;
        string? callsign = null;
        if (aircraft.pilots.Length > 0 && aircraft.pilots[0] != null && aircraft.Player != null)
        {
            (_, name, callsign) = Pilot(aircraft.Player.SteamID, aircraft.Player.GetPlayerName().SanitizedName);
        }

        var global = aircraft.GlobalPosition();
        reading = new AircraftReading(aircraft.definition.unitName ?? string.Empty, callsign, name,
            new WorldVector(global.x, global.y, global.z), aircraft.speed, aircraft.transform.eulerAngles.y);
        return true;
    }

    /// <summary>
    /// The aircraft while it may be tracked: one whose speed, altitude and heading the tooltip shows, from the same
    /// check <see cref="TryRead"/> makes before it reads any of them. Null for anything else, an enemy whose fix is
    /// lost included.
    /// </summary>
    private static Aircraft? Trackable(uint unitId)
    {
        if (!UnitRegistry.TryGetUnit(new PersistentID { Id = unitId }, out var unit) || unit == null || unit.disabled ||
            unit is not Aircraft aircraft || aircraft.definition == null)
        {
            return null;
        }

        var map = SceneSingleton<DynamicMap>.i;
        var hq = map != null ? map.HQ : null;
        return hq != null && aircraft.NetworkHQ != null && aircraft.NetworkHQ != hq && !hq.IsTargetPositionAccurate(aircraft, 20f)
            ? null
            : aircraft;
    }

    /// <summary>
    /// The game's own <c>GridLabels.GetGridPosition</c>, which names the cursor's and the player's squares in the full
    /// map's corner, so a block names a square exactly as the map does.
    /// </summary>
    public string? GridSquare(WorldVector position)
    {
        var map = SceneSingleton<DynamicMap>.i;
        if (map == null || map.gridLabels == null)
        {
            return null;
        }

        var square = map.gridLabels.GetGridPosition(new GlobalPosition(position.X, position.Y, position.Z));
        return string.IsNullOrEmpty(square) ? null : square;
    }

    /// <summary>
    /// The threshold of the end targeted with the Runway tool, for a player's aircraft only, named by the airbase's short
    /// name and the end's number, "FLDSPR 06L". A carrier's deck isn't numbered, so it goes by the carrier's short name
    /// alone. In ATC mode it's the end that aircraft's pilot shares with ATC instead, marked when it's off the norm, with
    /// the pilot's height off the glide path while on final when the Glide path scale setting is on.
    /// </summary>
    public Emergency BlockEmergency(uint unitId) => _emergencies.TryGetValue(unitId, out var emergency) ? emergency : Emergency.None;

    public RunwayEnd? BlockRunway(uint unitId)
    {
        Airbase.Runway runway;
        bool reverse;
        var offNorm = false;
        float? glide = null;
        string? label = null;
        if (_runways.Atc)
        {
            var entry = _settings.InferLandings.Value ? _runways.Landings.Lookup(unitId, Time) : null;
            if (_runways.PilotPicks.TryGetValue(unitId, out var pick))
            {
                (runway, reverse, offNorm) = (pick.Usage.Runway, pick.Usage.Reverse, pick.OffNorm);
                glide = _settings.MapToolGlideScale.Value ? GlideDeviation(unitId, pick.Usage) : null;
            }
            else if (entry is { } estimate && Trackable(unitId) is { } plane && plane.NetworkHQ != null &&
                plane.NetworkHQ == SceneSingleton<DynamicMap>.i.HQ)
            {
                (runway, reverse) = (estimate.Strip, estimate.Reverse);
            }
            else
            {
                return null;
            }

            label = entry?.Label;
        }
        else
        {
            if (_runways.Targeted is not { } end || !UnitRegistry.TryGetUnit(new PersistentID { Id = unitId }, out var unit) ||
                unit is not Aircraft { Player: not null })
            {
                return null;
            }

            (runway, reverse) = (_runways.Runways[end.RunwayIndex], end.Reverse);
        }

        var threshold = reverse ? runway.End : runway.Start;
        if (threshold == null)
        {
            return null;
        }

        var key = (runway, reverse, _settings.RunwayPaintedNumbers.Value);
        if (key != _runwayKey)
        {
            _runwayKey = key;
            _runwayName = RunwayName(runway, reverse, key.Value);
        }

        var global = threshold.GlobalPosition();
        return new RunwayEnd(label == null ? _runwayName : label + " " + _runwayName, new FlatVector(global.x, global.z), offNorm, glide);
    }

    /// <summary>The game's own glide slope error for the aircraft on that end, while it's on final.</summary>
    private static float? GlideDeviation(uint unitId, Airbase.Runway.RunwayUsage usage)
    {
        if (!UnitRegistry.TryGetUnit(new PersistentID { Id = unitId }, out var unit) || unit is not Aircraft aircraft || aircraft.definition == null)
        {
            return null;
        }

        var at = aircraft.GlobalPosition();
        var touchdown = usage.GetTouchdownPoint();
        var landing = usage.GetDirection();
        return GlidePath.OnFinal(new FlatVector(at.x, at.z), aircraft.transform.eulerAngles.y, at.y - touchdown.y,
            new FlatVector(touchdown.x, touchdown.z), new FlatVector(landing.x, landing.z))
            ? usage.GetGlideslopeError(aircraft, 0f)
            : null;
    }

    public (string Name, string Type, string Link) ArrivalIdentity(uint id)
    {
        if (Trackable(id) is not { } aircraft) return ("", "", "");
        var type = aircraft.definition.unitName ?? string.Empty;
        if (aircraft.Player == null)
        {
            var name = string.IsNullOrWhiteSpace(aircraft.UniqueName) ? $"Track {id}" : aircraft.UniqueName;
            return (name, type, "AI");
        }

        var player = aircraft.Player;
        var pilot = Pilot(player.SteamID, player.GetPlayerName().SanitizedName);
        return (pilot.Callsign ?? pilot.Name, type, _runways.PairedPilot?.Invoke(player.SteamID) == true ? "LINK" : "NO LINK");
    }

    public static string RunwayName(Airbase.Runway runway, bool reverse, bool painted)
    {
        var airbase = runway.airbase;
        if (airbase != null && airbase.AttachedAirbase)
        {
            var ship = airbase.SavedAirbase?.DisplayName ?? (airbase.TryGetAttachedUnit(out var unit) && unit != null ? unit.unitName : null);
            return string.IsNullOrWhiteSpace(ship) ? "DECK" : RunwayNames.ShortAirbase(ship!);
        }

        var (startNumber, endNumber) = RunwayMapOverlay.EndNumbers(runway, painted);
        return RunwayNames.ReferenceName(reverse ? endNumber : startNumber, airbase?.SavedAirbase?.DisplayName);
    }

    /// <summary>
    /// A player's name and callsign: the callsign in their name, else the one their row in the alias list gives. A
    /// callsign read from their name is offered to the list once.
    /// </summary>
    private (string Raw, string Name, string? Callsign) Pilot(ulong steamId, string raw)
    {
        if (_pilots.TryGetValue(steamId, out var known) && ReferenceEquals(known.Raw, raw))
        {
            return known;
        }

        TrackBlock.SplitPlayerName(raw, out var name, out var callsign);
        var aliases = Aliases();
        if (callsign == null && aliases != null && aliases.TryFind(steamId, raw, out var display))
        {
            TrackBlock.SplitPlayerName(display, out _, out callsign);
        }
        else if (callsign != null && aliases != null && _offered.Add(steamId))
        {
            Offer(steamId, raw);
        }

        return _pilots[steamId] = (raw, name, callsign);
    }

    /// <summary>The alias list, reloaded when its file changes. Null while the file is missing or unreadable.</summary>
    private RenamerAliases? Aliases()
    {
        var now = UnityEngine.Time.realtimeSinceStartup;
        if (now - _aliasCheckedAt < RenamerCheckSeconds)
        {
            return _aliases;
        }

        _aliasCheckedAt = now;
        try
        {
            _aliasPath ??= AliasPath();
            if (!File.Exists(_aliasPath))
            {
                _aliases = null;
                return null;
            }

            var written = File.GetLastWriteTimeUtc(_aliasPath);
            if (_aliases == null || written != _aliasWritten)
            {
                _aliasWritten = written;
                _aliases = RenamerAliases.Parse(File.ReadAllText(_aliasPath));
                _pilots.Clear();
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _aliases = null;
        }

        return _aliases;
    }

    /// <summary>
    /// Adds a disabled row for a player whose name carries a callsign, so the Renamer lists them without renaming
    /// anyone. The file is read again just before, so a save the Renamer made since the last check isn't lost, and
    /// replaced whole, as the Renamer writes it, so it's never seen half written. The Renamer may still save over the
    /// row, so the list is read back from the file on the next check rather than trusted from memory.
    /// </summary>
    private void Offer(ulong steamId, string raw)
    {
        if (_aliasPath == null)
        {
            return;
        }

        var temporary = _aliasPath + ".nomapoverhaul.tmp";
        try
        {
            var text = RenamerAliases.Parse(File.ReadAllText(_aliasPath))?.WithPlayer(steamId, raw, raw);
            if (text == null || RenamerAliases.Parse(text)?.Writable != true)
            {
                return;
            }

            File.WriteAllText(temporary, text);
            File.Replace(temporary, _aliasPath, null);
            _log.LogInfo($"Added {raw} to the Client-Side Renamer's alias list, disabled.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _log.LogWarning($"Couldn't add {raw} to the Client-Side Renamer's alias list: {exception.Message}");
            _aliasCheckedAt = float.NegativeInfinity;
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    /// <summary>The Renamer's Aliases / File setting when it's loaded, else its default, under BepInEx's config folder unless rooted.</summary>
    private static string AliasPath()
    {
        var configured = RenamerDefaultFile;
        if (Chainloader.PluginInfos.TryGetValue(RenamerGuid, out var renamer) && renamer.Instance != null &&
            renamer.Instance.Config.TryGetEntry<string>("Aliases", "File", out var entry) && !string.IsNullOrWhiteSpace(entry.Value))
        {
            configured = entry.Value;
        }

        return Path.GetFullPath(Path.IsPathRooted(configured) ? configured : Path.Combine(Paths.ConfigPath, configured));
    }
}
