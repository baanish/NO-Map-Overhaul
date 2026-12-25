# NO Map Overhaul

My map mod for Nuclear Option: numbered runways with an approach line and a runway callout for ATC, planning tools on the full map that you can share with your flight, and airbase names.

![A seven-waypoint route on the full map](docs/images/waypoint-route.jpg)

**To install it, add NO Map Overhaul in Nuclear Option Mod Manager, or follow the [install guide](docs/INSTALL.md).**

Up to 0.4.0 this mod was called Baanish UI Improvements. If you had it, delete `BepInEx/plugins/BaanishUiImprovements` when you install this; your settings carry over. Its missile arrows are now a mod of their own, [NO Missile Indicators](https://github.com/baanish/NO-Missile-Indicators).

Drawing sharing, new in 0.6.0 and off by default, shows your map drawings to teammates on your side who run the mod, on channels you name. Shockfront's dev team reviewed the design in October 2026 and said it's fine. The [sharing guide](docs/SHARING_GUIDE.md) shows how to set it up with your flight. To turn everything off without uninstalling, switch off **General → Enabled** in the settings.

## Runway markers

- **Runways on the map.** Each friendly runway is a black strip with white numbers. Its number sits past each end, so the west end of an east-west runway reads 09 and the east end 27, and zoomed in far enough it moves onto the runway, the way it's painted. Parallel runways get L, C or R. The numbers come from the runway heading, the same way the game numbers its landing clearance, and a setting shows the paint instead on the two Ignus runways painted differently. A dashed centre line runs down each runway. Every colour and size is a setting.
- **Approach line.** Within 5 km, a dashed 5 km centerline extends off the nearest end of the nearest runway, so you can judge the turn onto final. Numbered marks cross it at every kilometre or nautical mile from the threshold.
- **Targeting a runway.** The map's Runway tool targets the runway end you want, carrier decks included. Its line then shows at any distance, along with its traffic pattern (on the left, apart on parallel runways, and on a carrier a smaller right-hand circuit for VTOL aircraft) and dashes from your aircraft to the way in. On the circuit, a number beside your aircraft on both maps shows how far above or below the glide path you are.
- **HUD callout.** The same runway end gets a label pinned over its threshold in the 3D view, ready for an ATC call, naming the airbase too (`NBSCLI RWY 27`). Options drop the airbase name and hide the label until your gear is down.
- **Cockpit glide slope.** Pick a runway end to see the approach within 4 NM of the runway by default. Adjust the gear-up range from 1 to 10 NM or lower the gear to remove the limit. With gear down, the game's glide slope takes over final when it appears. Each turn shows the next leg and its target height above the runway.
- **ATC mode.** Switched on in the tools menu, in the cockpit or out of an aircraft, the maps give each friendly airbase its own colour, draws the runway in use you set at each one, tracks aircraft within 10 nm of an airbase, and shows the runway each tracked pilot has targeted on any channel, in white when it isn't the runway in use, with a glide path scale beside their data block on downwind, base and final. Pilots see the runway in use in their drawing colour, turning red if they target another end.
- **Arrivals panel.** In ATC mode, [a list beside the full map](docs/USER_GUIDE.md#arrivals-panel) where you sort the aircraft landing at each runway end, dragging the urgent ones up. Only you see it. Off by default.
- **Airbase boundary.** A faint shaded circle in the game's friendly map colour marks each friendly airbase's landing zone. Stop inside it after landing and the sortie ends as returned instead of crashed.

![Feldspar on the full map with its black runway strips, white numbers, name, and shaded landing zone; the minimap on final for runway 24L with its dashed approach line; and the MARIS RWY 21 callout over the threshold in the 3D view](docs/images/gallery-runways.jpg)

It doesn't guess which way you'll land. It always shows the end you're closest to, unless you target one. Helicopters get the airbase boundary but no runways (the Tarantula tiltrotor lands on runways, so it counts as a plane), and a carrier gets its approach line and pattern but no strip or numbers, because the ship's own icon already marks the deck.

## Map tools

On the full map, click **Tools** or press `H` to open a menu of planning tools beside the map. Click a tool in the grid or use its number key:

1. **Bearing/range** draws an arrow labelled with its bearing and range. End it on a contact and the label adds the contact's altitude, like a BRA call, and follows it.
2. **Circle** draws a range ring on the map and in the 3D view. Snap to the outer edge of a unit's range ring, or double-tap Circle and click the unit to mark its red weapon ring. The largest circle on each unit shows its name on the rim.
3. **Text** places a note, in size S, M, L or XL. Put it on a contact to tag it, and the tag follows the contact.
4. **Pen** draws freehand lines, or straight lines with Shift held.
5. **Waypoint** builds a numbered route, with the next two waypoints labelled in the 3D view with distance, bearing and time to go. The route shares to its channel, and teammates fly it as their own.
6. **Eraser** deletes a drawing.
7. **Recolour** gives one of your drawings the colour you've picked.
8. **Track** puts an ATC data block on an aircraft: type, callsign and name, altitude and climb trend, speed, heading, the map grid square it's in, and `MAYDAY`, `PAN PAN` or `MIN FUEL` when the pilot's own game reports one. Tracks share with your teammates and show in the 3D view.

Key `9` picks **Runway**. Click an end for its approach line and traffic pattern, or choose **Place** and drag to [mark a runway](docs/MAP_TOOLS.md#runway) anywhere. It snaps to straight roads and gives you the same map and cockpit guidance. **Racetrack**, picked from the menu, draws a holding pattern with an arrow on its inbound leg.

![The two-column tool grid with Bearing/range selected, viper as the drawing channel and one paired player](docs/images/toolbox.jpg)

![A BRA arrow to an enemy reading 189° 2.4nm 1.5k ft; two 2 nm range circles; a BRA label with a note stacked under it in the 3D view; and a range circle drawn as a ring on the ground](docs/images/gallery-map-tools.jpg)

Drawings clear when you leave the mission. A drawing on another unit uses only what your side knows. When your side loses the contact, the drawing stops where it was last seen and reads `lost`. When the unit is destroyed, the arrows, circles, notes, and route waypoints on it go. A shared drawing on a unit works the same way from the recipient's own tracks, and stays hidden only while the recipient's side has never known the unit.

The tools work alongside [NOAutopilot](https://github.com/qwerty1423/no-autopilot-mod). Its right-click waypoints work as usual while the tools menu is closed. While it is open, an optional NOAutopilot patch holds them back, so a right click that deletes a drawing doesn't also move your autopilot route.

In flight, press `J` to hide every drawing in the 3D view, yours and your teammates', and again to bring them back. Every key is listed in the game's controls menu under **Map Overhaul**, where you can change it.

See the [map tools guide](docs/MAP_TOOLS.md) for every tool, the keys, and planning ideas.

## Airbase names

Your side's airbases get a name label on the full map, so you can find the one someone just called out. That includes airbases a mission adds and ones your side captures. Enemy and neutral airbases get no name, since the game doesn't mark them.

With ATC mode off, both maps keep labels in view even in heavy traffic. Waypoint numbers and bearings take priority over circle measurements. Notes stay in full on both maps, as do airbase names on the full map. If nothing fits, labels overlap rather than disappear.

## Wind

The full map shows the wind above the grid square readout in its bottom-right corner. The compass's arrow points the way the wind blows, and under it are the bearing it blows from and its speed, such as `270° 12kt`. Under 1 kt it reads `CALM`.

## Map colour

To see the slopes around a valley, turn on **Enhanced map background** in F1 under **Map / Base Map**. It's off by default. Click either side of the light compass above the wind to turn the light by 15°. Both maps start with light from the northwest (315°) and remember the direction between flights.

You can also recolour the terrain and grid lines separately or turn the terrain grey on the minimap and full map. The default colours follow the game's theme.

## Formation info

Look at a friendly aircraft and the HUD names it as usual. The mod adds its range and height above you left of its triangle, and the closure rate and a rough time to reach it right of it. Enemy and neutral aircraft get nothing. Formation info shows within 5 nautical miles by default. Change the limit with the **Formation range** slider in F1.

Select one target to see your ETA above its HUD label and a bomb's fall time or a missile's estimated flight time below it. Missiles in flight show a countdown beside their icons, one per type and target. Yellow times use the target's last known position and movement.

## Shared drawings

Open **Tools → Channels**. Under **Broadcast**, type a name such as `viper`, pick a colour and click **Add**. Turn on sharing and click **Apply**. Everyone in your flight on the same channel sees each other's drawings on the map and minimap, with arrows, notes and circles in the 3D view too. Sharing works on player-hosted games and Steam dedicated servers, needs no server mod, and stays within your side. Point at a teammate's drawing to see who drew it. Switching channels switches drawing colours too. To leave a channel, click **Remove** beside its name and **Apply**. The channel you draw to stays named beside the Tools button on the full map with the menu closed.

The [sharing guide](docs/SHARING_GUIDE.md) shows how to set it up, and [sharing](docs/SHARING.md) covers the design and its limits.

## Install

Download `NoMapOverhaul-v<version>-plugin-only.zip` from [releases](https://github.com/baanish/NO-Map-Overhaul/releases) and follow the [install guide](docs/INSTALL.md). It covers BepInEx, checking the mod loaded, upgrading from Baanish UI Improvements, updating, and uninstalling.

The [user guide](docs/USER_GUIDE.md) covers every setting, how the runway end is chosen, the airbase abbreviations, and how to measure the mod's cost on your machine.

## Contributing

Bug reports and ideas are welcome. Include your game and mod versions, a screenshot, and what you expected to see. See [contributing](CONTRIBUTING.md) to build it yourself.

## License

[MIT](LICENSE). The waypoint reach rule is adapted from NOAutopilot, also MIT; see [third-party notices](THIRD_PARTY_NOTICES.md).

This project is an unofficial community modification and is not affiliated with, sponsored by, or endorsed by Shockfront Studios Pty Ltd. Original Nuclear Option assets, vehicle designs, audio, and code are Copyright Shockfront Studios Pty Ltd 2026. All rights reserved. Nuclear Option, the Nuclear Option logo, Shockfront Studios, the Shockfront Studios logo, and all associated logos, illustrations, images, names, vehicles, aircraft, locations, weapons, characters, and the distinctive likeness thereof, are either ® or ™, and/or © Shockfront Studios Pty Ltd, variably registered around the world. Developed and published by Shockfront Studios Pty Ltd. All other trademarks, logos, and copyrights are property of their respective owners.
