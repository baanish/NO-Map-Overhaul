namespace NoMapOverhaul.Sharing;

/// <summary>One paired session. Empty withdraws a previous label. No player identifier travels in the payload.</summary>
internal sealed class PeerDisplayName
{
    public const int MaxLength = 24;
    private uint _sent, _received;
    private string _published = string.Empty;
    private string? _label;
    private double _nextSend, _refresh, _nextReceive, _expires;

    public static bool ValidPayload(string value)
    {
        if (value == null || value.Length > MaxLength || value.Trim() != value) return false;
        foreach (var c in value)
            if (c is not (>= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or ' ' or '-' or '_'))
                return false;
        return true;
    }

    public static string Normalize(string value)
    {
        var trimmed = value.Trim();
        return ValidPayload(trimmed) ? trimmed : string.Empty;
    }

    public bool Due(string value, double now, out uint sequence)
    {
        sequence = 0;
        if (_sent == uint.MaxValue || !ValidPayload(value)) return false;
        if (value.Length == 0 ? _published.Length == 0 : now < _nextSend || value == _published && now < _refresh)
            return false;
        _nextSend = now + 2;
        sequence = ++_sent;
        return true;
    }

    public void Published(string value, double now)
    {
        _published = value;
        _refresh = now + 5;
    }

    public bool Accept(uint sequence, string value, double now, bool show)
    {
        if (sequence <= _received || !ValidPayload(value)) return false;
        _received = sequence;
        if (now < _nextReceive && (value.Length > 0 || _label == null)) return false;
        _nextReceive = now + 1;
        _expires = now + 15;
        _label = show && value.Length > 0 ? value : null;
        return true;
    }

    public string? Visible(double now, bool allowed)
    {
        if (!allowed || now >= _expires) _label = null;
        return _label;
    }
}
