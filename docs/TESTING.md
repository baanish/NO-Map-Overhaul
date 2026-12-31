# Testing

Automated checks come first, then in-game checks. A screenshot from one flight shows the setup it tested, not every map or aircraft.

## Automated

```powershell
dotnet run --project tests/NoMapOverhaul.Tests -c Release
```

734 tests pass. They cover:

- full map opacity from a clearer cockpit through the original view to a solid background;
- enhanced map background: the light's direction on opposite slopes, flat ground, wrapping in both directions at north, and missing, damaged or outdated height caches;
- marked runways: projecting either way along a road, rejecting bends, switching snapping off, signed grade, keeping the preview clear of the road, placing both numbers beside the strip at 5° heading intervals on both pattern sides, clearing bends beyond the ends, holding the numbers steady while panning and moving them around traffic, moving and undoing a strip, retaining its identity, and distinguishing its two-point pen record from ordinary drawings and other ID ranges;
- the arrivals panel: suggestions for the end shown and none queued by itself, pilots' picks sorted by time only for estimates on the picked end and shown as `PICK` otherwise, adding, moving both ways and removing on one end without touching another, places kept until the aircraft or its runway is gone, one end shown until nothing uses it and then the runway's other end, and its place beside the map clear of the game's HUD on 720, 1080 and 1440-line screens at every menu scale;
- the approach: nothing beyond range, the closer end from either side and over the runway, a base leg flown side-on, the nearest of parallel and crossing runways, a one-way runway giving only its landing end, and a targeted end winning at any range or with no aircraft;
- the approach line's layout: dashes, marks, and numbers in kilometres, nautical miles, and statute miles, the first mark's unit, the mark cap, and numbers and then marks hiding as the map zooms out;
- the traffic pattern's corners for a left and a right pattern to one end and a left pattern to the other, upwind 0.25 nm beside the runway on the side away from the pattern, base turning with the threshold 45 degrees behind so final is as long as downwind is wide, the slot steps pinned at 1800 m (10 s at 350 kt) and, on a carrier's circuit for an aircraft that can hover, about 617 m (10 s at 120 kt), and slots 2 to 4 moving the base and final turns out a step each for left and right patterns and on both carrier circuits, final lengthened to match, its starting side (left on land for every aircraft and away from each other on parallel runways from either end; on a carrier, left for an aeroplane and right for an aircraft that can hover, whatever the deck's lanes), and the way in by position: a straight-in from in front, a 45 degree entry from the pattern side, a midfield crossing from the other side and from behind, a carrier's orbit joined at a tangent, a carrier with the orbit off joined like a runway, counter-clockwise for an aeroplane and clockwise on the 1 nm orbit for an aircraft that can hover, none inside the circuit past either end of the runway, on downwind, on final, or on a narrow pattern's final inside 3 nm, the far side's midfield crossing kept beside the runway, on upwind, just inside the old half-offset boundary, over the runway and on across it abeam the runway until downwind, a later slot's straight-in lining up at its base turn when that's past 3 nm and at 3 nm on the hover circuit's slot 4 and its longer downwind and final getting none, an entry point already passed along the entry skipped but kept from wide of it, and the heading of the leg each joins;
- the turns: the radius policy (180 kt at 45 degrees of bank) and the circuit's size (1 nm with 120 kt turns and upwind 0.1 nm off the deck for an aircraft that can hover on a carrier, the setting with jet turns and upwind 0.25 nm off everywhere else), a quarter turn's ends and chords on its circle, turns tightening on short legs and sharing a leg between them, a rounded route's ends and turn direction, the default pattern's full turns and, with no upwind past the far end, a full crosswind turn started beside the runway, and a carrier's turn in, for an aeroplane leaving the orbit astern on the left, turning left, and rolling out on final about 2 nm out, and for an aircraft that can hover leaving on the right, turning right, and rolling out about 0.76 nm out;
- the Runway tool: a click targeting the end nearer the cursor, a one-way runway's landing end, a click on another end moving the target, a click on the targeted end, Clear, or a new mission clearing it, a click away from any runway keeping it, Flip moving the pattern side and back, Orbit and Circuit on a carrier deck held until a new target or Clear and absent on land, Slot naming the current slot and stepping 1 to 4 and round, kept by Flip, hidden while the orbit shows and back at the same place with the circuit, and reset by a new target or Clear, a right click within reach of the targeted end clearing it and anywhere else leaving it, the circuit or the orbit drawn but never both and the slot moving only the circuit, and the hover mark following the end under the cursor and going once the cursor leaves the map or the tool is switched off;
- the landing queue: the player's own slot kept with nobody else there, a pilot taking the first free slot and keeping it when one ahead leaves, a click on Slot stepping over taken slots, pilots who join at once or without hearing each other settling on one order with the earlier ticket first, a pilot joining when sharing starts and keeping the slot through a lost connection, pilots past the fourth waiting on slots of their own and moving up in order once a slot has looked free for 20 seconds, but not while picks are missing for less, a new end or aircraft joining afresh, a pilot outside the queue avoided but moving nobody, a pick's ticket sent and read back on protocol 11, a blocked pilot keeping a slot, the break pinned 900 m later a slot in the queue (about 309 m on the hover circuit) on one final, 1800 m or 10 s more to fly at 350 kt (617 m at 120 kt), and in one place outside it with the final longer instead, a waiting pilot's hold clear of the circuits, the way in for slots 2 to 4 and to the hold flown from all round without crossing a leg, and for slots 2 to 4 without entering the hold or going back to an earlier point, turning wide and steering 3 degrees off along the lane included, none on upwind or round the break, and the order's text with a 40 character name whole on the full map and cut to 16 on the minimap;
- ATC mode: a click putting a runway end in use and clicking it again or a right click clearing it, each airbase keeping its own colour on every refresh, an aircraft tracked inside 10 nm of its nearest airbase and dropped outside, over Most tracks an aircraft on short final last in the list tracked first and then the nearest, an aircraft in the air before nearer ones on the ground, two aircraft trading places at the cutoff changing no track, an aircraft keeping its place for 10 s after leaving final or touching down, a new choice once a second or when the limit changes, every aircraft tracked in the list's order up to the limit, final to either end of a runway counting as on approach but not a departure or a one-way runway's far end, a pilot counted as tracked by any track on the map, the controller's own, a teammate's or an automatic one, and a pick off the norm only when another end is in use at its airbase, with no airbase colour near the off-norm white, and the contrast colour a pilot sees for another end pinned for every palette colour and a custom blue;
- the estimated landing order: a straight-in, a base leg and an aircraft flying at the final from further out numbered by when they touch down, a go-around, a level pass, a departure, a high descent and traffic flying past or away left out, places holding between two aircraft that don't overtake, a pick deciding the end, a number showing only on its own end, starting over after a gap or a new mission, the time to slow down, four landing queue slots numbered in order from base with nobody on the holding circle numbered, and four recorded AI landings numbered right from 25 s out;
- sharing the same runway end without allocating a new record, and switching ends without changing the previous record;
- callout text, a targeted end's distance after it in each unit and rebuilt only when it shows differently, painted-number overrides, L, C and R on parallel runways (Feldspar and Harmony Sands from the game data, and three lines), the abbreviation table, and the fallback abbreviation rule;
- the drawing store: undo and redo, Clear as one step, the shape and point caps, replace, reset, save and restore, the 100-step history, and a destroyed unit taking its arrows, circles, and notes out of every step, and its waypoint out of a route under the same id, while other drawings stay;
- key modifiers: either Shift key or both matching a Shift binding, missing or extra keys blocking it, combinations requiring every other bound key, and non-Shift modifiers keeping their bound side;
- bearing, distance, and altitude text in each unit, which unit the game's setting picks, and the straight-line range, so a target overhead reads its height;
- the eraser and right-click: hit testing lines, rings, and labels where the map placed them, the topmost shape winning, reach, undoing an erase, and when a right-click is the game's, cancels, removes the tool's own mark, or deletes;
- ATC tracks: the speed in each unit, altitude to the nearest 100 ft or 10 m, a player's name split into name and callsign at its last bar, a chosen one held to 16 characters with its number kept, north as 360, the climb and descent threshold, the whole data block pinned in nautical miles and kilometres with a grid square and off the grid, the block beside formation info without the type and altitude and without an empty first line, a block changing only when its grid square does, a block whose values read the same again keeping the string it has, the runway line's name and range pinned, its airbase named without the kind of field for several airbases (`FLDSPR 06L`, `DSTBWL 16`) with Ashwood's auxiliary field kept apart, a carrier by its short name, and the HUD callout keeping the long form, the line showing only while a runway end is targeted, a click tracking and a second dropping, undo of both, the ground and other units refused, a click taking the aircraft in reach over a nearer ground unit, the track and drawing limits' warning, a track going with its aircraft beyond undo's reach, refreshing once a second with the trend since the last refresh, the aircraft's telemetry read only on the frames a block refreshes, a unit change rebuilding at once, the ring and block drawn in each track's colour and kept through a recolour, the block under the aircraft in the 3D view and its setting, the 3D block shortened only on the aircraft formation info shows on while the map block stays whole, a teammate's track built from this game and hidden while unreadable, the shared track carrying only the aircraft's id and colour, one block per aircraft with your own first, a redraw when a block fills in or hides, a track shown at the last known position while its fix holds and its grid square named and runway line measured from there, a log line per track event, the block's corners and leader, a track drawn in the off-norm colour while its pilot's pick is off the norm and as placed once it's back, and the off-norm track's second ring on a track of every palette colour, white included, with the runway line unchanged, and the glide path scale beside the block on final in the block's units, kept through a recolour, with the block's text unchanged;
- the cockpit glide slope: gear-up range abeam and beyond both runway ends at 4 NM, the cutoff at 1, 2.5 and 10 NM, turn heights in feet and metres at the map's arc midpoints, the bend from 1,500 ft into the 6% descent, touchdown, a flipped and delayed base, no aim circle past touchdown or far outside the pattern, and flown legs dropping off until touchdown is passed;
- the glide path scale: on final pinned at 9.9 and 10.1 nm out, past the touchdown point, either side of 10 degrees off the centre line and of 150 m close in, a 29 and 31 degree heading off the runway's and flying away, 10 m up and an aircraft on the ground, and a landing direction of any length; the caret's share of full scale, clamped at 100 m, and the label pinned in feet to 10 ft and in metres to 5 m, signed, with zero unsigned on the controller scale and signed for the pilot; the pattern's height pinned at the final turn, halfway along base, where the descent starts, level on downwind, and with a long final raising the cap; the pattern's reading pinned on downwind and base of a left-hand circuit, a slot 4 circuit, both sides of the hand-over halfway through the base turn, 44 and 46 degrees off downwind, 59 and 61 degrees off base, either side of half the offset off downwind, level on upwind and crosswind, nothing on the runway or ground, and the pilot's deviation in both unit systems, height above the runway on final, the same reading over a hill, a valley and level ground at a runway 800 m up, a reading below the runway over a valley, and nothing on ground above the runway;
- ATC tracks: the speed in each unit, altitude to the nearest 100 ft or 10 m, a player's name split into name and callsign at its last bar, north as 360, the climb and descent threshold, the whole data block pinned in nautical miles and kilometres with a grid square and off the grid, the block beside formation info without the type and altitude and without an empty first line, a block changing only when its grid square does, the runway line's name and range pinned, its airbase named without the kind of field for several airbases (`FLDSPR 06L`, `DSTBWL 16`) with Ashwood's auxiliary field kept apart, a carrier by its short name, and the HUD callout keeping the long form, the line showing only while a runway end is targeted, a click tracking and a second dropping, undo of both, the ground and other units refused, a click taking the aircraft in reach over a nearer ground unit, the track and drawing limits' warning, a track going with its aircraft beyond undo's reach, refreshing once a second with the trend since the last refresh, a unit change rebuilding at once, the ring and block drawn in each track's colour and kept through a recolour, the block under the aircraft in the 3D view and its setting, the 3D block shortened only on the aircraft formation info shows on while the map block stays whole, a teammate's track built from this game and hidden while unreadable, your own and a teammate's track still refreshing for the maps while drawings are hidden in the 3D view, the shared track carrying only the aircraft's id and colour, one block per aircraft with your own first, a track hidden by Other channels opacity leaving the map to the next one and keeping its 3D block, a redraw when a block fills in or hides, a track shown at the last known position while its fix holds and its grid square named and runway line measured from there, a log line per track event, the block's corners and leader, a track drawn in the off-norm colour while its pilot's pick is off the norm and as placed once it's back, and the off-norm track's second ring on a track of every palette colour, white included, with the runway line unchanged, and a pilot's emergency line above the grid square on your own and a teammate's track, gone once it clears;
- emergencies: MIN FUEL from 15% fuel, no low fuel notices with map tools off, PAN PAN on a damaged engine, a failed one with another running, or any part gone, MAYDAY with every engine failed or more than 12% of parts gone, a propeller not counted as an engine on a CI-22 or a VL-49, the order MAYDAY, PAN PAN, MIN FUEL, landing clearing every status, each status's block line and its colour (red for MAYDAY and PAN PAN, amber for MIN FUEL, on that line alone, finding the line by its text), a status reaching teammates on any channel or none, and an engine whose event can't remove a handler failing a single read, with the other engines unhooked, its leftover handler ignored, and the next aircraft's emergency read;
- the Client-Side Renamer's alias list: a row found by SteamID then by Steam name, enabled or not, a learned callsign added once as a disabled row with every other field kept, a list in another schema read but never written, a list the Renamer would refuse (an empty display name, a SteamID that isn't an individual account's in canonical form, a duplicate SteamID, a row with neither SteamID nor Steam name, a duplicate Steam name) never written, and text that isn't the list ignored;
- the Racetrack tool: three clicks placing one pen line, the fix and both legs and turns pinned for a right-hand and a left-hand pattern, the arrowhead's arms behind its tip halfway along the inbound leg, the start clicked again cancelling, a third click on the inbound leg's line placing nothing, and the pattern sent and decoded as a pen line point for point;
- recolouring: a drawing taking the picked colour as one undo step on its own channel, one already that colour left alone, every shape keeping its geometry and text, and the preview redrawing when the colour changes;
- the eraser with shared drawings: picking the nearest of shared and local shapes and breaking ties, skipping invisible geometry while a shape at alpha 1 stays selectable, passing over a drawing Other channels opacity hides to erase or recolour the visible one beneath, but not one it only dims, refusing a read-only shape under an overlap, permission changing while the cursor stays still, refusing a stale reference, safe callback defaults, and remote requests keeping received drawings and local history;
- who drew the drawing under the cursor: a teammate's owner by name, no one for your own, `Teammate` when the roster has no name, and one roster lookup per drawing pointed at;
- the waypoint route: when a waypoint counts as reached or passed, advancing, restarting, progress across undo, an erase, and undoing back to an older route, progress coming back after the perf test, a destroyed unit's waypoints leaving the route with the same waypoint next from every place along it and on a route erased or replaced before the kill and undone back, no undo or redo bringing one back, a route left empty going, the numbered drawing, the 3D label text with time to go, a route of plain clicks sharing to its channel in the bytes 0.7.6 sends and a teammate flying it, a teammate's route flown only while the player has none with its progress kept as it grows, loses a destroyed unit's waypoints, or resumes after a personal route or another teammate’s route, a teammate's route keeping its next waypoint when sharing or their connection restarts but not after a side change, a reused drawing ID starting a new route at WP1, and the flown teammate route being the one sent or changed last, also after a newer one is erased, and never a blocked teammate's;
- the pen: point spacing, simplifying, the point budget, straight drags and switching to and from freehand, releasing Shift without moving the pointer, extending the current stroke after undo or cancellation, Shift-click with map drift or slight cursor motion, extending or cancelling at the drawing limit, finishing a drag when undo frees a slot, and erase;
- text notes: typing, Escape, Backspace, the length cap, and placing, and sizes: the S to XL buttons saving the size, the preview and the placed note drawn at it, a recolour keeping it, and each size's scale of Text size pinned (0.8, 1, 1.4 and 2);
- notes on units: a click putting the note on a unit, following it, reading lost while stale and resuming, going when the unit is destroyed, undo, redo, and undoing a Clear never bringing it back, and a note still being typed when its unit is destroyed keeping the keyboard and saving nothing;
- bearing and range, and circles: clicks and drags, cancelling, holding the centre unit for the tooltip, outer-edge radii and snap windows, the named preview, Alt bypass, and double-tapping Circle to place the weapon ring or warn when none is visible; short names with full-name fallback, the largest local or shared circle alone carrying the name, and undo, redo, and erase moving it without affecting Text notes; a named circle using one slot, following its unit, and showing its 3D label only with its ring; the unchanged circle packet, and double-tapping Bearing/range to measure from your aircraft;
- pilot maps: runway numbers staying at their thresholds, airbase names moving with their supply symbols, every waypoint number and measurement fitting on a crowded minimap, waypoints and bearings taking priority over radii, numbers fitting between aircraft, a range using a free diagonal, a bearing clearing a circle at the tail of its arrow, moving before wrapping and wrapping before shrinking, keeping the least overlap clear of aircraft, notes keeping every word and typed break, a centred note wrapping to clear the rim of a smaller circle, stable sizing, searching in priority order across frames, clearing route legs and circle rims, the signed height keeping its gap from a turning aircraft and changing sides to clear the path, distance labels following their marks, an icon at the minimap edge, and switching back to ATC mode. Circle previews and placed radius labels clear their rings in both modes;
- label placement: each kind's candidate slots, the radius of a circle being placed staying above the cursor and inside the map and going below the cursor at the top edge without flipping back and forth, a note beside its unit's icon, priority order, keeping a slot, leaders, a label drawn twice, crowded bearings, the minimap's upright and relayout steps, the spatial index choosing every slot a brute-force reference chooses, and which notes may share a glyph batch without changing which draws over which;
- the tools menu: placement inside and outside the map at scales from 0.75 to 1.5, the outline and hit areas, the two-column tool grid, short and long hints across the full column, Text sizes, Waypoint and all six Runway options, both channel headings and counts with ten long names each, scrolling at maximum scale, the paired player list and Block buttons over two pages, hidden tools and their shortcuts, opening on the last visible tool, sharing states and version warnings, channel stepping and when the draw-to band shows;
- the PLAYERS roster: only paired teammates, those broadcasting on the drawing channel first, then by name, blocked players last, each row saying what the teammate broadcasts or only receives among this side's channels, `Teammate` for a name the roster doesn't have, six rows a page, and the saved block list keeping distinct non-zero Steam IDs, with block and unblock adding and taking out one;
- the channel list: counts and names from paired broadcasters on the current side, blocked players left out, stale rows rejected, Receive, Broadcast and Leave preserving other edits, both ten-channel limits, and five quick changes reaching a peer in one new handshake. A separate check fills the session limit and verifies that a known peer keeps trying until the window opens;
- channel privacy: private notes use the free tenth shortcut without displacing a channel. Tests check all four packet kinds, a shared channel with the same name, undo, redo, team changes, sharing restarts and private track logs;
- Channels on your side: long names stay clear of the buttons, counts match the listed teammates, or four with the Steam name under each while anyone listed has a chosen name, no taller than the six, and the buttons reflect the live lists, limits and unsaved edits;
- the author label beside the cursor: its offset at two screen sizes, flipping at the map's right and bottom edges, keeping clear of the menu, and staying inside the map;
- the custom colour picker: hue, saturation, and brightness to RGB and back for every palette colour and a sweep of bytes, where a press lands on the wheel and what a drag past its rim picks, the wheel texture's colours and edge, and the saved `#RRGGBB` list skipping invalid entries, keeping six, adding and removing a slot, and adding no copy of a swatch's colour;
- existing channel lists: names and shortcut order survive the update, saved colours stay put and missing ones take the current drawing colour only once;
- each channel's drawing colour: the saved `channel=#RRGGBB` list finding a channel by its exact name, none for a channel not listed or the local channel, skipping malformed entries, a new pick replacing the channel's old colour and moving it first, opaque, and the oldest inactive colour dropping past 20 without losing an active channel’s colour;
- the perf test's frame statistics, report, slice order, per-part timings, and typical and heavy drawings, longer tests keeping the slice order and settle times, sharing modes starting on a shared half minute, the `-nomo-perftest` flag's mode and start, and the sharing table and per-cycle lines;
- a failing drawing pausing for 1 second, doubling to 60, and resetting after 30 healthy seconds;
- each part's worst frame, leaving out a frame that had a garbage collection;
- the performance log's detail and teammates lines: render counters reading n/a where unmeasured, rebuild and ring counts starting over each window, mission time, each teammate's drawings held and shown, Steam's session status or n/a, and teammates not ready with no traffic folded into a count;
- 3D ring projection: near-plane and screen-edge clipping, heading, the chord count, moving a ring instead of rebuilding it, and thousands of random rings matching a reference copy of the earlier algorithm;
- the shared mesh the 3D ring shader places: both ends of each chord decoding to the same pair of points, and each triangle joining neighbouring lanes of one chord;
- a line keeping its mesh when the drawing has only moved: a pan within float rounding keeps it, a short segment turning round inside the point tolerance rebuilds it, and so does a line doubling back;
- tracked positions: live, stale at the game's last known position rather than an older one seen live, lost, first seen stale, and never known;
- the wind readout: the arrow pointing downwind, the label's from bearing and speed in each unit, and `CALM` under 1 kt;
- formation info on hover: range, closure, and relative altitude from the offset and both velocities, closing, opening, abeam, and crossing; range, closure, and altitude text in both unit families; the ETA policy's dash below 5 kt of closure, opening, and from an hour up; and two pinned readouts;
- the formation range limit: the exact distance cutoff, no cutoff at Unlimited, the slider's finer steps near the player, and the same limit displayed in all three distance units;
- weapon ETA: the `BOMB` label to one decimal place and the `TOF` and `TTI` labels in whole seconds, no timer for an empty station, guns or a selection other than one target; the pre-launch estimate's `TOF ~23s` label and its blank outside the HUD's `MIN` to `MAX` range; a hidden turn leaving ETA and TOF unchanged until the next fix, timing to a fixed point after 30 seconds of drift or on reaching sea level, a first sighting of a stale track, a stationary fix and a missile with no useful closure; a fired missile's label counting down the estimate it was fired on, and range divided by closure standing in without one; which missiles get a label: the newest of each type at each target, at most four, the soonest to hit; labels that would overlap stacked just below one another;
- supply tags: the two nearest ammo and the two nearest fuel sources within range, chosen per kind; trucks bunched on screen sharing one tag with their total stock, and a fuel source never joining an ammo tag; a bunch short only when no one source covers the rearm; the `!` when a source holds less than the rearm needs and never for a full aircraft; the rearm need counting missing rounds by mass and skipping cargo and massless stations; and the tag text;
- the missile flight model: a straight shot matching the rocket equation, a blank when the missile slows below its self-destruct speed short of the target, longer times off the nose and shorter against a closing target, a blank against a target it can't catch; and twelve launches recorded in game (two IRM-S2, three AAM-29 Scythe, one ARAD-116, four AGM-68, two Tusko-B), each predicted time pinned and within 5% (at least 0.5 s) of the time the missile flew, and within a second at Estimate precision ±1 s and a second and a half at Rough; and the cost of one estimate, under 0.15 ms for the longest of those shots and under 0.06 ms for the shortest, with nothing allocated beyond the flight it starts;
- sharing's security checks: a Steam ID listed twice or on another faction getting no drawings, a flooding teammate or stranger leaving the receive budget to honest teammates, and a snapshot with the wrong session or an old sequence rejected before its drawings are decoded or cached;
- note text: line and paragraph separators and text-direction controls rejected when typed, sent, and received, and characters the font lacks shown as one question mark each, surrogate pairs included;
- settings migration from a real 0.4.0 file, a new value winning, changed keys carried to the game's controls once and their ids pinned, and dropping obsolete settings including text outline width and the missile estimate's old switch;
- each release's one-time look switch (0.6.0's, and 0.7.0's for the approach line's colour): a setting saved at an old default moving to the new one, one a player changed staying, the new defaults pinned, and a file a release already marked keeping that release's and earlier old values, with no other key touched;
- carrying settings over from the Baanish UI Improvements file on the first start, without the missile arrows, and never over settings already saved.

The 0.6.0 sharing tests also cover:

- channels: ten-channel parsing, stepping the drawing channel round the Broadcast list both ways, leaving `atc` and rejoining without ATC mode restoring drawing or erase rights, separate Broadcast and Receive routing, ten disjoint channels in each list, a list update with either direction invalid changing neither list nor the selection, unchanged canonical subscriptions keeping peer-session identity on a repeated Apply, switching between Receive and local drawing, channels kept through edits and history, old-team history made local-only, Broadcast receiving implicitly when the Receive list is empty, and controllers exchanging runways and receiving pilot picks with empty or full Broadcast lists;
- the wire format: all five binary shape types, pen dots included, a shared runway pick keeping its airbase, runway end, slot, side, and pilot, a shared runway in use keeping its airbase and runway end, a shared emergency keeping its pilot and status and rejecting any other status byte, every drawing kind shared with unit-linked, fixed, and mixed anchors, exact zero positions and elevation for wire anchors, rejecting nonzero anchored fallback data, literal note text and whole Unicode input, a note's size in the low two bits of its alpha for each size, opaque on arrival and within 3/255 of opaque on the wire, an M note's alpha byte unchanged and a note with no size read as M on both ends, notes of only whitespace or Unicode format characters rejected on encode and decode while joined emoji and mixed Unicode text survive, strict packet and geometry limits, maximum canonical control-frame sizes, header-only version checks, protocol versions 2 through 9 rejected on every packet kind and told apart from malformed data, and malformed, mutated, and truncated data;
- received drawings: channel changes keep matching drawings until replacement or expiry, with blocks, departures and resets taking effect during pairing; unit circles and notes placed on the recipient's tracks, unknown versus stale anchor visibility, received drawings split evenly between teammates with distinct IDs for hidden drawings, a blocked teammate's drawings hidden at once, their share of the pool going to the others, and shown again on unblock, stable remote drawing IDs, content and order changes, owner isolation, reset isolation, and a controller's runway in use kept like a drawing;
- budgets and floods: received-snapshot cadence, change costs including ID rotation, budget refill and deferral that still delivers the newest snapshot, the per-peer byte window, a simulated ten-second attack of changing 100-note snapshots with rotating IDs at 5 Hz, a stall's backlog received up to the flood limit, receive and nonce churn budgets surviving a restart, and quarantine surviving a timeout and a roster rejoin, with its 64-ID stop condition and local reset;
- sending: the oldest drawings that fit when a snapshot is over them, snapshot retries, three consecutive send failures and the exact 30-second retry deadline, nonce rotation, heartbeats reporting the newest snapshot a teammate holds, and unchanged heartbeat references and versions;
- pairing: faction and mission epochs, simultaneous and repeated handshakes, a session nonce asking for display names, which an older release's never does, a heartbeat Hello crossing a one-sided restart, sparse probes to teammates not yet known to run the mod that channel changes don't renew, version warnings that survive channel changes and clear on a compatible Hello, a teammate whose Hello arrives after the probes ran out pairing despite a lost acknowledgement, late incoming handshakes after three exhausted capability attempts, recovery from a dropped confirming acknowledgement, reconnect and expired-peer replay rejection, and a full teammate roster told apart from invalid peer data;
- display names: which characters and lengths are allowed, the packet's exact length, a tag character in one rejected as malformed, names going only to a paired build that asks for them, the 5-second refresh and 15-second expiry, replacing and withdrawing, refusing a name from another session, mission or team or a replay, a typed name counting after two seconds and a cleared one at once, the name from before sharing stopped not going out again, the Steam name showing instead of a name that matches another player's Steam name, alias or chosen name, two that match or that the chat filter masks alike both giving way, an alias kept over a chosen name, one announcement per batch of changes with a listener that throws passed over, and the chat filter running again only when the name or the setting changes;
- editing and erasing: edit requests limited to drawing IDs actually sent and to both players' channel lists, both broadcasters required for collaboration, peers built read-only by default, delivery through Receive without publishing or erasure, shared BRA erase permission revoked and restored, and erase eligibility during cooldown and sequence exhaustion.

BRA rendering tests pin map and HUD measurements to positions the receiver provides. Received arrows read lost at the last known position and hide only for a unit never known, and local lost-track labels stay. Teammates' drawings stack in the order the teammates first sent them, through edits, until one pairs again. These tests don't run Unity's faction lookup. Scheduling tests pin the 200 ms deadline, five polling ticks across 120 frames, and no catch-up burst after a stall. The received-drawing store accepts 32 owners and rejects a 33rd. The wire format accepts five 50-waypoint routes and rejects a sixth route or a 51st waypoint.

The reused encode and receive buffers keep each packet's bytes apart and reject a length past the packet or the buffer. The allocation-free channel-name check agrees with configuring that name. A snapshot readdressed to another teammate matches one encoded for them byte for byte. A teammate's unchanged drawings come back as the same objects from one snapshot to the next, never across teammates' sessions and never once shown on the map. With that cache primed, truncated and randomly damaged frames decode or fail exactly as without it, and records spliced from it still fail the snapshot's point cap and duplicate-ID checks. A receive test double pins 32-message native batches, the 128-message global window, exhaustion leaving a one-shot erase queued without releasing it, partial-window dequeue sizes, and reset.

After restoring the test project, run the focused sharing and collaborative erase tests:

```powershell
pwsh ./tools/Test-Sharing.ps1
```

The script builds first and stops at the first failure. It runs the game-free state logic, not native Steam sends, receive queues, or live roster admission.

Network-log tests pin silence while disabled, invariant timestamps, 128 event lines per five seconds, suppression counts flushed during idle updates, no catch-up windows after a stall, and disabling and re-enabling. They run the log limiter without Steam or Unity.

Steam callback ownership tests reject foreign outgoing and incoming handles, including a second connection to the same peer, and invalid handles. They keep the gameplay listener's full connection lifecycle, and its terminal cleanup when listener metadata is missing. Recovery tests pin an accepted send that later fails asynchronously, duplicate callbacks, the exact 30-second deadline, one probe per mission to an unknown peer across failures, an incoming Hello during backoff, and recovery for a peer that was compatible before.

After building the plugin, this script checks the installed Mirage callback signatures and fields, then calls the compiled ownership prefixes with synthetic Steam handles:

```powershell
pwsh ./tools/Test-SteamConnectionOwnership.ps1
```

Its seven offline cases cover owned, foreign, invalid, and terminal callbacks. It makes no native Steam calls and applies no Harmony detours, since installing the patches needs the game's Mono runtime.

The suite doesn't start Unity or the game. It doesn't cover drawing, map scale, font borrowing, input handling, 3D label stacking, the perf test switching the mod and map, or game-version compatibility.

## Channel subscriptions and private notes

Two players on the same side started with no channel in common. At 1920 x 1080 and menu scales 1 and 1.5, Channels showed all three of the other player's Broadcast channels above the local lists. Receive, Broadcast and Leave changed the saved lists without applying a draft colour, a typed name, an added channel or a change to the sharing switch. Blocking removed all three rows and unblocking restored them.

With sharing off, Draw to Channel 10 selected private notes and a circle drawn there left the outgoing list empty. With ten channels in each list, the page showed Full and explained why private notes had no slot. At scale 1.5 the page scrolled to Apply and Cancel, and Draw to Channel 10 still selected the tenth Broadcast channel.

## Tools menu

On Nuclear Option 0.35.4 (build 27635720) at 2560x1440, the Tools action (`H` by default) closed and reopened the menu on Pen. The drawing channel stayed visible while closed. Picking a colour changed the drawing colour, and **+** opened the custom picker. Adding and removing a Broadcast channel took effect on Apply. Both Sharing and ATC mode switched on and off.

The grid showed all ten tools. Text showed four sizes, Waypoint showed Skip and Restart, and Runway in ATC mode showed Place and Move. A drag between thresholds placed a runway. It disappeared on Undo, came back on Redo and disappeared on Clear.

In a two-player loopback mission at 1920x1080, the grid, the open Players list and the Channels page fit on screen at menu scales 1 and 1.5. The list showed one paired pilot broadcasting on `viper`. Block changed the row to `blocked, hidden from you` and Unblock restored the channel. Both games stayed connected.

Channels showed `viper` and `command` under Broadcast and `tower` under Receive. Adding and removing `guard` under Receive and `falcon` under Broadcast changed the saved lists on Apply. Switching back to `viper` dimmed the circle drawn on `command`. Recolour changed the route to cyan and previewed the circle in magenta.

The layout tests cover two pages of players, two lists of ten long names at scale 1.5 and the six buttons for a carrier approach with marked runways enabled.

## Marked runways

On Ignus in game build 27635720, both ends snapped to a road on a heading of 095°. Picking 10 showed 10 and 28 beside the strip, clear of the bend past 28. Both numbers stayed full size and 14 icon units from the centre line on the full map and minimap. On the minimap they moved together to the other side to clear the upwind leg.

On Heartland in game build 27635720, the drag read `Road  0.9nm  055°  grade +0.1%`. The full map and minimap showed 06/24 along the road and 10/28 off the road with snapping off. Picking 06 drew its circuit. On final, the KR-67's cockpit showed the approach and `RWY 06` at 2.5 then 1.9 nm. Moving the strip 1,100 m south moved the selected threshold and pattern with it. Erasing it removed the pick and cockpit guide, leaving 10/28.

With marked runways on both sides of a two-player loopback mission, the pale drag readout sat clear of the road in a hollow frame. The other pilot received 06/24, picked 06 and saw the circuit and cockpit guide. The owner received the pick. Moving the strip 1,100 m south shifted the other pilot's map and cockpit thresholds by the same distance. The label layout kept 06 active and 24 at the far end. Erasing the strip cleared both numbers, the pick and the guide.

In a separate loopback mission, 0.7.8 received the strip as a two-point pen line. It accepted the pilot's pick and the controller's runway in use without assigning an airbase, then received the move and erase. The straight pen line drawn on 0.7.8 stayed a pen line on both maps.

## Enhanced map background

On game build 27635720 at 1920 x 1080, the full map showed relief on Heartland, Inverno Highlands and Ignus Archipelago. The light compass sat above the wind, clear of the grid readout and the side controls. Turning it moved the light without panning the map. On Heartland and Inverno, dragging from the compass with Pen selected left the map centre and the drawing count unchanged.

With **Enhanced map background** left off, neither terrain shader loaded, no light compass appeared and the mod created no terrain cache. Switching it on in flight shaded the southern approach to Agrapol and the mountains around Tyrzo. Roads, airbases and labels remained visible in green and greyscale. The minimap showed the same relief without the compass. Switching it off restored the original material and released the terrain textures and shaders. Switching it back on reused the saved heights.

One click on the left of the compass changed 315° to 300°. A fresh game process started at 300° with the saved value. With Pen selected and menu scale at 0.75 and 1.5, the compass stayed above the wind and clear of the Tools menu. At 1.5 the menu covered part of Agrapol in this view.

## Map text

At 2560 x 1440 with the default UI scale, the canopy no longer showed through the Pen hint, Channels or the custom colour picker. The dark letters on green fills were faint at normal weight. With the heavier ink, `On`, `Apply` and the selected tool's key were readable.

Compared with 0.7.8 on game build 27635720 at the same resolution and scale. Runway 16, Agrapol Airbase and Dustbowl Highway Strip had no dark edges. The wind readout showed `CALM`. Waypoint 2 had no frame or fill on either map. The bearing `063° 4.1nm` and the radius `1.8nm` had thin, hollow frames. The circle's line crossed the radius, making it hard to read. The KR-67 Ifrit data block kept its dark fill and coloured frame.

Compared three tints and stroke weights for `Hold east` in green, red and cyan over light, dark and busy ground on the default and greyscale maps. The middle weight kept the three colours distinct and made the letters stand out over the terrain without an outline.

The game's grid lines still cross the labels. At 2x zoom, runway 34 overlapped Dustbowl Highway Strip and 36 overlapped Sandrift Airbase both before and after the text change.

## Pilot label placement

On Nuclear Option 0.35.4 at 2560 x 1440, a flight into Sandrift runway 36 had a four-waypoint route, a bearing arrow, two circles and a note. With 0.7.8 at 2.5x zoom, the names covered 36 at Sandrift and 34 at Dustbowl. The Sandrift ammo symbol touched the note.

On the colour and greyscale full maps, the names and supply symbols cleared the runway numbers and the note. The route still ran through 36. In both views and on the minimap, waypoint numbers 1 to 4 and `297° 3.0nm` cleared the aircraft and drawing lines. The note read `Hold east of field` at the centre of its circle. The circle radius and vehicle range both showed. With ATC mode on in an earlier flight, both radius labels cleared their circles and the track blocks kept their fill.

With six more aircraft and two more circles on the minimap, the bearing slid to the tail of its arrow, clear of the cyan circle. All four waypoint numbers, the note and all four circle captions stayed visible. The two added radii used the smaller size. The arrow crossed the edge of the `0.6nm` caption. No label box overlapped another label or an aircraft image.

The signed height sat 4 pixels to the right of the aircraft image, level with its centre, in all four views. It read `-30ft` on both full maps and the ordinary minimap, then `+30ft` after the aircraft flew on. In an earlier flight it stayed visible for all 392 frames sampled on the full map and 374 on the minimap.

## In-game checks for 0.8.0 beta 1

These ran on Nuclear Option 0.35.4 (game build 27635720), except where a row names another game build. Rows marked "two games" or "four games" ran copies of the game on one PC with the loopback build, which shares without Steam. Some teammates in the landing queue were put in locally.

**Build** says which code ran. "Beta" is the code in the beta's DLL. "Earlier" is a build from before the landing queue's pattern changed shape, and the code that row covers hasn't changed since.

### Landing queue

| Check | Build | Result | What showed in game |
| --- | --- | --- | --- |
| Joining and leaving, four games | Earlier | PASS | Pilots who joined at once each got their own slot. The order came out right after a pilot left or ejected, a change of runway end, sharing turned off and on, a channel change and a block. It also did after a 24 second drop, with four pilots in the four slots and nobody waiting. |
| Waiting behind a pilot who has the queue off, two games | Earlier | PASS | The waiting pilot didn't take the slot in use after one channel change, or after three in ten seconds, when the other game turned the third one away. After its owner ejected, the slot was taken 20.2 seconds later. |
| Waiting, four games | Earlier | PASS | The waiting pilot kept their place through a channel change, and moved up when a slot came free. |
| **Slot** button, two games | Beta | PASS | Each click moved to the next free slot, and both games showed the same order. |
| Mod turned off and on, two games | Beta | PASS | Turning the mod off gave the slot up. Turning it on joined behind the other pilot. |
| Slots given late | Beta | PASS | Slots 2 to 4 were given in flight. On the run in, over the runway and on final there were no dashes. Past the runway's far end, slots 2 and 3 were led across to the pattern side first, and slot 4 got no dashes, because its break is further out. Well off to either side, the dashes led back out and round to the run in. From the holding circle only slot 3 was tried, and its dashes led round to the run in too. |
| Time to the threshold | Beta | PASS | From 3 nm before the runway end, flown level at 355 kt, slot 1 took 135.6 seconds, slot 2 143.3 and slot 4 162.8. That is 7.7 and 27.2 seconds after slot 1, against 9.9 and 29.6 worked out for that speed. Slot 3, flown at 404 kt, took 127.9, less than slot 1. |
| Way in through the holding circle | Beta | PASS | A slot 2 pilot coming in from the pattern side followed the dashes across the circle. |
| Jet's circuit on a carrier | Beta | PASS | The breaks for slots 1 to 4 were 900, 1,800, 2,700 and 3,600 m past the deck's far end. |
| VTOL circuit on a carrier | Beta | PASS | Final was 1,900 m in every slot, and the breaks were 900, 1,200, 1,500 and 1,900 m past the deck's far end, to the nearest 100 m. |
| Orbit on a carrier, two games | Beta | PASS | A pilot who went into the orbit gave up their slot. The pilot behind doesn't move up by themselves and has to click **Slot** to take it. |
| Cockpit guidance | Beta | PASS | In slot 4 it matched the pattern on the map. |
| Moving up from the hold, two games | Beta | PASS | Both pilots waited, and each took a freed slot about 20 seconds after it came free. |
| Controller's view, two games | Beta | PASS | A slot 2 pilot in the queue showed with a 4,600 m final and a break 1,800 m past the runway's far end, and with the setting off, 6,400 m and 900 m. A waiting pilot showed as the holding circle. |
| Order label | Earlier | PASS | With short names, 22 and 40 characters, it stayed clear of the final approach line and its distance numbers on both sides of the runway. On the minimap it did at the three headings that had the runway in view. |
| 0.7.8 pilot ejecting, two games | Earlier | PASS | The slot went to the waiting pilot about 20 seconds later. |
| 0.7.8 teammate, two games | Earlier | PASS | With either version hosting, drawings went both ways and the two stayed paired. The 0.8.0 pilot took slot 2 behind the 0.7.8 pilot and kept it when that pilot changed slot or cleared. |
| 0.7.7 controller, two games | Earlier | PASS | The controller saw the queued pilot's longer final. |

### Display names

| Check | Build | Result | What showed in game |
| --- | --- | --- | --- |
| Names both ways, two games | Earlier | PASS | `Baanish \| Reaper 5-1` and a full 40 characters arrived. Changing, clearing and retyping a name worked. Half-typed names and a name with a tag weren't sent. |
| Falling back to the Steam name, two games | Earlier | PASS | It came back when two players chose the same name or one copied a Steam name, and the chosen names returned when that ended. |
| Hiding names, two games | Earlier | PASS | The game's chat filter, blocking a player and turning **Show teammate display names** off each hid the name, and undoing it brought the name back. |
| Sharing turned off and on, two games | Earlier | PASS | The name went within 17 seconds. A name typed while sharing was off was the first one sent when it came back on. |
| Where names show, two games | Earlier | PASS | A label beside a drawing showed all 40 characters. The Players list showed `Baanish \| Reaper 5-1` whole with the Steam name under it, and shortened a 40 character name. The track block shortened it to stay inside its box. |
| 0.7.8 teammate, two games | Earlier | PASS | The typed name was in neither of 0.7.8's logs. |
| 0.7.7 teammate, two games, game build 27560655 | Earlier | PASS | Drawings went both ways, and no name was sent to it. |
| Opposing player, two games, game build 27560655 | Earlier | PASS | The two never paired, and no name was sent. |

### Fixes and drawing

| Check | Build | Result | What showed in game |
| --- | --- | --- | --- |
| Shared route loses a waypoint, two games | Beta | PASS | The route's first waypoint went, 3 points to 2. The teammate's guidance stayed on the same unit, now numbered WP1 instead of WP2. |
| Place on a shared route, two games | Beta | PASS | After a channel was added, the route left and came back, and the teammate was still heading for WP3 of 3. |
| Newest shared route erased, two games | Beta | PASS | Guidance went to the other route, which had changed most recently. Two of the teammates were put in locally. |
| Note on a destroyed aircraft | Beta | PASS | Pressing Enter after the aircraft was destroyed saved no note. |
| Erasing with **Other channels opacity** at `0` | Beta | PASS | A right-click erased the line in view and left the hidden one. |
| Track on another channel with **Other channels opacity** at `0` | Beta | PASS | The aircraft showed its automatic ATC track. On 0.7.7 the same check left an empty plate and no track. |
| Clicks and drags on the map | Beta | PASS | Clicks selected a unit, added a waypoint and placed an arrow, and right-clicks erased a drawing and gave a move order. A 6 km Pen drag drew 6.0 km and a 4 km Circle drag a 4.0 km radius, with the map still. The Waypoint tool's drag panned the map and placed nothing. In another run, a 17.82 km Pen drag and a 13.24 km Circle drag also came out full size, and the same kind of drag with no tool moved the map 392 px. |

### Over Steam, two PCs

One PC hosted a private game and the other joined it, on two Steam accounts. Both ran the beta's own DLL.

| Check | Result | What showed in game |
| --- | --- | --- |
| Display names | PASS | Names went both ways. A changed name and a cleared one arrived, and a copied name fell back to the Steam name. The Players list kept the Steam name. |
| Beside the Client-Side Renamer 0.3.0 beta | PASS | A name set for a player in the Renamer won over the one they shared, and gave way when it was removed. |
| Without the Renamer | PASS | Chosen names showed in the mod's own places, and the game's labels kept the Steam name. |
| Landing queue | PASS | The two pilots took slots 1 and 2, also after one left and came back. Joining at the same moment gave them different slots. |
| Received names on disk | PASS | None of the names received was in the 103 files searched, all written during the session. |

Not checked in game on this build:

- a drop of 20 seconds or more while a pilot is waiting for a slot. On an earlier build, which waited 10 seconds before giving a free slot away, a waiting pilot took slot 1 for about 3 seconds during a 24 second drop and gave it back afterwards. The beta waits 20 seconds;
- any dropped connection on the beta's own build or over Steam;
- more than two PCs over Steam;
- the landing queue's cockpit guidance for slots 1 to 3;
- the holding circle moving with a ship.

## In-game checks for 0.7.8

The released 0.7.7 and the same code with the 0.7.8 fix ran the same mouse drags on Nuclear Option 0.35.4 (game build 27635720), in single player with the full map open. Neither log had an error from the mod.

| Drag | Mouse moved | 0.7.7 | With the fix |
| --- | --- | --- | --- |
| No tool | 402 px | Map moved 382 px | PASS: map moved 382 px |
| Pen | 431 px, 17.82 km | Map moved 420 px, stroke 0.45 km | PASS: map still, stroke 17.82 km |
| Circle | 320 px, 13.24 km | Map moved 304 px, radius 0.66 km | PASS: map still, radius 13.24 km |
| Waypoint tool | 402 px | Map moved 382 px, no waypoint | PASS: map moved 382 px, no waypoint |
| From the colour wheel | 300 px | Map moved 285 px | PASS: map still |

A click with no tool still selected a unit, and a click with the Waypoint tool still placed a waypoint, in both.

Only a dragged circle went wrong on 0.7.7. In a normal install of 0.7.7 on 0.35.4, clicking the centre and then the edge drew the circle correctly, seen by hand.

With no unit selected, a right-click during a Pen drag dropped the stroke, and the map stayed still for the next 100 px with the button held.

On Nuclear Option 0.35.3 (game build 27560655) the fix drew the same full 17.82 km stroke and 13.24 km radius with the map still. Dragging with no tool or with the Waypoint tool still panned, and clicks still selected a unit and placed a waypoint. The log had one warning, that `DynamicMap.isPointerDown` is missing in that game version, which is expected there.

On the released 0.7.8 files, in a 1440 x 1080 window where the menu lies over the map, a 300 px drag that started on a tool button kept the map still and drew nothing. A plain 402 px drag there moved the map 382 px.

## In-game checks for 0.7.7

Every change in 0.7.7 ran together in one build on Nuclear Option 0.35 (game build 27560655). Single player ran at 1920x1080. The two rows marked "two games" ran two copies of the game on one PC with the loopback build, which shares without Steam.

| Check | Result | What showed in game |
| --- | --- | --- |
| Keys in the controls menu | PASS | On a copy of a real player's saved controls, all 23 keys had their defaults and the game's 58 keyboard and mouse bindings didn't change, with the mod on, removed and put back. Keys changed in F1 moved over once. `G + W` and a joystick button went to their defaults, and the log named both. |
| `J` hides the 3D drawings | PASS | A circle, notes, waypoint labels, a bearing label, a track block and a teammate's circle and note went and came back. The minimap kept them, and the runway callout and landing pattern stayed. A new mission showed them again. The teammate's drawings were put in locally. |
| Shared waypoint routes, two games | PASS | Two plain clicks read `Next: WP1 of 2. Shared with your channel.`, and the route reached the teammate, whose 3D view labelled both waypoints and whose Waypoint tool flew it. A teammate on 0.7.6 flew it too. One on 0.7.5 saw it on the map only. |
| Cockpit landing pattern | PASS | On a gear-down circuit to Sandrift 36, with the ground between 280 and 1,730 ft below the aircraft, the pattern's height above the runway and the target used for the map's glide reading agreed within 17 ft at all 264 readings. Downwind disappeared once the aircraft was on base. |
| Glide readings | PASS | On final the map's difference and the game's own `GetGlideslopeError` agreed within 1 ft. |
| Controller's glide scale, two games | PASS | The scale beside the pilot's track showed about the same difference on downwind and base, over the same high ground. |
| ATC tracks over the limit | PASS | With **Most tracks** at 8 and thirteen aircraft in range, the KR-67 on final, which joined last, was tracked. |
| Circle's radius while placing | PASS | It showed above the cursor and whole at the right, left and bottom edges, in the corner and past it, and below the cursor at the top edge. |
| First full map | PASS | The tools menu, a drawing, the Channels page and the map after a restart worked, with **Show map tools** on from the start and turned on in flight. In three runs of each version on a slower PC than the one in [First full map of a mission](#first-full-map-of-a-mission), the first full map's worst frame averaged 65.1 ms, against 87.6 ms on 0.7.6. The mod's share fell from 55.0 to 19.8 ms. |
| Engine event that can't be unhooked | PASS | With the fault injected, a new aircraft still read PAN PAN after engine damage, and the map kept drawing. |

Not checked in game: 0.7.7 over Steam, carriers, the canvas HUD, a controller, and a display other than 1920x1080.

## In-game checks for 0.7.6

| Check | Result | What showed in game |
| --- | --- | --- |
| Channel editor | PASS | Saved names and colours carried over. Adding and removing names persisted after Apply, and switching channels restored their colours. |
| Hidden tools | PASS | The grid closed up, hidden shortcuts stopped working and existing drawings stayed. |
| Racetrack | PASS | Three clicks placed the holding pattern with an arrow on the inbound leg. |
| Text sizes | Partial | All four buttons appeared. M, L and XL drew at distinct sizes. S and a teammate's view of the sizes were not verified in game. |
| Shared waypoint routes, two PCs over Steam | PASS | Plain clicks stayed private. After Shift+click, the other pilot flew the route with independent progress. Blocking hid the route and unblocking restored it. |
| Draw-to channel | PASS | With the menu closed the channel stayed beside Tools on the full map and off the cockpit minimap. |
| Glide guidance on the map | PASS | Pilot and controller saw radar height against the path on downwind, base and final at Sandrift 36. |
| Cockpit pattern | PASS | The line curved through the turns with target heights and handed final to the game's glide slope. With gear up it appeared inside the original range and disappeared outside. The new 1 to 10 NM slider, legacy canvas and carriers were not checked in game. |

## First full map of a mission

On Nuclear Option 0.35.3 (build 27560655) at 1920x1080, in single player near Sandrift Airbase, three runs of 0.7.6 alternated with three of the build that makes the tools menu during mission load. **Log performance** gave the worst frame around each action, averaged here over the three runs.

| Worst frame | 0.7.6 | Menu built during load |
| --- | ---: | ---: |
| First full map, mod | 43.7 ms | 12.9 ms |
| First full map, whole frame | 63.8 ms | 32.6 ms |
| First full map after restarting the mission, mod | 10.5 ms | 2.2 ms |
| First time the menu opens, mod | 9.8 ms | 12.5 ms |
| Mission load, mod | 18.9 ms | 48.0 ms |

In screenshots the closed menu, open menu, Channels page, colour picker, the menu after hiding Racetrack and the menu after restarting the mission matched 0.7.6. With two game instances on one PC on the loopback build, both broadcasting `alpha`, the roster listed the teammate with a **Block** button on both sides, and a Bearing/range arrow drawn on one showed on the other, as in 0.7.6.

On two PCs over Steam, in two sessions, both broadcast `alpha` on the same side. Each roster listed the other player, and a Bearing/range arrow drawn on each showed on the other. The first full map's worst frames were 13.0 and 14.2 ms for the mod and 27.9 and 31.4 ms for the whole frame on the host. On the slower joined PC they were 27.3 and 20.7 ms, and 61.1 and 63.8 ms, no longer than its worst frames with the map closed. 0.7.6 was not timed over Steam.

In single player, with **Show map tools** off at the start and turned on in flight, the menu is still built on the next full map, so the stall stays. In one run of each build, the worst frame was 38.5 ms for the mod and 52.7 ms in all on 0.7.6, and 36.3 and 50.4 ms with the menu built during load. The menu, a Bearing/range arrow and the Channels page worked and looked the same on both.

## ATC tracks over the limit

NO-Agentic-Framework ran these on 2026-12-21 on Nuclear Option 0.35 (game build 27560655), in single player at 1920x1080.

- **Who gets a track.** With **Most tracks** at 8, twelve CI-22s flew near Sandrift Airbase and a KR-67 joined last, about 7 km out on final to 36. 0.7.6 tracked the first eight CI-22s and not the KR-67. With the change, the KR-67 was tracked, then three CI-22s lined up with Dustbowl Highway Strip's 34, then the four nearest to Sandrift.
- **Crowded field.** With **Most tracks** at 32 and 50 or more aircraft in range, 32 tracks showed throughout. The log had no errors from the mod.

Not checked in game: aircraft on the ground coming last, an aircraft keeping its place for 10 s after landing, and multiplayer.

## The key that hides drawings in the 3D view

NO-Agentic-Framework ran these on 2026-12-21 on Nuclear Option 0.35, in single player at 1920x1080. The saved controls were a copy of a real player's, put back before each start.

| Check | Result | What showed in game |
| --- | --- | --- |
| Hide and show | PASS | One press took a circle, a note, a bearing label, waypoint labels, a track block, and a teammate's circle and note out of the 3D view. The next brought them back. The minimap didn't change. The teammate's drawings were put in locally, not sent over Steam. |
| New mission | PASS | Restarting with drawings hidden showed them again. |
| Keys that must not act | PASS | `J` did nothing in chat, in an IMGUI text field, in the pause menu, on the controls screen, on the full map, or while typing a note. |

The runway callout and the landing pattern were not checked.

## The keys in the controls menu

NO-Agentic-Framework ran these on 2026-12-22 on Nuclear Option 0.35 (game build 27560655), in single player at 1920x1080. The saved controls were a copy of a real player's, put back before each start.

| Check | Result | What showed in game |
| --- | --- | --- |
| Section | PASS | **Map Overhaul** stood beside Game, Chat, Mission Editor, and Debug, and listed all 23 keys. |
| Defaults | PASS | Every key had its default for a player with no saved controls and for one with controls saved before the mod. The game kept `H` on ToggleHoldSelectedUnits. |
| Rebinding | PASS | Tools moved from `H` to `K` on the controls screen. On the full map `K` then opened the menu, and `H` left it open. A key already in use brought up the game's Replace, Add, or Cancel question. The tools menu showed changed keys and left a cleared one blank. |
| Restore Defaults | PASS | Every keyboard and mouse binding, the game's and the mod's, matched a new player's, and the flight keys still worked. |
| Old settings | PASS | Keys changed in F1 moved over once: a letter, a function key, a cleared key, one with two modifiers, and a mouse button. `G + W` and a joystick button went to their defaults, and the log named both. The old settings were gone from the file. Putting the old file back later didn't replace a key changed in the controls menu. |
| Removing the mod | PASS | With the keys at their defaults, rebound, or moved from the old settings, starting without the mod left all 58 of the game's keyboard and mouse bindings as before. With the mod back, the rebound keys were still set. |
| Where the keys work | PASS | In flight, tool keys did nothing, and channel keys worked only with Channel keys in flight on. On the full map both worked, `2` and `Shift+2` apart. `Shift+3` left the game's throttle on Shift working, and `J` worked with `W` or Shift held. `J` in chat or an IMGUI text field, `Shift+3` in chat, and `4` while typing a note did nothing. |
| Beside NoWingmen | PASS | With NoWingmen 2.2.5's control on `I`, `I` and `J` each worked only their own. |

No controller was connected, so putting a key on a joystick button, and joystick bindings with the mod removed, were not checked. Pressing a mouse button set for a key was not checked either.

## Map keys while typing

In the F8 altitude field in NOMADD Autopilot 0.6.6, `4` entered the digit without picking Pen, `Shift+2` left the channel alone and `H` left Tools closed. On Map Overhaul 0.7.9 the same number keys picked Pen and switched channels. With the fix, both shortcuts worked again after Enter and after closing the panel with the field focused. Closing the map while typing also left channel keys working in flight. Text and Channels both accepted digits.

## Shared waypoint routes

NO-Agentic-Framework ran this on 2026-12-17 on Nuclear Option 0.35 (game build 27462665), in single player at 1920x1080. Sharing was on, broadcasting `alpha`, with no teammate. Waypoints went on two friendly trucks ahead. A plain click on the first made a personal route, and the status offered Shift+click. A Shift+click on the second shared the whole route: `Next: WP1 of 2. Shared with your channel.` With the map closed, the 3D labels read `WP1 4.9nm 350° 0:25` and `WP2 10nm 008° 0:55` at 689 kt. 4.9 nm at 689 kt is 25.6 s.

On 2026-12-18, two PCs over Steam on the same build, one hosting and one joined, both broadcasting `alpha`. The host plain-clicked two friendly trucks into a personal route. Its snapshot left the route out (`shapes=0; omittedLocalOnly=1`), and for 45 s the joined player saw no waypoint labels and received no drawing. The host then Shift+clicked a third truck, and its next snapshot carried the route (`shapes=1`). The joined player flew it as its own: `WP1 9.3nm 357° 1:08` and `WP2 13nm 353° 1:37` in the 3D view, and the Waypoint tool read `Flying a teammate's route, next WP1 of 3.` Blocking the host took the labels away, and unblocking brought them back. Each side kept its own progress: the host had flown past WP1 by then and showed WP2 next.

## Supply sources

Flying north off Sandrift at about 1,300 ft with the gear down, imperial units, after a short gun burst so a rearm was needed, with friendly munitions and fuel trucks spawned ahead and one munitions truck emptied to 10 kg for the test:

- Five munitions trucks in a column showed one tag with their total, `1.8nm 50.0t`. The emptied truck read `1.3nm 22lb !`. A third munitions truck farther out got no tag, with two ammo tags already up. Both fuel trucks got tags, `1.6nm` and `2.3nm`.
- With the gear up, no tag showed.
- On the minimap and the full map, the munitions trucks showed the ammo glyph and the fuel trucks the fuel glyph, in the game's friendly colour.
- The perf log's Supply part, held 30 to 40 s in each state with the trucks in view: 0.019 ms a frame with the tags up on the minimap (worst frame 0.11 ms). With the gear up, 0.006 ms with the full map open and 0.004 ms on the minimap (worst frames 0.11 and 0.07 ms), all of it the map's glyphs and airbase names; flying with no trucks near, 0.002 ms, the same as with every supply setting off. It took 6 to 7 ms once at mission start and 1.5 ms once as the full map first opened.

Not checked in game: a captured depot changing glyph, a warship's two tags, and a client that joined after a source was drawn from.

## Base map colour

To check in game, on the minimap and full map:

1. Leave both colours at `00FF00FF`. The terrain and grid lines follow the game's colour theme.
2. Set **Base map colour** to amber. The terrain and coastline change, but the grid lines stay green in the Vanilla theme.
3. Turn **Greyscale** on and off. The terrain turns grey and back to amber without reopening the map.
4. Change **Grid colour**. Only the grid lines change. Grid square labels, icons, tracks, runways, drawings and the HUD keep their colours.
5. Turn the mod off and back on, then reset both colours. The game's colours return when the mod is off or both settings are at their defaults.

## Weapon ETA

### Live and stale tracks

In 0.35.4, a selected CI-22 showed `ETA 0:21` and `TOF ~8s` for an AAM-29. After four seconds without a spot the times turned yellow. The ETA counted down from `0:17` to `0:16`. With the clock stopped, turning the unseen aircraft from south to east left `ETA 0:16`, `TOF ~7s` and `TTI 6s` unchanged. The unrounded flight time stayed at 6.87757 s. The same track gave a yellow `BOMB 10.3s` and yellow times on both the waypoint on the aircraft and the next waypoint.

Once the sensors picked the turning aircraft up again, `ETA 0:14`, `TOF ~6s` and `TTI 3s` used the HUD colour again. Both waypoint times returned to the route colour.

Against blue sky, clouds and terrain, the stale times rendered in yellow without a backing. At 36.9 seconds since the last sighting, the CI-22 still showed `ETA 0:25` and `TOF ~9s`. Reacquisition restored the usual green `ETA 0:18` and `TOF ~8s`.

With a missile in flight, the yellow times disappeared on the full map, in external view, with the HUD off and when looking away. Both live and stale times showed over the cockpit frame and behind the pause menu. Clearing the selection removed the target times but kept the missile countdown. Ejecting removed all three.

### Earlier flights

With no target, neither timer showed. A targeted CI-22 showed `BOMB 11.5s` left of its marker and `ETA 0:31` right of it. Show weapon ETA and Show target ETA each turned off and back on independently. With the gun or a missile not yet fired selected, the left side stayed blank. `MSL` appeared beside `ETA` after launch, disappeared when the gun was selected and came back when the missile was. A ground vehicle read `BOMB 24.4s` beside `ETA -`, matching the bombing HUD's `ToF` of 24.4. The log had no errors from the mod.

## Missile ETA

With the estimate on, a KR-67 holding 3,000 m and heading north fired at targets ahead. Each launch's log line gave the time the missile flew and the launch it flew from. The predicted times below are the ones the characterization test pins for those logged launches:

| Missile | Target | Range | Predicted | Flew |
| --- | --- | --- | --- | --- |
| IRM-S2 | CI-22 flying away | 2,795 m | 4.6 s | 4.6 s |
| IRM-S2 | CI-22 flying away | 5,700 m | 10.4 s | 10.3 s |
| AAM-29 Scythe | CI-22 head on | 14,255 m | 13.5 s | 13.6 s |
| AAM-29 Scythe | CI-22 head on | 34,344 m | 35.1 s | 35.6 s |
| ARAD-116 | T9K41 Boltstrike | 14,238 m | 16.7 s | 16.7 s |
| AGM-68 | Spearhead MBT | 5,273 m | 9.8 s | 9.9 s |
| AGM-68 | Spearhead MBT | 5,987 m | 10.3 s | 10.5 s |

The ground launches were logged by range and heights alone, so the test places them straight ahead of a level aircraft. An ARAD-116 fired from about 20 km was predicted at 21.6 s and missed after 21.0 s. At a CI-22 10.7 nm ahead, the AAM-29 read `MSL ~18s` left of the marker. Switching to the IRM-S2, which the HUD called `OUT OF RANGE`, blanked it at once, and the gun left it blank. The log had no errors from the mod.

A KR-67 at 3,000 m fired a Tusko-B at a landing craft on open sea from 21.5, 29.5 and 55 km, with the ship given to the player's side as a track. None hit: from 21.5 and 55 km the missile tumbled at the top of its loft, losing about 350 m/s in three seconds, and self-destructed below its 200 m/s limit after 21 to 22 s, and from 29.5 km it hit the sea after 44 s. Two earlier shots from 3.2 to 3.4 km missed too. The estimate read 34.1 s at launch for the 21.5 km shot. The run didn't read the HUD's `MIN` for Tusko-B, so whether that shot and the two close ones were inside it, where the HUD reads `TOO CLOSE`, is still open; the estimate now stays blank inside `MIN` as it does past `MAX`. The shots at a small carrier below time the model from inside it.

Against a small carrier, also tracked, with its guns and missiles held off aircraft and missiles, a KR-67 at 226 m/s fired from 29.3 km at 1,000 m and from 44.3 km at 500 m. Both missiles flew their loft and hit the ship. The estimate read 48.3 s and 78.5 s at launch; they flew 48.7 s and 79.4 s, so it read 0.4 s (0.8%) and 0.9 s (1.1%) short. With the carrier's air defence on, the same two shots were shot down 5.3 km and 6.3 km short, after 39.4 s and 65.3 s.

With a small carrier 55 km out targeted from 500 m, the estimate read `MSL ~99s` on the live track. Once your side lost sight of the ship, it stayed the target and the estimate kept showing, `MSL ~96s` over the next 3 s, timed at its last known position. At 30 km the KR-67's own sensors kept the carrier a live contact, so the track never went stale there.

Two Tusko-Bs fired 5 s apart from 1,000 m at a small carrier 30 km out, air defence off, both hit. The readout read `TOF ~48s` before the first shot and kept an estimate after each, `TOF ~40s` after the first. Each missile got its own `TTI` label beside its HUD icon, in the target readout's size: `TTI 13s` and `TTI 12s` with both in view. While a missile climbs at the top of its loft its icon and label are above the view; the map's time reads long there (84 s just after a launch the missile flew in 41 s) and comes within about 3 s of the real time once the missile is back in view. The mod's cost per frame averaged 0.060 to 0.063 ms before launch and 0.058 to 0.061 ms with both labels up, so the labels add nothing measurable.

## Cockpit glide slope

On 0.35.2, a gear-down circuit to Sandrift 36 showed **BASE 1500 ft** on downwind and **FINAL 940 ft** on base. In the 3D cockpit at 3840x2160, switching **Pattern glide slope** off on base removed the pattern and turn label. On final at 1.8 nm, both settings showed the same single line to the runway and the game's aiming circle. There was no second line or touchdown bar. The canvas HUD and carrier circuits were not checked in game.

## Runway selection after respawn and service

On game build 26327221, a pilot picked Agrapol with `9`, ejected and spawned in another aircraft in the same mission. In 0.7.0 the pilot kept the pick and a teammate received it again for the new aircraft. With the fix the pilot had no selection and the pick stayed off the 0.7.0 teammate's map.

On the ground, refuelling and rearming each cleared a selection on the same aircraft. In 0.7.0 both left it set.

## Colour per channel

On Nuclear Option 0.35.2 at 1920x1080 in single player, the old Broadcast list `Viper, Cobra, LEAD` opened as three lowercase rows in order, all in the default green. A separate check with saved colours showed orange, green and magenta. Receive kept `command` and `watch`.

Typing `Falcon`, picking cyan and clicking **Add** put `falcon` fourth with a cyan chip. Removing `cobra` and clicking **Apply** left `viper`, `lead` and `falcon` in that order on reopening. `Shift+3` selected `falcon` and cyan, and `Shift+1` restored `viper` and green. A previous check on 0.35 confirmed the colour picker changed new lines without recolouring existing ones. Not checked here: a teammate receiving the drawings.

## In-game checks on Nuclear Option 0.35

NO-Agentic-Framework ran these on 2026-12-17, game build 27462665, in single player at 3840x2160. They add evidence, but the owner's own check of how things look still decides.

- **Loading.** 0.7.3 stopped at startup on 0.35, because the full map's change event moved from the map class onto the map itself. With the fix the mod loaded in free flight and in Escalation, and the logs had no errors from it.
- **Map tool keys.** With the full map open, keys `1` to `9` each picked their tool, read from the hint the tools menu showed. `H` closed and reopened the menu. With Broadcast `alpha,bravo`, `Shift+2` and `Shift+1` moved the band to `2/2` and `1/2`. With Pen picked, a drag with Shift held drew one straight line, and `Z` and `Y` undid and redid it.
- **Runway tool and the map.** In Escalation, a click on Sandrift 36's end targeted it: Flip, Slot and Clear showed and its pattern drew on the map. Runway numbers, airbase names with their supply glyphs, and the wind compass drew on the 0.35 map.
- **HUD readouts.** 0.35 flies with a 3D HUD and has no way back to the canvas HUD. On this build the formation info, target ETA, weapon ETA, missile time to impact and runway callout don't show on it, and supply tags draw on the canvas above it.

- **Map tools.** The first run after the load fix showed that every measurement, track block and note label failed to draw: 0.35's TextMeshPro keeps four texture coordinates per glyph vertex, where the label mesh kept two. With that fixed, in single player at 3840x2160: Pen drew a line, Bearing/range measured `046° 6.7nm` from the aircraft, Circle showed a friendly's tooltip on hover, Recolour turned a circle red and the Eraser removed it, Text placed `TANKER`, Waypoint drew a three-point route, and Track drew blocks for a KR-67, a `C-75 Mercator` and a `Q-4D Hammerhead` on the map and in the 3D view. Setting the base map amber and the grid cyan recoloured the map. The log had no errors from the mod.
- **Sharing and ATC.** Two game instances on one PC, on the loopback build, both broadcasting `alpha`: a Pen line drawn on the host reached the client (`snapshot applied; seq=2; shapes=1`), and the host's menu listed the teammate. The ATC switch turned on the `ATC` badge and the status `ATC mode. Broadcast: alpha. Sharing with 1 teammate(s).` In ATC mode the host tracked the client's KR-67 inside 10 nm of Sandrift in the airbase's colour. With its left engine damaged, the client's game logged `Emergency PAN PAN active`, and the host's block for it read `PAN PAN`.
- **Missile TOF.** The `TOF` guess before a shot was blank on 0.35, since a missile prefab's rigidbody reports a top spin rate of 0. With the game's default limit it read `TOF ~8s` for an IRM-S2 at 5.2 km.
- **Cost.** Single player at 1920x1080 on a Core Ultra 9 laptop with integrated Arc graphics, about 40 fps: level flight with a missile selected, a friendly just ahead and a CI-22 targeted 6 km out, 50 s of the mod's 5 s performance lines. The mod took 0.074 ms per frame on average (0.069 to 0.082 ms per window), 1.49 ms in its worst frame, and allocated at most 0.7 KB per frame. The `TOF` estimate at the default precision cost 0.003 ms per frame on average and at most 0.10 ms in a frame, apart from a single 1.02 ms frame on the first estimate after the target was picked. For comparison, 0.34.6 measured 0.060 to 0.063 ms per frame before a launch, on a desktop in a different scenario.

- **Two PCs over Steam.** Two PCs on different Steam accounts, one hosting in ATC mode and one joined, both broadcasting `alpha`: each one's Pen line showed on the other's map. Blocking the joined player hid their line on the host's map, and unblocking brought it back. The ATC host tracked the joined player's aircraft automatically. In a second session on the 0.7.4 release, the ATC host clicked Sandrift's south end with the Runway tool: its 36 pattern drew in the airbase's colour, and the joined pilot's map drew it in the pilot's drawing colour. With the host's game damaging the joined pilot's left engine, the pilot's own game raised `PAN PAN`, and the host's track block for that aircraft read `PAN PAN` in red. Blocking the pilot hid their Pen line and their status line, and unblocking brought both back. The log had no errors from the mod on either PC.
- **Glide path scale.** Two game instances on one PC on the loopback test build, at 1920x1080. The pilot flew level at 700 m toward Sandrift 36 on its extended centre line from 14 km out and targeted 36 with the Runway tool. The controller had ATC mode on and tracked the pilot automatically. The scale stood right of the pilot's block, with the caret at the bottom and `-660ft` at 6.7 nm, above centre with `+240ft` at 4.3 nm, and at the top with `+1280ft` at 1.4 nm. It went once the pilot passed the field. The log had no errors from the mod.
- **The way in while flying.** In the same run, the pilot's map showed Flip, Slot 1 and Clear with Sandrift 36 targeted, the left-hand pattern, and dashes from the aircraft to the straight-in.
- **Carrier orbit.** At 3840x2160, a KR-67 flew south of the Hyperion on Ignus. A click on the ship targeted its deck, and **Orbit** swapped the circuit for the 2.5 nm orbit round the ship: counter-clockwise, with an arrow at four points, the turn in from astern on the left, and the approach line. The button then read **Circuit**.
- **Inverno Highlands' runways.** Each of the 20 landing runways was photographed straight down at both ends at 3840x2160. Every painted number matches the heading number the mod shows, so the map needs no paint override there. The parallel pair is painted 05/23 on both runways, and the mod adds L and R. The map labelled Tyrzo Airbase 13/31.
- **Bomb fall time.** A KR-67 at 3,000 m with GPO-500s selected and an enemy truck 11.4 nm out targeted and tracked showed `BOMB 23.1s` under the 3D HUD's target readout, where the game's own bombing cue read `ToF 23.1`.
- **Waypoint's 3D markers.** A two-waypoint route placed on the map showed `WP1 6.4nm 353°` and `WP2 12nm 007°` in the cockpit view once the map closed.
- **Runway selection after service and respawn.** A runway end targeted with the Runway tool cleared on a base rearm, on a respawn after ejecting at Sandrift, and, after a flight and landing it survived, on a fuel truck refuelling the parked aircraft.
- **Map settings.** Parked at Sandrift: General / Enabled off removed every runway, name and landing zone and on brought them back; runway and number colours, Greyscale, and a darker landing zone showed at once; at map zoom 9.5 the dashed centre line showed and went with Show centre line off. A helicopter got the landing zone and no runways. The approach line drew its numbered nautical mile marks.
- **Map tools.** A Bearing/range arrow to a SAM read `000° 24km 500 m` in kilometres, and `lost` once its track went stale. A double-tapped Circle put a threat circle on the SAM, and a circle from the aircraft snapped to its range ring as `Ifrit range, 3.0nm`. A `LEAD` note on a friendly followed it. Circles drew in the 3D view with the shader and on the CPU, and went with Circles in 3D view off; Show on minimap off cleared the minimap and Tracks in HUD off dropped the block under the friendly. Menu scale 1.5 enlarged the menu, Show map tools off hid the button and drawings, an arrow and a note on a CI-22 went when a missile killed it, and a mission restart cleared every drawing. The perf test ran to its table.
- **HUD switches.** Formation range 0.1 nm hid formation info that read `RNG 1490ft` at 5 nm. Show target ETA and Show weapon ETA off removed `ETA 0:22` and `TOF ~9s`. Mark ammo sources off removed the ammo tag. On final, the callout read `SNDRFT RWY 36`, and `RWY 36` with Include airbase name off.
- **Emergencies and channels.** In a loopback group in ATC mode, a client at 10% fuel showed `MIN FUEL` in amber in the host's block, and `MAYDAY` in red with both engines failed. A line the client drew on `bravo`, which the host only receives, showed dimmed beside the host's own line on `alpha`.

Not checked in game: runway numbers on the runway and turned with it, parallel and painted numbers, the callout's gear-down option, the fuel tag switch, the author label on a teammate's drawing, and the NOAutopilot patch. In 0.35's data, every unit with the game's rearm or refuel part is still one the mod tags.

## In-game checks for hiding map tools

Run on Nuclear Option 0.35 (build 27462665), single player at 1920x1080, airborne with the full map open. With all nine tools shown they filled three rows. Switching Circle and Pen off with the menu open took both out, closed the rest up to seven tools with two dotted cells, and moved the menu from Pen to Bearing/range. A Pen line drawn before stayed on the map, and keys `4` and `2` picked nothing. With Text off too, six tools filled two rows and the column moved up. Switching all three back on brought back the nine tools, and `4` picked Pen again. Not seen in game: the F1 window's switches, every tool hidden, or a fourth row, which needs a tenth tool.

## In-game checks for the circle's radius label

Run on Nuclear Option 0.35.3 (build 27560655), single player at 1920x1080, with time stopped and the full map open.

- **While placing.** With the cursor near the right edge, 0.7.6 put the label off the map. It now shows above the cursor, whole, near the right, left and bottom edges, in the top right corner, and while a drag runs off the map.
- **Top edge.** The label went below the cursor. As the cursor came back down it stayed below until 8 pixels of room were spare, then went above once.
- **Map view and text size.** The label held its place at map zoom 1, 2 and 3.6, with the map panned, and with Text size 18 and Menu scale 1.5. The full map always has north up, so there was no rotation to check.
- **Placed circle.** Its label sat at 12 o'clock on the ring, as in 0.7.6.

Not seen in game: a radius snapped to a unit's range ring, whose longer label names the unit, a resolution other than 1920x1080, and the pointer itself, which captures leave out.

## In-game checks for the Racetrack tool

Run on Nuclear Option 0.35 (build 27462665) with no errors from the mod. In single player at 3840x2160, the Racetrack cell opened the menu's fourth row, beside two dotted cells, and clicking it picked the tool and showed its first hint. In a two-player group on loopback, both broadcasting `alpha`: the host's three clicks showed the leg's preview and then the whole pattern following the cursor, and placed a right-hand racetrack with its arrow on the inbound leg. The client applied the host's snapshot with the one drawing (`snapshot applied; seq=2; shapes=1`). Not seen in game: a racetrack recoloured or erased, because the map scrolled with the aircraft and the clicks missed the line, and the racetrack on the client's screen, which showed another part of the map. Both recolouring and erasing go through the pen line's own paths.

## In-game checks on the 3D HUD

Run on 2026-12-17, game build 27462665, in single player at 3840x2160, with no errors from the mod in any run.

- **Readouts.** A KR-67 ahead showed `RNG 1450ft` over `ALT +40ft` and `Vc +21kt` over `ETA 0:40` either side of its 3D label. A targeted CI-22 showed its ETA, and a fired missile `TTI 5s` by its marker. On approach `SNDRFT RWY 36` stood over the threshold, and parked with the gear down Sandrift's munitions showed the ammo glyph and `0.2nm 100.0t`.
- **Target ETA placement.** Beside the marker, a CI-22 right of centre put `ETA` over the HUD's altitude readout. Centred above the game's label, `ETA 0:41` cleared the altitude and NEZ columns for a CI-22 right of centre, and `ETA 0:31` cleared the speed column for one left of centre. With the marker on the speed column itself, the ETA crossed it as the game's own label did.

- **Weapon ETA.** In a two-instance session at 1920x1080, a CI-22 at 5.2 km showed `ETA 0:29` above the game's label and `TOF ~8s` below its range. That target sat beside the missile range scale, so `TOF` crossed the game's `TGT` pointer.

- **Cost.** The same single-player flight as the 0.35 cost check, the same build twice, with formation info, target ETA and weapon ETA first on (the defaults) and then all three off:

  | State | Mod per frame, average | Worst frame | Missile estimate, average / worst | In-flight labels, average / worst | Allocated per frame |
  | --- | --- | --- | --- | --- | --- |
  | All three on | 0.077 ms | 0.59 ms | 0.002 / 0.10 ms | 0.003 / 0.04 ms | 0 to 0.7 KB |
  | All three off | 0.069 ms | 0.62 ms | 0.001 / 0.00 ms | 0.000 / 0.00 ms | 0.1 to 0.4 KB |

  The three readouts cost about 0.008 ms per frame together, and off they cost nothing measurable. In both states the worst frame came from building the map's meshes. Per frame on the 3D HUD, only while the HUD is active and the feature is on: target ETA and weapon ETA place their texts above and below the game's readout on the 0.25 s refresh, not every frame; formation info reads the HUD's hovered friendly through a field reference; each missile in flight gets one marker lookup and one screen-to-HUD projection; each visible supply tag gets one projection and a colour set through the game's shared property block; the runway callout keeps its 3D text once made. None of these allocates. Searches of the HUD's objects (`GetComponentInChildren`) run only when a text is first made, or while the cockpit is still booting.

Not checked in game: `BOMB`.

## Glide guidance on the circuit

On Nuclear Option build 27560655, a KR-67 targeted Sandrift 36 and flew its left-hand circuit, once on 0.7.6 and once with the readings measured from the runway's height.

- **Over high ground.** Early on base the aircraft was about 380 ft above a ridge and 1,740 ft above the runway. 0.7.6 read `-1120ft` there, and the new build `+250ft`.
- **Against the game's glide slope.** On final the map read `+260ft`, `+400ft` and `+550ft` where the game's own `GetGlideslopeError` gave 260, 397 and 549 ft. Two miles or less from touchdown, 0.7.6 read up to about 180 ft away from it.
- **ATC scale.** On a separate flight, a controller saw `-340ft` on 0.7.6 and `+160ft` on the new build at the same spot on base.

Upwind, crosswind, later slots and carrier circuits were not checked in game.

## Boot with sharing on

NO-Agentic-Framework ran these on 2026-12-19, game 0.35.2 (build 27525286), with sharing on and Broadcast `alpha`.

- **No error flood before the main menu.** Booting into a single-player mission, the released 0.7.4 logged `NetworkManagerNuclearOption was not preloaded by menu` 208 times, one per frame until the menu loaded the network manager. This build logged it once, and that one line comes from the framework's own start-up, not the mod. A slower boot logs proportionally more on 0.7.4.
- **Sharing still works.** Two game instances on one PC, on the loopback build: a Pen line drawn on the host reached the client (`snapshot applied; seq=2; shapes=1`), with the same single start-up line in each log.

## In-game checks for the 0.7.0 release

NO-Agentic-Framework ran these on 2026-12-11, game build 26327221, on the release's code. Each fix ran before and after, in single player, in two game instances on one PC, or in a Steam session between two PCs. They add evidence, but the owner's own check of how things look still decides.

- **Sharing status with both channel lists empty.** With sharing on and no session, the menu read `WAITING` and `Local. Waiting for a Steam team session.`, where the build before read `SHARING OFF` and a message about receiving
- **Runway choices without a drawing channel.** Over Steam, with `viper` in both lists on both PCs and `atc` in neither, a pilot's runway pick, a pen line and its undo reached the controller. A controller with ATC mode on and `atc` in neither list sent Sandrift 18 in use, and the pilot, with both lists empty, received it. A controller broadcasting only `viper` no longer received the pilot's `atc` drawing. Both PCs logged protocol 11.
- **Version warning.** Against a teammate on 0.7.0 beta 7, the warning led the sharing status before and after a channel change, with Broadcast set, with only a Receive channel, and with both lists empty. The channel and the connection state showed with it in all four cases, over three lines.
- **Emergencies with the map tools off.** A damaged aircraft with the tools hidden logged no emergency send lines until the tools showed. Over Steam, a pilot's `PAN PAN` reached the other PC's track block in red, and leaving the aircraft cleared it there. A client's own emergency wasn't checked, because the framework can't damage a joined player's aircraft.
- **Runway refresh allocations.** Seven 5 s windows in single player showed the same allocation and map refresh time as the build before. Single player has no runway in use, so the saving itself is covered by unit test only.
- **Teammate roster.** Over Steam the host counted one eligible teammate while the other PC was in the session and none after it left.

## Automated in-game checks for the 0.7.0 prototype

Unless noted, these checks ran on 2026-12-02, game build 26327221, at 2560x1440.

- **Circle range assist.** On 2026-12-09, an earlier build on game build 26327221 confirmed dragging, centre then edge clicks, Alt bypass and double-tap placement. The current rim label has automated coverage and has not been checked in game.

- **Formation range.** On 2026-12-09, game build 26327221, a friendly KR-67 3 km ahead showed both columns at the default 5 nm. At 0.1 nm both columns disappeared, and Unlimited brought them back without moving either aircraft. The stock `KR-67` label stayed visible in all three captures. At 3840x2160 with the default UI scale, the F1 slider showed `5 nm` below Show formation info. The log had no errors from the mod.
- **Formation info on hover.** A friendly AI KR-67 closing from 3 km ahead kept the game's own `KR-67` label above its triangle, unchanged, and showed `RNG 1.6nm` over `ALT +100ft` left of the triangle and `Vc +230kt` over `ETA 0:25` right of it, in the game's friendly colour, clear of the triangle and of the HUD's speed and altitude readouts. Turning Show formation info off left only the game's label, and turning it on brought the readout back. A friendly pulling away read `ETA -`. With no friendly near the aim and a Boscali fighter dead ahead, no label showed. The log had no errors from the mod. A second run at 1280x720, with the game's units set to metric, showed `RNG 3.0km` over `ALT +30m` and `Vc +426km/h` over `ETA 0:25`. With that friendly targeted, neither the game's label nor the readout showed for 3 s. With Vanilla Icons Plus 1.5.5 loaded and its Disable Vanilla Friendly Hover Names on, the game named no friendly, and the readout showed beside the KR-67 at the same place, `RNG 3.0km` over `ALT +30m` and `Vc +428km/h` over `ETA 0:25`. Switched off, the game's label came back with the readout beside it. Switched on again mid-flight, the label went and the readout stayed. Not yet checked: a friendly player's name in multiplayer.
- **Target ETA.** A Boscali FS-12 targeted 4.7 km ahead, closing at 363 km/h by the target screen's `REL`, showed `ETA 0:46` right of its marker, between the game's `FS-12` above and `4.7km` below, in the label's colour. Turning Show target ETA off took it away. The log had no errors from the mod. A later run on 2026-12-06, same build, had a tracked FS-12 ahead show no ETA until it was targeted, then `ETA 0:40` beside the game's readout. Not yet checked in game: the dash for a ground target, a stale track, or several targets.
- **Runway approach lines and targeting.** In a test mission with a KR-67 airborne near South Boscali General Aviation and a friendly Hyperion class carrier, at 1920x1080. With nothing targeted, the automatic line came off runway 08, the end nearer the aircraft, with marks numbered `1km`, `2` to `5`, on the full map and the minimap. Clicking runway 26's end with the Runway tool (`9`) targeted it: the straight-in line and its marks moved to 26, read in nautical miles and in kilometres after switching Distance units, and a left-hand pattern showed with an arrow on each leg. Clicking 26 again went back to the automatic line. Targeting the carrier drew one line off its stern along the landing deck, with marks and a left-hand pattern, on the full map and the minimap; none of its takeoff lanes showed. **Clear** dropped the carrier target. Not yet checked: the line and pattern following a carrier under way (the test carrier was stopped), the HUD callout following a targeted end, the full map zoomed far out with a target, and the target clearing when its airbase is captured.

- **Runway pattern side, the way in, and Clear.** At 1920x1080. A KR-67 8 km west of South Boscali General Aviation, on runway 08's extended centre line, targeted 08: a left-hand pattern north of the runway, and dashes from the aircraft to the line-up point 3 nm out ending in a chevron, on the full map and the minimap. On the Ignus map, flying south of Feldspar International Airport, targeting 24L put its pattern on the south side, away from 24R, with dashes to a 45 degree entry onto midfield downwind. **Right** moved the pattern north and turned the way in into a crossing over the runway's middle. **Clear** removed the target, the pattern, and the dashes. The mod's per-frame time was unchanged against the first version of the tool (0.072 ms on the full map), and a map refresh rose from about 0.08 to about 0.11 ms. Not yet checked: the hover mark at a zoom where it reads (it was too small to make out in the captures), the aeroplane and VTOL starting sides on the Annex and the Hyperion, a join from behind the runway, and the picked side's button, which showed as a plain green block without its label.
- **The way in across midfield, on to downwind.** At 1920x1080 on game build 26327221. A KR-67 at 1,550 m west of Sandrift Airbase with 18 targeted, its pattern east of the runway, flew east across the runway's middle. Before the crossing the dashes crossed midfield onto downwind. About 370 m past the centre line they still ran on to downwind, where they used to stop. About 100 m short of downwind, banked into the turn north, they had shrunk into the aircraft without pointing back to midfield. The log had no errors from the mod.

- **Runway tool description captures.** Run on 2026-12-03 at 1920x1080 with default settings (approach line `00D900B2`, Line width 1, Border width 1), time frozen for each capture. On Feldspar 24L, with its pattern on the south side, the far-side crossing over midfield showed from abeam the threshold, abeam midfield, along upwind 1 km and 3.3 km past the threshold, and about a mile out. It was still drawn 9 to 12 m short of the centre line and gone 55 m past it. From 1.6 km past the threshold and 1.9 km off on the far side, the crossing now shows where the earlier rule drew nothing. With Agrapol 32 targeted, the HUD callout counted down `12km`, `11`, `10`, `9.4km` to `1.8km` while flying in, and read `4.8nm` to `2.6nm` after switching the game's unit system to imperial in flight. After **Clear** it read `AGRPL RWY 32` with no distance in both units. With the performance log on, the mod took 0.095 ms a frame and allocated 0.31 KB with the end targeted, against 0.088 ms and 0.27 KB untargeted, both at 46 fps. On the Hyperion with a VTOL aircraft, Slot 1 to 4 turned base 618, 632 and 632 m further out each step, against 1.81 km a step for an aeroplane on the same ship. **Orbit** swapped the circuit for the orbit and back, **Slot** was hidden with the orbit on and came back at the same place with **Circuit**, and a right click on the targeted end cleared it while a right click on a drawing still deleted it. Runway numbers and airbase names read over the lines. Not yet checked: Border width other than its default.
- **ATC mode.** Run on 2026-12-04 at 1920x1080 on game build 26327221, out of an aircraft at Sandrift Airbase with Broadcast set to `ATC`. The status line read `ATC mode. Broadcast: atc.` A click on Sandrift 18 and one on a Dustbowl Highway Strip end drew those patterns in blue and red, and AI aircraft near each airbase showed tracks in its colour. Frame time over four slices with ATC mode on and four off, about 1,000 frames each: mean 11.67 ms on and 11.56 ms off, 95th percentile 13.02 ms and 12.51 ms. In a two-player game, a pilot broadcasting on `ATC` targeted Sandrift 18; the ATC player saw that pattern in the pilot's colour and `SNDRFT 18 3.0nm` in the pilot's track block.
- **ATC mode in the cockpit.** Run on 2026-12-06 at 1920x1080 on game build 26327221, flying a KR-67 at 2,700 m near Sandrift Airbase with sharing off, no channels, and 32 friendly AI aircraft spawned round it. With the **ATC mode** switch off, the minimap showed their icons and no tracks. Clicking the switch at the bottom of the menu turned it **On**, put the `ATC` badge on the band, and tracked all 32 on the full map and, back in the cockpit, on the minimap; the player's own aircraft got none. Clicking it again turned it **Off**, and the tracks went. With the map closed, the mod's time per frame was about 0.23 ms with 32 tracks and 0.06 ms with ATC mode off. A longer run with 32 tracks, three 30 s windows flying with the map closed, averaged 0.18 ms (0.35 ms in the worst 5 s window) and 0.5 KB per frame, and frame time matched a build without ATC mode in the cockpit. Not seen in game: a runway in use set from the cockpit, and picks and runways in use travelling with the switch on.
- **Glide path scale.** Run on 2026-12-05 at 1440x810 on game build 26327221 with the loopback test build: two game instances on one PC, the game set to metric units. The controller got out of its aircraft over Sandrift Airbase, broadcasting on `ATC`. The pilot flew level at 700 m toward Sandrift 36 on its extended centre line, from 16 km out, and targeted 36 with the Runway tool. The pilot's automatic track on the controller's map showed the scale outside its block, right of the plate, with the plate at its usual size and the leader ending on it. The caret sat at the bottom with `-185m` at 12 km, above centre with `+55m` at 8.3 km, and at the top with `+385m` at 4.1 km, matching a level pilot passing through the game's glide path about 9 km out. The block's runway line read `SNDRFT 36` and the range as before. The log had no errors from the mod.

- **Formation info outside an aircraft.** In Escalation with the full map open, ATC broadcasting and Formation info on, p99 frame time fell from 18.46 ms to 14.80 ms. The median worst mod frame per 5 s fell from 8.32 ms to 2.19 ms. Each build had two runs of three 30 s windows at 1x and 1920x1080. In a separate run, both Formation info readouts appeared when the player entered their first aircraft and aimed at a friendly.

- **Tools menu.** Run on 2026-12-05 at 2560x1440 and 1280x1024 on game build 26327221, with time stopped, the full map open, Broadcast `alpha,bravo,charlie`, Receive `command`, and a limit of 10 drawings. Closed, the Tools button stood alone left of the map's corner. Key `H` opened the band and the column outside the map at both sizes. The step buttons went `1/3`, `2/3`, `3/3` and round to `1/3`, the other way round to `3/3`, and the wheel on the band stepped to `2/3`. Keys `9` and `2` changed the picked cell, the band's icon and the hint, and Circle showed its `5`, `10`, `20` km row. With the limit reached, the hint read `Drawing limit reached: erase or undo to draw more.` in amber with a mark on the band's icon. The Channels page showed both fields, the `Sharing: On` switch, the status, Apply and Cancel, and Escape went back to the menu. With the menu closed, a channel key showed the band alone, which then went away. Dark text on the filled cells (the picked tool's key, `On`, `Sharing: On`, Apply) read as solid ink. A second run on the final build, with three 32-character names in each list, showed every name on two lines, six lines a list, at both sizes. With the Circle, Undo and Redo keys changed to `K`, `U` and `I` while the menu was open, the menu showed the new keys the next time it opened, and `K` picked Circle. A third run at 1600x1200 and 1200x1200 showed the menu outside the map at 4:3 and inside its top-left corner at 1:1, with the band, the column and the Channels page whole, and the game's airbase icons and names under the menu faint through its ground. Not seen in game: a real mouse wheel. The test input's wheel reaches the game's zoom without going through the mouse's input maps, so the map zoomed along with the step. A test build that also held that path off stepped the channel with the map still, and zoomed again with the pointer off the band.

- **Map tool hover.** On game build 26327221 at 1920x1080, the T9K41 Boltstrike tooltip appeared with Tools closed and with Circle active. Moving off the icon hid it until Circle snapped to the unit. It stayed visible between the centre and edge clicks, over a radius preset, and during a drag past the map edge. Clicking the edge or a preset, releasing the drag, or right-clicking to cancel cleared it. The same icon still responded to hover after each gesture, and the full map stayed open. At 3840x2160, the red weapon range, cyan detection range, and unit label stayed visible beside the green radius preview.

## Shared tracks: two-client check

Run on 2026-12-13, game build 26327221, over loopback.

Two clients joined one match, the sender with sharing on and broadcasting on the `reaper`, `private` and `atc` channels. The sender drew a pen stroke and placed a track by hand. A receiver with default settings, which has sharing off, got neither. A receiver with sharing on and no channels to receive got neither, and the sender skipped both for it. A receiver set to receive the same channels got the pen stroke and the track, and showed the track. 0.7.1 and this change behaved the same way. With no one paired, the sender's automatic ATC track logged as a teammate's track on 0.7.1 and as an ATC track with this change.

## Shared tracks: acceptance cases

These are the cases a two-PC session must pass before shared tracks count as working. One player hosts and the other joins the same faction over Steam, both with sharing on and network logging on, both broadcasting the same channel unless a case says otherwise. Each step is read from both players' logs (`NO Map Overhaul Track` lines and the sharing network log) as well as from the screen.

1. **Pairing.** Both logs show the handshake. A teammate on protocol 7 or older shows as on another version and never pairs.
2. **Placing.** The host tracks a friendly aircraft. Within a second the joiner sees its ring and block, and the joiner's log says the teammate's track on that unit was shown. The block reads the same type, altitude, speed, and heading within one refresh. The callsign and name are the joiner's own game's name for that pilot, so they can read differently on each PC.
3. **Owner drops.** The host clicks the aircraft again. The track leaves the joiner's map within a second.
4. **Teammate drops.** The joiner erases the host's track with the Eraser. The host accepts the erase as owner and the track leaves both maps. With the channel on the joiner's Receive list instead, the Eraser can't pick it.
5. **One block per aircraft.** Both players track the same aircraft. Each sees one block on it, their own.
6. **Enemy track.** The host tracks an enemy while the side's fix on it is accurate. The joiner sees it. When the fix is lost the host's log says the track was lost and it leaves both maps.
7. **Aircraft destroyed.** A tracked aircraft is shot down. The track leaves both maps and the owner's undo can't bring it back.
8. **Late joiner.** The host places two tracks, then the joiner joins. Once paired, the joiner sees both.
9. **Tracker leaves.** The joiner tracks an aircraft, then quits the game. The track leaves the host's map once the host drops the peer.
10. **HUD.** A received track's block shows under the aircraft in the joiner's 3D view, and not with Tracks in HUD off.
11. **Counting.** Each player's counter counts only their own tracks.

Who may do what: only the owner places a track and drops it by clicking, undoing, or clearing. A teammate who broadcasts its channel can ask the owner to erase it, as with any drawing, and a teammate who just receives can't. A late joiner gets each teammate's current tracks with their other drawings. A player's tracks leave their teammates' maps when that player leaves. Each player may hold up to Most tracks of their own, 32 by default. Teammates' tracks count against the received drawings' limits, and every block in the 3D view shares the 32 labels the HUD allows.

## Automated in-game checks for the Track tool

NO-Agentic-Framework ran these on 2026-12-02, game build 26327221, in airborne free flight with friendly AI aircraft spawned nearby. They add evidence, but the owner's own check of how things look still decides.

- **Placing and dropping.** With key 8 picked, clicking two friendly aircraft put a ring on each with a three-line block beside it, and the strip read 2/10. Clicking one again dropped its track and the strip read 1/10.
- **Refused targets.** Clicking a friendly truck left nothing on the map, and the strip read "Only friendly aircraft can be tracked."
- **Following.** After six seconds of flight each ring and block had moved with its aircraft, with new speed and heading.
- **Climb mark.** The arrow glyph first used for the climb trend showed as `?` in the map's font, which holds ASCII alone. `^` and `v` replaced it and read in game.
- **Minimap and loss.** A tracked aircraft showed its ring and block on the minimap. Shooting it down removed its track. The log had no errors from the mod.
- **Enemies, names, and the HUD.** With the build that shares tracks, an enemy fighter 12 km ahead with a live radar fix took a track like a friendly. After the player turned away and the last friendly sensor near it was shot down, its icon went stale and its track went within a few seconds, with one `lost` line in the log. With a Client-Side Renamer list holding a disabled row for the player's SteamID (`name | Viper 1-1`), the player's own track read `KR-67 Ifrit Viper 1-1` and the name, and heading north read `360°`. The enemy's block showed in the 3D view under its HUD marker. The strip counted 3/32.
- **Sharing between two PCs.** A Steam session on two PCs with separate accounts ran the acceptance cases above (DLL SHA-256 `ad29d44b07c6737f78761542beffeb36014ba2d1fb80094ecb9b2554128e90fb` on both, network logging on). The host flew under the test framework; the joiner first joined under it, then from the game's own command line so its map could be used by hand. All eleven cases passed. Pairing logged a handshake on both sides, and a joiner on the protocol 6 build logged `runs protocol 7, this build 6; ignoring it until it matches` while the host logged the reverse. Joining after the host had placed three tracks, the joiner applied a snapshot of three shapes and logged each teammate's track shown, twice. A new track reached the joiner in the next snapshot. The owner's undo, the joiner's Eraser (`erase request accepted; removed=True` on the owner), and the host's Eraser on a joiner's track each took the track off both maps. With the channel under Receive, the host's Eraser didn't highlight the joiner's track, and a click left it in place with "Erase not sent". With both players tracking one fighter, each saw a single block, their own, and the other's track logged hidden. An enemy tracked on a live radar fix showed on the joiner; when the host turned away it logged `lost`, and the joiner logged it hidden, then removed. A tracked friendly shot down by missiles logged `lost` and left the joiner's map, and the owner's undo brought nothing back. The joiner's tracks left the host (`receivedShapes` 1 to 0) once its game closed. A received track's block hung under the aircraft in the 3D view, and went with Tracks in HUD off, while the minimap still showed it. Each counter counted only its own tracks (1/32 beside three received, 3/32 beside one). The joiner's game named the host's pilot by its own Steam name for that account, without the callsign the host's game shows.
- **The Renamer's alias list.** With Client-Side Renamer 0.1.1 loaded and the player's own aircraft parked on a runway, the block read the game's name alone while the list had no row for the player and while the file was malformed. The Renamer kept its last list then, and the file was left as it was. A disabled row `Tester | Viper 1-1` for the player's SteamID64 gave the callsign Viper 1-1. An enabled row matched on the Steam name renamed the player to `Tester | Viper 3-3`, and the tool then added a disabled row for that SteamID64, which the Renamer loaded. Tracks showed on the minimap.
- **A dedicated server.** On 2026-12-02 and 2026-12-03, on a password-protected dedicated server running the game's own server tool over Steam, a player who joined it tracked a friendly AI fighter from the faction-select map, and the block followed the aircraft. In a session with two players on separate accounts, both on the same Broadcast channel, one player's track on their own parked aircraft showed on the other's map, and dropping it took it off that map. The server isn't counted as a teammate. Neither player's log had errors from the mod.
- **A parked aircraft.** On 2026-12-03, on a dedicated server, the player's own CI-22 parked in a revetment couldn't be tracked. The revetment's icon sits over the aircraft's, the click picked it (`Building 'Aircraft Revetment'`), and the tool refused it. With the pick taking an aircraft within reach first, the same click tracked the CI-22 and a second click dropped it.
- **Grid square.** On 2026-12-03, with time stopped, each block named the square the map's own grid label gave with the cursor on that aircraft: the player's own (`If107`) and a live enemy's (`He108`). The enemy's block in the 3D view read the same square as its map block.
- **Runway line.** With runway 06L at Feldspar International Airport targeted, a friendly's and an enemy's blocks each gained a fourth line, such as `FLDSPR INT RWY 06L 360° 5.9km`. Targeting 06R instead renamed the line on the next refresh, and Clear took it away, leaving three-line blocks.
- **A kill.** A tracked enemy fighter shot down by a friendly AI fighter lost its ring and block at once, the strip went from 2/32 to 1/32, and the log had one line for it. The log had no errors from the mod.
- **A stationary enemy's fix and changed blocks.** A block's change redraws through the drawing's revision, and a track whose fix holds without a live sighting shows at the last known position, with its grid square named from there. Unit tests cover both; neither was set up in game.

## Automated in-game checks for the menu's text size

NO-Agentic-Framework ran these on 2026-12-08, game build 26327221, in Escalation with the map open over the hangar, once with the build before the change and once after, at 1920x1080, 2560x1440 and 3840x2160. They add evidence, but the owner's own check of how things look still decides.

- **Text size.** Before, the menu's smallest labels were about 7.5 pixels tall at 1920x1080. After, the menu and all its text are a third larger, and the menu takes the same share of the screen at all three resolutions.
- **Placement.** At 16:9 the larger menu still stands left of the map, clear of the map's buttons, and the Channels page opens in its place. The log had no errors from the mod.
- **Menu scale.** The shots are at the default Menu scale of 1. Other scales were checked by unit test only.

## Automated in-game checks for the draw-to channel

On Nuclear Option 0.35.2 (build 27525286) at 1920x1080 near Sandrift Airbase, with sharing on and Broadcast `reaper`, the full map showed `DRAW TO reaper` beside the Tools button with the menu closed. The cockpit minimap showed no channel before opening the full map or after closing it.

Earlier checks on Nuclear Option 0.35 (build 27462665) with Broadcast `monsoon,mon1`:

- **Default settings.** Shift+2 with the map closed left the channel on `monsoon`. On the full map, Shift+2 moved the band to `mon1` (`2/2`), and it was still up three seconds later.
- **Channel keys in flight on.** With the map closed, Shift+2 selected `mon1` and Shift+1 switched back to `monsoon`.
- **Show draw-to channel off.** The closed menu on the full map was the Tools button alone.

## In-game checks for straight pen lines

In single-player on game build 26327221 at 1920x1080, a bent cursor path with Right Shift held drew a straight line. A Left Shift-click extended it. Undo removed only the extension, Redo restored it, and clicking the extension with Eraser removed the whole stroke. Right Shift+2 and Left Shift+1 still switched drawing channels. The session did not test sending the stroke to another player.

## In-game check for cockpit note colour

In single-player on game build 26327221, a red Text note appeared red on the map in both builds. In the cockpit captures, it appeared green before the fix and red after it.

## Automated in-game checks for 0.6.1

NO-Agentic-Framework ran these on 2026-11-07 and 2026-11-08, game build 26327221, at 1920x1080. They add evidence, but the owner's own check of how things look still decides.

- **3x3 rail.** The rail stood in three columns left of the map, its 3x3 tools in 31-pixel cells, clear of the speed readout and the BDF button. The two cells after Recolour showed dimmed dots, a COMING SOON tag on hover, and ignored a click. The Recolour icon, a paint bucket with a drop, matched the other icons' weight. Its hint fit on one row of the strip.
- **Recolour.** With red picked, pointing at a magenta Bearing/range arrow drew it red over itself, label plate included. A click left it red, and Undo brought the magenta back. A red 5 nm circle on the player's aircraft, recoloured cyan, turned cyan on the full map, on the minimap, and as its ring in the 3D view. The log had no errors from the mod.

## Automated in-game checks for 0.6.0 beta 4

NO-Agentic-Framework ran these on 2026-10-22, game build 24724372. They add evidence, but the owner's own check of how things look still decides.

- **3D rings on the GPU.** Paused frames at 150 m past ten ships with the heavy drawings, flying straight and weaving. Each frame was shot with the shader and with the CPU path (RingsOnCpu) at the same moment. Seven of eight frames differ by 2 to 38 pixels in 3.7 million. The eighth, with many rings edge-on at the horizon, differs by 1,690. Rings cut at the screen edge and the near plane alike, hide while the full map is open, and the log names the path in use. The shader loads from the plugin folder.
- **Batched notes.** The same flight and perf-test drawings, shot with notes batched and with one TextMeshPro object per note, on the minimap and full map at the same slice. The notes read the same, rims and colours included, and stand upright on the heading-up minimap. The mod's graphics fell from 138 to 99, and its TextMeshPro objects from 39 to 19.
- **Rail with custom colours.** At 2560x1440 and 1920x1080, with two custom colours saved, the rail stood in three columns left of the map. Its top sat about 14 design pixels above the map's and clear of the speed readout, and its bottom cleared the BDF button. Add on a colour that the built-in green swatch or the custom purple one already had picked that swatch and saved nothing. Add on a new colour still saved it in the next slot.
- **Four players sharing.** Four game instances on one PC ran the loopback build (`build/Build-Loopback.ps1`) for 15 minutes, each running the Bidirectional perf test with 71 drawings and a note changing twice a second. There was no decline across 32 cycles and no growth in graphics or heap. A pre-fix build under the same load didn't decline either, so the drop the owner reported in larger sessions is still unreproduced.
- **Performance log detail.** Two runs: single player flying level before, during, and after a perf test, then four loopback players each running the Bidirectional perf test. Every window logged its detail line. Outside the test it held the canvas update and render counters, about 0.5 ms and 285 batches a frame in single player and 0.65 ms and 300 batches on the group's host. While the test ran it held the perf test's own note, and the canvas time came back once the test ended. Rebuild counts rose with the test's drawings. Rings read up to 16 on the GPU, and not drawn while the full map was open. The context read 1 on the team in single player and 4 in the group. The host's teammates line named three ready peers, each holding and showing 71 drawings at the test's heavy slices, with their messages and kilobytes each way and `Steam n/a` on the loopback transport. Steam's session status wasn't checked between two PCs. Both runs passed again once each window started before its lines were written: 19 windows in single player, and 35 to 46 per player in the group. Each window had its detail line, every window had a teammates line once sharing paired, mission time read in multiplayer, and the log raised no warning.

## Local 0.6.0 preview

A two-player Steam playtest on 2026-10-05 reported missing drawings and unreliable channel changes. A repeat test with diagnostics found the same protocol and assembly build on both clients, 20 outgoing Hello attempts on the host and 29 on the other client, no completed handshake, and no exchanged snapshots. The host's game log twice records Mirage trying to accept a Steam Messages connection and getting InvalidParam just before the drawing session fails. The installed Mirage transport's callbacks had no connection ownership checks. The compatibility patch filters those callbacks, and asynchronous failures now trigger bounded recovery.

On 2026-10-06, startup with the installed fix showed both ownership patches loading under the game's Mono runtime. The log records `Steam gameplay callbacks now require their transport's own connection or listen socket.` and assembly build `35eba305-4f40-4466-aadc-c03e647adead`. The installed DLL matched the built and packaged DLL, SHA-256 `1ee0f57f9ac5b80b050906c5212f834fc55441160a12123cb64dc43ed76e0385`. This shows the patches install, not that multiplayer delivery works.

On 2026-10-06, a manual Steam test ran the protocol-3 live 0.6.0 installs on Vulcan and Gemini with separate accounts. The paired logs show delivery both ways, with 74 snapshots applied on Vulcan and 73 on Gemini, and no send failures logged. Matching snapshot sequences and shape counts tie both logs to the same session. Channel changes briefly hit receive limits before later snapshots arrived. The author reported that the other drawings worked, but BRA arrows attached to aircraft and units were missing. Both logs repeatedly record `omittedAnchored=1`, because that build left those arrows out before sending. The protocol-4 update allows BRA anchor references and uses the recipient's live tracks for visibility and measurements.

On 2026-10-06, the author reported that the protocol-4 playtest looked good on both machines. Track loss, reacquisition, and collaborative erase weren't reported separately. [Sharing validation](SHARING.md#validation-before-release) lists the remaining cases.

On 2026-10-10, two Steam sessions on Vulcan and Gemini, game build 24724372, checked whether sharing traffic disturbs a teammate without the mod. In the first, Vulcan hosted (DLL SHA-256 `f3d4bc40a77c8371d41119cdf8b4d7613df8482a0cfa7332fcd17088c3751359`, network logging on) and Gemini joined the same faction with BepInEx disabled. The host sent 19 Hellos and recorded 9 failed drawing sessions over nine channel changes. Gemini stayed connected throughout. Its verbose Steam log shows each drawing session timing out, reported only through the Messages session-failed callback and never through the connection-status callback that the game's transport reads. In the second, Gemini hosted unmodified and Vulcan joined as a modded client (DLL `3eb223fa97274121fdcd4460780f66d699a68cea43c8f5fad405dc0048fac67b`). The host never surfaced the drawing connection, and both games stayed connected. The 2026-10-05 failure happened because both players ran the mod, which turns on the Messages interface on the receiving side. The same run showed that each channel change renewed the probe budget for a teammate without the mod. Discovery now keeps that budget for the whole mission. A teammate running a different mod that uses Steam Messages without this patch is still untested.

Later on 2026-10-10, a paired Steam playtest of the protocol-5 build (DLL SHA-256 `aa1bbe04aae23da54063fe245c030cff7544326fcfefc0ab021c57ebb53d9014`, network logging on both) had Vulcan host and Gemini join the same faction. Vulcan broadcast `command` and received `command,test`. Gemini broadcast `test` and received `command`. The pair handshook on Gemini's first faction choice, and Gemini drew all seven of the author's drawings: a pen line, a note, two circles with ranges, a BRA arrow from the aircraft, and a five-waypoint route. A channel Apply on Vulcan, adding `test` to Broadcast, re-paired in 0.2 s and restored all eight drawings, and an owner erase reached Gemini. With both broadcasting `test`, Vulcan erased Gemini's three-waypoint route. Gemini accepted the request as owner, and the empty snapshot reached Vulcan 0.3 s later. Idle peers exchanged only heartbeats, with no snapshot resends. Neither log recorded a quarantine, a flood reset, or a mod exception. The author asked for drawings on channels other than the selected one to draw dimmer.

An automated single-player check through NO Agentic Framework (DLL `f0ed4ba8`, Broadcast `command,test`) then drew a waypoint route on `command` and a circle on `test` on the full map. While drawing to `test`, the route drew at reduced opacity and the circle at full. After Shift+1 selected `command`, the circle dimmed and the route returned to full. The circle's summed red channel fell from 190,229 to 126,167 against the map. The waypoint tool kept extending its one route. The author compared 25% opacity with a darkened colour in game and chose half opacity and 60% brightness. The Waypoint tool's guide line now dims with its route, and a further check confirmed both states on a three-waypoint route.

A further two-PC session the same day covered the reverse join order, with Gemini hosting and Vulcan joining (DLL `e715f603`, network logging on both). With Vulcan on BDF and Gemini on PALA, both sharing sessions ran with no eligible teammate and exchanged nothing. The game offers no team change within a mission, and a client that rejoins keeps its faction. With both on BDF, the pair handshook on Vulcan's faction choice, and Gemini's two-waypoint route reached Vulcan. After Vulcan's game was killed and rejoined, Gemini dropped and re-added it. The pair handshook again 2 s after it reappeared, and the route reached Vulcan 0.2 s later. No log recorded a quarantine or a mod exception.

Lifecycle checks followed, with Vulcan hosting through NO Agentic Framework so sharing could be switched mid-session:

- With Vulcan's sharing off while Gemini drew, Vulcan sent nothing. Switching it on first never paired. The probes went out without Steam's session-restart flag and failed at once on the broken session that Gemini's unanswered probe had left. With the flag restored (DLL `d97057d7`), Vulcan received Gemini's two drawings 12 s after switching on, within Gemini's retry cooldown.
- Switching Vulcan's sharing off cleared its received drawings and closed the channel. Gemini expired the peer 15 s later and stayed connected. Switching it back on re-paired within 24 s (DLL `50df2b8a`).
- Restarting the mission, through the framework or the host's own Restart Mission button, returned the host to the main menu, and the client quit. Sharing reset on both sides and closed its channels without errors.
- In two of about twelve sessions, the joined client's main thread froze for about a minute. Each freeze began about two seconds after its 60-second probe opened a new drawing connection while the host's sharing was off or just enabled. The client stopped reading its gameplay connection, and the server dropped it. The connection guard filtered no close in the second freeze. No freeze came from sessions with probe failures alone, typing with a probe failure, Enter while typing, both sides connecting at once, or four automated repeats of the full sequence. The mod now logs any frame gap over five seconds and any Steam call that blocks past 250 ms, so a recurrence names where the frame stopped.
- Another client crash in that series came from replacing its plugin DLL while the game ran, not from the mod.
- A teammate's received circles appeared on the host's minimap with their range label, and as a 3D ring in the cockpit view.

On 2026-10-17, a two-PC Steam session checked the beta 3 build (DLL SHA-256 `9681f002d54614c5bb6559102c0d513897ebbf110b51fb61f511d905ff8834f3` on both PCs) in Escalation, with Vulcan hosting and Gemini joining over Steam. The author reported that sharing worked, including circles, notes, and routes attached to units. Before this session, Vulcan's crash folder held four reports from sessions where sharing ran. Each ended at the game's Steam shutdown with no sharing reset logged before it. This time Gemini closed its game while still paired with Vulcan, then Vulcan closed its own. Neither wrote a crash report, and Vulcan's log shows sharing reset before the game's quit sequence and Steam shutdown.

On 2026-10-24, a dedicated-server session checked sharing on a server that isn't a player's own (DLL SHA-256 `025f1164d93923882e7b7ad114226f5865771169cd79ef87349259470391dc3f` on both PCs). The official dedicated server (Steam app 3930080) ran hidden and password-protected in Steam mode on a Linux VM, with Escalation. Vulcan and Gemini joined it with `-autoConnect`, and both picked BDF. A beta 4 log from a public Steam dedicated server had stopped at `server Steam identity not eligible`. With this build, both logs reached `active Steam team session`, the pair handshook with one channel matching each way, and a pen line drawn on Gemini reached Vulcan (`rx Snapshot accepted`, one received shape). Neither log recorded a quarantine or a mod exception.

On 2026-10-24, logs from three modded players in one ATF session on beta 5 each showed at least one main-thread freeze of 0.38 to 1.01 s when sharing connected. The session had 27 on the team, and each player had 26 eligible teammates, 2 of them modded. Steam's warning showed its service thread holding the networking lock in `BeginFetchNetworkConfig` while handling a P2P signal. Each player logged 66 to 79 failed sessions from probing teammates without the mod three times. The same day, the build that holds sessions until Steam's relay config is current and probes once (DLL SHA-256 `9e32d539d005ec9d1382c69eb98492e3d5b859d14fd5b5d639635f674b6621bf` on both PCs) ran on the VM's dedicated server. Both logs record the config going current within 10 s of launch, before joining. The pair handshook 0.4 s after the second player picked BDF, and a pen line reached the other PC. Neither Player.log recorded a Steam lock held longer than 16 ms. Whether the freeze is gone with 26 teammates needs a big server to check.

Later on 2026-10-24, the build with the security review's fixes (DLL SHA-256 `aad6f7d063ec76608fce729f5caca4db9ea8d344316ab0c7ab5ec650d713ab2c` on both PCs) ran on the VM's dedicated server. Both clients picked BDF and paired, and a pen line drawn on Gemini reached Vulcan. With Vulcan's tool rail open, hovering that line started the strip with `Drawn by` and Gemini's player name. Hovering empty map showed the usual hint. Vulcan's Player.log recorded no Steam lock held for 100 ms or more and no exception.

On 2026-10-25, NO Agentic Framework sessions at Feldspar on Ignus (2560x1440) checked the RC's map changes with the `rc/0.6.0` build. Runway numbers moved onto the runway once zoomed in and stayed upright. The centre line drew 30 m dashes with 60 m gaps and wasn't drawn zoomed out. The black text outline traced each letter at width 1 and thickened at 2. With two Broadcast channels, Shift+2 moved Draw to onto the second and Shift+1 back to the first. A seeded airbase name size of 11, an old default, came up as 14 on the first start, as the one-time look switch moves it.

Later on 2026-10-25, the RC 1 build (DLL SHA-256 starting `ebe98619`, on both PCs) ran on the VM's dedicated server in Steam mode. Vulcan and Gemini joined BDF and paired, and a pen line drawn on Gemini reached Vulcan. Neither Player.log recorded a Steam lock hold after sharing started, and the only ICE warnings came from the game's own server connection.

On 2026-10-17, a single-player NO Agentic Framework session checked the in-place redraw with the build that adds it. It drew a three-waypoint route, undid back to two waypoints, redid to three, then switched the drawing channel. Undo removed the third waypoint's line, marker, and number and left nothing behind. Redo restored them, and after the switch the route dimmed with its labels. A teammate's changing drawings use the same redraw but weren't checked between two PCs.

On 2026-10-22, NO Agentic Framework sessions on Vulcan checked the 3D rings drawn by the shader (DLL SHA-256 `0c774007208de1a80964665cfa872c1074a8c79ea99e3af582e386e6364c632d`, `nomapoverhaul-shaders.bundle` `a6d16586ca334f08d2f855af251b4a4c267e31579a945ddfa47ae91bc7b426a1`) at 2560x1440. They flew at 150 m past 10 ships carrying the perf test's heavy drawings, straight and weaving 60 degrees either way. Each of eight paused frames was shot twice, once drawn by the shader and once with RingsOnCpu on. The two matched, including rings cut by the screen's edges and rings passing under and behind the camera. Seven frames differed in 2 to 38 of 3,686,400 pixels by more than 24 levels. One, with many rings stacked edge-on near the horizon, differed in 1,690. Without the bundle beside the DLL, the log said the rings were drawn on the CPU, and they were. In the perf test's heavy minimap slices, flying straight and then weaving, the rings' own time fell from 0.198 to 0.030 ms a frame and from 0.144 to 0.031. Mesh rebuilds fell from 0.339 to 0.016 and from 0.259 to 0.027, and canvas time from 1.050 to 0.726 and from 1.052 to 0.847. Not checked: the shader's rings hiding while the full map is open, other graphics cards, and Direct3D 12 or Vulkan.

On 2026-10-05, a live-stack UI check at 1920×1080 showed mixed-case Broadcast input displaying `command, medusa` at once, and Shift+C appending a lowercase `c`. Receive input stayed lowercase with Caps Lock, and uppercase Receive text displayed `command, skynet`. The check discarded its drafts and restored the Caps Lock state. Paste goes through the same character-validation hook in the installed TextMeshPro input code, but this check didn't exercise clipboard paste.

The source compiles against the installed game's assemblies. Unit tests run the protocol and session logic without Steam or Unity. The local dev build was installed on 2026-10-05, and its DLL hash matched the compiled artifact. An offline live-stack session through NO Agentic Framework and Computer Use showed legible selected-channel and sharing-toggle labels with dim highlights at 1920×1080, and the author approved the screenshot. The session logged no errors from NO Map Overhaul. The shorter-copy update, typing and control restoration, and destination visibility during hover still need in-game checks. The earlier observations below apply to their named versions, not to 0.6.0 sharing. [Sharing validation](SHARING.md#validation-before-release) lists the remaining multiplayer checks.

## In-game status for v0.5.0

Tested on Nuclear Option 0.34.2 (Steam build 24724372), Unity 2022.3.62, BepInEx 5.4.23.4, in single-player free flight and the Escalation mission, with other client mods loaded, NOAutopilot among them. Most rows date from 2026-09-26. The gear-down callout, the master switch, the map tools and their keys, the settings layout, and the perf test date from 2026-09-30, and airbase names and runway numbers across zoom from 2026-10-01. The author saw every row marked Observed in game, before the mod was renamed from Baanish UI Improvements.

| Area | Status | Evidence or remaining work |
| --- | --- | --- |
| Plugin loads | Observed | `NO Map Overhaul 0.5.0 loaded.` in `LogOutput.log`. |
| Fresh install | Not yet tested | The plugin-only archive extracted into a game with no earlier install loads, and creates `com.baanish.nuclearoption.mapoverhaul.cfg`. |
| Upgrade from Baanish UI Improvements | Observed | With the old folder removed by the install script, the first start logged `Carried 45 saved settings over`, and F1 showed the old values without the missile arrows. |
| Old install left beside it | Not yet tested | With `BepInEx/plugins/BaanishUiImprovements` still there, the log warns to delete it, and runways, names, and the Tools button draw once. |
| Master switch | Observed | Turning General → Enabled off in F1 removes the runways, approach line, and HUD label. Turning it back on restores them. Airbase names and the boundary weren't turned on for this check. |
| Strip alignment | Observed | North Boscali (Heartland): strips sit on the runway outlines painted on the map, both runways. |
| Runway numbers | Observed | North Boscali 03, 21, 12, 30 at the correct ends in the HUD font; Opal with both ends numbered. |
| Contrast on busy map art | Observed | Feldspar: the dark rim keeps strips visible over bright linework. |
| Dashed approach line | Observed | Opal: dashes off the lined-up end at the approach width and opacity. |
| Carriers excluded | Observed | No runway graphics on ships. |
| HUD callout | Observed | `RWY xx` sits below the lined-up threshold, with and without IncludeAirbaseName. |
| Callout with gear down only | Observed | With OnlyWithGearDown on, the label stays hidden with the gear up and shows once the gear lever is down. |
| Map tools rail | Observed | Every tool, swatch, Undo, Redo, and Clear work; left clicks go to the tool and not to unit selection; a Pen drag doesn't pan the map. |
| Rail and strip placement | Observed | The rail stands left of the map and the strip above it, both outside the map, and the strip stays clear of the mission clock; each hover tag shows beside the cell it names. |
| Map tool keys | Observed | `H` opens and closes the rail; `1` to `6` pick Bearing/range, Circle, Text, Pen, Waypoint, and Eraser, opening the rail when it's closed. |
| Waypoint route | Observed | Numbered route with the next two waypoints labelled in the 3D view; the route moves on as waypoints are flown; Restart goes back to waypoint 1 without skipping waypoints behind; undo back to an erased route resumes its progress; markers clip at the minimap edge. |
| Text notes and typing | Observed | Typing a note with W, A, S, D, and M leaves the aircraft alone, and the controls, the Escape pause menu, and NOAutopilot's hotkeys work again after Enter. |
| Notes on units | Observed | A note placed on a contact follows it on the map and in the 3D view, reads `lost` when the track goes stale, and goes when the contact is destroyed. |
| 3D labels on one unit | Observed | A bearing label and a note on the same unit stack in the 3D view instead of overlapping, with the bearing on top. |
| Bearing, circle, and 3D rings | Observed | Arrows, circles, and labels draw flat and thin in the default green; a circle's radius stays at the cursor when dragged over a unit; circles show as rings in the 3D view. |
| BRA labels | Observed | An arrow ending on a unit adds the unit's altitude to its label, and the range is the straight line through the air to it. |
| Bearing from your aircraft | Observed | Double-tapping the Bearing/range key starts the arrow on your aircraft, and it follows you as you fly. |
| Rail reopens on the last tool | Observed | Closing and reopening the rail, or the map, brings back the last tool picked. |
| Tools under a moving map | Observed | With the cursor still while the full map follows the aircraft, the eraser's highlight stays on what a click would delete. |
| Right click | Observed | With the rail open, right click cancels a drawing in progress or deletes a drawing, and NOAutopilot places no waypoint; with a friendly unit selected, the game's move order wins; with the rail closed, NOAutopilot's right click works. |
| Map labels on the turning minimap | Observed | Bearings, radii, and close waypoint numbers stay upright, clear of each other and of their arrowheads while the minimap turns; plated text renders sharp. |
| Fair play | Observed | An arrow tied to an enemy freezes and reads `lost` about 4 s after the radar track breaks, and resumes on reacquiring it. |
| Airbase names, friendly only | Observed | Only your own side's airbases get names, including captured and mission-added ones. |
| Settings layout | Observed | F1 shows the grouped sections in order, with the advanced rows behind "Advanced settings"; saved values carried over to the new sections. |
| Perf test | Observed | Escalation, level flight, interleaved slices. Frame rate against the mod off: no drawings -1.3% (minimap) and -0.6% (full map); typical drawings, 11 shapes, -6.3% and +2.5% (within noise); heavy drawings, 71 shapes, -17.8% and -6.3%. |
| Approach follows the nearest end | Observed | The line and callout show off the nearest runway end, including on a base leg flown side-on to the runway. Earlier heading-based rules failed in game three times: a closed pattern switched ends, circling flip-flopped, and final-only hid the line during the turn onto final. |
| Helicopter hides runways | Observed | A helicopter sees no strips, line, or callout; the Tarantula tiltrotor sees runways. |
| Minimap rotation | Observed | Numbers stay upright while the heading-up minimap turns. |
| Airbase capture | Observed | Runways appear and disappear as an airbase changes faction. |
| Airbase boundary | Observed | The circle centers on each friendly airbase, also in a helicopter, and the tuned 1% fill and 10% edge read well. |
| Harmony Sands takeoff-only lane | Observed | The takeoff-only lane is hidden; its garbled custom-name label is gone. |
| Feldspar painted numbers | Observed | Ignus: 16/34 on the crossing runway, and the free-flight mission's duplicate airbases carry the same numbers. Other fields' paint hasn't been compared. |
| Harmony Sands painted numbers | Checked by agent | 2026-10-11, NO Agentic Framework free camera over each threshold: all four ends of the parallel pair are painted 14 or 32, with no letter. Main's build labelled the southwest runway 13/31. |
| Number as painted setting | Checked by agent | 2026-10-11, NO Agentic Framework, Ignus at 4K: on (the default), Feldspar's crossing runway reads the painted 16/34; off, it reads 15/33 like the game's clearance. |
| Parallel runway letters | Checked by agent | 2026-10-11, NO Agentic Framework, Ignus with Feldspar friendly: the long runways read 06L/24R (north) and 06R/24L (south), and the crossing runway keeps 16/34. Main's build showed 06 and 24 on both. Not yet seen by the author. |
| Airbase names | Observed | Full map with ShowNames on: one name per airbase under its centre, clear of the friendly icon, and Ignus free flight's three Feldspar airbases share one label. |
| Airbase names zoomed in | Observed | Zooming the full map in moves each name down to its capture circle's edge, below the base's units, up to a limit. |
| Runway numbers zoomed out | Observed | Zooming the full map far out hides every runway's numbers on the same wheel click; the cutoff of 100 was tuned live at 3K. |
| Map text rim | Observed | Runway numbers and airbase names at size 8 read over bright map linework with the 1-unit dark rim. |
| Multiplayer | Observed for v0.4.0 | A multiplayer session showed no problems. Join direction and lobby size weren't recorded. The v0.5.0 map tools haven't been flown in multiplayer yet. |

"Observed" means seen in game during manual testing. It doesn't mean an automated test covers it.
