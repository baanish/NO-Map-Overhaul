using NoMapOverhaul.Sharing;
using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>How a build learns that a teammate's reads display names, without protocol 11 releases noticing.</summary>
internal static class SessionNonceTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("a session nonce asks for display names, and an older release's never does", AsksForNames),
    };

    private static void AsksForNames()
    {
        var nonce = SessionNonce.Create();
        Expect(SessionNonce.AsksForNames(nonce) && SessionNonce.Create() != nonce, "ours asks, and stays random");
        // Released builds read these bytes, so where they are is part of the wire format.
        var bytes = nonce.ToByteArray();
        Expect(bytes[7] >> 4 == 8 && bytes[15] == 1, "version digit 8 and the names flag in the last byte");
        for (var i = 0; i < 1000; i++) Expect(!SessionNonce.AsksForNames(Guid.NewGuid()), "a random GUID asks for nothing");
    }
}
