using System.Collections.Generic;

namespace NoMapOverhaul.MapTools;

/// <summary>Channel bindings treat either Shift key, or both together, as the same modifier. All other keys match exactly.</summary>
internal static class ChannelKeyModifiers
{
    public static bool RequiresShift<TKey>(IEnumerable<TKey> required, TKey leftShift, TKey rightShift)
    {
        var comparer = EqualityComparer<TKey>.Default;
        foreach (var key in required)
        {
            if (comparer.Equals(key, leftShift) || comparer.Equals(key, rightShift)) return true;
        }

        return false;
    }

    public static bool Match<TKey>(IEnumerable<TKey> required, IEnumerable<TKey> held, TKey leftShift, TKey rightShift)
    {
        var wanted = new HashSet<TKey>(required);
        var pressed = new HashSet<TKey>(held);
        if (wanted.Remove(rightShift)) wanted.Add(leftShift);
        if (pressed.Remove(rightShift)) pressed.Add(leftShift);
        return wanted.SetEquals(pressed);
    }
}
