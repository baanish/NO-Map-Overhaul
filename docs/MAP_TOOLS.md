# Map tools

The map tools let you plan on the full map: bearing and range measurements, range circles, text notes and contact tags, freehand lines, and a waypoint route with markers in the 3D view. Drawings stay local unless you turn on [sharing](SHARING_GUIDE.md), and clear when you leave the mission. Sharing is new in 0.6.0 and still under test.

The [user guide's settings table](USER_GUIDE.md#settings) lists every setting mentioned here, in its **Map Tools** sections. The limits are advanced settings, which F1 shows with **Advanced settings** ticked.

## Quick start

1. Open the full map.
2. Click **Tools** near the map's top-left corner, or press `H`. The grid opens on Bearing/range the first time, then on the last tool you picked.
3. Press `5` for Waypoint, then click the map to drop waypoints. A numbered route appears, and a line runs from your aircraft to the next waypoint.
4. Close the map. The next two waypoints show in the 3D view with their distance, bearing and time to go, such as `WP2 4.2nm 045° 1:36`.
5. Open the map again. The menu closed with the map, so your clicks go to the game until you press `H` or click **Tools**.

## Mouse and keys

These work on the full map. The mouse works while the menu is open. The keys work with the menu open or closed.

| Do this | To |
| --- | --- |
| Left click or drag | Use the picked tool. |
| `Shift` + left click or drag with Pen | Extend the last stroke with a click, or draw a straight segment with a drag. |
| Right click while drawing | Cancel what you're halfway through. |
| Right click a drawing | Delete your drawing, or request a shared erase on a collaborative channel. Undo restores only your work. |
| Right click one of your colours | Remove it from the menu. |
| Right click the targeted runway end, with Runway picked | Clear the Runway tool's target, as **Clear** does. |
| `H` | Open or close the menu, like clicking **Tools**. |
| `1` to `9` | Pick Bearing/range, Circle, Text, Pen, Waypoint, Eraser, Recolour, Track, or Runway, in the menu's order. With the menu closed, this opens it on that tool. |
| `1` twice, quickly | Pick Bearing/range and measure from your aircraft: your next click sets the other end. |
| `Shift+1` to `Shift+9`, `Shift+0` by default | Pick a Broadcast channel, slots 1 through 10. If there is no tenth channel, `Shift+0` picks private notes. Receive channels have no shortcuts. |
| `Z` | Undo. |
| `Y` | Redo. |
| Drag on empty map | Pan the map, except with Pen and Circle, which draw by dragging. |

The keys don't act while you type a note, chat, or type in one of the game's text boxes, or while a game menu is open. Shift+digits select Broadcast channels by default, with either Shift key. Ordinary tool shortcuts don't act with Shift or Ctrl held.

With a friendly unit selected, right click gives it a move order as usual, and the tools leave that click alone.

## Changing the keys

![The Map Overhaul section of the game's controls menu, listing the map keys](images/controls-menu.jpg)

Every key is in the game's own controls menu: press **Map Overhaul** beside Game, Chat, Mission Editor, and Debug. Change or clear a key there as you would one of the game's, or put it on a mouse or joystick button. **Restore Defaults** on that screen resets these keys along with the game's.

The game also has `H` on **ToggleHoldSelectedUnits**, which tells selected ground vehicles to hold position. With some selected on the full map, `H` does that as well as opening the menu. Move either one if that gets in your way.

Up to 0.7.6 these keys were settings in F1. Any you changed move to the controls menu the first time you start this version, except a combination with a letter or other ordinary key as the modifier (such as `G+W`), a mouse button with a modifier, or a joystick button. A key like that goes back to its default, and the log names it.

## Hiding drawings in the 3D view

With the full map closed, press `J` to hide every map drawing in the 3D view: circles, notes, bearing labels, waypoint labels and track blocks, yours and your teammates'. Press it again to bring them back. The full map and minimap keep showing them, a route still moves on as you fly it, and the runway callout and landing pattern stay. A new mission starts with drawings shown.

If you already use `J` for one of the game's controls, it does both until you change one: this one is **Toggle 3D Drawings** (see [changing the keys](#changing-the-keys)).

## The menu

![The two-column tool grid with Bearing/range selected, viper as the drawing channel and one paired player](images/toolbox.jpg)

The band beside **Tools** names the channel your next drawing goes to (see [sharing](SHARING_GUIDE.md)). The menu opens on Bearing/range (`BRG/RNG`) the first time, then on the last tool you picked. Closing the map closes the menu.

Click any tool in the grid or press the key shown beside its name. The selected tool turns green. Click **Racetrack** to use it, since it has no key by default.

Turn off tools you don't use under **F1 → Map Tools / Tools in Menu**. Hidden tools lose their shortcuts, but their drawings stay on the map and are still shared. If you turn off every tool, Bearing/range stays.

Tools that use colour show six swatches: green, white, orange, red, magenta and cyan. Pick one for your next drawing. By default, each Broadcast channel remembers the colour you pick on it (see [sharing](SHARING_GUIDE.md#choosing-where-new-drawings-go)).

Under the swatches is a row for up to six colours of your own. Click **+** to open the colour picker in the map's top-left corner. Drag around the wheel to pick the hue, out from its centre for a stronger colour, and along **Brightness** for a lighter or darker one. The swatch beside **Add** shows the result. **Add** puts the colour in the next free slot and draws with it. If a swatch already has that exact colour, **Add** picks that swatch instead. **Cancel**, Escape, or closing the map leaves the row as it was. Your colours work like the six above and are kept for your next game. Right click one to remove it. The colour you're drawing with stays until you pick another. When all six slots are full, **Add** picks the colour without saving it.

The hint says what your next click does. The buttons below it belong to the tool, such as **Skip** and **Restart** for a route. An amber hint explains a limit or warning. Undo, Redo and Clear appear when you can use them.

**Sharing** and **ATC mode** each have a switch. Click **Channels** between them to manage both channel lists and check the connection. Once teammates pair, click **Players** for the list and the Block buttons.

When there's no room left of the map, the menu moves inside its top-left corner. **Menu scale** under **Map Tools / General** sizes the whole menu and its text from 0.75 to 1.5, with 1 the default. If a scroll bar appears, roll the wheel over the list. Over the band, the wheel changes your drawing channel instead.

## Waypoint

You fly one route at a time. Skip and Restart act on it, and new waypoints go on your own route, whichever drawing channel is selected. The route stays on the channel it started on.

Click the map to add a waypoint to the end of your route. Waypoints are numbered in order and joined by one line. Click on or beside a unit's icon to put the waypoint on that unit, and it moves with the unit.

A route shares to the channel it's drawn on, like any drawing: every teammate on that channel who has no route of their own flies it as theirs, with the same 3D labels, line, Skip, and Restart (see [sharing](SHARING_GUIDE.md#shared-routes)). With Draw to set to Local, the route stays on your map. To keep a route between a few pilots, draw it on a channel only they use.

![A seven-waypoint route with numbered markers, and a line from the aircraft to the next waypoint](images/waypoint-route.jpg)

![The same route on the heading-up minimap](images/minimap-route.jpg)

While you fly, a line runs from your aircraft to the next waypoint. A waypoint counts as reached when you fly within 2.5 km of it, or when you pass it with it still within 10 km behind you. The route then moves on to the next one. Taxiing doesn't count.

- **Skip** moves on to the following waypoint without flying the next one.
- **Restart** goes back to waypoint 1. A waypoint already behind you then waits until you've turned toward it.
- **Undo** takes back the last waypoint. The Eraser deletes the whole route.

The next two waypoints show in the 3D view with their distance and bearing from you, and the time to reach each along the route at your ground speed, such as `WP2 4.2nm 045° 1:36`. The time shows while you're heading toward the next waypoint. A waypoint on a unit no longer tracked by your side, or one that leaves the game, reads `lost` and stays where the unit was last seen. A time that depends on a lost waypoint turns yellow, including the time to the waypoint beyond it. When the unit is destroyed, its waypoint leaves the route: the waypoints either side join up and are numbered again, the waypoint you're heading for stays next, and Undo can't bring it back. A route left with no waypoints goes. A route holds up to 50 waypoints.

With NOAutopilot installed, both routes work side by side. Plan the autopilot's route with right clicks while the tools menu is closed. The menu holds NOAutopilot's right clicks back while it's open, so a right click to delete a drawing doesn't also drop an autopilot waypoint.

## Pen

Press and drag to draw a line. The map doesn't pan while you draw. A click without dragging leaves a dot.

Hold either Shift key while you drag to keep the line straight. If you press Shift partway through a drag, the line goes straight from the last point you drew. Release Shift to go back to freehand.

With Pen still selected, Shift-click to extend your last stroke to the cursor. The extension keeps the stroke's colour and channel. If the last stroke is gone or you are drawing to a different channel, Shift-click leaves a dot instead. Undo removes the extension; erasing any part removes the whole stroke. Turn off **Straight pen lines** in F1 under **Map Tools / Drawing** to disable both Shift gestures.

![A pen line marking a sortie path, with a note being typed beside it](images/pen.jpg)

Pen lines share a budget of points, set by **Most pen points**. A line that uses up the budget stops where it is, and the tool's hint turns amber. Erase or undo a line to draw more.

## Text

Click where the note should go, type it, and press Enter. Escape drops it. Clicking somewhere else places what you've typed and starts a new note there.

![A note reading HIGH PRI!!! tagging an enemy contact](images/unit-note.jpg)

Click on or beside a unit's icon to put the note on that unit, such as `BOMBERS` on a contact. The note sits beside the unit's icon and follows the unit, and in the 3D view it shows on the unit at its altitude. When your side loses track of the unit, the note stops where the unit was last known and reads `lost`, and it follows again once the unit is spotted. When the unit is destroyed, its note goes, and Undo can't bring it back. A unit that only leaves the game, such as an aircraft that lands back or one whose player disconnects, leaves its note reading `lost`.

While you type, your keys go to the note, not to the aircraft. Close the chat box before you place a note, since both read the same keys. A note is one line of up to 64 characters, and it also shows in the 3D view: on its unit, or on the ground at that spot.

The **S**, **M**, **L** and **XL** buttons in the menu set the size of the note you're typing and of the notes after it, and the size you pick is kept for your next game. M is the usual size, set by **Text size** in F1. S is a little smaller, L about half as big again, and XL twice M. Teammates see each note at the size it was placed. A teammate on a release before sizes sees every note at M. The size is for the map; in the 3D view notes keep the game's label size.

## Bearing and range

Click where to measure from, then where to. An arrow joins the two points, and the label at its head reads the bearing in degrees true and the distance, such as `045° 4.2nm`. Before your second click, the arrow follows the cursor, so you can read a measurement without placing it.

![A bearing and range arrow ending on an enemy, labelled 189° 2.4nm 1.5k ft](images/bra.jpg)

![In the 3D view, the BRA label on a contact with its note stacked under it](images/hud-bra-note.jpg)

Click on or beside a unit's icon to tie that end to the unit. The arrow and its numbers then follow the unit as the map updates. Tie one end to your own aircraft and the other to a target, and the label is always your bearing and range to it. The label also shows in the 3D view.

To measure from yourself without finding your own icon, such as over a crowded airbase, press `1` twice within about a third of a second. That picks Bearing/range and ties the start to your aircraft, replacing a start you'd already placed, so your next click sets the other end. While you're dead or spectating, the hint says there's no aircraft to measure from.

When the arrow ends on a unit, the label adds that unit's altitude above sea level, like a BRA call: `045° 12nm 18k ft` in miles, or `045° 22km 5500 m` in kilometres. Feet show in thousands, to the nearest 100 ft below 10,000 ft (`4.5k ft`) and the nearest 1,000 ft above; metres show to the nearest 100 m. An arrow ending on a spot on the map shows no altitude.

The range is the straight line between the two ends, through the air: a unit's end is at its altitude, and a spot on the map is on the ground. So a target straight above you reads its height as range. The bearing is still measured across the map. Circles and waypoint distances measure across the ground.

## Circle

Press on the centre and drag out to the radius, or click the centre and then the edge. The radius shows near the cursor as you draw, then just outside the ring. It moves aside if the ring would cross the text.

![Two 2 nm range circles with their radius labels](images/circles.jpg)

![A range circle drawn as a ring on the ground in the 3D view](images/hud-ring.jpg)

Put the centre on a unit and the circle follows it. The game's tooltip and range rings stay visible while you set the radius. Move the edge near either ring to snap to the outside edge of its glow. This leaves a small margin beyond the game's range. The preview shows the unit's short name and the radius you'll draw. Hold **Alt** to draw at the cursor instead.

Double-tap the Circle key (`2` by default), then click a unit to draw a threat circle at the outside edge of its red weapon ring. If no weapon ring is visible, Circle tells you and leaves threat mode armed. Right click to cancel. Turn off **Circle range assist** to draw without snapping or threat circles.

The largest circle on each unit shows its short name on the rim, including circles drawn with Alt. Smaller circles still show their radius. Undo or erase the largest circle and its name moves to the next-largest. Teammates on this version see the name too. Older compatible builds see the circle without the name.

Each circle also shows in the 3D view as a thin ring, level with its centre: at the unit's altitude, or on the ground. The named circle shows the name on its north rim. Turn both off with **Circles in 3D view**. The 3D view draws up to 16 rings.

## Eraser, undo, and clear

With the Eraser, an editable drawing under the cursor turns red, and a click deletes it. A right click erases a drawing with any tool picked. **Clear** deletes your drawings at once, as one step, so Undo brings them all back.

On a shared channel, both players must broadcast its name to erase another member's drawing. Broadcast channels also receive, and Receive adds read-only subscriptions. An erase request leaves the drawing visible until the owner's update arrives. Redraw on the same Broadcast channel to replace it. Drawings on Receive channels have no erase highlight and block deleting a local drawing directly beneath them. Undo affects only your drawings, and the owner can undo a shared erase. See [erasing a teammate's drawing](SHARING_GUIDE.md#erasing-a-teammates-drawing).

## Recolour

![Recolour selected, with a route changed to cyan and a circle previewing magenta on the full map](images/toolbox-recolour.jpg)

Pick **Recolour**, then a swatch. Point at one of your drawings and it shows in that colour. Click to keep it, and Undo puts the old colour back. A drawing you share changes colour for your teammates too. A teammate's drawing keeps the colour they gave it.

## Track

Track is for a player working as air traffic control. Click an aircraft's icon to track it: any aircraft on your side, or an enemy while your side tracks it live. An aircraft's icon wins over a nearer ground unit's, so a parked aircraft can be tracked through the revetment it sits in. A ring goes round the icon, and a data block hangs beside it on a short line:

```text
KR-67 Ifrit Viper 1-1 Maverick
12.4k ft ^ 420kt 270°
Jh122
```

The first line is the aircraft type, the pilot's callsign, and the player's name. An AI aircraft shows its type alone. The callsign comes from the player's name when it has the form `name | Viper 1-1`. That's the name a teammate [chose](SHARING_GUIDE.md#names-teammates-choose), when they send one, and otherwise their Steam name. With the [Client-Side Renamer](https://github.com/baanish/NO-Client-Side-Renamer) installed, a player whose name carries no callsign gets the one their row in its alias list gives, and a callsign read from a name goes into that list as a new row, switched off, so it renames nobody. The second line is the altitude above sea level, a `^` while it climbs or a `v` while it descends faster than about 300 ft a minute, the speed, and the heading. The third line is the map grid square the aircraft is in, named the way the full map names your own square in its corner, such as `Jh122`. An enemy your side has lost sight of, whose fix still holds, shows the square of its last known position. An aircraft off the map grid has no third line. On a player's aircraft, while you have a runway end or a carrier deck targeted with the Runway tool, one more line gives the airbase's short name and the end's number, then the range from its threshold to the aircraft, such as `FLDSPR 06L 5.9km`. The short name leaves out words for the kind of field, such as International or Airport. A carrier deck goes by the carrier's short name alone. Clearing the target takes the line away. An AI aircraft's track has no runway line. When a teammate's game reports an emergency on their own aircraft, a line above the grid square reads `MAYDAY`, `PAN PAN` or `MIN FUEL` until it ends or they land. That line alone draws in red for `MAYDAY` and `PAN PAN` and amber for `MIN FUEL`, on the map and in the 3D view; the rest of the block keeps the track's colour. Altitude reads to the nearest 100 ft, or 10 m in kilometres. Speed reads in knots beside nautical miles, km/h beside kilometres, and mph beside statute miles. North reads 360, never 000.

The track follows the aircraft, and its data block updates once a second. The block also shows in the 3D view, under the aircraft, unless you turn off **Tracks in HUD**. While formation info shows on a tracked friendly under the game's name label, its block there drops the type, which the label gives, and the altitude above sea level with its climb mark, leaving formation info's height relative to you. It keeps the callsign and name, speed, heading, and grid square. With Vanilla Icons Plus hiding the game's name label, the block stays whole. Click the aircraft again to drop its track. You can track up to 32 aircraft at once, set by **Most tracks**. The menu shows how many you're tracking. Teammates' tracks don't count.

On the full map the data block takes the upper right of its ring when that's clear, then the upper left, lower right, and lower left, then the same corners further out. It keeps clear of unit icons, airbase names, and other labels, as the other tools' labels do.

A track is a drawing. Undo, the Eraser, right click, and **Clear** remove it, and it goes to your Broadcast channel like any other drawing. A teammate receives which aircraft you track and nothing else: their own game builds the block from what it shows them. Each aircraft shows one block, your own track first. With **Other channels opacity** at `0`, a track on another channel leaves the map to the next one and still shows in the 3D view. A track goes when its aircraft is destroyed, lands and leaves the game, or leaves your side, and an enemy's track goes when the track goes stale.

In [ATC mode](USER_GUIDE.md#atc-mode), every aircraft within 10 nm of a friendly airbase is tracked on its own, in that airbase's colour. Those tracks stay on your map, and the Eraser and undo leave them alone.

## Runway

The Runway tool targets one end of a friendly runway, carrier deck or marked runway, so its approach line and traffic pattern show wherever you are. Point near a runway end and a bar across its threshold, with a short stub of centre line, marks the end a click picks. Click to target it. **Flip** moves the traffic pattern to the other side. Click the targeted end again, right click it, or click **Clear** to go back to the nearest runway's line. In [ATC mode](USER_GUIDE.md#atc-mode), a click puts an end in use instead of targeting it.

To mark a runway, choose **Place** and drag between the thresholds. The arrow shows length, heading and average grade in the direction you draw. **Road** means both ends snapped to the same straight stretch of road. Otherwise the arrow reads **Free**. Click **Snap on** to draw freely even beside a road. Release to place the strip, then click the end you want to approach.

Choose **Move** and drag one of your strips to shift both ends together. Anyone targeting it follows the move. Erase the strip to remove it and clear that target. You can undo, redo and recolour a strip like a pen line.

Share the strip on a drawing channel so teammates can pick it too. A teammate on 0.7.8 or with **Marked runways** off sees a straight pen line instead. A runway choice alone never draws the strip for someone who doesn't receive it.

## Racetrack

The Racetrack tool draws a holding pattern. It has no key: click its cell in the menu. Click where the inbound leg starts, then the fix it ends at. An arrow follows the cursor until the second click, and clicking the start again cancels. Then move to the side the pattern turns: the pattern follows the cursor, as wide as the cursor is from the inbound leg, with a half-circle turn at each end. Click to place it. An arrowhead halfway along the inbound leg shows the way it's flown, so a pattern on the right of the leg flies right-hand turns. Right click to cancel at any step.

A racetrack is a pen line once placed: it shares, erases, recolours, and undoes as one, and counts its 55 points against **Most pen points**. Teammates on a release without the tool still see it.

## Planning ideas

- **Mark a SAM's range.** Double-tap the Circle key and click the SAM's icon. Its ring also shows in the 3D view.
- **Time on target from two sides.** Each pilot puts a circle of the same size around the target and picks an entry point on it, on opposite sides. Measure from each entry point to the target, and call "in" together so both arrive at once. Unless you share drawings, each pilot draws their own.
- **Keep a target's bearing handy.** Measure from your aircraft to a moving target, with both ends on units. The label keeps updating as you both move, while your side tracks the target.
- **Brief a route.** Drop waypoints over the ingress, add notes such as `IP` or `EGRESS`, and fly it with the 3D labels.
- **Tag contacts for a flight.** As ATC or AWACS, put notes such as `BOMBERS` or `CAP 2` on contacts' icons. Each tag follows its contact, reads `lost` when your side loses it, and goes when it's destroyed, so the picture you call out stays current. Without sharing, the tags are for your own calls.

## What drawings know

Drawings only use what your side knows. A drawing on a unit follows it only where the game shows that unit to you, at the altitude your side knows, and you can only tie a drawing to a unit whose icon is on your map. When nothing on your side has spotted the unit for 4 seconds, or it leaves the game, the unit is lost: the drawing stops where the unit was last known, its label reads `lost`, and its bearing and range stop changing except as you move. If your side spots the unit again, the drawing follows it again. When the unit is destroyed, the bearing and range arrows, circles, and notes on it go from your map and your teammates' maps, and Undo can't bring them back. A route loses its waypoint on the unit and joins up around it.

## Where drawings show

Drawings show on the full map and on the minimap. Turn off **Show on minimap** to keep the minimap clear. They sit under the game's unit icons, so they never hide a unit.

On the full map, point at a teammate's drawing, with the tools menu open or closed, and the name of whoever drew it shows beside the cursor, such as `Maverick`. It's the name the game shows for that player, so a drawing can't pass as someone else's. A teammate who sends a [name they chose](SHARING_GUIDE.md#names-teammates-choose) shows by that name instead, unless it matches another player's. Your own drawings name no one. A drawing whose owner the game can't name, because Steam hasn't sent their name yet or they've just left, reads `Teammate`. Near the map's right or bottom edge the name moves to the cursor's other side.

In the 3D view, a measurement's label shows at the arrowhead, a note shows on its unit or on the ground at its spot, the next two waypoints show with their distance and bearing, and each circle shows as a ring. They hide with the HUD and while the map is open. Labels on one point, such as a measurement and a note on the same contact, stack downward from it with the measurement on top.

On both maps, notes use a lighter tint of your drawing colour and heavier strokes. Waypoint numbers sit directly on the map. Bearings, ranges and circle radii have thin coloured frames. Only aircraft data blocks have a dark background.

With ATC mode off, both maps keep labels in view when space runs out. Waypoint numbers and bearings get a spot before circle radii and vehicle ranges. A label looks for a free spot near its mark, then tries two lines if it can break between words. Waypoint numbers and measurements can shrink one step. If nothing fits, the label overlaps as little as possible, avoiding aircraft first. Notes keep their size, the point you picked and any line breaks you typed. The markers, lines and circles stay where you drew them. The same goes for drawings from teammates.

Distances follow the game's unit setting: kilometres for metric, nautical miles for imperial. Set **Distance units** to always use one unit. Altitudes go with it: metres beside kilometres, feet beside miles.

## Keeping it fast

A few drawings cost almost nothing, and a map full of them costs frames. Two limits keep that in check. **Most drawings** caps the number of drawings, 100 by default, and **Most pen points** caps pen detail.

To measure the cost on your own machine, run the perf test described in the [user guide](USER_GUIDE.md#the-perf-test).
