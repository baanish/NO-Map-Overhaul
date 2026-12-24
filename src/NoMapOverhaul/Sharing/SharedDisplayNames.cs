using System;
using System.Collections.Generic;

namespace NoMapOverhaul;

/// <summary>
/// The names teammates chose for themselves, as they may show right now, for the map and for other mods. The
/// Client-Side Renamer binds to <see cref="Get"/> and <see cref="Changed"/> by reflection, so both keep their
/// signatures. A name is what its player typed and proves nothing: the PLAYERS roster keeps the Steam name beside it. Never
/// write one to a file or a log. Unity's main thread only.
/// </summary>
public static class SharedDisplayNames
{
    private static readonly Dictionary<ulong, string> Shown = new();
    private static bool _unannounced;

    /// <summary>
    /// The name to show instead of this player's Steam name, or null to show the Steam name. The local player's own only
    /// while it's being sent. The same string until the name changes.
    /// </summary>
    public static string? Get(ulong steamId) => Shown.TryGetValue(steamId, out var name) ? name : null;

    /// <summary>Some name <see cref="Get"/> returns has changed. Raised after the change, once for all that changed together.</summary>
    public static event Action? Changed;

    /// <summary>Goes up with every change, for text that holds a name.</summary>
    internal static int Version { get; private set; }

    internal static bool Any => Shown.Count > 0;

    internal static void Set(ulong steamId, string? name)
    {
        if (name == null ? !Shown.Remove(steamId) : Get(steamId) == name) return;
        if (name != null) Shown[steamId] = name;
        Version++;
        _unannounced = true;
    }

    internal static void Clear()
    {
        if (!Any) return;
        Shown.Clear();
        Version++;
        _unannounced = true;
    }

    /// <summary>Raises <see cref="Changed"/> if anything changed since the last call. A listener that throws stops neither the others nor sharing.</summary>
    internal static void Announce(Action<Exception> failed)
    {
        if (!_unannounced) return;
        _unannounced = false;
        if (Changed == null) return;
        foreach (var listener in Changed.GetInvocationList())
        {
            try { ((Action)listener)(); }
            catch (Exception error) { failed(error); }
        }
    }
}
