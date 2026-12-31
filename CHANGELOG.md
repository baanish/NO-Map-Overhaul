# Changelog

## 0.8.0 beta 2

Includes everything in 0.7.9, 0.7.10 and 0.7.11, listed below.

### Added

- **Estimate landing order** works out which runway end each friendly aircraft is landing on in ATC mode, and who gets there first, from how it flies. AI aircraft and players without the mod are included. A tracked aircraft's data block shows `EST #2` for an estimate, or `#1` for a pilot who picked that end. It's off by default, under **Map Tools / Tracks**, and never shared.
- **Arrivals panel** lists the aircraft landing at one runway end beside the full map in ATC mode. You add, reorder and remove them, and only you see the list. With **Estimate landing order** on, it shows each aircraft's time to touchdown. It's off by default, under **Map Tools / Tracks**.
- The landing queue works on marked runways.

### Changed

- In the landing queue, the way in for slots 2 to 4 goes round the holding circle instead of straight through it. The circle is 0.5 nm further out, to leave room for a wide turn past it. A pilot who gets a slot close to the circle can still cross it.

### Fixed

- A CI-22 whose engine has failed now shows `MAYDAY` instead of `PAN PAN`, and so does a VL-49 with all four engines failed. The propellers were counted as engines still running.

## 0.8.0 beta 1

### Added

- **Landing queue** gives teammates landing on the same runway end a place each instead of all starting on Slot 1. Every place flies the same final, and each later one turns off upwind 900 m further on, 10 seconds more to fly at 350 kt. The steps are shorter on a carrier's circuit for VTOL aircraft. Places 2 to 4 are led in to the start of upwind. The order shows beside the runway end, and a fifth pilot holds at a circle outside the pattern. A controller on 0.7.8 still sees a longer final, and a **Slot** set by hand keeps it. It's off by default, under **Map / Approach Pattern**, and needs **Sharing** on.
- **My display name**, under **Map Tools / Sharing**, is a name teammates see instead of your Steam name beside your drawings, in track blocks, in the landing order and under **Players**, which keeps the Steam name too. It starts empty, and a name you type is sent while sharing is on. **Show teammate display names** turns off the names others send.
- Other mods can show the same names. The Client-Side Renamer 0.3.0 beta puts them on the game's own labels.

### Fixed

- When a teammate's route loses a waypoint because its unit was destroyed, you keep heading for the same waypoint instead of skipping one.
- Changing channels, or a dropped connection, no longer sends you back to waypoint 1 of a teammate's route.
- When a teammate erases the route you're flying, you go to the shared route changed most recently instead of an older one.
- A note you're still typing on a unit is no longer saved if the unit is destroyed first.
- With **Other channels opacity** at `0`, a right click, the Eraser and Recolour no longer pick a drawing you can't see.
- With **Other channels opacity** at `0`, an aircraft you track on another channel shows its automatic ATC track instead of an empty plate.

## 0.7.11 - 2026-12-29

### Added

- **Tools > Channels** has a **Channels on your side** list of the channels paired teammates broadcast. **Receive**, **Broadcast** and **Leave** save straight away, without **Apply**.
- With fewer than ten Broadcast channels, `Shift+0` picks private notes. They stay on your PC with sharing on and keep their own colour.

### Changed

- Teammates' drawings on channels you keep stay on your map for up to 15 seconds while a channel change reconnects. You can't erase them until they refresh.
- **Receive only** is now called **Receive**.

### Fixed

- When a unit with a shared waypoint on it is destroyed, teammates keep the right next waypoint.
- A right click or the Eraser no longer deletes drawings that **Other channels opacity** makes fully transparent.

## 0.7.10 - 2026-12-27

### Fixed

- Typing in another mod's text field no longer switches map tools or channels.

### Added

- The project README and both downloads now include the Nuclear Option legal notice.

## 0.7.9 - 2026-12-26

### Added

- **Map / Base Map > Enhanced map background** (`EnhancedMapBackground`) is off by default. Turn it on to see hills and valleys shaded on both maps. Click either side of the light compass above the wind to turn the light in 15° steps.
- **Map / Base Map > Map opacity** adjusts how much of the cockpit shows through the full map. The default keeps the game's opacity.
- **Runway** (`9`) can mark a runway anywhere, snap it to a straight road and share it with teammates. Pick either end for map and cockpit guidance. **Move** shifts both ends together. Teammates on 0.7.8 see marked runways as plain lines.
- **Map Tools / General > Marked runways** (`ForwardRunways`) is on by default. Turn it off to hide **Place** and **Move** and see marked runways as plain lines.

### Changed

- Target ETA now includes ground targets. When your side loses sight of a target, the HUD keeps estimating times from its last known position and movement. Those times turn yellow, as do waypoint times that use a stale track.
- Runway numbers and airbase names no longer have dark outlines. Notes use a brighter, heavier version of the drawing colour at the same size. Waypoint numbers have no box. Bearings, ranges and radii keep a thin frame but no fill. Only ATC data blocks keep their dark background.
- The Tools menu has a solid background and bolder text on selected buttons. The grid shows each tool by name, with its key if assigned. Tools that use colour always show the swatches and **+**. **Channels** shows **Broadcast** and **Receive only** together, with a count for each. Long lists scroll.
- Removed **Map / Outline > Text outline width** (`TextOutlineWidth`). The saved value is discarded. There is no replacement setting.
- With ATC mode off, crowded labels on the full map and minimap move, wrap or overlap rather than disappear. Waypoint numbers and measurements can also shrink one step. Bearings and waypoint numbers get a spot before circle measurements. Notes keep every word at the point you picked. On the full map, airbase names move with their supply symbols and stay in full.
- The signed glide deviation now sits just to the right of your aircraft on both maps, or on the left to clear the path. Removed the **PATH ... above RWY** line on the full map.

## 0.7.8 - 2026-12-24

Fix for Nuclear Option 0.35.4. It also works on 0.35.3.

### Fixed

- Drawing with **Pen** or dragging out a **Circle** no longer drags the full map along with the cursor. The game changed how it pans the map in 0.35.4, so strokes and dragged circles came out far too small. Clicking a circle's centre and then its edge still worked. Dragging on the tools menu keeps the map still too.

## 0.7.7 - 2026-12-22

### Added

- `J` hides every map drawing in the 3D view, yours and your teammates', and shows them again on the next press. The full map and minimap keep them, the runway callout and landing pattern stay, and a new mission starts with the drawings shown.
- A **Map Overhaul** section in the game's controls menu lists all 23 map keys, where you can change or clear them.

### Changed

- The map keys are no longer settings in F1. Their defaults are the same. Keys you changed move to the controls menu once, on the first start. A combination of ordinary keys (such as `G + W`), a mouse button with a modifier and a joystick button can't move and go back to their defaults, and the log names each one.
- Every waypoint route shares to the channel it's drawn on, like any other drawing. Shift+click no longer does anything special. A route started on Local stays on your map.
- The cockpit landing pattern sits at the runway's height instead of following the ground under you. Its line matches the game's glide slope line, and legs disappear about two seconds after you join the next one.
- The full map's **PATH** reading and the controller's glide scale measure height above the runway instead of above the ground. The label now reads `PATH 1500ft above RWY`.
- With more aircraft in range than **Most tracks**, ATC mode tracks your side's aircraft on final first, then others in the air, then those on the ground.

### Fixed

- The circle's radius shows above the cursor while you place it, instead of on the ring where it could be off the map.
- With the map tools on when a mission starts, the tools menu is built during loading instead of on the first full map, which shortens the stutter there. Turning **Show map tools** on during a mission still builds it on the next full map.
- When another mod leaves an engine event that can't be unhooked, the map keeps drawing (#106).

## 0.7.6 - 2026-12-19

### Added

- **Tools → Channels** now lets you add and remove channels by name and pick a colour for each Broadcast channel. Switching channels restores the last colour you picked for that channel. Existing drawings keep their colours.
- With the tools menu closed, the full map still names the channel you draw to beside **Tools**. The cockpit minimap stays clear. Turn on **Channel keys in flight** to switch channels with the full map closed.
- **Tools in Menu** lets you hide individual tools and disable their shortcuts without losing drawings.
- **Racetrack** draws a holding pattern with three clicks: the start of the inbound leg, the fix and the side to turn toward.
- **Text** remembers your choice of S, M, L or XL for new notes. Teammates on 0.7.6 see the size you chose.
- Waypoint labels show time to go at your ground speed. Shift+click a waypoint to share the whole route. Teammates without a route of their own can fly it, each with independent progress.
- The pilot's map and the controller's track show glide guidance using radar altitude on downwind, base and final.
- The cockpit shows the selected runway's curved approach and target heights. **HUD / Runway Callout → Gear-up pattern range (NM)** sets when the line appears, from 1 to 10 NM (default 4 NM). Lower the gear to remove the range limit. When the game's glide slope appears, it takes over final and the pattern stops at the end of the turn.

### Changed

- Plain clicks now make a personal waypoint route. Players on 0.7.0 through 0.7.5 still send every route, so their routes arrive as shared. Turn off **Fly teammates' routes** to keep them on the map only.

## 0.7.5 - 2026-12-19

Hotfix for 0.7.4.

### Fixed

- With map sharing on, the game no longer logs thousands of `NetworkManagerNuclearOption was not preloaded by menu` errors while it starts, which also set off Blueprinter's error flood warning. Sharing is unchanged (protocol 11) and works with 0.7.4.

## 0.7.4 - 2026-12-17

Early update for Nuclear Option 0.35.

### Fixed

- Loads on Nuclear Option 0.35.
- Measurements, track blocks and notes on the map show their labels again on 0.35.
- The `TOF` estimate for a missile you haven't fired shows again on 0.35.
- Formation info, target ETA, weapon ETA, missile time to impact, supply tags and the runway callout show on 0.35's 3D HUD. The target ETA sits above the game's target readout and the weapon time below it, clear of the speed and altitude columns.

## 0.7.3 - 2026-12-17

### Added

- Supply sources. With your landing gear down, the HUD tags your side's nearest ammo and fuel sources with a glyph and the distance: munitions and fuel trucks, depots, containers and warships. An ammo tag adds the ammunition the source holds, and `!` when that won't cover a full rearm of your loadout. Sources bunched together, like trucks outside a depot, share one tag, and an ammo tag shows what they hold together. The nearest two of each kind within 5 km show by default; **HUD / Supply Sources** sets the range, the count and the glyph size, and turns ammo or fuel off. On the minimap and full map, supply trucks and depots away from an airbase show an ammo or fuel glyph in place of their own icon, overlapping ones of a kind showing as one, and an airbase with ammo or fuel gets the glyphs after its name; **Map / Supply Sources → Supply glyphs** turns that off.

## 0.7.2 - 2026-12-14

### Added

- Weapon ETA. Left of your target's HUD marker, `BOMB 12.3s` shows the bombing HUD's fall time. `TOF ~23s` estimates how long the selected missile would take to reach your target if fired now, flown from the missile's own motor, drag and guidance, at its last known position once your side loses sight of it; cruise missiles, ballistic missiles and guided bombs stay blank. Missiles in flight show their own time to impact beside their HUD icons, `TTI 18s`, counting down from the estimate each was fired on, whatever weapon is selected: one for each type of missile at each target, at most four, stacked where they would overlap. **HUD / Formation Info → Estimate precision**, an advanced setting, trades the estimate's closeness for cost: Perfect, ±1 s (the default) or Rough. **HUD / Formation Info → Show weapon ETA** turns it off.

- Base map colour. **Map / Base Map** recolours the terrain and coastline separately from the grid lines on the minimap and full map. **Greyscale** turns the terrain grey without losing the colour you picked. Both colours default to the game's colour theme.

### Fixed

- Release archives carry the release's own date on their files. Extracted over an older version, the plugin could load under the older version's name and number in BepInEx's log, because each release's files had the same fixed date.

## 0.7.1 - 2026-12-12

### Fixed

- Respawning, rearming or refuelling clears the runway you picked with the Runway tool, both on your map and on ATC's.

## 0.7.0 - 2026-12-12

### Added

- Formation info. When the HUD names a friendly aircraft near your aim, its range and height above you show left of its triangle, and the closure rate and a rough time to reach it show right of it. **HUD / Formation Info → Show formation info** turns it off.
- Formation info defaults to a 5 nautical mile limit. The **Formation range** slider lets you set it from 0.1 to 50 nautical miles or choose Unlimited.
- Target ETA. A rough time to reach your target shows right of its HUD marker, beside the game's range. Enemies you haven't targeted get none. **HUD / Formation Info → Show target ETA** turns it off.
- Wind on the full map. A compass above the grid square readout points the way the wind blows, with the bearing it blows from and its speed under it, such as `270° 12kt`, or `CALM` under 1 kt.
- A Track tool, the eighth, on key `8`. Click a friendly aircraft, or an enemy your side has an accurate fix on, to put a ring and a data block on it: type, callsign and name, altitude and climb trend, speed, heading, and the map grid square it's in. A player's aircraft also gets the airbase, end and range of the runway end they target. Tracks show on the minimap and in the 3D view, and teammates on your channel see them.
- A Runway tool, the ninth, on key `9`. Click a runway or carrier deck end to target it: its approach line and traffic pattern show at any range, with upwind beside the runway and the turns drawn as flown and dashes from your aircraft to the way in. On a carrier deck, **Orbit** swaps the circuit for its orbit and the turn in from astern: a left-hand circuit 2.5 nm wide for aeroplanes, and a right-hand one 1 nm wide, orbited clockwise, for VTOL aircraft. **Flip** moves the pattern to the other side, **Slot** sets your place in line for a flight landing together, turning base 10 seconds later per slot, and **Clear** or a right click on the target goes back to the nearest runway. The HUD callout for a targeted end adds your distance to its threshold, such as `AGRPL RWY 32 4.2nm`. The lines draw under the runway numbers and airbase names. **Map / Approach Pattern** sets its size.
- ATC mode, switched on by **ATC mode** at the bottom of the tools menu, in the cockpit or out of an aircraft, on the full map and the minimap. Each friendly airbase gets its own colour, the Runway tool sets each airbase's runway in use and shows its pattern, and aircraft within 10 nm of an airbase are tracked automatically. The controller sees the runway end any tracked pilot targets, whatever channel the pilot is on, as a pattern and on the pilot's data block, and one off the runway in use turns white. Broadcasting on a channel named `ATC` no longer turns it on, as it did in the betas.
- A glide path scale beside a tracked pilot's data block in ATC mode, while the pilot is on final for the runway end they picked. A caret above or below the centre tick shows them high or low against the game's glide path, beside their height off it, such as `+120ft`. **Map Tools / Tracks → Glide path scale** turns it off.
- Pilots see each runway in use that ATC sets, whatever channels they list: its traffic pattern shows on their map in their drawing colour, and turns a contrasting colour, red or green, while they target another end at that airbase.
- A tracked pilot's data block reads `MAYDAY`, `PAN PAN` or `MIN FUEL` when their own game finds an engine out or damaged, parts gone, or 15% fuel or less, in red for `MAYDAY` and `PAN PAN` and amber for `MIN FUEL`. It reaches every teammate on any channel.
- Blocking. **Players** in the tools menu lists every teammate you share with and what they do on your channels. **Block** hides everything that player shares with you, their drawings, tracks, runway picks, runways in use and emergencies, until you press **Unblock**. They aren't told.
- Hover over a unit with a map tool selected to see its tooltip and range rings.
- Hold Shift and drag with Pen for a straight line, or Shift-click to extend your last stroke.

### Changed

- One tools menu, hanging from the **Tools** button left of the map, replaces the icon rail beside the map, the strip above it, and the Draw to bar in its corner. Every tool cell shows its key. The picked tool's hint and buttons sit under the colours, and sharing's switch, status and channel lists come last. **Channels** opens the channel lists in the same panel.
- The menu's top band names the channel you draw to. With two or more Broadcast channels, its arrows or the mouse wheel step through them, going round at either end. A channel key pressed with the menu closed shows the band for a moment.
- The Tools menu's text matches the game's HUD text, larger than before. **Map Tools / General → Menu scale** sets its size from `0.75` to `1.5`.
- Drag or click to size a circle, snap to a range ring's outer edge, or double-tap Circle to place a weapon ring. The largest circle on a unit shows its short name on the rim.
- A destroyed unit takes the bearing and range arrows, circles, and notes on it off your map and your teammates' maps, and Undo can't bring them back. A waypoint on it leaves your route, which joins up and keeps the same waypoint next. A unit that only leaves the game, such as an aircraft that lands back or one whose player disconnects, keeps its drawings, reading `lost`, notes included.
- The approach line has a mark at every kilometre or mile from the threshold, numbered when zoomed in, and comes off friendly carrier decks too.
- The approach line, traffic pattern and way in are easier to see: 70% opacity instead of 40%. **Border width** in **Map / Approach Line** sets their dark border, 1 by default, apart from the runways' outline. The first start moves the line's colour to the new default once if it's still at the old one. Anything you changed stays as you set it.
- Joining from the side away from the pattern, the way in leads on to downwind after you cross the runway, instead of ending at its centre line.
- The map's labels, rings, lines, drawings and sharing cost less per frame.
- Sharing uses protocol 11, so teammates on 0.6.1 or a 0.7.0 beta must update to share.

### Fixed

- Changing channels no longer hides the warning that a teammate has a different mod version.
- Map notes keep their chosen colour in the cockpit.
- Fixed a map tool error when quitting the game with the mouse button held.
- A drawing put on a unit your side has lost sight of sits on the unit's map icon. If your side had seen the unit again somewhere else since an earlier drawing on it, the new drawing could land at the older spot.

## 0.6.1 - 2026-11-12

### Added

- A Recolour tool, the rail's seventh, on key `7`. Pick a colour, then click one of your drawings to give it that colour. Undo puts the old one back, and a shared drawing changes for your teammates too.

### Changed

- The rail's tools sit in a 3x3 grid of flatter cells, still beside the map, with two cells marked coming soon after Recolour.

## 0.6.0 - 2026-10-31

### Added

- Drawing sharing, off by default. Turn it on in **Tools → Channels**, name a channel, and teammates on your side who run the mod on the same channel see each other's pen lines, circles, notes, waypoint routes and Bearing/range arrows. It works on player-hosted games and Steam dedicated servers, and the server needs no mod. **Receive only** channels let you watch without drawing, and players who both broadcast a channel can erase each other's drawings on it. A drawing on a unit sends only which unit it's on, so each player places it from their own side's tracks. Pointing at a teammate's drawing shows who drew it.
- Channel keys: Shift+1 to Shift+9 and Shift+0 pick the channel new drawings go to. They're rebindable in **F1 → Map Tools / Keys and Limits**.
- Drawings on other channels show fainter, set by **Other channels opacity** and **Other channels brightness**.
- Up to six drawing colours of your own, picked on a colour wheel from the **+** under the rail's swatches.
- Runway numbers move onto the runway when you zoom in, and stay upright. **Map / Runways** has **Numbers on runway**, **On runway from** and **Turn with runway**.
- A dashed centre line down each runway, with 30 m dashes and 60 m gaps that grow as you zoom in, in **Map / Runway Centre Line**.
- Parallel runways get L, C or R, so Feldspar's long runways read 06L and 06R.
- **Number as painted** shows the painted number on the two runways where it differs from the one ATC calls.
- **Minimap number size**, separate from the full map's **Number size**.
- **Map / Outline → Text outline width**.
- **Log network** and a per-part breakdown in **Log performance**, both off by default, and a perf test that can measure sharing between two PCs.

### Changed

- A new default look: black runways with white numbers in a black outline, a centre line, airbase names at size 14, landing zones shown, and the HUD callout naming the airbase. The first start switches each of these still at its old default to the new one, once. Anything you changed stays as you set it.
- Runway numbers match the number ATC calls in its landing clearance.
- Drawing costs much less. A shader draws the 3D view's rings, using a new file, `nomapoverhaul-shaders.bundle`, beside the DLL. Notes draw from shared meshes, drawings off the map switch off, and drawings on units redraw only when a unit moves.
- The 0.6.0 betas switched both logs on to find a multiplayer slowdown. 0.6.0 switches them back off once for anyone who ran one.

### Fixed

- The dark outline around runway numbers, airbase names and notes never drew, because it used the game's additive HUD text material, which can only brighten. It draws now.
- A drawing error no longer switches the whole mod off. The mod rebuilds its graphics after a short pause.
- Map labels on moving units keep their places instead of jumping between slots.
- Label plates stop below Unity's mesh vertex limit instead of failing to draw.
- Leaving a mission undoes each of the mod's changes even when one of them fails.

## 0.5.1 - 2026-10-01

### Changed

- Airbase names move down to the edge of the airbase's capture circle as the full map zooms in, so they stay clear of the base's units.
- Runway numbers on the full map all hide together once the map is zoomed far out, so they don't pile onto the airbases. The minimap always shows them. The cutoff is the advanced setting Map / Runways → Numbers from zoom.

## 0.5.0 - 2026-09-30

The mod is renamed NO Map Overhaul, from Baanish UI Improvements, and is now a map mod.

### Added

- Map tools on the full map (`H`, keys `1` to `6`): bearing and range arrows with the contact's altitude and straight-line range, range circles that also show as rings in the 3D view, text notes that can tag a contact and follow it, a pen, waypoint routes labelled in the 3D view, an eraser, undo, redo, and clear. Right click deletes a drawing or cancels one in progress. Double-tapping the Bearing/range key measures from your own aircraft.
- Drawings on other units use only what your side knows, and freeze and read `lost` when the track goes stale.
- A one-button perf test and an optional performance log.
- An install guide, while the Nuclear Option Mod Manager listing is pending.

### Changed

- Renamed to NO Map Overhaul: new plugin ID, DLL, and settings file. Saved settings carry over from Baanish UI Improvements, and a leftover install of it is switched off with a log line naming the folder to delete.
- F1 settings are grouped into ordered sections, with tuning knobs marked advanced.
- Airbase names show your own side's airbases only, including captured and mission-added ones.

### Removed

- Missile arrows. They are now their own mod, NO Missile Indicators.

## 0.4.0 - 2026-09-30

### Added

- Missile arrows, on by default: a red arrow on the screen edge toward each incoming missile outside the view, on the correct side even when the missile is behind you. Only missiles the game's missile warning knows about get one.

## 0.3.0 - 2026-09-30

### Added

- An option, off by default, to show the HUD runway callout only while the landing gear is down.
- A master switch, `General → Enabled`, that hides everything the mod draws without uninstalling it.

## 0.2.0 - 2026-09-26

### Added

- Optional airbase names on the full map, off by default: a faint label under every airbase, friendly, enemy, and neutral, so a base named on comms is easy to find.

### Changed

- Runway numbers and airbase names get a thin dark rim, so they read at a smaller size: both now default to 8.

## 0.1.0 - 2026-09-26

First release: runway markers.

### Added

- Friendly runways drawn on the minimap and full map as filled strips with a thin dark rim, numbered at each end from the runway heading, with painted numbers overriding where they differ.
- A dashed approach line off the nearest end of the nearest runway, within 5 km. Each dash plus gap is 500 m.
- A `RWY 27` HUD label pinned over that runway's threshold, with an optional abbreviated airbase prefix for ATC calls.
- The approach line and label follow the nearest runway end, with no guess about the landing direction, so they're there while you turn onto final. Earlier heading-based guesses got the end wrong while manoeuvring near the field.
- An optional airbase boundary, off by default: a faint circle in the game's friendly map colour marking where a landed, stopped aircraft counts as returned. It is also the capture zone.
- BepInEx settings for visibility, colours, sizes, ranges, and line length, editable live with Configuration Manager.

### Known limits

- Helicopters see only the airbase boundary; the Tarantula tiltrotor counts as a plane. Carriers are excluded by design.
- The HUD label hides when the threshold is behind the camera.
