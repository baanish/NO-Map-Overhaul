# User guide

## Install

The [install guide](INSTALL.md) covers installing BepInEx and the mod, checking that it loaded, upgrading from Baanish UI Improvements, updating, and uninstalling.

## What you see

The runways, approach line, callout, boundary, and names show only at friendly airbases, meaning your faction's. When an airbase changes hands, its runways appear or disappear within a tenth of a second. Helicopters get the airbase boundary and names, but no runways, approach line, or callout, unless you target a runway end with the Runway tool, which shows its line, pattern, way in, and callout in a helicopter too. The Tarantula tiltrotor lands on runways, so it gets everything a plane does. Carriers get the approach line and, when you target the deck, its traffic pattern and orbit, all moving with the ship. They get no strip, number, or HUD callout, since the ship icon already marks the deck and its lanes have names, not numbers.

### On the map

Runways show on both the minimap and the full map. The game uses one map object for both, so everything pans, zooms, and rotates with it. Each runway is a filled strip with a thin dark rim. When you zoom out, the strip keeps a minimum width so it never shrinks to nothing. Far out on the full map the numbers hide, except for your approach and any end in use when ATC mode is off. The minimap always shows them.

Each end carries the runway number you'd land on from that end. The mod works each number out from the runway heading, the same way the game numbers an unnamed runway in its landing clearance. Two runways on Ignus are painted differently from the game's number, and the map shows the game's, the one ATC calls. Feldspar's crossing runway reads 15/33 where it's painted 16/34, and the southwest one of Harmony Sands' parallel pair reads 13/31 where it's painted 14/32. To show the paint instead, turn on **Map / Runways → Number as painted**. Parallel runways get L, C or R for the side the runway lies on as you land, so Feldspar's two long runways read 06L and 06R landing northeast, and 24R and 24L landing southwest. The paint has no letters. The mod adds them so you can tell the two runways apart. A mission can give a runway its own name, which the clearance uses. The mod ignores it, because mission names don't always match the paint. The mod doesn't draw takeoff-only runways.

### The approach line

Within 5 km of a runway, a dashed line extends 5 km off the nearest end of the nearest runway. A mark crosses it at every whole kilometre, nautical mile, or statute mile from the threshold, in the map tools' **Distance units**, and there's a dash between each pair of marks. Zoomed in far enough, the marks carry numbers: `1km` at the first, then `2`, `3`, and so on. They normally sit on your right as you fly in. With ATC mode off they can switch sides to clear an aircraft or another label. Zoomed out, the numbers hide first, then the marks. The line is fainter than the runway strip so the two don't read as one.

It's there to judge the turn onto final, so it shows whatever your heading, including side-on to the runway on base. Over the runway it follows whichever end is closer, and it hides once you're on the ground. A one-way runway, such as a carrier deck, only ever shows the end you land from.

### Targeting a runway

The map's **Runway** tool, key `9`, picks the runway end you want instead of the nearest one. Click near an end of a friendly runway or carrier deck to target it. While the cursor is near an end, a bar across its threshold and a short stub of centre line mark the end a click picks. Click the targeted end again, right click it, or click **Clear** to go back to the nearest runway.

For a strip of your own, choose **Place** and drag from one end to the other. **Road** means both ends snapped to a straight stretch of road. **Free** means they follow your drag. Click **Snap on** to switch snapping off. The arrow shows the direction of the heading and grade: `+2.0%` means the far end is 2 m higher for every 100 m along the strip. That's an average between the ends. The mod doesn't check for obstacles or bumps, change the terrain, provide rearming or direct AI aircraft to land there.

Click either end of a [marked runway](MAP_TOOLS.md#runway) for guidance, or put it in use in ATC mode. Teammates need the drawing to use that runway, even if they already receive your runway choices.

With ATC mode off, neither map hides labels to make room. The numbers on a marked runway stay full size beside their ends. If the map is too crowded, labels can overlap.

A targeted end shows at any distance, on the full map and the minimap, and the HUD callout follows it. It also gets its traffic pattern: upwind, crosswind, downwind, base, and final, with a small arrow on each leg for the way it's flown. Upwind runs 0.25 nm beside the runway, on the side away from the pattern, from abeam the runway end you land at to past the far end; crosswind then crosses the extended centre line to downwind. On a carrier, a VTOL aircraft's upwind runs 0.1 nm beside the deck. Final is the approach line itself, with its distance marks, and it's the only leg drawn over the runway. The pattern is drawn from the runway alone, never from where you are. Downwind runs 2.5 nm off the centre line, and base is turned once the runway end is 45 degrees behind you, so final is 2.5 nm long too. **Map / Approach Pattern** changes the size.

The corners are drawn as turns, the way a jet flies them: 180 kt at 45 degrees of bank, a turn radius of about 0.47 nm. Where a leg is too short for that, such as crosswind on a narrow pattern, the turn tightens to fit.

On a targeted carrier deck, **Orbit** in the tools menu swaps the circuit for the orbit flown before landing, and **Circuit**, in its place, swaps back. With the orbit on, the map shows the orbit, the turn in onto final, and the approach line; the circuit's legs are hidden. A new target starts with the circuit. The orbit is a circle round the ship as wide as the circuit, flown the way the circuit turns, with an arrow at four points round it. A turn in leaves the orbit astern of the ship, on the circuit's side of the deck, and turns onto final. An aeroplane flies a left-hand circuit 2.5 nm wide, so the orbit runs counter-clockwise and the turn in turns left onto final about 2 nm out. A VTOL aircraft, one with auto hover such as the Vortex, the Vagrant, or the Tarantula, flies a right-hand circuit 1 nm wide with tighter turns, so the orbit runs clockwise and the turn in turns right onto final about 0.76 nm out.

The pattern is on the left, the usual circuit, with two exceptions. On a carrier, a VTOL aircraft flies a right-hand pattern. On parallel runways each pattern goes on the side away from the other runway, so the two circuits don't cross: 06L's on the left, 06R's on the right. While an end is targeted, **Flip** in the tools menu moves its pattern to the other side. Targeting another end starts it on its usual side again.

Landing as a flight, **Slot** in the tools menu sets your place in line, from Slot 1 to Slot 4. Each click moves to the next, and the button names the slot you're in. Slot 1 is the pattern above. Each later slot extends downwind and turns base 1800 m further out, 10 seconds at 350 kt, so final is that much longer too, and each pilot turns base about 10 seconds after the one ahead. On a carrier's 1 nm circuit for VTOL aircraft the step is about 617 m (0.33 nm), 10 seconds at 120 kt. The step is fixed and never follows your speed. The orbit and its turn in have no base turn to move, so **Slot** is hidden while the orbit shows, and your place comes back with the circuit. Your slot stays as you set it, whatever teammates do, unless you turn on the landing queue. A new target or **Clear** goes back to Slot 1.

**Landing queue** (off by default, under **Map / Approach Pattern**) gives pilots landing on one runway a slot each. It needs **Sharing** on, and you join the line when you turn that on. The channels you use and the one you draw to make no difference. With it on:

- Targeting a runway end gives you the first slot no teammate targeting that end has. Clicking **Slot** moves you to the next free one.
- With two or more pilots to that end, the order shows beside it on the map, such as `1 Goose` over `2 You`. A teammate who chose a display name shows by that name. A controller in ATC mode sees it too, with the setting on. The minimap shortens long names.
- Every slot turns base in the same place and flies the same final as slot 1. Each later slot breaks later instead: you turn off upwind 900 m further on than the slot ahead and fly 900 m more downwind. That's 1800 m more in all, 10 seconds at 350 kt. On a carrier's circuit for VTOL aircraft it's about 309 m each way, 10 seconds at 120 kt.
- The 10 seconds hold when you fly the upwind leg together at about the same speed. It's a later turn, not a measured gap, so watch the aircraft ahead if one of you is faster or arrives early.
- In slots 2 to 4 the way in always leads to the start of upwind, 0.25 nm beside the runway, since joining any later would skip your break. It lines you up a little over 3 nm before the runway end, and goes round the outside of the pattern and the holding circle if you come from the side or from beyond the runway.
- When a pilot leaves, nobody else's slot changes, so your pattern doesn't move while you fly it. The next pilot to join gets the free slot.
- With all four slots taken, the button reads **Waiting**. The map draws no landing pattern for you, only a circle marked `Hold here, waiting for a slot`, 1.5 nm in radius, outside downwind on the pattern side (1.75 nm outside it at the default downwind offset), and the way to it. The cockpit pattern and the **PATH** reading go too. Everyone waiting at that end on the same side gets the same circle, so hold at different heights. The way in for slots 2 to 4 goes round the circle. A pilot who gets a slot within about 0.5 nm of it can still be led across its edge, and one who has to turn round within about 2 nm of it can swing through it, so keep your height apart from anyone holding. About 20 seconds after a slot frees up and you're next, its pattern and way in appear by themselves. On a carrier the circle moves with the ship and is clear of the ship's orbit.
- Your slot is free for others 5 seconds after you touch down, so a bounce doesn't lose it. It's also free as soon as you clear the target, pick another end, leave the aircraft or fly the ship's orbit.
- A player you've blocked still lands, so they keep their slot and show as `Blocked player`.
- A controller on this version sees your later break, or your holding circle without its label, whether or not they use the setting. One on 0.7.x sees the old, longer final instead, with the break where slot 1 has it, and an even longer one while you wait.
- Teammates with the setting off, or on 0.7.x, choose their own slots, and slots 2 to 4 set by hand keep the longer final. You aren't given a slot one of them has when you join, but they can still end up on yours.

While you're flying, dashes also run from your aircraft to the way into the pattern, chosen by where you are and never by your heading. In slots 2 to 4 of the landing queue, or waiting for one, they go as described above. Otherwise:

- In front of the runway, within 30 degrees of its extended centre line and at least as far out as the line-up point, they lead to a straight-in, lined up on the centre line 3 nm out, or at your slot's final turn when that's further out.
- On the pattern side, they lead to a 45 degree entry that joins downwind abeam the runway's middle.
- On the other side, they lead to a point abeam the runway's middle, then across the runway onto downwind. They stay until you reach downwind: over the runway and on across it, they lead straight across to downwind. Flying in beside the runway or along upwind still shows them.
- To a carrier with **Orbit** on, away from its straight-in, they lead to the orbit, meeting it going its way. With it off, a carrier is joined like a runway.
- On downwind, inside the pattern past either end of the runway, or on final, there are none: the pattern shows the way.

The dashes turn onto the leg they join, the same way as the pattern's corners. Once you're flying an entry past its first point, they lead straight on to where it joins.

Near a boundary between two of these, the choice can switch as you move.

Your target clears when you respawn, rearm, refuel, leave the mission, or lose the airbase. Touchdown alone keeps it, so you can fly a touch-and-go without picking the runway again.

On the full map and minimap, the number beside your aircraft shows how far above or below the glide path you are. `+30ft` means 30 feet high and `-30ft` means 30 feet low. Look just to the right of your aircraft, or on the left if the path runs to the right. Other labels move around the reading. It updates once a second while you fly the selected circuit or its final. **Glide path scale** turns it off for both pilots and controllers.

At the default spacing, fly 1,500 ft above the runway on upwind, crosswind and downwind. Start down on base when the target begins to fall. The guide follows the game's 3.4 degree glide path back around the turns, so a tight circuit can start the descent earlier. If a longer final puts the turn above 1,500 ft, hold that higher altitude until final. Hills and valleys under you don't move the reading, so it won't match your radar altitude over uneven ground. Check the terrain ahead yourself.

### ATC mode

A player working as air traffic control turns on ATC mode with the **ATC mode** switch at the bottom of the tools menu, whether they're flying or out of an aircraft. The switch stays as you left it from one game to the next. ATC mode shows on the full map and on the cockpit's minimap. Its colours, runway patterns, and automatic tracks work with sharing off. Pilots' runway picks reach you, and your runways in use reach them, only while sharing is on. While it's on, the sharing status line on the map starts with `ATC mode.`, and the band at the top of the tools menu shows an `ATC` badge. With it off, nothing on this page changes.

- Each friendly airbase, carriers included, gets its own colour, the same one every time you open the map. A base won or lost changes no other base's colour.
- The Runway tool sets the runway in use. Click an end to put it in use at its airbase, and that end's traffic pattern shows in the airbase's colour. Click it again or right click it to clear it. An airbase with no runway in use shows its runways as usual.
- Every aircraft within 10 nm of a friendly airbase gets a track in the colour of the nearest one. An enemy must still be tracked live. The track drops once the aircraft is more than 10 nm from every friendly airbase. Your own aircraft never gets one. These tracks stay on your map: they aren't sent, and undo and the Eraser don't touch them. **Most tracks** caps them, and tracks you add yourself work as before. Over the cap, your side's aircraft on final to a friendly runway come first, then other aircraft in the air, then aircraft on the ground, each nearest to a friendly airbase first. The choice is made again once a second. A tracked aircraft keeps its place until another moves ahead by coming onto final or taking off, or is more than 1 nm nearer, so tracks don't flicker between two aircraft at similar distances.
- A pilot you have a track on, an automatic one or one you placed, shows the runway end they've targeted, whatever channel they broadcast on, none included, as long as their sharing is on. Its pattern shows on your map in the pilot's drawing colour, at their slot and side, and their aircraft's data block gains the runway line, such as `FLDSPR 06L 5.9km`.
- A pilot who targets an end other than the runway in use at that airbase, as in a mayday or pan pan, stands out: their pattern and their track turn white, at full strength on any channel, and their track gets a second white ring round the first, so it stands out even when the pilot draws in white. At an airbase with no runway in use, every pick shows in the pilot's colour.
- On the circuit, the scale beside a tracked pilot's block shows their height off the path for the runway they picked. A triangle points above centre when high and below when low. It stops at the end of the scale at 100 m (about 330 ft), but the number keeps counting. The scale measures from the runway's height, even though the block's regular altitude is above sea level. On final the target is 6 percent of the distance to touchdown, even with the circuit hidden or a carrier orbit selected. Final starts within 10 nm of touchdown, at least 10 m above ground, within 10 degrees of the extended centre line (or 150 m close in) and heading within 30 degrees of the runway.
- A pilot in trouble shows it in their data block, on any track, in or out of ATC mode, whatever channel they broadcast on, as long as their sharing is on. Their own game sends `MAYDAY` when every engine has failed or more than 12% of the aircraft's parts are gone, `PAN PAN` when an engine is damaged or failed or any part has come off, and `MIN FUEL` at 15% fuel or less. The most urgent one shows, in red for `MAYDAY` and `PAN PAN` and amber for `MIN FUEL`. It goes when the trouble ends, the pilot touches down, or the pilot leaves the aircraft. Your game never reads a teammate's fuel or damage: it only shows what their game sent.

- With sharing on, pilots see the runway in use in their drawing colour. Other controllers see it in the airbase's colour unless they've set their own runway there. Neither player needs a drawing channel. A pilot who targets another end at that airbase sees it turn red, or green if they draw in red or a colour nearer red than green, such as white, orange or magenta. It goes from their map when you clear it or leave ATC mode.

Your own runway target is set aside while ATC mode is on, so it isn't drawn or sent to other controllers, and the Runway tool sets runways in use instead. The approach line to the nearest runway still shows while you fly an aeroplane. Turn ATC mode off to target an end for your own landing; a target you'd set before comes back.

#### Arrivals panel

**Arrivals panel** (off by default, under **Map Tools / Tracks**) puts a list on the right of the full map in ATC mode, where you sort the aircraft landing at one runway end. Only you see it. Pilots aren't told their place or when you move them, so tell them yourself.

- The panel lists one runway end at a time. An end gets a list once you put it in use with the Runway tool, a pilot targets it, or an estimate or an aircraft you added points to it. The arrows beside its name change ends.
- Rows with a number are your order. Rows with a `+` are suggestions: aircraft with a landing estimate for that end, soonest first, then pilots who targeted it but have no estimate there. Click one to put it at the back of your order. Nothing joins by itself.
- **Add aircraft** lists every other aircraft of your side you have a track on, for one that isn't suggested.
- Drag a numbered row onto another to put it there, such as an aircraft in trouble onto row 1. Right-click a row to remove it. With a ship or vehicle selected on the map, a right-click orders that unit instead, so deselect it first.
- `~0:37` is an estimate of the time to touchdown. It needs **[Estimate landing order](LANDING_ORDER.md)**, and the panel works without it. A pilot who targeted that end shows `PICK` until there's an estimate for it.
- `LINK` marks a teammate whose mod is sharing with yours, `NO LINK` any other player, and `AI` a computer pilot.

An aircraft keeps its place while it flies, even past **Most tracks**. It leaves when it touches down, is destroyed or changes sides. To move one to another end, remove it and add it there. Your order stays with the map closed or ATC mode off, and goes when you leave or restart the mission or turn the panel off.

### The HUD callout

The same runway end gets a label pinned just below its threshold in the 3D view, such as `RWY 27`. It uses the same font as the game's own "Taxi to Runway" label and hides with the HUD. It also hides when the threshold is behind you. A carrier deck gets no callout. For an end you target with the Runway tool, the label adds your distance along the ground to the threshold, such as `AGRPL RWY 32 4.2nm`, in the map tools' Distance units: tenths under 10 and whole numbers from 10 up, and in kilometres whole metres under 1 km.

With **Include airbase name** on, the label adds the airbase: `NBSCLI RWY 27`.

With **Only with gear down** on, the label shows only while your gear is down. It appears as soon as you lower the gear lever.

### Cockpit glide slope

Pick a runway end with the Runway tool. With gear up, the cockpit shows the approach within 4 NM of the nearest point on the runway, measured horizontally. Set **HUD / Runway Callout → Gear-up pattern range (NM)** from 1 to 10 NM. Lower the gear to remove the range limit.

The line follows the minimap's curves from downwind through base and looks like the game's glide slope line. Legs you've flown disappear within about two seconds of joining the next one, and the whole pattern comes back once you pass touchdown. With gear down, the game's glide slope takes over final when it appears. The pattern line stops at the end of the turn onto final. If the game's guide isn't showing, the line continues to a short bar at touchdown. Look around to see the parts outside your forward view. **Flip** and **Slot** move the turns just as they do on the map.

Each diamond marks the middle of a turn and names the next leg and the height above the runway to reach there. For example, **BASE 1500 ft** means turn onto base 1,500 ft above the runway. With gear down, a circle shows where to aim along your current leg until the game's guide takes over.

The guide works back from touchdown at 6% along the remaining legs. It levels off 1,500 ft above the runway, or higher if a long final needs more height at the turn. Hills and valleys under you don't move it, so your radar altitude won't match the labels over uneven ground. Check the terrain ahead yourself.

With no runway picked or with **Pattern glide slope** off, you get the game's usual guide.

### Formation info

When you look at a friendly aircraft and the game names it above its HUD triangle, the mod adds range and altitude left of the triangle and closure and ETA right of it:

```text
RNG 1.9nm  /\  Vc +88kt
ALT +290ft     ETA 1:18
```

- `RNG` is the straight-line range to it.
- `Vc` is the closure rate, positive while you close on it and negative while it pulls away.
- `ALT` is its height above you, negative when it's below.
- `ETA` is the range divided by the closure rate, a rough time to reach it if neither of you turns or changes speed. It reads `-` while you close slower than 5 kt or pull apart, and when it would be an hour or more.

Range shows in feet under a nautical mile, then in nautical miles. With the game's units set to metric, it shows metres, kilometres, and km/h. The lines show for the friendly the game would name, so enemy and neutral aircraft never get them, and neither does a friendly in your target list. They still show when Vanilla Icons Plus hides the game's name with Disable Vanilla Friendly Hover Names on. **HUD / Formation Info → Show formation info** turns them off.

Formation info shows within 5 nautical miles by default. In F1, open **HUD / Formation Info** and use **Formation range** to set the limit. The slider uses finer steps for close flying. Its rightmost position, **Unlimited**, restores the previous behaviour with no distance limit. The game's name label is not affected.

Select one target, including a ground target, to see a rough time to reach it above the game's HUD label: `ETA 0:46`. It follows the same closure rule as formation info. With several targets selected it reads `ETA -`. **HUD / Formation Info → Show target ETA** turns it off.

Yellow means your side has lost sight of the target. The marker stays at its last known position. The times assume it keeps its last speed and heading for another 30 seconds, or until it reaches sea level. After that, they count to that fixed point for as long as the track lasts. If you first select a target after it goes stale, the mod never saw it move, so it times the target as if it stood still.

Just below the game's range on the same marker, a second time shows only while you have one target selected that isn't on your side, and the selected station still has a bomb or missile to fire:

- `BOMB 12.3s` with a bomb selected: how long a bomb released now would take to fall to the target's height, raised for a bomb set to burst in the air. The game works out the bombing HUD's `ToF` the same way. It isn't the countdown to release, and it doesn't include a glide bomb's glide.
- `TOF ~23s` with a missile selected: a guess at how long a missile fired now would take, in whole seconds. It stays a guess for the next shot after you fire.

Your missiles in the air get their own time to impact beside their HUD icons, `TTI 18s` in whole seconds, whatever weapon you have selected: one for each type of missile at each target, on the newest you fired, so you can time a salvo of Tusko-Bs and AGM-68s to land together. Two Tusko-Bs at one ship show one time, Tusko-Bs at two ships show two, and a Tusko-B and an AGM-68 at one ship show two. At most four show at once, the four that hit soonest. Where missiles fly close together, a label that would cover another moves just below it. It starts at the guess for that missile when it left the rail, the `TOF` you fired on for the selected one, and counts down. If there's no estimate or the countdown runs out, the label uses range divided by closure. There's no fallback if the missile isn't closing or the time exceeds three minutes.

Nothing shows below the range for guns or other weapons. **HUD / Formation Info → Show weapon ETA** turns these off independently of **Show target ETA**.

For the guess, the mod flies the selected missile forward from your aircraft's position, speed and heading, using the missile's own motor, weight, drag, turn limits and guidance, loft included, and assumes the target holds its course and speed. **Estimate precision**, an advanced setting, trades how close the guess is against what it costs: **±1 s**, the default, flies it in longer steps and less often than **Perfect**, and stays within about a second of the missile's real time. That makes it an estimate, hence the `~`: a target that turns, a seeker that loses lock, or a missile that weaves changes the real time. Once the missile is in the air, its `TTI` label gives its own time. The guess stays blank for missiles it can't follow (cruise missiles, ballistic missiles and guided bombs), inside the `MIN` range where the HUD reads `TOO CLOSE`, past the `MAX` range where it reads `OUT OF RANGE`, and for a shot the missile wouldn't make. On a live track, laser-guided missiles need a laser and anti-radiation missiles need an active radar. A yellow time assumes guidance and doesn't confirm either. It reads modded missiles' values from the missile itself, and sends nothing over the network.

### Supply sources

With your landing gear down, the HUD tags your side's ammo and fuel sources near you, so you can find a munitions truck on the road or the fuel tank at a depot. Each tag sits just above its source: an ammo or fuel glyph, then the distance. Ammo is three rounds, fuel a jerry can. An ammo tag adds the ammunition the source holds, by weight in the game's own format (`1.2nm 22046lb`), and ends in `!` when that's less than a full rearm of your loadout would take now. A full aircraft never gets a `!`. Fuel sources show no amount: the game doesn't track one, and a fuel source refuels without limit.

Ammo sources are munitions trucks, ammunition bunkers and dumps, munitions containers and pallets, and warships. Fuel sources are fuel trucks, fuel tanks, fuel containers, and warships. A warship is both, so it gets two tags, one above the other.

Only the nearest two of each kind within 5 km get a tag, among the sources on screen. Sources bunched together on screen, like a line of trucks outside a depot, share one tag on the nearest of them. An ammo tag shows what the bunch holds in all: `0.4nm 110230lb`. Its `!` still means none of them can cover the rearm alone, since a rearm comes from one source. The distance follows the map tools' **Distance units**.

**HUD / Supply Sources → Mark ammo sources** and **Mark fuel sources** turn each kind off. **Range (km)** sets how far to look, from 1 to 10 km, and **Sources per kind** how many tags each kind gets.

On the minimap and full map, your side's supply trucks, depots, containers and pallets away from an airbase show an ammo or fuel glyph in place of their own icon, at the icon's size and in the game's friendly colour. One that supplies both shows the ammo glyph, and glyphs of one kind that overlap show as one until you zoom in. Warships keep their own icon. At an airbase, its supplies keep their own icons, and the full map puts an ammo or fuel glyph after the airbase's name when it has any. **Map / Supply Sources → Supply glyphs** turns this off.

### The airbase boundary

**Map / Airbase Boundary → Show landing zone**, on by default, shades each friendly airbase's landing zone with a faint circle and a thin edge line, in the game's friendly map colour.

The circle is the game's own rule. An aircraft that counts as landed inside it (radar altitude under 5 m, speed under 2.5 m/s) ends the sortie as returned rather than crashed. The same radius is the airbase's capture range, so the circle is also the capture zone.

### Airbase names

**Map / Airbase Names → Show airbase names**, on by default, labels your faction's airbases on the full map. The name normally sits below the base. With ATC mode off, it can move to another side with its ammo and fuel symbols. The name always appears in full.

Every airbase the game gives your side an icon for gets a name. That covers the map's own airbases, ones a mission adds, ones your side captures, and ones the mission switched off, which the game still marks. The name is the one the game shows when you hover over the icon. Enemy and neutral airbases get no name, since the game doesn't mark them. Carriers get none either, since the ship's icon marks the deck. Airbases sharing a name get one label: Ignus free flight has three airbases called "Feldspar International Airport".

By default the labels are pale green. They don't show on the minimap.

### Wind

The full map shows the wind in its bottom-right corner, above the game's grid square readout. The compass's arrow points the way the wind blows, like a windsock, and the line under it gives the bearing the wind blows from and its speed: `270° 12kt` is a 12 kt wind from the west. The speed follows **Map Tools / General → Distance units**: knots with nautical miles, km/h with kilometres, and mph with statute miles. Under 1 kt the arrow becomes a dot and the line reads `CALM`.

It's the mission's wind, the same for every player. A mission can make it shift every two minutes, and mission events can change it. The gusts around it aren't shown. It shows whenever the full map is open and has no setting.

### Map tools

On the full map, the **Tools** button just outside the map's top-left corner, or the `H` key, opens a menu of planning tools beside the map. Keys `1` to `9` pick bearing and range measurements, range circles, text notes that can tag a contact, a pen, a waypoint route with markers in the 3D view, an eraser, a recolour tool, an ATC track tool that puts a data block on an aircraft, and the Runway tool, which targets a runway end (see [Targeting a runway](#targeting-a-runway)). A Racetrack tool with no key, picked from the menu, draws a holding pattern. `Z` and `Y` undo and redo. Drawings start local and clear when you leave the mission. In flight, `J` hides every drawing in the 3D view, yours and your teammates', and shows them again (see [hiding them](MAP_TOOLS.md#hiding-drawings-in-the-3d-view)). The keys are in the game's controls menu, not F1 (see [changing the keys](MAP_TOOLS.md#changing-the-keys)). The [map tools guide](MAP_TOOLS.md) covers every tool, the mouse and keys, and planning ideas.

Hover a unit with Tools open to see its range rings. Start a circle on the unit and move near either ring to snap to its outer edge. Double-tap the Circle key (`2` by default) and click a unit to draw to the outer edge of its red weapon ring. Hold **Alt** to draw at the cursor. The largest circle on each unit shows its short name on the rim.

With Pen selected, hold Shift and drag to draw a straight line. Shift-click extends your last stroke if it is on the selected channel.

## How the runway end is chosen

Within range, the mod picks the runway nearest to you, measured to the runway strip itself, and then whichever of its two ends is closer. Heading plays no part. The map line and the HUD label always show the same end. An end you target with the Runway tool replaces this choice at any distance.

Between two runways or ends at about the same distance, the choice can switch as you move. Guessing the landing end from your heading and traffic-pattern leg picks the wrong end while you manoeuvre near the field, so the mod doesn't guess.

## Settings

With Configuration Manager installed, press F1 in game to change settings. Changes apply immediately. Click the mod's name to open its settings, and hover over a setting's name for a longer description. Settings marked *advanced* are tuning knobs. F1 shows them only with **Advanced settings** ticked at the top of its window, or when a search finds them.

Without Configuration Manager, edit `BepInEx/config/com.baanish.nuclearoption.mapoverhaul.cfg` while the game is closed. The game's first start with the mod creates it. Each section below is a `[Section]` heading in the file, and the key is the name before `=`. Colours are hex `RRGGBBAA`.

Up to 0.4.0 this mod was called Baanish UI Improvements. Its saved settings carry over into these sections the first time the game starts with NO Map Overhaul. The missile arrows are the exception: they moved to [NO Missile Indicators](https://github.com/baanish/NO-Missile-Indicators).

The table lists the sections in the order F1 shows them.

When a release changes a default, its first start moves a setting still at the old default to the new one, once, and keeps any you changed. 0.6.0 did this for the map's look, and 0.7.0 does it for the approach line's colour only.

| Section | F1 name | Key | Default | What it does |
| --- | --- | --- | --- | --- |
| General | Enabled | Enabled | `true` | Off hides everything the mod draws, as if it were not installed. Use it to check whether a problem comes from the mod or the game. |
| Map / Runways | Show runways | ShowRunways | `true` | Draw runways and their numbers. |
| Map / Runways | Runway colour | RunwayColor | `000000FF` | Strip fill. |
| Map / Runways | Number colour | RunwayLabelColor | `FFFFFFFF` | Runway number colour. |
| Map / Runways | Number both ends | NumberBothEnds | `true` | Number both ends of every runway. Off hides the number at the end of a one-way runway that the game never lands you from. |
| Map / Runways | Numbers on runway | NumbersOnRunway | `true` | Once you zoom in far enough for a number to fit across its runway, draw it on the runway at that end, the way it's painted, upright like the rest of the map's text. |
| Map / Runways | On runway from | NumbersOnRunwayFrom | `0.75` | How large a number must be able to show across its runway, as a multiple of its size beside it, before it moves onto it, from `0.5` to `5`. Higher waits until you're zoomed in further. |
| Map / Runways | Turn with runway | NumbersOnRunwayTurn | `false` | Turn a number on the runway to read for a pilot landing there, like the paint, instead of keeping it upright. |
| Map / Runways | Number as painted | PaintedNumbers | `false` | Where the paint on a runway differs from the game's number, show the paint: 34/16 rather than 33/15 on Feldspar's crossing runway, 14/32 rather than 13/31 on Harmony Sands' southwest runway. Off shows the number ATC calls. Applies to the map and the HUD callout. |
| Map / Runways | Number size, *advanced* | RunwayLabelSize | `10` | Runway number size on the full map. |
| Map / Runways | Minimap number size, *advanced* | MinimapRunwayLabelSize | `8` | Runway number size on the minimap. |
| Map / Runways | Minimum width, *advanced* | RunwayMinWidth | `6` | Narrowest a strip gets when zoomed out. |
| Map / Runways | Numbers from zoom, *advanced* | NumbersMinGridSquare | `100` | On the full map, hide runway numbers while one grid square is narrower than this on screen. Outside ATC mode your approach and any end in use stay numbered. The minimap always shows the numbers. `0` always shows them. |
| Map / Runway Centre Line | Show centre line | ShowCentreLine | `true` | A dashed line down the middle of each runway. |
| Map / Runway Centre Line | Line colour | Color | `FFFFFFFF` | Centre line colour. |
| Map / Runway Centre Line | Line width | Width | `1` | Centre line width, in map icon units. |
| Map / Runway Centre Line | Dash length (m) | DashLength | `30` | Length of each dash on the ground, so dashes grow as you zoom in like the paint. Zoomed out, once a dash would be shorter than 2 map icon units, the line isn't drawn. |
| Map / Runway Centre Line | Gap length (m) | GapLength | `60` | Gap between dashes on the ground. |
| Map / Approach Line | Show approach line | ShowLine | `true` | Draw the dashed straight-in line, off the nearest runway or the targeted end. Off leaves the targeted end's traffic pattern and way in, which have their own switches. |
| Map / Approach Line | Show within (km) | TriggerRangeKm | `5` | How close to a runway the approach line and the HUD callout appear. A targeted end shows at any distance. |
| Map / Approach Line | Line length (km) | LineLengthKm | `5` | Approach line length. |
| Map / Approach Line | Line colour | LineColor | `00D900B2` | Approach line colour. The distance numbers use it at full strength. |
| Map / Approach Line | Distance marks | DistanceMarks | `true` | Mark the line at every whole distance unit from the threshold and number the marks when zoomed in. |
| Map / Approach Line | Carrier approach | Carriers | `true` | Let the line and the pattern come off a friendly carrier's deck. |
| Map / Approach Line | Line width, *advanced* | LineWidth | `1` | Width of the approach line, the traffic pattern, the carrier orbit and the way in. |
| Map / Approach Line | Border width, *advanced* | BorderWidth | `1` | Width of the dark border around the approach line, the traffic pattern, the carrier orbit and the way in, in **Outline colour**. `0` turns it off. |
| Map / Approach Pattern | Show traffic pattern | ShowPattern | `true` | Draw the traffic pattern to the targeted runway end, with an arrow on each leg. It starts on the left, on a carrier on the right for a VTOL aircraft, and on parallel runways on the side away from the other runway. **Flip** in the Runway tool moves it. On a carrier deck, **Orbit** in the Runway tool shows its orbit and the turn in from it instead. **Slot** in the Runway tool turns base 10 seconds later per place in line. The nearest runway's automatic line never gets one. |
| Map / Approach Pattern | Downwind offset (nm) | DownwindOffsetNm | `2.5` | How far downwind runs from the centre line, from `0.5` to `5`. Base is turned with the runway end 45 degrees behind, so final is as long, plus 1800 m for each later **Slot** (about 617 m on a carrier's VTOL circuit). On a carrier, a VTOL aircraft's circuit is 1 nm whatever this is. |
| Map / Approach Pattern | Upwind (nm) | UpwindNm | `0.5` | How far upwind runs past the far end before the crosswind turn, from `0` to `5`. |
| Map / Approach Pattern | Show the way in | ShowJoinGuidance | `true` | While you fly, draw dashes from your aircraft to the targeted end's way in: a straight-in 3 nm out from in front (further out for a later slot), a 45 degree entry to downwind from the pattern side, across the runway's middle from the other side, or onto a carrier's orbit. |
| Map / Approach Pattern | Landing queue | LandingQueue | `false` | When you and teammates who share target the same runway end, take the first free Slot instead of all starting on Slot 1, and list who has which slot beside that end. Each later slot also turns off upwind 900 m further on, along the upwind leg the map draws. Every slot flies the same final. With all four taken you hold at a circle outside the pattern until a slot frees up. |
| Map / Airbase Names | Show airbase names | ShowNames | `true` | Name your faction's airbases on the full map. |
| Map / Airbase Names | Name colour | Color | `BFFFBFFF` | Name colour. |
| Map / Airbase Names | Name size, *advanced* | Size | `14` | Name size. |
| Map / Airbase Boundary | Show landing zone | ShowBoundary | `true` | Shade each friendly airbase's landing zone. |
| Map / Airbase Boundary | Fill opacity, *advanced* | FillOpacity | `0.01` | Opacity of the shaded zone, from 0 to 1. |
| Map / Airbase Boundary | Edge opacity, *advanced* | EdgeOpacity | `0.1` | Opacity of the edge line, from 0 to 1. `0` hides it. |
| Map / Outline | Outline colour, *advanced* | OutlineColor | `000000FF` | Rim around runway strips and approach dashes. |
| Map / Outline | Outline width, *advanced* | OutlineWidth | `1` | Rim width around runway strips. The approach line, traffic pattern, carrier orbit and way in use **Border width** under Map / Approach Line instead. `0` turns it off. |
| Map / Base Map | Base map colour | BaseMapColor | `00FF00FF` | Colour of the terrain and coastline on the minimap and full map. At the default, the game's stock green, the map follows the game's colour theme. |
| Map / Base Map | Greyscale | Greyscale | `false` | Show the terrain and coastline in grey without changing the saved **Base map colour**. Grid lines keep **Grid colour**. |
| Map / Base Map | Enhanced map background | EnhancedMapBackground | `false` | Shade hills and valleys on the full map and minimap. Click the left or right side of the light compass above the wind to turn the light in 15° steps. The bearing starts at 315° (northwest) and is saved between flights. You can switch back to the original map in flight. |
| Map / Base Map | Map opacity | MapOpacity | `1` | How solid the full map's background looks over the cockpit. `0.5` shows more of the cockpit, `1` keeps the game's opacity and `2` hides the cockpit behind the map. Changes apply immediately, with or without terrain shading. The minimap, labels, icons and drawings keep their own colours. |
| Map / Base Map | Grid colour | GridColor | `00FF00FF` | Colour of the grid lines. Grid square labels keep theirs. At the default, the game's stock green, the grid follows the game's colour theme. |
| Map / Supply Sources | Supply glyphs | ShowGlyphs | `true` | Show your side's ammo and fuel sources on the minimap and full map with an ammo or fuel glyph instead of their own icon, and name an airbase's ammo and fuel with glyphs after its name. A unit that supplies both gets the ammo glyph. Warships and an airbase's own supplies keep their own icons. |
| HUD / Runway Callout | Show runway callout | ShowRunwayCallout | `true` | Show the `RWY 27` label. |
| HUD / Runway Callout | Pattern glide slope | PatternGlideslope | `true` | Show the selected runway's approach and turn heights in cockpit view. With gear down, the game's glide slope takes over final when it appears. |
| HUD / Runway Callout | Gear-up pattern range (NM) | PatternGearUpRangeNm | `4` | With gear up, show the cockpit pattern within 1 to 10 NM of the nearest point on the selected runway. With gear down, there is no range limit. |
| HUD / Runway Callout | Only with gear down | OnlyWithGearDown | `false` | Show the label only while the landing gear is down. |
| HUD / Runway Callout | Include airbase name | IncludeAirbaseName | `true` | Prefix the label with the abbreviated airbase name. |
| HUD / Runway Callout | Callout colour | CalloutColor | `33FF33FF` | Label colour. |
| HUD / Formation Info | Show formation info | ShowOnFriendlyHover | `true` | When the HUD names a friendly aircraft near your aim, add its range, closure rate, height above or below you, and a rough time to reach it. Never shown for enemy or neutral aircraft. |
| HUD / Formation Info | Formation range | FormationRangeNm | `5` | Maximum straight-line distance for formation info. The file uses nautical miles from `0.1` to `50`, or `51` for Unlimited. The slider displays the limit in the selected **Distance units**. |
| HUD / Formation Info | Show target ETA | ShowTargetEta | `true` | Show a rough time to reach one selected target. Yellow means the estimate uses its last known position and movement. |
| HUD / Formation Info | Show weapon ETA | ShowWeaponEta | `true` | Show bomb fall time, missile flight time and time to impact. Stale estimates turn yellow. |
| HUD / Formation Info | Estimate precision, *advanced* | EstimatePrecision | `WithinASecond` | How closely the missile time estimate (`TOF`, and the `TTI` it counts down from) is worked out, on a slider. **Perfect**: closest, about 0.01 ms per frame. **±1 s**: within about a second, about 0.004 ms. **Rough**: within about 1.5 s, about 0.002 ms. In the file: `Perfect`, `WithinASecond`, or `Rough`. |
| HUD / Supply Sources | Mark ammo sources | MarkAmmoSources | `true` | With the landing gear down, tag your side's ammo sources near you on the HUD with an ammo glyph, the distance and the ammunition the source holds, and `!` when that won't cover a full rearm of your loadout as it is now. |
| HUD / Supply Sources | Mark fuel sources | MarkFuelSources | `true` | With the landing gear down, tag your side's fuel sources near you on the HUD with a fuel glyph and the distance. The game doesn't track how much fuel a source holds, so no amount shows. |
| HUD / Supply Sources | Range (km) | RangeKm | `5` | Tag only sources within this distance, from `1` to `10` km. |
| HUD / Supply Sources | Sources per kind | PerKind | `2` | Most tags of each kind, nearest first, from `1` to `5`: `2` tags the two nearest ammo sources and the two nearest fuel sources. Sources bunched together on screen share one tag, and an ammo tag shows their total stock. |
| HUD / Supply Sources | Icon size (%) | IconSize | `66` | Height of the ammo or fuel glyph before each tag's text, as a percentage of the text size, from `30` to `150`. |
| Map Tools / General | Show map tools | ShowTools | `true` | Show the Tools button on the full map and everything drawn with it. Off hides both. Drawings come back when it's on again, until you leave the mission. |
| Map Tools / General | Show on minimap | ShowOnMinimap | `true` | Show drawings on the minimap as well as the full map. Off keeps the minimap clear. The full map and the 3D labels still show them. |
| Map Tools / General | Marked runways | ForwardRunways | `true` | Place and move runways and use them for guidance. Off hides those controls and shows marked runways as pen lines. |
| Map Tools / General | Show draw-to channel | ShowDrawTo | `true` | While sharing is on with a broadcast channel, name the channel new drawings go to beside the Tools button on the full map with the menu closed. |
| Map Tools / General | Circles in 3D view | ShowCirclesIn3D | `true` | Draw circles and their names in the 3D view, level with the circle's centre. |
| Map Tools / General | Distance units | DistanceUnits | `Game` | **Game setting** follows the game's unit setting. Nautical miles, kilometres, or statute miles always use that unit. Altitudes show in metres with kilometres and in feet with miles. In the file: `Game`, `NauticalMiles`, `Kilometres`, or `StatuteMiles`. |
| Map Tools / General | Menu scale | MenuScale | `1` | Size of the full map's Tools menu, its colour picker and the drawing author label, text and layout together, from `0.75` to `1.5`. `1` matches the game's HUD text, and `0.75` is the menu's earlier, smaller size. Roll the wheel over a long list to scroll it. |
| Map Tools / Tools in Menu | Bearing/range | ShowBearingRange | `true` | Show Bearing/range in the full map's Tools menu. Off takes its cell out of the menu, the tools after it move up to fill the gap, and its key does nothing. What you already drew with it stays on the map and is still shared. With every tool off, the menu keeps Bearing/range. |
| Map Tools / Tools in Menu | Circle | ShowCircle | `true` | Show Circle in the full map's Tools menu. Off takes its cell out of the menu, the tools after it move up to fill the gap, and its key does nothing. What you already drew with it stays on the map and is still shared. With every tool off, the menu keeps Bearing/range. |
| Map Tools / Tools in Menu | Text | ShowText | `true` | Show Text in the full map's Tools menu. Off takes its cell out of the menu, the tools after it move up to fill the gap, and its key does nothing. What you already drew with it stays on the map and is still shared. With every tool off, the menu keeps Bearing/range. |
| Map Tools / Tools in Menu | Pen | ShowPen | `true` | Show Pen in the full map's Tools menu. Off takes its cell out of the menu, the tools after it move up to fill the gap, and its key does nothing. What you already drew with it stays on the map and is still shared. With every tool off, the menu keeps Bearing/range. |
| Map Tools / Tools in Menu | Waypoint | ShowWaypoint | `true` | Show Waypoint in the full map's Tools menu. Off takes its cell out of the menu, the tools after it move up to fill the gap, and its key does nothing. What you already drew with it stays on the map and is still shared. With every tool off, the menu keeps Bearing/range. |
| Map Tools / Tools in Menu | Eraser | ShowEraser | `true` | Show Eraser in the full map's Tools menu. Off takes its cell out of the menu, the tools after it move up to fill the gap, and its key does nothing. What you already drew with it stays on the map and is still shared. With every tool off, the menu keeps Bearing/range. |
| Map Tools / Tools in Menu | Recolour | ShowRecolor | `true` | Show Recolour in the full map's Tools menu. Off takes its cell out of the menu, the tools after it move up to fill the gap, and its key does nothing. What you already drew with it stays on the map and is still shared. With every tool off, the menu keeps Bearing/range. |
| Map Tools / Tools in Menu | Track | ShowTrack | `true` | Show Track in the full map's Tools menu. Off takes its cell out of the menu, the tools after it move up to fill the gap, and its key does nothing. What you already drew with it stays on the map and is still shared. With every tool off, the menu keeps Bearing/range. |
| Map Tools / Tools in Menu | Runway | ShowRunway | `true` | Show Runway in the full map's Tools menu. Off takes its cell out of the menu, the tools after it move up to fill the gap, and its key does nothing. What you already drew with it stays on the map and is still shared. With every tool off, the menu keeps Bearing/range. |
| Map Tools / Tools in Menu | Racetrack | ShowRacetrack | `true` | Show Racetrack in the full map's Tools menu. Off takes its cell out of the menu. Racetracks you already drew stay on the map and are still shared. |
| Map Tools / Drawing | Drawing colour, *advanced* | Color | `33FF33FF` | Colour of new lines, arrows, and text. The menu's swatches set it, and any colour works here. |
| Map Tools / Drawing | Colour per channel | ColorFollowsChannel | `true` | Each Broadcast channel keeps its own drawing colour. A colour picked while drawing to a channel becomes that channel's, and switching channel switches to its colour. Choose a colour when adding a channel in **Tools → Channels**. Existing channels without a saved colour start with the current drawing colour. Teammates see your drawings in the colour you drew them in. Off, one colour serves every channel. |
| Map Tools / Drawing | Other channels opacity | OtherChannelsOpacity | `0.5` | How opaque drawings on a channel other than the one you're drawing to show, as a share of their own. `1` shows them like the rest. |
| Map Tools / Drawing | Other channels brightness | OtherChannelsBrightness | `0.6` | How bright those drawings show, as a share of their own colour. `1` keeps their colour. |
| Map Tools / Drawing | Line width, *advanced* | LineWidth | `1.5` | Width of drawn lines. Arrowheads grow with it. |
| Map Tools / Drawing | Straight pen lines | StraightPen | `true` | Hold either Shift key to draw straight segments with Pen. |
| Map Tools / Drawing | Circle range assist | CircleRanges | `true` | Snap to the outer edge of a unit's range ring. Double-tap the Circle key for a threat circle at the red weapon ring. Hold Alt to skip snapping. |
| Map Tools / Drawing | Text size, *advanced* | TextSize | `10` | Size of text the tools draw on the map. |
| Map Tools / Drawing | Note size | NoteSize | `M` | Size of new Text notes: `S`, `M`, `L` or `XL`. M is Text size, S is 0.8 times it, L 1.4 times and XL twice. The Text tool's buttons set it, and teammates see each note at the size it was placed. |
| Map Tools / Waypoints | Fly teammates' routes | TeammateRoutes | `true` | With no route of your own, fly a teammate's route from a channel you broadcast or receive: the same 3D labels and line as yours. Off keeps their routes to the map. |
| Map Tools / Waypoints | Reached within (km), *advanced* | WaypointReachKm | `2.5` | How close to a waypoint counts as reaching it. |
| Map Tools / Waypoints | Passed within (km), *advanced* | WaypointPassedKm | `10` | How far behind you a waypoint still counts as reached. `0` turns it off. |
| Map Tools / Tracks | Tracks in HUD | ShowInHud | `true` | Show each track's data block in the 3D view too, under the aircraft, without the type and altitude while formation info shows on it under the game's name label. Off keeps tracks to the maps. |
| Map Tools / Tracks | Estimate landing order | InferLandings | `false` | In ATC mode, work out which runway end each friendly aircraft is landing on, AI and players without the mod included, and who gets there first, from how they fly. It shows on their data blocks: `EST #2` for an estimate, `#1` for a pilot who picked that end. It's never shared. See [Estimated landing order](LANDING_ORDER.md). |
| Map Tools / Tracks | Arrivals panel | ArrivalPanel | `false` | In ATC mode, sort the aircraft landing at each runway end in a [list beside the full map](#arrivals-panel). Only you see it: pilots aren't told their place, and no pilot's landing slot changes. |
| Map Tools / Tracks | ATC mode | AtcMode | `false` | Work as air traffic control on the maps, in the cockpit or out of it: each friendly airbase gets its own colour, the Runway tool sets each one's runway in use, and aircraft near your airbases are tracked. The **ATC mode** switch in the tools menu sets it too. |
| Map Tools / Tracks | Glide path scale | GlideScale | `true` | On both maps, show how far above or below the glide path you are on the selected circuit. In ATC mode, show the high or low reading beside each tracked pilot's block. |
| Map Tools / Tracks | Most tracks, *advanced* | MaxTracks | `32` | Most aircraft you track at once, from `1` to `64`. Teammates' tracks don't count. In ATC mode it also caps the automatic tracks, counted apart from yours: aircraft on final first, then others in the air, then those on the ground, nearest to a friendly airbase first. |
| Map Tools / Keys and Limits | Channel keys in flight | ChannelKeysInFlight | `false` | Let the channel keys pick the channel for new drawings with the full map closed too. Set the keys in the game's controls menu, under Map Overhaul. Left Shift is also the game's default Increase Throttle key, so with a keyboard throttle each Shift press nudges the throttle up while held. Tool, undo and redo keys stay on the full map. |
| Map Tools / Keys and Limits | Most drawings, *advanced* | MaxShapes | `100` | Most drawings kept at once. At most `100`, what one teammate can share. |
| Map Tools / Keys and Limits | Most pen points, *advanced* | MaxPenPoints | `2500` | Most freehand points kept across all pen strokes, so the map stays fast. At most `2500`. |
| Map Tools / Sharing | My display name | MyDisplayName | empty | The name you go by, such as `Baanish \| Reaper 5-1`. A name typed here is sent to your teammates who have this mod whenever sharing is on, whatever channels you share, and they see it instead of your Steam name. Clear it to take it back. Up to 40 characters: letters A to Z, digits, spaces and `\| - _ . ' / # ( ) [ ]`. A name with anything else isn't sent. See [names teammates choose](SHARING_GUIDE.md#names-teammates-choose). |
| Map Tools / Sharing | Show teammate display names | ShowDisplayNames | `true` | While you share drawings, show the names teammates chose instead of their Steam names: beside their drawings, in track blocks and under Players in the Tools menu, which keeps the Steam name too. The Client-Side Renamer shows them on the game's own labels. When a name matches another player's, the Steam name shows. See [names teammates choose](SHARING_GUIDE.md#names-teammates-choose). |
| Diagnostics | Perf test | PerfTest | button | **Run perf test** in F1 compares the frame rate with and without the mod automatically. See [The perf test](#the-perf-test). |
| Diagnostics | Perf test sharing, *advanced* | PerfTestSharing | `LocalOnly` | Where the perf test's drawings go: `LocalOnly`, `Send`, `Receive`, or `Bidirectional`. See [Testing with sharing](#testing-with-sharing). |
| Diagnostics | Perf test cycles, *advanced* | PerfTestCycles | `4` | How many times the perf test measures each condition: `4`, `8`, `16`, `32`, `64`, or `128`. More cycles measure sustained performance. |
| Diagnostics | Log performance, *advanced* | LogPerformance | `false` | Log the frame rate, the mod's own time, Unity's UI and render costs, and each teammate's sharing every 5 seconds. See [Measuring the mod's cost](#measuring-the-mods-cost). |
| Diagnostics | Log network | LogNetwork | `false` | Log drawing-sharing events and rejection reasons when troubleshooting. |
| Diagnostics | Draw 3D rings on the CPU, *advanced* | RingsOnCpu | `false` | Build the circles' rings in the 3D view on the CPU instead of drawing them with the mod's shader, as it does when `nomapoverhaul-shaders.bundle` is missing. For comparing the two, or if the rings look wrong on your graphics card. |

Both logs start off. The 0.6.0 betas switched them on to find what slowed some multiplayer sessions down, so 0.6.0 switches them back off once for anyone who ran one. Turn either on and it stays on.

Widths and sizes use the same units as the game's own map icons, so they look the same at every zoom level.

The **+** beside the menu's swatches adds up to six colours of your own. Right click one to remove it (see [the menu](MAP_TOOLS.md#the-menu)). The file keeps them under the key `CustomColors` in `[Map Tools / Drawing]` as comma-separated `#RRGGBB`, such as `#FF8000,#8040FF`. F1 doesn't show this key. The mod ignores entries that aren't `#RRGGBB`.

Sharing's channels aren't in F1. On the full map, open **Tools → Channels**. Enter a name and pick a colour under **Broadcast**, or click **+ Add** beside **Receive** to enter a name there. Click **Add**. To leave a channel, click **Remove** beside its name. Turn sharing on or off, and press **Apply**. The [sharing guide](SHARING_GUIDE.md) covers setting it up with your flight, picking a channel with the channel keys, erasing a teammate's drawing, and troubleshooting. [Sharing](SHARING.md) is the technical reference.

**Channels on your side** shows what paired teammates broadcast. **Receive**, **Broadcast** and **Leave** save immediately, without applying edits to the lists below. [Using a teammate's channel](SHARING_GUIDE.md#using-a-teammates-channel) explains each button.

When you have fewer than ten Broadcast channels, `Shift+0` selects private notes. The colour you pick there is saved separately in `PrivateNotesColor` under `[Map Tools / Drawing]`. Both private notes and `DRAW TO Local` keep new drawings on your map. With sharing on, your emergencies still go to every paired teammate, and your runway picks to teammates in ATC mode. To stop both, turn **Sharing** off and stop any multiplayer perf test.

Once a teammate pairs with you, click **Players** below **Channels** to see who's paired and [block a player](SHARING_GUIDE.md#blocking-a-player).

The config file keeps the keys `Enabled`, `BroadcastChannels`, `ReceiveChannels`, and `BlockedPlayers` in `[Map Tools / Sharing]`, hidden from F1. `BlockedPlayers` holds the Steam IDs of the players you've blocked, separated by commas. Sharing starts off, with both lists empty. Invalid channel names in the file turn sharing off until you correct them.

A perf test keeps sharing your drawings and showing your teammates' as before. Its own drawings stay local unless **Perf test sharing** sends them. A team or mission change during a test cancels it and discards the test drawings.

## Logging multiplayer sharing

**F1 → Diagnostics → Log network** writes timestamped `Network` lines to `BepInEx/LogOutput.log`. It's off by default. To troubleshoot, turn it on for both clients before you reproduce the issue.

The log records mission eligibility, channel-change resets, anonymous peer labels, handshakes, channel-match counts, Steam send results, connection failure codes, snapshot counts and bytes, exclusions, receive limits, quarantines, and erase results. A successful Steam send only means the message was queued locally. A receiver's `snapshot applied` line confirms that its drawing store accepted the update. Local-only drawing exclusions and channel mismatches have separate counts.

Each client picks its own peer labels, so labels don't match between players. Use the build identifier and protocol version to check that both clients run the same DLL. The log omits Steam IDs, IPs, session nonces, channel names, note text, and drawing coordinates. It keeps at most 128 event lines per five seconds, plus a count of the events it dropped. Turning logging off stops those lines and doesn't change sharing.

Reproduce the issue, then save both players' `BepInEx/LogOutput.log` files before restarting the game, which overwrites them. Include each player's Broadcast and Receive setup in the bug report. Other mods and the game may write personal information to the same file. The omissions above apply only to this mod's `Network` lines.

## Measuring the mod's cost

With **Diagnostics → Log performance** on (an advanced setting), the mod writes two lines to `BepInEx/LogOutput.log` every 5 seconds, and a third while you share with teammates. The first looks like this:

```text
[Info   :NO Map Overhaul] Perf 5.0 s, mod on: 1679 frames, 335.7 fps avg (2.98 ms), 1% low 216.7 fps, worst frame 17.7 ms. Mod per frame 0.022 ms avg, 0.141 ms worst. Map refresh 49x, 0.054 ms avg, 0.089 ms worst. Mod allocated 0.1 KB per frame. GC 1x, heap 93 of 104 MB. Drawings 0 own, 0 received, 0 shown. Mod graphics 26 drawn, 8 TMP, 34 held. Sharing sent 0 (0.0 KB), received 0 (0.0 KB), 0 snapshots applied, Steam calls 0.0 ms, worst 0.0 ms. Mod ms per frame by part: Draw 0.004, Labels 0.001, Upright 0.001, 3D text 0.003, 3D rings 0.003, Input 0.002, Runways 0.002, Sharing 0.003, Missile 0.000, Meshes 0.000.
```

- **mod on** or **mod off** is whether Enabled was on for those 5 seconds, or **on and off** if you flipped it partway.
- **fps avg**, **1% low**, and **worst frame** are the whole game's frame rate. The 1% low is the rate that 99% of frames beat, so it shows stutter the average hides.
- **Mod per frame** is the time the mod's own code takes each frame. **Map refresh** is the time it takes on each of the game's map updates, about 10 a second. Neither counts what the graphics card spends drawing the mod's lines and text. That cost shows only in the frame rate, which is why the comparison below flips the mod off.
- The rest counts what the mod holds and does. That's memory allocated and garbage collections, your drawings and teammates', the mod's graphics, sharing traffic, the time spent in Steam's calls, and the mod's time per frame. The time per frame splits into the parts the perf test's third table names, each as average/worst frame (see [The perf test](#the-perf-test)). A number that keeps climbing while the frame rate falls points at the part to blame.

The **Perf detail** line after it covers the same 5 seconds:

- **Unity canvas update** is what Unity spends each frame laying out, rebuilding and batching every UI canvas, the game's HUD and map as well as the mod's, as an average and the worst frame. While the perf test runs it takes this timer, and the line says so.
- **batches**, **SetPass calls**, **draw calls** and **vertices** are Unity's render counters per frame, averaged. They count what the frame asked the graphics card to draw. **n/a** marks a counter this build of the game doesn't record.
- **Rebuilt** counts how often, in those 5 seconds, the mod laid out the map labels again, rebuilt its own meshes, and took a changed set of teammates' drawings.
- **3D rings** is the most circles drawn in the cockpit view in one frame, and whether the mod's shader (**GPU**) or the CPU drew them. **not drawn** means no frame got that far, such as with the map tools off.
- Then comes the game's state as the line is written. That's the players on your side counting you, the icons on the map (units and airbases), whether the minimap or the full map was showing, and the mission time.

While you share with teammates, a **Perf teammates** line follows, with one entry per teammate. Each is labelled **peer 1**, **peer 2** and so on, the same labels the network log uses. They're local to your game, and the log never names a player or a Steam ID.

- **ready** means the two games have paired, so drawings flow. **not ready** means they're still looking for each other. Teammates not ready and silent for the whole 5 seconds, usually players without the mod, only get a count at the end: **3 not ready with no traffic**.
- **drawings held, shown** is how many drawings the teammate's last update left with you, and how many of those your map draws. It shows fewer when there are more than 400 teammates' drawings to share out, or a drawing is on a unit your side has never seen.
- **snapshots applied** is how many of their updates your game took. **in** and **out** are the messages and kilobytes received from them and sent to them.
- The rest is Steam's own view of the connection. That's its state (**Connected** when all is well), **ping**, **quality** (the share of packets that arrived, **n/a** while Steam can't tell), the reliable bytes **pending** (queued, not yet sent) and **unacked** (sent, not yet confirmed), and the **queue** time a new message would wait. Pending bytes or queue time that climb mean Steam can't send as fast as sharing queues. **Steam n/a** means Steam has no session with that teammate. The loopback test build always reads it.

When the frame rate drops, compare the lines from before the drop with those during it.

- If only the first line's frame rate falls, with the mod's times and the canvas update flat, look at the game or the graphics card. Check the render counters and the context.
- If the canvas update grows with the **Rebuilt** counts, look at UI rebuilds.
- If a mod time grows, the first line names its part.
- If a teammate's queue or pending bytes climb, or their messages arrive in bursts, look at the connection with that teammate.

Here is an example from the host of a four-player test on one PC, just after every player ran the perf test. Its teammates connect over the loopback test build, so Steam has nothing to report.

```text
[Info   :NO Map Overhaul] Perf 5.0 s, mod on: 297 frames, 59.4 fps avg (16.84 ms), 1% low 59.3 fps, worst frame 65.4 ms. Mod per frame 0.049 ms avg, 0.409 ms worst. Map refresh 46x, 0.079 ms avg, 0.120 ms worst. Mod allocated 0.3 KB per frame. GC 0x, heap 136 of 168 MB. Drawings 0 own, 0 received, 0 shown. Mod graphics 26 drawn, 8 TMP, 34 held. Sharing sent 6 (0.4 KB), received 6 (0.4 KB), 0 snapshots applied, Steam calls 0.5 ms, worst 0.1 ms. Mod ms per frame by part, average/worst frame: Draw 0.011/0.06, Labels 0.001/0.01, Upright 0.001/0.00, 3D text 0.005/0.02, 3D rings 0.005/0.03, Input 0.003/0.00, Runways 0.003/0.01, Sharing 0.013/0.36, Missile 0.000/0.00, Meshes 0.000/0.00.
[Info   :NO Map Overhaul] Perf detail: Unity canvas update 0.67 ms avg, 1.15 ms worst frame; per frame 300 batches, 205 SetPass calls, 300 draw calls, 387720 vertices. Rebuilt label layouts 0x, meshes 0x, received drawings 0x. 3D rings 0 at most, on the GPU. Multiplayer, 4 on the team, 47 map icons, minimap, mission time 3:42.
[Info   :NO Map Overhaul] Perf teammates: peer 7 ready: drawings 0 held, 0 shown; 0 snapshots applied; in 2 (0.1 KB), out 2 (0.1 KB); Steam n/a. peer 8 ready: drawings 0 held, 0 shown; 0 snapshots applied; in 2 (0.1 KB), out 2 (0.1 KB); Steam n/a. peer 9 ready: drawings 0 held, 0 shown; 0 snapshots applied; in 2 (0.1 KB), out 2 (0.1 KB); Steam n/a.
```

Over Steam, each teammate's entry ends with the connection instead, such as `Steam Connected, ping 48 ms, quality 100%, reliable 0 B pending, 0 B unacked, queue 0.0 ms.`

To compare with and without the mod in one session:

1. Turn on Log performance in F1, and close F1, since its window costs frames too.
2. Fly something repeatable for at least 20 seconds, such as straight and level over the same area, or sit still on the runway. Keep the camera still.
3. Open F1, turn **Enabled** off, close F1, and hold the same view for another 20 seconds.
4. Turn Enabled back on and Log performance off.

Compare the **mod on** lines with the **mod off** lines, skipping any line that reads **on and off**. The difference in fps avg and 1% low is the mod's full cost. With Enabled off, the mod's own times read near zero.

### The perf test

The perf test runs the comparison for you, and adds a typical and a heavy load of map drawings. It takes about 85 seconds.

1. Load the preset Escalation mission and spawn in an aircraft.
2. Fly straight and level, or sit still on the runway, in the cockpit view. The game shows the minimap only in the cockpit view.
3. Open F1 and press **Diagnostics → Run perf test**. Close F1 within 5 seconds, since its window costs frames too.
4. Don't touch the camera or the map until the result appears. The test opens and closes the full map itself.

It measures eight conditions: the minimap with the mod off, with it on, with it on plus typical drawings, and with it on plus heavy drawings, then the same four on the full map. Within each map the four take turns in slices of 2 seconds, four times over, reversing the order every other round. Each slice starts after half a second for the switch to settle. So each condition gets 8 seconds, spread across the same stretch of flight, and a frame rate that drifts as you fly affects all four alike.

The typical drawings are about what you'd keep up in a mission: a 7-waypoint route, 3 bearing arrows, 2 circles, 3 notes, and 2 short pen lines. Each arrow ends on one of the 3 nearest units the map shows, and the first one starts on another. One circle sits on the nearest unit, so its 3D ring moves with it.

The heavy drawings fill the minimap: ten long pen lines using 90% of **Most pen points**, a full 50-waypoint route, 20 bearing arrows, 20 circles, and 20 notes. Arrows, half the circles, and every tenth waypoint sit on the nearest units the map shows, up to 10 of them, so they move with those units like drawings on real targets.

The header says how many units each set rode on. Fewer anchors means fewer drawings redrawing ten times a second, so compare runs with the same count.

When it's done, the game's message feed shows a short summary of how much the average and 1% low fps dropped in each condition, against the same map with the mod off. `BepInEx/LogOutput.log` gets the full tables, with each condition's fps, 1% low, and the mod's own time per frame and per map refresh:

```text
[Info   :NO Map Overhaul] Perf test: each condition measured in 4 slices of 2.0 s, taking turns with the others in its view, 0.5 s to settle after each switch. Drawings: typical 11 shapes on 3 live units, heavy 71 shapes on 10 live units (at most 10). Changes are against the same view with the mod off.
Phase                                 Avg fps   1% low Mod ms avg/max   Refresh ms avg/max   Avg fps change    1% low change
Minimap, mod off                        140.7    118.2    0.001/0.004      0.001/0.003 80x         baseline         baseline
Minimap, mod on                         138.8    116.9    0.080/0.312      0.300/0.910 80x     -1.9 (-1.4%)     -1.3 (-1.1%)
Minimap, mod on, typical drawings       136.4    114.3    0.120/0.418      0.540/1.320 80x     -4.3 (-3.1%)     -3.9 (-3.3%)
Minimap, mod on, heavy drawings         129.6    104.0    0.210/0.655      1.200/2.410 80x    -11.1 (-7.9%)    -14.2 (-12.0%)
...
Rendering per frame. Canvas ms is every canvas's rebuild and batching, the game's too. n/a is a stat this build doesn't record.
Phase                                 Canvas ms  BuildBatch ms  WillRender ms  Batches  SetPass Draw calls   Vertices  Mod graphics/TMP
Minimap, mod off                          0.310            n/a            n/a      212       64        240     410233               0/0
...
Mod ms per frame by part. Meshes is the mod's graphics rebuilding their meshes, which counts in Canvas ms, not Mod ms. Other is the rest of Mod ms.
Phase                                     Draw    Labels   Upright   3D text  3D rings     Input   Runways   Sharing   Missile       TTI    Supply    Meshes     Other
Minimap, mod on                          0.004     0.002     0.001     0.003     0.000     0.004     0.010     0.003     0.000     0.000     0.000     0.004     0.014
...
Worst frame ms by part: each part's costliest single frame without a garbage collection, the spikes behind a 1% low.
Phase                                     Draw    Labels   Upright   3D text  3D rings     Input   Runways   Sharing   Missile    Meshes
Minimap, mod on                          0.120     0.210     0.004     0.140     0.020     0.020     0.020     0.300     0.000     0.050
...
```

The second table is for finding where a cost comes from. **Canvas ms** is the time Unity spends rebuilding and batching all UI each frame, the game's included, so compare it with the mod-off phase like the fps. **Batches**, **SetPass**, **Draw calls**, and **Vertices** are Unity's render counters for the whole frame, and the two marker columns read n/a unless the game is a development build. **Mod graphics/TMP** counts the mod's graphics at the end of the condition's last slice, and how many of them are TextMeshPro text.

The third table splits the mod's own time per frame:

- **Draw** is drawing shapes into their meshes.
- **Labels** is placing map labels.
- **Upright** is turning markers and notes upright on the minimap.
- **3D text** is the tools' per-frame work and 3D labels.
- **3D rings** is the circles in the 3D view.
- **Input** is the tools menu and its input.
- **Runways** is the HUD callout, runway numbers and cockpit glide slope. The glide slope's line mesh counts under **Meshes**.
- **Sharing** is sending and receiving teammates' drawings.
- **Missile** is the missile estimate flying the selected missile to the target. It runs two to four times a second at **Estimate precision** Perfect and less often at the coarser settings, on a frame quicker than average when one comes, so its worst frame is the cost of one estimate.
- **TTI** is the time to impact beside your missiles in flight: picking which get a label, setting their text, and placing them by their icons.
- **Supply** is the HUD's supply tags, looking for sources twice a second and moving the tags onto them each frame, and the map's supply glyphs: overlaps four times a second, trucks and airbase supplies every 2 s.
- **Meshes** is rebuilding the mod's own meshes. Unity does that in its canvas update, so it counts in Canvas ms, not Mod ms.
- **Other** is whatever Mod ms the named parts don't cover.

The fourth table gives each part's single costliest frame. The 1% low comes from slow frames, which an average hides, so a part that is cheap on average but spikes shows up here. A frame with a garbage collection is left out, since the collection pauses whichever part happens to be running.

To cancel, press the button again. The test also stops on its own if you leave the mission, lose the aircraft, or open or close the map. Your own drawings then come back with their undo history, and the map goes back to how you had it. A route you were flying keeps the waypoint you were on. Leaving the mission is the exception: your drawings clear, as they always do when you leave.

While it runs, the test shows your drawings on the minimap and switches the mod off and on. It does this without changing **Show map tools**, **Show on minimap**, or **Enabled**, so even a crash can't leave them changed.

#### Testing with sharing

**Perf test sharing**, an advanced setting, measures what sharing costs between two PCs. `Send` sends the test's drawings, `Receive` draws none and shows what the other PC sends, and `Bidirectional` does both.

To run it, join a Steam multiplayer mission on the same team on both PCs, then start the test on each within the same half minute. Slices start on the next half-minute mark of the clock, so the two PCs measure the same condition at the same time. A test that sends replaces one note every half second while its drawings show, about as often as a busy teammate changes one.

The test uses a `perf-test` channel of its own and needs no channel set up. With Sharing on, your own drawings and your teammates' keep travelling as before. With Sharing off, your own drawings and runway choices stay local, but the test can still send emergencies.

Every test logs a **Sharing and memory** table. For each condition it gives sharing traffic per second, the time the game spends inside Steam's calls, managed memory allocated per frame (the game's too), garbage collections, and how many teammates' drawings showed.

**Perf test cycles** repeats each condition more times. `4` takes about 85 seconds, and each step up doubles it. A test of more than 4 cycles also logs each cycle's average fps per condition, so a frame rate that falls as the test runs shows up as a trend down the rows.

For unattended runs, start the game with `-nomo-perftest <mode>`, such as `-nomo-perftest bidirectional`. The test starts by itself 15 seconds after you're first in an aircraft. `-nomo-perftest bidirectional@<unix seconds>` names when its first slice measures, to line two PCs up exactly.

## Airbase abbreviations

With **Include airbase name** on, the airbases on the stock maps use these abbreviations:

| Airbase | Callout prefix |
| --- | --- |
| North Boscali Airbase | NBSCLI |
| South Boscali General Aviation | SBGA |
| Harmony Sands Airstrip | HMNY SNDS |
| Vigil Cay Naval Airbase | VGL CAY |
| Broken Atoll Airbase | BRKN ATL |
| Hogshead Airbase | HGSHD |
| Agrapol Airbase | AGRPL |
| Feldspar International Airport | FLDSPR INT |
| Maris Airport | MARIS |
| Cliffline Airbase | CLFFLNE |
| Sandrift Airbase | SNDRFT |
| Ashwood Airbase | ASHWD AB |
| Ashwood Auxiliary Airstrip | ASHWD AUX |

The mod shortens any other airbase, including those in custom missions, by the same rules:

- It drops the words Airbase, Airport, Airstrip, Airfield, and Naval.
- International, Auxiliary, Highway, Heliport, and the compass directions get standard short forms: INT, AUX, HWY, HELI, N, S, E, W.
- Every other word keeps its first letter and its consonants.

So Dustbowl Highway Strip becomes `DSTBWL HWY STRP`.

## Known limits

- Only runways at your own faction's airbases are shown.
- The HUD label hides when the runway threshold is behind the camera. It doesn't pin to the screen edge.
- If you've bound the game's Select control to the left mouse button, a click with a map tool also selects the nearest unit. The default binding is Enter. The drawing tools don't intercept the game's selection binding.
