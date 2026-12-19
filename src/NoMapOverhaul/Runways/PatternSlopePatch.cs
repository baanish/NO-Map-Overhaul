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
    private static RunwayHudCallout _callout = null!;
    private static readonly PatternSlopeOverlay Overlay = new();
    private static PatternSlope? _slope;
    private static (Airbase.Runway Runway, bool Reverse, bool Left, int Slot, float Offset, float Upwind, bool Vtol, bool Metric) _builtFor;
    private static Aircraft? _aircraft;
    private static GlobalPosition _end;
    private static Vector3 _aim;
    private static bool _patched;

    public static void Apply(ModSettings settings, ApproachRunways runways, RunwayHudCallout callout)
    {
        _settings = settings;
        _runways = runways;
        _callout = callout;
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
        Overlay.Reset();
        _slope = null;
        _builtFor = default;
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
            Overlay.Hide();
            Harmony.UnpatchSelf();
        }
        _patched = enabled;
    }

    private static void Physical(PhysicalAirbaseOverlay __instance)
    {
        if (!PhysicalHud.Active) return;
        var start = ModTimings.Start();
        if (DrawPattern(out var usage))
        {
            DrawPhysical(__instance, SceneSingleton<CameraStateManager>.i.mainCamera, _aircraft!, usage);
        }
        ModTimings.Stop(ModSection.RunwayOverlays, start);
    }

    private static void Canvas(AirbaseOverlay __instance, Image ___glideslope, Image ___glideslopeAimPoint)
    {
        if (PhysicalHud.Active) return;
        var start = ModTimings.Start();
        if (DrawPattern(out var usage))
        {
            ___glideslope.enabled = ___glideslopeAimPoint.enabled = DrawCanvas(__instance, _aircraft!, usage);
        }
        ModTimings.Stop(ModSection.RunwayOverlays, start);
    }

    private static bool DrawPattern(out Usage usage)
    {
        usage = default;
        var aircraft = _aircraft;
        if (aircraft == null || !aircraft.gearDeployed ||
            aircraft.disabled || aircraft.radarAlt < 1f || CameraStateManager.cameraMode != CameraMode.cockpit ||
            SceneSingleton<CameraStateManager>.i is not { } view || view.followingUnit != aircraft || view.mainCamera == null ||
            !_runways.ToolsShown || _runways.Atc || _runways.SelectedRunway is not { } selected ||
            selected.GetStart() == null || selected.GetEnd() == null || _runways.Orbit)
        {
            Overlay.Hide();
            return false;
        }

        usage = selected;
        var offset = _settings.ApproachPatternOffsetNm.Value * NavFormat.MetersPerNauticalMile;
        var upwind = _settings.ApproachPatternUpwindNm.Value * NavFormat.MetersPerNauticalMile;
        var metric = PlayerSettings.unitSystem == PlayerSettings.UnitSystem.Metric;
        var key = (usage.Runway, usage.Reverse, _runways.PatternLeft, _runways.Slot, offset, upwind, _runways.Vtol, metric);
        if (_slope == null || _builtFor != key)
        {
            var size = ApproachPattern.Size(_runways.TargetedOnShip, _runways.Vtol, offset);
            ApproachPattern.Corners(Flat.Zero, Flat.UnitY * usage.Runway.Length, _runways.PatternLeft,
                size.Offset, upwind, size.Beside, ApproachPattern.Stagger(_runways.Slot, size.SlotStep), Corners);
            var touchdown = Vector3.Distance(usage.GetStart().position, usage.GetTouchdownPoint().ToLocalPosition());
            _slope = new PatternSlope(Corners, Flat.UnitY * touchdown, size.Offset, metric);
            _builtFor = key;
        }

        var position = aircraft.transform.position;
        var origin = usage.GetStart().position;
        origin.y = position.y - aircraft.radarAlt;
        var direction = usage.GetDirection();
        direction.y = 0f;
        var rotation = Quaternion.LookRotation(direction);
        Overlay.Draw(_slope, origin, rotation, view.mainCamera, _callout.HudStyle);
        var inverse = Quaternion.Inverse(rotation);
        var guide = _slope.Guide(Ground(inverse * (position - origin)), Ground(inverse * aircraft.transform.forward), aircraft.radarAlt);
        if (guide is not { } line) return false;
        origin.y = position.y;
        _end = (origin + rotation * new Vector3(line.End.X, line.EndHeight, line.End.Y)).ToGlobalPosition();
        _aim = origin + rotation * new Vector3(line.Aim.X, line.AimHeight, line.Aim.Y);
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
