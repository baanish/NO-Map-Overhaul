using System;

namespace NoMapOverhaul.Sharing;

/// <summary>
/// The session nonce each side makes for a pairing, which also says that its build reads display names. Protocol 11
/// releases from before names quarantine a sender for a packet kind they don't know, and a new protocol version would
/// end all sharing with them. They take any nonzero nonce, and theirs come from <see cref="Guid.NewGuid"/>, whose
/// version digit is always 4. A nonce here has version digit 8, which UUIDs keep for custom data, and its last byte
/// holds flags. So a name goes only to a teammate whose nonce asks for it, and an older release never sees one.
/// </summary>
internal static class SessionNonce
{
    private const int VersionByte = 7;
    private const int FlagsByte = 15;
    private const byte CustomVersion = 0x80;
    private const byte ReadsNames = 1;

    /// <summary>A fresh nonce. All but the version digit, the variant and the flags is random: 114 bits.</summary>
    public static Guid Create()
    {
        var bytes = Guid.NewGuid().ToByteArray();
        bytes[VersionByte] = (byte)(CustomVersion | (bytes[VersionByte] & 0x0F));
        bytes[FlagsByte] = ReadsNames;
        return new Guid(bytes);
    }

    /// <summary>Whether the build that made this nonce reads <see cref="DrawingPacketKind.DisplayName"/> packets.</summary>
    public static bool AsksForNames(Guid nonce)
    {
        var bytes = nonce.ToByteArray();
        return (bytes[VersionByte] & 0xF0) == CustomVersion && (bytes[FlagsByte] & ReadsNames) != 0;
    }
}
