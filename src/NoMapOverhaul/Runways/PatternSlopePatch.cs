using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using NoMapOverhaul.Diagnostics;
using NoMapOverhaul.Hud;
using NoMapOverhaul.MapTools;
using NuclearOption.PhysicalHUD;
using UnityEngine;
using UnityEngine.UI;
using Flat = System.Numerics.Vector2;
using Usage = Airbase.Runway.RunwayUsage;

namespace NoMapOverhaul.Runways;

internal static class PatternSlopePatch
{
    private static readonly Harmony Harmony = new(Plugin.PluginGuid + ".pattern-slope");
    private static readonly Flat[] Corners = new Flat[ApproachPattern.CornerCount];
    private static ModSettings _settings = null!;
    private static ApproachRunways _runways = null!;
    private static Aircraft? _aircraft;
    private static GlobalPosition _end;
    private static Vector3 _aim;
    private static bool _patched;

    public static void Apply(ModSettings settings, ApproachRunways runways)
    {
        _settings = settings;
        _runways = runways;
        CopyDraw(typeof(PhysicalAirbaseOverlay), nameof(DrawPhysical));
        CopyDraw(typeof(AirbaseOverlay), nameof(DrawCanvas));
        settings.Enabled.SettingChanged += OnSetting;
        settings.HudPatternSlope.SettingChanged += OnSetting;
        runways.TargetChanged += OnTarget;
        OnTarget();
    }

    public static void Remove()
    {
        _settings.Enabled.SettingChanged -= OnSetting;
        _settings.HudPatternSlope.SettingChanged -= OnSetting;
        _runways.TargetChanged -= OnTarget;
        if (_aircraft != null) _aircraft.onSetGear -= OnGear;
        _aircraft = null;
        Harmony.UnpatchSelf();
        _patched = false;
    }

    private static void OnSetting(object? sender, EventArgs args) => OnTarget();

    private static void OnTarget()
    {
        if (_aircraft != null) _aircraft.onSetGear -= OnGear;
        _aircraft = _settings.Enabled.Value && _settings.HudPatternSlope.Value &&
            _runways.SelectedRunway.HasValue && GameManager.GetLocalAircraft(out var aircraft) ? aircraft : null;
        if (_aircraft != null) _aircraft.onSetGear += OnGear;
        Sync();
    }

    private static void OnGear(Aircraft.OnSetGear gear) => Sync();

    private static void Sync()
    {
        var enabled = _aircraft != null && _aircraft.gearDeployed;
        if (_patched == enabled) return;
        if (enabled)
        {
            Harmony.Patch(AccessTools.Method(typeof(PhysicalAirbaseOverlay), "LateUpdate"),
                postfix: new HarmonyMethod(typeof(PatternSlopePatch), nameof(Physical)));
            Harmony.Patch(AccessTools.Method(typeof(AirbaseOverlay), "LateUpdate"),
                postfix: new HarmonyMethod(typeof(PatternSlopePatch), nameof(Canvas)));
        }
        else
        {
            Harmony.UnpatchSelf();
        }
        _patched = enabled;
    }

    private static void Physical(PhysicalAirbaseOverlay __instance)
    {
        if (!PhysicalHud.Active) return;
        var start = ModTimings.Start();
        if (Guide(out var usage))
        {
            DrawPhysical(__instance, SceneSingleton<CameraStateManager>.i.mainCamera, _aircraft!, usage);
        }
        ModTimings.Stop(ModSection.RunwayOverlays, start);
    }

    private static void Canvas(AirbaseOverlay __instance, Image ___glideslope, Image ___glideslopeAimPoint)
    {
        if (PhysicalHud.Active) return;
        var start = ModTimings.Start();
        if (Guide(out var usage))
        {
            ___glideslope.enabled = ___glideslopeAimPoint.enabled = DrawCanvas(__instance, _aircraft!, usage);
        }
        ModTimings.Stop(ModSection.RunwayOverlays, start);
    }

    private static bool Guide(out Usage usage)
    {
        usage = default;
        var aircraft = _aircraft;
        if (aircraft == null || !aircraft.gearDeployed ||
            aircraft.disabled || aircraft.radarAlt < 1f || CameraStateManager.cameraMode != CameraMode.cockpit ||
            SceneSingleton<CameraStateManager>.i is not { } view || view.followingUnit != aircraft || view.mainCamera == null ||
            !_runways.ToolsShown || _runways.Atc || _runways.SelectedRunway is not { } selected ||
            selected.GetStart() == null || selected.GetEnd() == null)
        {
            return false;
        }

        usage = selected;
        var carrier = usage.Runway.airbase != null && usage.Runway.airbase.AttachedAirbase;
        if (carrier && _runways.Orbit) return false;
        var size = ApproachPattern.Size(carrier, _runways.Vtol,
            _settings.ApproachPatternOffsetNm.Value * NavFormat.MetersPerNauticalMile);
        ApproachPattern.Corners(Ground(usage.GetStart().position), Ground(usage.GetEnd().position), _runways.PatternLeft,
            size.Offset, _settings.ApproachPatternUpwindNm.Value * NavFormat.MetersPerNauticalMile, size.Beside,
            ApproachPattern.Stagger(_runways.Slot, size.SlotStep), Corners);
        var position = aircraft.transform.position;
        var guide = PatternSlope.Guide(Ground(position), Ground(aircraft.transform.forward), aircraft.radarAlt, Corners,
            Ground(usage.GetTouchdownPoint().ToLocalPosition()), size.Offset);
        if (guide is not { } line) return false;
        _end = new Vector3(line.End.X, position.y + line.EndHeight, line.End.Y).ToGlobalPosition();
        _aim = new Vector3(line.Aim.X, position.y + line.AimHeight, line.Aim.Y);
        return true;
    }

    private static Flat Ground(Vector3 point) => new(point.x, point.z);

    private static void CopyDraw(Type overlay, string draw) =>
        HarmonyLib.Harmony.ReversePatch(AccessTools.Method(overlay, "DrawGlideslope"),
            new HarmonyMethod(typeof(PatternSlopePatch), draw), AccessTools.Method(typeof(PatternSlopePatch), nameof(Points)), null);

    private static IEnumerable<CodeInstruction> Points(IEnumerable<CodeInstruction> instructions)
    {
        var end = AccessTools.Method(typeof(Usage), nameof(Usage.GetTouchdownPoint));
        var aim = AccessTools.Method(typeof(Usage), nameof(Usage.GetGlideslopeAimpoint));
        var nextTurn = AccessTools.Method(typeof(PatternSlopePatch), nameof(NextTurn));
        var aimPoint = AccessTools.Method(typeof(PatternSlopePatch), nameof(AimPoint));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(end)) instruction.operand = nextTurn;
            else if (instruction.Calls(aim)) instruction.operand = aimPoint;
            yield return instruction;
        }
    }

    private static GlobalPosition NextTurn(ref Usage usage) => _end;

    private static Vector3 AimPoint(ref Usage usage, Aircraft aircraft, float distance, float time) => _aim;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool DrawPhysical(PhysicalAirbaseOverlay overlay, Camera cam, Aircraft aircraft, Usage usage) =>
        throw new NotImplementedException();

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool DrawCanvas(AirbaseOverlay overlay, Aircraft aircraft, Usage usage) =>
        throw new NotImplementedException();
}
