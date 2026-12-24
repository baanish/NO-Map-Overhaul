# Sharing drawings with your flight

Sharing shows your map drawings to teammates on your side who run NO Map Overhaul, and shows you theirs. You pick named channels, such as `viper` for your flight, and you see a teammate's drawing when you both use its channel. Sharing is off until you turn it on.

This guide is for players. [Sharing](SHARING.md) is the technical reference: the network design, the security checks, and every limit.

## Quick start

Everyone in the flight does this:

1. Install NO Map Overhaul and join the same side in a Steam multiplayer game.
2. Open the full map and press `H` to open the tools menu. The band along its top reads `DRAW TO Local`. Click **Channels**, near the bottom of the menu.
3. Under **Broadcast**, enter the flight's channel name, such as `viper`, pick a colour and click **Add**. Click **Sharing: Off** so it reads **Sharing: On**, then click **Apply**.
4. The band now reads `DRAW TO viper` and `SHARING ON`. Draw something, and it shows on your flight's maps once your games pair. To check, open **Channels** and read the status above **Apply**, such as `Sharing with 3 teammate(s).`

![Channels on your side with Receive, Broadcast and Leave buttons, private notes in slot 10 and viper under Broadcast](images/sharing-channels.jpg)

Your settings are saved, so next time you only need to join the same side.

## What gets shared

Pen lines, circles, text notes, Bearing/range arrows, tracks, and waypoint routes all share. They show on your teammates' full map and minimap. Arrows, notes, circles, and track data blocks also show in their 3D view, the same as yours do. A shared track carries only which aircraft it's on, and each teammate's game fills in the data block from what it shows them.

A drawing on a unit, such as a note on a contact or an arrow to a bandit, sends only which unit it's on. Each teammate's game places it using what their own side knows. When their side loses the unit, the drawing stops where it was last seen and reads `lost`, as yours does. If their side has never seen the unit at all, the drawing stays hidden until it does. A track works differently: it hides while their game can't read the aircraft, and an enemy's track hides once their side's fix on it is lost.

## Shared routes

A route shares to the channel it's drawn on, like any drawing, and a route drawn to Local stays on your map. To share a route with only a few pilots, draw it on a channel only they use. Every teammate on that channel, Broadcast or Receive, gets it on their maps, and if they have no route of their own they fly it as theirs: the line to the next waypoint, the 3D labels with distance, bearing and time to go, and **Skip** and **Restart** for their own progress.

- Your own route always comes first. A teammate who clicks a waypoint starts their own route and flies that instead. Erasing it brings the shared route back.
- With several shared routes, you fly the one sent or changed most recently.
- Only you, or a teammate who collaborates on that channel, can erase a shared route. When it's erased, it leaves every teammate's map and 3D view.
- To keep teammates' routes on the map only, turn off **F1 → Map Tools / Waypoints → Fly teammates' routes**.
- A blocked player's route never shows and is never flown.
- Players on 0.7.6 fly your routes as if you had shared them with Shift+click. Players on 0.7.5 and earlier see them on their maps, but don't fly them.

Teammates without the mod see nothing. Their game gets at most one connection attempt from yours per mission, and nothing else.

## How channels work

You have two lists of channel names:

- **Broadcast** channels are your working channels. Your new drawings go to one of them, you see teammates' drawings on all of them, and you can erase a teammate's drawing on a channel you both broadcast.
- **Receive** channels are ones you want to watch. You see their drawings but can't draw on them or erase anything on them.

A teammate's drawing reaches you when its channel is in their Broadcast list and in either of your lists. With an empty Broadcast list, new drawings stay on your own map.

With sharing on and both lists empty, the band reads `DRAW TO Local` and shows `WAITING` or `SHARING ON`. Your emergencies still go to every paired teammate, and your runway picks to teammates in ATC mode or with **Landing queue** on. To stop both, turn **Sharing** off and stop any multiplayer perf test.

### Example: a squadron with a lead and two flights

| Player | Broadcast | Receive |
| --- | --- | --- |
| Lead | `command` and `viper` | |
| Viper 2 and 3 | `viper` | `command` |
| Cobra 1 to 4 | `cobra` | `command` |

- Lead draws the package plan on `command`. Everyone sees it, and nobody else can erase it.
- Lead also flies with Viper, so Lead and the Viper wingmen draw on `viper` together and can erase each other's drawings there.
- Each flight sees the other flight's channel name, but not its drawings unless they subscribe to that channel too.
- If an AWACS player should also draw on `command`, they broadcast `command` too, and Lead and AWACS can then edit each other's `command` drawings.

### Using a teammate's channel

With sharing on, **Channels on your side** lists the Broadcast channels of paired teammates you haven't blocked. The count tells you how many have that channel in their Broadcast list, not how many are drawing. You don't need a channel in common to see the list.

- **Receive** shows the channel's drawings without sending your own.
- **Broadcast** sends and receives drawings. It moves the channel from Receive to Broadcast if needed.
- **Leave** takes it out of both lists.

These three buttons save straight away. **Cancel** won't undo them. Other edits on the page still wait for **Apply**. If a button says **Edited**, apply or cancel your edit to that channel first. If it says **Full**, make room in the list and apply the change. Teammates get a run of quick changes together. Drawings on channels you keep stay on your map for up to 15 seconds while you reconnect. You can't erase them until they refresh.

### Adding and removing channels

**Channels** shows both lists and a count beside each heading. Each list takes up to 10 names, 32 characters each. Roll the wheel over the list to scroll.

- The name field starts under **Broadcast**. To move it to **Receive**, click **+ Add** beside that heading. The other list stays in view.
- Type a name and click **Add**. For a Broadcast channel, pick a colour with the colour chip before you click **Add**.
- To leave a channel, click **Remove** beside its name, then **Apply**.
- Names use letters, digits, spaces, dots, underscores, and hyphens. Capitals turn lowercase as you type, so `Viper` and `viper` are the same channel.
- **Apply** saves both lists and the Sharing button. If a name isn't allowed, the page shows why in amber and keeps your old lists.
- **Cancel**, Escape, or closing the map throws away changes you haven't applied.

## Choosing where new drawings go

**Draw to** on the menu's band names the channel your next drawing goes to. It starts on your first Broadcast channel, or **Local** if your Broadcast list is empty.

To change it, use either of these:

- With two or more Broadcast channels, the band shows your place in the list, such as `2/3`, and two arrows. Click an arrow, or roll the mouse wheel with the pointer on the band, to step to the next or previous channel. Stepping past either end goes round to the other.
- With the full map open, press `Shift+1` to `Shift+9` for Broadcast channels 1 to 9, and `Shift+0` for channel 10. Either Shift key works.

If you have fewer than ten Broadcast channels, `Shift+0` picks **Private** instead. Your name beside it is a label, not a channel other players can subscribe to. These drawings stay on this PC, even when sharing is on. Pick a colour while drawing privately to save it separately. To draw on a shared channel again, select one of your Broadcast channels. With ten Broadcast channels, slot 10 stays with the tenth one.

To rebind those keys, change **Draw to Channel 1** to **Draw to Channel 10** in the game's controls menu, under **Map Overhaul**. Clear one to turn its shortcut off. Receive channels have no keys, since you can't draw on them.

Each Broadcast channel keeps its own drawing colour. Pick a swatch, one of your colours, or a new colour from the picker while drawing to a channel, and that becomes the channel's colour: switching to the channel later switches you to it, and it's kept for your next game. When you update, your old channels appear in the same order. Each keeps its saved colour or starts with your current drawing colour. So a flight can agree that `mon1` draws blue and `monsoon` white, set each once, and `Shift+1` and `Shift+2` change both channel and colour. To use one colour for every channel, turn off **Colour per channel** in **F1 → Map Tools / Drawing**.

Teammates see your drawings in the colour you drew them in, even if they use a different colour for that channel. Changing a channel's colour doesn't recolour drawings already on it: use Recolour for that.

A drawing stays on the channel you drew it on. Changing Draw to later, or editing, undoing, or redoing the drawing, doesn't move it. Changing Draw to halfway through a drawing cancels that drawing.

Drawings on any other channel, yours and teammates', show fainter and darker, so you can see at a glance what the current channel holds. **Other channels opacity** and **Other channels brightness** in **F1 → Map Tools / Drawing** set how faint. Set both to `1` to turn the dimming off.

![The full map with a route on viper drawn normally, a command circle dimmed, and the menu's band reading DRAW TO viper](images/toolbox-dimmed.jpg)

You fly one route, whatever Draw to says. **Skip** and **Restart** act on it, new waypoints go on your own route, and the route stays on the channel it started on, not the one Draw to names.

## Seeing who drew what

On the full map, point at a teammate's drawing. Their in-game name shows beside the cursor, such as `Maverick`. It works with the tools menu open or closed. The name comes from the game's player list, so nobody can pass a drawing off as someone else's.

Your own drawings show no name. A drawing reads `Teammate` when the game can't name its owner yet, usually because Steam hasn't sent the name or the player has just left.

![A teammate's pen line, with their in-game name, blurred here, beside the cursor](images/sharing-author.jpg)

## Erasing a teammate's drawing

You can erase a teammate's drawing when you both broadcast its channel. Pick the Eraser (`6`) and point at it, and it turns red. Click to erase it. A right click does the same with any tool picked.

Your game asks theirs to erase it, so the drawing stays on your map until their game sends the change. To replace it, draw the new version on the same channel.

- Drawings on your Receive channels never turn red and can't be erased. A visible one also stops you erasing your own drawing directly beneath it. The Eraser and right click ignore drawings made fully transparent by **Other channels opacity**.
- Undo (`Z`) and **Clear** act only on your own drawings.
- An erase you make lands in the owner's undo history, so they can undo it and bring the drawing back.

## Blocking a player

Once a teammate pairs with you, click **Players** in the tools menu to see everyone paired with you, six to a page, or four while anyone listed shows a [chosen name](#names-teammates-choose). Under each name it says what they do on your channels, such as `broadcasts alpha, command` or `receives alpha`. Teammates broadcasting on the channel you draw to come first.

**Block** hides everything that player shares with you: drawings, tracks, routes, notes, Bearing/range arrows, circles, their runway pick, the runways they've set in use as a controller, and their emergency. If you both use **Landing queue**, they keep their slot, since they still land there, and show as `Blocked player`. It all goes at once, and **Unblock** brings it back at once. Their row stays at the bottom of the list, reading `blocked, hidden from you`.

A block works only on your game, and the blocked player isn't told. They still see what you share, and your game ignores their requests to erase your drawings. The block is kept by Steam ID, so it holds when they change their name and through later games. A blocked player who isn't in your game doesn't show in the list.

## Names teammates choose

If you fly under a name that isn't your Steam name, your teammates can see that name instead. The settings are under **F1 → Map Tools / Sharing**, and they work only while sharing is on.

- **My display name** is what you go by, such as `Baanish | Reaper 5-1`. It starts empty. **A name you type there is sent to your teammates who have this mod whenever sharing is on**, whatever channels you share. It goes out two seconds after you stop typing. Clear it to take it back at once. A name can be up to 40 characters: letters A to Z, digits, spaces and `| - _ . ' / # ( ) [ ]`. A name with anything else isn't sent.
- **Show teammate display names** shows the names your teammates send. It's on by default. You don't have to send one yourself.

A teammate's name shows beside their drawings, and in the block of a track on their aircraft, where `Baanish | Reaper 5-1` reads as the callsign `Reaper 5-1` and the name `Baanish`. The block holds each to 16 characters and keeps a flight's number, so `Nightingale 12-34` reads `Nighting.. 12-34`. **Players** in the tools menu lists them by it with their Steam name underneath, so you can check who is who. While anyone listed there has a chosen name, the list shows four players to a page.

Anyone can type any name. If a teammate's matches another player's Steam name, you see their own Steam name instead. If two teammates choose the same name, you see both Steam names. Look-alike spellings aren't caught. Names go through the game's chat filter if you have it on, and blocking a player hides the name they chose. If another mod gives a player the alias you picked for them, you keep seeing your alias. Your game never saves the names it receives.

The other side never gets your display name. Teammates on 0.7.7 or earlier don't get it either, and still share drawings with you as before.

With a version of the Client-Side Renamer that supports them, chosen names show on the game's own labels too.

## Limits worth knowing

- **Your side only.** The other side never gets your drawings, even on a channel with the same name. Spectators get none.
- **100 drawings each.** Each player shares up to 100 drawings, with up to 5 routes of 50 waypoints. Past that, the status line reads `Sharing limit reached: your newest 2 drawing(s) aren't shared.` until you erase some.
- **400 teammates' drawings on your map.** Teammates' drawings share that space evenly, so four teammates with 100 drawings each fit. With more drawing heavily, each shows their oldest drawings up to an equal share, and a player leaving gives the others room back.
- **Up to 33 players on a side.** On a bigger dedicated server, only part of the side can share with each other.
- **Turning sharing off** removes teammates' drawings from your map at once. Your drawings leave their maps within 15 seconds.
- **A teammate who leaves** or goes quiet disappears from your map after 15 seconds.
- **Switching sides** keeps your earlier drawings on your map, but they stop being shared, including anything undo can bring back.
- **Leaving the mission** clears every drawing, yours and teammates', as it always does.

## Dedicated servers and player-hosted games

Sharing works on player-hosted games and on Steam dedicated servers, such as the big community servers. The server needs no mod. Drawings go between the players' own Steam accounts.

Servers running in UDP mode can't share, because the mod needs each player's Steam identity. There the status line stays on `Waiting for a Steam team session.`

Players on 0.7.0 can't pair with players on 0.6.1 or earlier, or on a 0.7.0 beta. In 0.6 you needed at least one channel to pair.

## Privacy

- **Channel names are an honour system, not passwords.** Anyone on your side with the mod can type any channel name and see what's drawn there. Teammates' games can see the names you use. A teammate can screenshot or copy anything you share.
- **Your IP address on player-hosted games.** Steam may connect two players directly, so a teammate you pair with may learn your IP address. On dedicated servers, drawings go through Steam's relays, and teammates can't learn it.
- **The server decides who's on your side.** A modified server or host could list any Steam account as your teammate, and your drawings would go to it.
- **Blocking is private.** A block only hides a player on your own map. Nothing is sent to them.
- **The network log is anonymous.** It labels teammates peer 1, peer 2, and so on, and leaves out Steam IDs, IP addresses, channel names, note text, and drawing positions.

## Troubleshooting

### What the status line means

The band shows where your drawings go. Open **Channels** to check the connection above **Apply**. Warnings also appear in amber under the switches in the tools menu.

| Status | What it means |
| --- | --- |
| `Sharing off.` | Click the switch beside **Sharing** in the menu so it reads **On**. |
| `Waiting for a Steam team session.` | You're not yet on a side in a Steam multiplayer mission, the mission is still loading, or the server runs in UDP mode. |
| `Waiting for teammates with sharing enabled.` | Your game is looking, but no teammate has answered yet. |
| `Sharing with 3 teammate(s).` | Your game has paired with three teammates. Whether you see their drawings depends on your channels. |
| `2 teammate(s) on another mod version.` | Those two run a version that can't pair with yours. |
| `Sharing limit reached: ...` | You have more than 100 drawings. Erase some to share the newest. |
| `Sharing unavailable; toggle sharing to retry.` | Sharing hit an error. Turn it off and on with the menu's sharing switch. |
| `Sharing unavailable on this game build.` | A game update changed something the mod relies on. Report it with your log. |

### Nobody pairs

Work down this list with the teammate who doesn't pair:

1. Both of you are on the same side, in the same Steam multiplayer mission.
2. Both of you have 0.7.0 installed. Check that the mod loaded (see the [install guide](INSTALL.md)).
3. Both of you have the switch beside **Sharing** in the menu set to **On**.
4. Pairing starts when the second of you turns sharing on, even with both lists empty. Check the status line again after a few seconds.

If the status line says you're sharing with them but their drawings don't show, compare channels. Their drawing's channel must be in their Broadcast list and in one of yours. Also check what their drawing is on: a drawing on a unit your side has never seen stays hidden.

### A teammate shows as on another version

Their build can't pair with yours. Both of you update to the latest release, then rejoin the mission.

### Sending a log

If sharing misbehaves, a log from both players finds the cause:

1. Both players turn on **F1 → Diagnostics → Log network**. It's off by default.
2. Reproduce the problem.
3. Before restarting the game, which overwrites it, each player copies `BepInEx/LogOutput.log` from the game folder.
4. [Open an issue](https://github.com/baanish/NO-Map-Overhaul/issues) with both logs, each player's Broadcast and Receive lists, and what you expected to see.

The mod's network lines leave out Steam IDs, IP addresses, channel names, note text, and drawing positions. Other mods and the game may write personal details into the same file, so read it before posting. The [user guide](USER_GUIDE.md#logging-multiplayer-sharing) explains what the network lines record.
