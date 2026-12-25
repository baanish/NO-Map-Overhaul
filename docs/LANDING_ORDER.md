# Estimated landing order

A controller in ATC mode sees which runway end a pilot is landing on only when that pilot has picked one with the Runway tool, which needs this mod. AI aircraft and players without the mod show nothing. **Estimate landing order** works out the end and the order from how each friendly aircraft flies, so you can see who gets there first. It starts off.

## Using it

Turn on ATC mode, then **Estimate landing order** under **F1 → Map Tools / Tracks**. The runway line of a tracked aircraft's data block then shows:

- `EST #2 FLDSPR 06L 2nm`: an estimate. It seems to be landing on 06L, and should be the second to get there.
- `#1 FLDSPR 06L 4nm`: the pilot picked this end. The number is still worked out from how they fly.

The number is the order aircraft should arrive in, not a clearance and not a pilot's **Slot** in the landing queue. A pilot in slot 1 who is further out than the pilot in slot 2 shows `#2`. Each runway end has its own order. Your own aircraft counts too, so the others are numbered behind you.

It's worked out in your game and never sent. It changes no tracks, picks or patterns.

## How it decides

Once a second it compares every friendly aircraft's position, height, speed and heading with the second before. An aircraft is landing on a runway end when it's no higher than an arrival would be and, twice in a row, it is either:

- on final, within 10 nm, and aimed at the touchdown point;
- or flying straight at the extended centre line from up to 9 km away, to meet it 1.5 to 7 km before touchdown.

It stays on that end through the turn onto final. A pilot's own pick decides the end, and the number shows once they fly towards it. The estimate goes when the aircraft climbs away, flies level in the last 2.5 km, turns away or touches down. A second or two of odd flying doesn't drop it.

The order goes by when each aircraft should touch down. That allows for slowing to the aircraft type's own landing speed, so a fast jet behind a slow propeller aircraft can be ahead of it in line.

A pilot flying a landing queue pattern gets a number on base, whichever slot they have. Nobody on the holding circle gets one, as long as **Downwind offset** is at its default or wider.

## How good it is

Checked against 43 landings by the game's own AI, recorded in game version 0.35.4. 28 are at two crowded airfields, where its limits were tuned. The other 15 are from a 35 minute Escalation battle it hadn't seen.

| Before touchdown | Crowded airfields: right end | Right end and right number | Battle: right end | Right end and right number |
| --- | --- | --- | --- | --- |
| 15 s | 28 of 28 | 25 | 15 of 15 | 15 |
| 30 s | 26 | 21 | 14 | 14 |
| 45 s | 27 | 20 | 13 | 13 |
| 60 s | 16 | 8 | 9 | 9 |

- Half the landings showed the right end without a break from 57 seconds before touchdown or earlier.
- Between 30 and 60 seconds out, 9 in 10 predicted times were within 7 seconds.
- Many of the wrong numbers at the crowded airfields came from an aircraft ahead that then went around: 5 of the 7 at 45 seconds.
- In the battle, aircraft that weren't landing or were landing elsewhere showed a wrong estimate for 324 of 7,225 aircraft-seconds in the air.

No landing by a player has been measured. Landing queue patterns and the holding circle are checked with made-up flights along the paths the map draws.

## What it can't know

- A pilot who goes around keeps their place until they climb, turn away or reach the last 2.5 km without descending, and everyone behind them is one too high until then.
- With parallel runways it can show the nearer one until the aircraft turns onto final.
- A low pass down the runway looks like a landing until it's nearly over the runway. An aircraft flying low and straight across a final gets a number until it has crossed.
- Carriers are left out, because their decks move, and so are marked runways and helicopters. A pilot who picked a marked runway shows as `PICK` in the Arrivals panel. The Tarantula counts as a plane.
- Only tracked aircraft have a data block to show it on. The others still count in the order, so numbers can skip.
