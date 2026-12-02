using static NoMapOverhaul.Tests.Program;

namespace NoMapOverhaul.Tests;

/// <summary>Moving settings saved at an old default to each release's new look, once, and nothing a player changed.</summary>
internal static class LookUpgradeTests
{
    public static readonly (string Name, Action Test)[] All =
    {
        ("a setting saved at an old default moves to the new look", OldDefaultsMove),
        ("a setting a player changed keeps its value", ChangedSettingsStay),
        ("the look's new defaults are pinned", NewDefaultsPinned),
        ("0.7.0 moves only the approach line's colour and width on a file 0.6.0 already moved, and nothing once it has run", UpgradeRunsOncePerRelease),
    };

    private static void OldDefaultsMove()
    {
        ExpectText(LookUpgrade.Upgrade("", SettingSections.MapRunways, "RunwayColor", "00D900D9") ?? "kept", "000000FF");
        ExpectText(LookUpgrade.Upgrade("", SettingSections.MapRunways, "RunwayColor", "00d900d9") ?? "kept", "000000FF");
        ExpectText(LookUpgrade.Upgrade("", SettingSections.MapAirbaseNames, "Size", "8") ?? "kept", "14");
        ExpectText(LookUpgrade.Upgrade("", SettingSections.MapAirbaseNames, "Size", "11") ?? "kept", "14");
        ExpectText(LookUpgrade.Upgrade("", SettingSections.HudRunwayCallout, "IncludeAirbaseName", "false") ?? "kept", "true");
        ExpectText(LookUpgrade.Upgrade("0.6.0", SettingSections.MapApproachLine, "LineColor", "00D90066") ?? "kept", "00D900B2");
        ExpectText(LookUpgrade.Upgrade("0.6.0", SettingSections.MapApproachLine, "LineWidth", "1") ?? "kept", "1.5");
    }

    private static void ChangedSettingsStay()
    {
        ExpectText(LookUpgrade.Upgrade("", SettingSections.MapRunways, "RunwayColor", "FF0000FF") ?? "kept", "kept");
        ExpectText(LookUpgrade.Upgrade("", SettingSections.MapAirbaseNames, "Size", "20") ?? "kept", "kept");
        ExpectText(LookUpgrade.Upgrade("", SettingSections.MapRunways, "RunwayMinWidth", "6") ?? "kept", "kept");
        ExpectText(LookUpgrade.Upgrade("", SettingSections.MapApproachLine, "RunwayColor", "00D900D9") ?? "kept", "kept");
        ExpectText(LookUpgrade.Upgrade("0.6.0", SettingSections.MapApproachLine, "LineColor", "FF000066") ?? "kept", "kept");
        ExpectText(LookUpgrade.Upgrade("0.6.0", SettingSections.MapApproachLine, "LineWidth", "2") ?? "kept", "kept");
    }

    private static void NewDefaultsPinned()
    {
        var pinned = string.Join(", ", LookUpgrade.Changes.Select(change => $"{change.Release} {change.Key}={change.NewDefault}"));
        ExpectText(pinned, "0.6.0 RunwayColor=000000FF, 0.6.0 RunwayLabelColor=FFFFFFFF, 0.6.0 NumbersOnRunwayFrom=0.75, 0.6.0 PaintedNumbers=false, " +
            "0.6.0 RunwayLabelSize=10, 0.6.0 ShowNames=true, 0.6.0 Color=BFFFBFFF, 0.6.0 Size=14, 0.6.0 ShowBoundary=true, 0.6.0 OutlineColor=000000FF, " +
            "0.6.0 TextOutlineWidth=2, 0.6.0 OutlineWidth=1, 0.6.0 IncludeAirbaseName=true, 0.7.0 LineColor=00D900B2, 0.7.0 LineWidth=1.5");
        ExpectText(LookUpgrade.Release, "0.7.0");
    }

    /// <summary>
    /// A file 0.6.0 marked keeps a 0.6.0 setting a player set back to its old default, and the drawing tools' own line
    /// width; once 0.7.0 has marked it, the approach line's old values stay too.
    /// </summary>
    private static void UpgradeRunsOncePerRelease()
    {
        ExpectText(LookUpgrade.Upgrade("0.6.0", SettingSections.MapRunways, "RunwayColor", "00D900D9") ?? "kept", "kept");
        ExpectText(LookUpgrade.Upgrade("0.6.0", SettingSections.MapOutline, "OutlineWidth", "0.75") ?? "kept", "kept");
        ExpectText(LookUpgrade.Upgrade("0.6.0", SettingSections.MapToolsDrawing, "LineWidth", "1") ?? "kept", "kept");
        ExpectText(LookUpgrade.Upgrade("0.7.0", SettingSections.MapApproachLine, "LineColor", "00D90066") ?? "kept", "kept");
        ExpectText(LookUpgrade.Upgrade("0.7.0", SettingSections.MapApproachLine, "LineWidth", "1") ?? "kept", "kept");
    }
}
