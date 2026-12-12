# Estimated landing order

A controller in ATC mode sees which runway end a pilot is landing on only when that pilot has picked one with the Runway tool, which needs this mod. AI aircraft and players without the mod show nothing. **Estimate landing order** guesses the end and the order from how each tracked friendly aircraft flies. It is a prototype and starts off.

## Using it

Turn on ATC mode, then **Estimate landing order** under **F1 → Map Tools / Tracks**. Each tracked friendly aircraft that is landing gets a prefix on its data block's runway line:

- `PICK #1 FLDSPR 06L 4nm`: the pilot picked this end, and `#1` is the slot they chose. A pick always wins over an estimate.
- `EST #2 FINAL HIGH FLDSPR 06L 2nm`: an estimate. The number is the aircraft's place in line for that end. `FINAL` or `BASE` is the leg it seems to be on, and `HIGH`, `MED` or `LOW` is how closely it matches that leg. They describe geometry, not a measured probability.

The estimate is local to your game. It's never shared, and it changes nothing about tracks, picks or sharing. Only picked ends get the pattern, off-norm and glide path cues. Only tracked aircraft are estimated, so with the track limit reached the order can leave aircraft out.

## What it reads

Only what the map already shows: each tracked aircraft's position, altitude, speed and heading, for aircraft of your side, never your own. Picks come from the runway picks ATC mode already receives (`CollectAtcPatterns`), and tracks from the same source as the map's track blocks (`GameTrackSource`). Neither establishes a teammate's or AI aircraft's gear, flaps, fuel or pilot state as visible on the map. Whether another interface could read them is unverified, so the estimate treats them as unknown and gives them no weight. Pilots with and without the mod are judged the same way, and AI aircraft too.

Runway ends come from the friendly airbases the map knows, in the directions the runway allows. Each threshold's elevation stands in for the touchdown point. Carriers are left out, since their decks move. A pick on a carrier still shows.

## How it decides

About once a second, it compares each aircraft with its last sample. An aircraft counts as landing on an end after two matching intervals in a row, so three samples, in each of which:

- it flies at 35 to 150 m/s and descends at 1 to 16 m/s, with its motion matching its heading and speed;
- it is within 10 km of the threshold, in front of it, and between 10 m and 10% of the distance plus 50 m above it;
- it is either on final, lined up with the runway and closing on it, or on base, 1.5 to 6 km out and 0.5 to 5 km to the side, flying straight at the centre line.

On final it is `HIGH` within 75 m of the centre line, 40 m of a 6% glide path and about 10 degrees of the runway heading, and `MED` otherwise. Base is always `LOW`. An aircraft that fits two ends at once gets no estimate. Downwind and turns get none either, since they say little about which end comes next.

The estimate drops at the next sample when the aircraft climbs, levels off, turns away or passes the threshold. A track that stops updating for 3 seconds, a mission or side change, and turning off the setting, the tools or ATC mode all clear it.

## Order

Picked pilots keep the slots they chose, per runway end. The rest are ranked by seconds to the threshold, skipping slots a pick holds: along the runway divided by closing speed on final, or the distance to the centre line plus the distance along it, divided by speed, on base. Ties go to the lower unit ID. Ranks above 4 are shown but match no pattern slot. Two pilots who pick the same slot both keep it.

Shared landing queues are proposed to feed in the same way: each resolved queue claim would become a pick, with its slot, before the ranking runs. Which wins when a queue claim and a runway pick disagree is still open.

## Known limits

- A descending low pass looks like an arrival.
- Wind, lag, formation turns, slow aircraft and a level base leg can hide a real arrival.
- There's no touchdown signal, so a landing is never confirmed, only the estimate dropped.
- Open questions before wider use: the precedence between shared queue claims and runway picks, how to show two pilots on one slot, whether to smooth ranks that jump, and whether a list of the whole queue is needed.

## Tests

`LandingTests` replays generated samples on a 2 km east-west runway, 09/27, at an assumed 100 m elevation. At second two, the third sample, 09 ranks an aircraft about to touch down, a go-around, a straight-in and a base leg in that order. At second three only the straight-in and the base leg remain. A level overflight and a departure never queue, and 27 ranks separately. No recorded flights are used yet.
