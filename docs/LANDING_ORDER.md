# Estimated landing order

In ATC mode, **Landing queue** lets you order arrivals on the right of the full map. **Estimate landing order** suggests a runway end and an order from how each tracked friendly aircraft flies. The two settings are independent and start off. Neither changes a pilot's circuit or sends the order to another player.

## Using it

Turn on ATC mode, then **Landing queue** under **F1 → Map Tools / Tracks**. Each end in use, with a pilot pick, with an estimate or with a queue gets a list. The arrows by the name switch ends. Set an end in use with Runway if there isn't one yet.

1. Click a `+` row to accept a suggestion, or choose **Add aircraft** to pick any unqueued friendly track. A pilot pick is a suggestion too.
2. Drag a numbered row onto another to move it to that position. The other numbers close up. Long lists show nine rows at a time. The last row repeats on the next page so you can move an aircraft across pages.
3. Right-click to remove an aircraft. Its suggestion can still show. To change ends, remove it first and add it on the other end.

An aircraft keeps its place if the estimate drops. It leaves when its track or runway is lost, or the game counts it as landed (below 5 m and slower than 2.5 m/s). Closing the full map keeps the order. Turning off the panel, the map tools or ATC mode, changing sides or leaving the mission clears it.

Turn on **Estimate landing order** for times in the panel and a prefix on the runway line of each qualifying track:

- `PICK #1 FLDSPR 06L 4nm`: the pilot picked this end, and `#1` is the slot they chose. A pick always wins over an estimate.
- `EST #2 FINAL HIGH FLDSPR 06L 2nm`: an estimate. The number is the aircraft's place in line for that end. `FINAL` or `BASE` is the leg it seems to be on, and `HIGH`, `MED` or `LOW` is how closely it matches that leg. They describe geometry, not a measured probability.

The estimate is local to your game. It's never shared, and it changes nothing about tracks, picks or sharing. Only picked ends get the pattern, off-norm and glide path cues. Only tracked aircraft are estimated, so with the track limit reached the order can leave aircraft out.

## What it reads

The estimate uses position, global altitude relative to the runway, speed and heading for tracked friendly aircraft, never your own. The stock tooltip uses radar altitude instead. Gear, flaps, fuel and the AI's own plans play no part. Pilots with and without the mod are judged the same way, and AI aircraft too.

Runway ends come from the friendly airbases the map knows, in the directions the runway allows. Each threshold's elevation stands in for the touchdown point. Carriers are left out, since their decks move. A pick on a carrier still shows.

## How it decides

About once a second, it compares each aircraft with its last sample. An aircraft counts as landing on an end after two matching intervals in a row, so three samples, in each of which:

- it flies at 35 to 150 m/s and descends at 1 to 16 m/s, with its motion matching its heading and speed;
- it is within 10 km of the threshold, in front of it, and between 10 m and 10% of the distance plus 50 m above it;
- it is either on final, lined up with the runway and closing on it, or on base, 1.5 to 6 km out and 0.5 to 5 km to the side, flying straight at the centre line.

On final it is `HIGH` within 75 m of the centre line, 40 m of a 6% glide path and about 10 degrees of the runway heading, and `MED` otherwise. Base is always `LOW`. An aircraft that fits two ends at once gets no estimate. Downwind and turns get none either, since they say little about which end comes next.

The estimate drops when the aircraft climbs, levels off, turns away or passes the threshold. An aircraft missing from a sweep loses its estimate. A gap over 3 seconds between sweeps clears the samples. This measures time between local readings, not the age of a network update.

## Order

The panel shows the controller's numbered queue first. Unaccepted estimates follow in predicted arrival order, then pilot picks without an estimate. A pilot's slot is a choice of circuit, not a place in this queue. `EST` on the map always describes the estimate, even after the controller reorders the queue.

On final the time left is distance along the centre line divided by closing speed. On base it's the distance to the centre line plus the distance along it, divided by speed. Both assume the aircraft keeps its current speed. A turn or a speed change can reverse the order. Each estimate is added to its own sample time before comparing arrivals. Ties go to the lower unit ID. The panel rounds the remaining seconds up.

## Known limits

- A descending low pass looks like an arrival.
- Wind, lag, formation turns, slow aircraft and a level base leg can hide a real arrival.
- There's no touchdown signal, so a landing is never confirmed, only the estimate dropped.
- `NO LINK` means no current connection through the mod. It cannot distinguish an unmodded pilot from one with sharing off or an incompatible version.

## Tests

`LandingTests` replays generated samples on a 2 km east-west runway, 09/27, at an assumed 100 m elevation. At second two, the third sample, 09 ranks an aircraft about to touch down, a go-around, a straight-in and a base leg in that order. At second three only the straight-in and the base leg remain. A level overflight and a departure never queue, and 27 ranks separately.

`ArrivalTests.Sandrift` replays three position samples per aircraft from four friendly AI tracks near Sandrift. The test approximates runway 36's centre line and uses fixed speeds and headings close to the observed ones. It checks which tracks qualify and the order of the three finals, not their exact times.
