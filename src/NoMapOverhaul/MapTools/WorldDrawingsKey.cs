using System;
using System.Collections.Generic;
using BepInEx.Logging;
using HarmonyLib;
using Rewired;
using Rewired.Data;
using Rewired.Data.Mapping;
using UnityEngine;

namespace NoMapOverhaul.MapTools;

/// <summary>
/// The control that shows or hides the drawings in the 3D view, listed with the game's own controls and rebound there. It
/// joins the user data the game's input manager (Rewired) builds itself from, just before it does. Rewired gives a saved
/// key map the default key of any action the map was saved without, unless the player has put that key on something else.
/// With the mod gone it drops the entries for the unknown action as it loads a map and keeps the rest.
/// </summary>
internal static class WorldDrawingsKey
{
    /// <summary>
    /// Saved in players' controls, so it never changes. The game's own ids count up from 0, and NoWingmen's is 9001.
    /// Rewired sizes arrays by the highest id, so a very large one runs out of memory.
    /// </summary>
    private const int ActionId = 5640;

    private const string ActionName = "Map Overhaul: Toggle 3D Drawings";
    private const string ActionCategory = "Gameplay";

    /// <summary>The key map with the game's flight, camera and gameplay keys: its map category and layout.</summary>
    private const int DefaultMap = 0;

    private static readonly Harmony Harmony = new(Plugin.PluginGuid + ".world-drawings-key");

    /// <summary>Whether an IMGUI text field, such as the F1 window's search box, has the keyboard. Unity keeps it internal.</summary>
    private static readonly Func<bool>? ImguiTyping = AccessTools.PropertyGetter(typeof(GUIUtility), "textFieldInput") is { } getter
        ? AccessTools.MethodDelegate<Func<bool>>(getter)
        : null;

    private static ManualLogSource? _log;
    private static bool _added;

    /// <summary>The control went down this frame, outside an IMGUI text field.</summary>
    public static bool Pressed =>
        _added && GameManager.playerInput is { } player && player.GetButtonDown(ActionId) && ImguiTyping?.Invoke() != true;

    public static void Apply(ManualLogSource log)
    {
        _log = log;
        Harmony.Patch(AccessTools.DeclaredMethod(typeof(InputManager_Base), "Awake"),
            prefix: new HarmonyMethod(typeof(WorldDrawingsKey), nameof(BeforeInputStarts)));
    }

    public static void Remove() => Harmony.UnpatchSelf();

    /// <summary>A throw here would leave the game without controls, so it costs only this one.</summary>
    private static void BeforeInputStarts(InputManager_Base __instance)
    {
        try
        {
            Add(__instance.userData);
            _added = true;
        }
        catch (Exception exception)
        {
            _log?.LogWarning($"No key to show or hide drawings in the 3D view: the game's controls didn't take it. {exception}");
        }
    }

    /// <summary>Everything is found and built before the first change, so a throw leaves the user data as it was.</summary>
    private static void Add(UserData userData)
    {
        if (userData.ContainsAction(ActionId))
        {
            throw new InvalidOperationException($"Another mod already uses control id {ActionId}.");
        }

        var category = userData.GetActionCategoryId(ActionCategory);
        var keys = userData.GetKeyboardMap(DefaultMap, DefaultMap).actionElementMaps;
        var actions = (List<InputAction>)Field(typeof(UserData), "actions").GetValue(userData);
        var categories = (ActionCategoryMap)Field(typeof(UserData), "actionCategoryMap").GetValue(userData);
        var action = new InputAction();
        Set(action, "_id", ActionId);
        Set(action, "_name", ActionName);
        Set(action, "_descriptiveName", ActionName);
        Set(action, "_type", InputActionType.Button);
        Set(action, "_categoryId", category);
        Set(action, "_userAssignable", true);
        var key = new ActionElementMap();
        Set(key, "_actionId", ActionId);
        Set(key, "_elementType", ControllerElementType.Button);
        Set(key, "_keyboardKeyCode", KeyboardKeyCode.J);

        actions.Add(action);
        categories.AddAction(category, ActionId);
        keys.Add(key);
    }

    /// <summary>
    /// Rewired obfuscates its internal setters, whose names change with each of its builds, but not its saved fields. Its
    /// constructor for a key looks the key up on the keyboard, which doesn't exist yet.
    /// </summary>
    private static System.Reflection.FieldInfo Field(Type type, string name) =>
        AccessTools.DeclaredField(type, name) ?? throw new MissingFieldException(type.Name, name);

    private static void Set(object target, string field, object value) => Field(target.GetType(), field).SetValue(target, value);
}
