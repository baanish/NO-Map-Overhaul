using System;
using System.Collections.Generic;

namespace NoMapOverhaul.Sharing;

/// <summary>
/// One pairing's display names: when ours is due to go out, and the teammate's last one. An empty name withdraws the one
/// before it. The packet carries no player ID: the authenticated sender is whose name it is.
/// </summary>
internal sealed class PeerDisplayName
{
    public const int MaxLength = 40;
    public const double RefreshSeconds = 5;
    public const double ExpirySeconds = 15;

    private uint _sent, _received;
    private string _published = string.Empty;
    private string _name = string.Empty;
    private double _refreshAt, _expiresAt;

    /// <summary>ASCII letters, digits, spaces and a few marks. No quote mark or angle bracket, so a name can't end its own quotes or carry a formatting tag.</summary>
    public static bool IsValid(string name)
    {
        if (name.Length > MaxLength || name.Trim().Length != name.Length) return false;
        foreach (var c in name)
            if (c is not (>= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or ' ' or '|' or '-' or '_' or '.' or
                '\'' or '/' or '#' or '(' or ')' or '[' or ']')) return false;
        return true;
    }

    public bool Due(string name, double now) => name != _published || name.Length > 0 && now >= _refreshAt;

    public uint NextSequence() => ++_sent;

    public void Published(string name, double now)
    {
        _published = name;
        _refreshAt = now + RefreshSeconds;
    }

    public bool Accept(uint sequence, string name, double now)
    {
        if (sequence <= _received || !IsValid(name)) return false;
        _received = sequence;
        if (name != _name) _name = name;
        _expiresAt = now + ExpirySeconds;
        return true;
    }

    /// <summary>The teammate's name, or null with none or an expired one.</summary>
    public string? Current(double now) => _name.Length > 0 && now < _expiresAt ? _name : null;
}

/// <summary>
/// The player's own name as it goes out. F1 saves a text setting on every keystroke, so a name counts once it has stood
/// for two seconds. Clearing it counts at once.
/// </summary>
internal sealed class TypedDisplayName
{
    public const double SettleSeconds = 2;
    private string _typed = string.Empty;
    private string _settled = string.Empty;
    private double _typedAt;

    public string Settled(string typed, double now)
    {
        typed = typed.Trim();
        if (!PeerDisplayName.IsValid(typed)) typed = string.Empty;
        if (typed != _typed)
        {
            _typed = typed;
            _typedAt = now;
        }

        if (typed.Length == 0 || now - _typedAt >= SettleSeconds) _settled = _typed;
        return _settled;
    }

    /// <summary>For when sharing stops: edits aren't seen until it starts again, so the name from before must not go out first.</summary>
    public void Clear() => _typed = _settled = string.Empty;
}

/// <summary>
/// Which chosen names may show, worked out once per sharing tick. A chosen name stands in for the Steam name, so one that
/// matches somebody else's doesn't show: another player's Steam name, an alias the user of this PC gave another player,
/// or another chosen name, which then doesn't show either. Letter case and outer spaces don't count. Look-alike spellings
/// aren't caught. A player with an alias from the user of this PC keeps the alias.
/// </summary>
internal sealed class DisplayNameRules
{
    private const ulong Several = ulong.MaxValue;
    private readonly Dictionary<string, ulong> _owners = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<ulong> _withoutAlias = new();
    private readonly List<(ulong Player, string Name, string Shown)> _chosen = new();

    public bool AnyChosen => _chosen.Count > 0;

    public void Clear()
    {
        _owners.Clear();
        _withoutAlias.Clear();
        _chosen.Clear();
    }

    /// <param name="shown">The name through the game's chat filter. Two names it masks alike look the same, so it's compared too.</param>
    public void Choose(ulong player, string name, string shown) => _chosen.Add((player, name, shown));

    /// <param name="accountName">The name of the player's Steam account, or null while Steam hasn't sent it.</param>
    /// <param name="gameName">The name the game holds, which differs from the account's when it's an alias.</param>
    public void AddPlayer(ulong player, string? accountName, string? gameName)
    {
        Own(player, accountName);
        Own(player, gameName);
        if (accountName != null && accountName == gameName) _withoutAlias.Add(player);
    }

    /// <summary>Compares the chosen names, once every player and every chosen name is in.</summary>
    public void Settle()
    {
        _chosen.RemoveAll(chosen => !_withoutAlias.Contains(chosen.Player));
        foreach (var chosen in _chosen)
        {
            Own(chosen.Player, chosen.Name);
            Own(chosen.Player, chosen.Shown);
        }
    }

    /// <summary>The chosen name to show for this player, or null to show the name the game has.</summary>
    public string? NameFor(ulong player)
    {
        foreach (var chosen in _chosen)
            if (chosen.Player == player) return _owners[chosen.Name] == player && _owners[chosen.Shown.Trim()] == player ? chosen.Shown : null;
        return null;
    }

    private void Own(ulong player, string? name)
    {
        var key = name?.Trim();
        if (string.IsNullOrEmpty(key)) return;
        _owners[key!] = _owners.TryGetValue(key!, out var owner) && owner != player ? Several : player;
    }
}
