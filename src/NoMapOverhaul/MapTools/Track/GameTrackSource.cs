using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using NoMapOverhaul.Airbases;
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
    private readonly ManualLogSource _log = Logger.CreateLogSource("NO Map Overhaul Track");
    private readonly List<AirbaseFix> _airbases = new();
    private readonly Dictionary<string, string> _shortNames = new();

    /// <summary>Each player's split name by SteamID64, kept until the name the game gives changes.</summary>
    private readonly Dictionary<ulong, (string Raw, string Name, string? Callsign)> _pilots = new();

    /// <summary>Players already offered to the alias list this session, so each is written at most once.</summary>
    private readonly HashSet<ulong> _offered = new();

    private RenamerAliases? _aliases;
    private string? _aliasPath;
    private DateTime _aliasWritten;
    private float _aliasCheckedAt = float.NegativeInfinity;

    public GameTrackSource(ModSettings settings) => _settings = settings;

    public float Time => UnityEngine.Time.time;

    public int MaxTracks => _settings.MapToolMaxTracks.Value;

    public bool ShowInHud => _settings.MapToolTracksInHud.Value;

    public void Log(string message) => _log.LogInfo(message);

    public bool TryRead(uint unitId, out AircraftReading reading)
    {
        reading = default;
        if (!UnitRegistry.TryGetUnit(new PersistentID { Id = unitId }, out var unit) || unit == null || unit.disabled ||
            unit is not Aircraft aircraft || aircraft.definition == null)
        {
            return false;
        }

        var map = SceneSingleton<DynamicMap>.i;
        var hq = map != null ? map.HQ : null;
        if (hq != null && aircraft.NetworkHQ != null && aircraft.NetworkHQ != hq && !hq.IsTargetPositionAccurate(aircraft, 20f))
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

    public string? ReferenceLine(WorldVector position, DistanceUnit units) => TrackBlock.AirbaseLine(Airbases(), position, units);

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
            TrackBlock.SplitPlayerName(display, out var aliasName, out callsign);
            name = callsign != null ? aliasName : name;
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

    /// <summary>
    /// The side's airbases in use, carriers included, by the short names the HUD callout uses
    /// (<see cref="RunwayNames.AbbreviateAirbase"/>). A carrier with no airbase name goes by its ship's.
    /// </summary>
    private IReadOnlyList<AirbaseFix> Airbases()
    {
        _airbases.Clear();
        var map = SceneSingleton<DynamicMap>.i;
        var hq = map != null ? map.HQ : null;
        if (hq == null)
        {
            return _airbases;
        }

        foreach (var airbase in hq.GetAirbases())
        {
            if (airbase.disabled || airbase.center == null)
            {
                continue;
            }

            var name = AirbaseLabelOverlay.NameOf(airbase) ?? (airbase.TryGetAttachedUnit(out var ship) && ship != null ? ship.unitName : null);
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            if (!_shortNames.TryGetValue(name!, out var shortName))
            {
                shortName = RunwayNames.AbbreviateAirbase(name!);
                _shortNames.Add(name!, shortName);
            }

            var center = airbase.center.GlobalPosition();
            _airbases.Add(new AirbaseFix(shortName, new FlatVector(center.x, center.z)));
        }

        return _airbases;
    }
}
