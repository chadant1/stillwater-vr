# Stillwater: The Bone Cisterns

A playable build of Section 2. This file records what changed from the original concept and why.

## Rules the player learns

1. It is blind. It hears, it feels moving water, and it feels heat.
2. It goes to where it last heard you, not to where you are.
3. The storm covers you for 8 seconds in every 30.

## Changes from the concept

| Original | Now | Why |
|---|---|---|
| Close the lantern shutter to hide | The Dredged feels the lantern's heat within 2.4 m | A blind creature has no reason to care about light. Heat makes the shutter matter, and makes you stand in the dark while it passes. |
| Water level is fixed in Section 2 | Each surge raises it 2.2 cm, up to 26 cm | The rain that hides you also drowns the hiding ledges. Waiting forever stops being safe. |
| Opening the valve opens the exit | It also drains the cistern by 40 cm | The falling water uncovers three more of them, lying where you have been walking. They turn to look. They never attack. |
| Mic detects your voice | It also says your voice back, slowed down, 12 to 26 seconds later | The scariest sound in the game is one you made. The clip stays in memory and is never saved or sent. |
| It wades past the ledge | If it stops to listen, it slowly rises until its face is level with yours | From a ledge you would otherwise look down on it. |
| Rumble warns of a surge | Rumble, plus lightning through the storm drain | One flash lights the whole rotunda, so the warning also shows you where it is. |
| Figure-eight layout | Added the Crawl, a 1.2 m high duct from the entry hall to the rotunda | The second loop of the eight needed a second route. You have to really crouch, with your face near the water. |
| Limited decoy stones | Loose skulls and buckets can be thrown too | You can always improvise a decoy, but it is louder. |
| Lichen marks safe ledges | Lichen also brightens when ripples reach it | Something moving in the dark shows up as a glow along the wall. |
| Death | The water rises over your view. A skull is added to the entry ledge each time | Your view is never dragged, which avoids motion sickness. |
| Exit ends at a beacon | The beacon lights, then every flame dies | See for yourself. |

## Easier mode

It is a layer on top, not a second tuning. `Forewarning.cs` only reads where the creature is and makes a noise about it; nothing in `Dredged.cs` knows which mode is on. In the original mode it does nothing at all.

- Distance is how far the creature would have to travel, so one on the other side of a wall does not set it off.
- Under 8 m it rattles, about every 2.6 seconds. The gap shrinks to about 1.2 seconds when it is beside you. Under 5.5 m counts as close.
- It is silent in the last chase.
- While a warning plays, the microphone ignores more of the headset's own sound, so the rattle cannot give you away.

## The six beats

1. **Reveal.** Dry ledge. Through the bars it freezes each time a drip lands.
2. **First steps.** Floating lids, skulls and two hidden sinkholes. Sound the floor before stepping.
3. **Freeze.** It comes down the gallery and past the ledge. If something distracts it, it still comes later.
4. **Rain.** Cross the rotunda during a surge.
5. **Wheel.** Two full turns. Turning fast screams. At 42% it comes to the doorway behind you.
6. **Dash.** The tunnel narrows until it cannot follow.

## Tuning values

| What | Where |
|---|---|
| Surge period, length, water rise | `Director` in the scene |
| How loud wading is | `Displace` in `PlayerRig.cs` |
| How well it hears, how fast it forgets | `Update` in `Dredged.cs`, `Perceived` in `NoiseBus.cs` |
| How long it hesitates after losing you | `calm` in `Dredged.cs` |
| Its speed in each state | the `switch` in `Dredged.cs` |
| Easier mode: when it starts to rattle, and when it counts as close | `near` and `close` on `Forewarning` in the scene |
| Wheel turns needed | `Valve.total` in the scene, in degrees |
| Level shape | `rooms()` in `Tools/gen/gen_level.py` |
