using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

internal static class DrawingPeerQuarantineTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("drawing quarantine has a fixed fail-closed identity budget", Capacity),
    };

    private static void Capacity()
    {
        var quarantine = new DrawingPeerQuarantine();
        Expect(DrawingPeerQuarantine.MaxRejectedPeers == 64, "quarantine retains at most 64 distinct IDs before stopping sharing");
        for (ulong id = 1; id < 64; id++) Expect(!quarantine.Reject(id), "below the rejection cap");
        Expect(!quarantine.Allows(1) && quarantine.Allows(100), "below the cap only the rejected IDs are refused");
        Expect(quarantine.Reject(64), "64th distinct rejected ID stops all sharing");
        Expect(!quarantine.Allows(100) && !quarantine.Allows(64), "capacity exhaustion fails closed for every ID");
        Expect(quarantine.Reject(65) && !quarantine.Allows(65), "further IDs cannot evade the bounded record");
        quarantine.Clear();
        Expect(quarantine.Allows(1) && quarantine.Allows(65), "explicit local reset starts an empty rejection record");
    }
}
