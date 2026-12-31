# Stillwater

A stealth-horror game for Meta Quest 3, with two levels so far. Something blind lives in the flooded ossuary. It hears you, feels the water you move, and feels the heat of your lantern.

![It listens at your eye level](Screenshots/e_listening.png)

> **Early build, only briefly tested on a headset.** It runs on Quest 3, at about 70 of 72 fps so far. An automated player finishes the level in the Unity editor, but a full playthrough on a headset is not confirmed yet. The second level, new in 0.3.0, has only been played by the automated player, and its frame rate on a headset has not been measured. Please [open an issue](../../issues) and say how it runs.

## Play it

You need a Quest 3, 3S or 2, a computer and a USB cable. Quest 3 is what it was designed for.

1. Download `Stillwater.apk` from [Releases](../../releases).
2. In the Meta Horizon phone app, turn on **Developer Mode** for your headset. Meta asks for a free developer account the first time.
3. Connect the headset by USB, put it on and accept **Allow USB debugging**.
4. Install the APK with [SideQuest](https://sidequestvr.com), Meta Quest Developer Hub, or [adb](https://developer.android.com/tools/releases/platform-tools):

   ```
   adb install -r Stillwater.apk
   ```

5. In the headset's app library, choose **Unknown Sources**, then **Stillwater**.

Use headphones, stand if you can, and clear about 2 x 2 m. If you sit, the game raises you to standing height.

**Microphone:** allow it if you want the creature to hear you. The game works without it. Your voice is only held in memory and is never saved or sent.

**Content:** horror, human remains, drowning, sudden loud sounds, darkness and brief lightning flashes.

## The two levels

**The Bone Cisterns.** Knee-deep water, a creature that wades, and a storm that covers your noise. Find the wheel, drain the cistern, get out.

**The Drowned Nave.** A flooded church, with water up to your chest. This one swims.

- Hold the lantern above the water. On your chest it drowns.
- Something long passes under the surface. Floating candles go out as it comes. Stand still and it brushes past your legs.
- Ring both bells to raise the gate to the altar. Hang the lantern on the brass hook beside each rope, because hauling takes both hands. Haul gently.
- The organ hides your noise for about 8 seconds. You hear it breathe in first.
- It cannot reach you on a tomb. Climb onto one when you need to.
- One way through is so low that you have to crouch with your face near the water.

You go on to the Nave when you finish the Bone Cisterns. To go straight there, hold a palm for about a second on the brass plate to the side of the first ledge. A plate on the Nave's porch takes you back.

| | |
|---|---|
| ![The nave by candlelight](Screenshots/q_nave.png) | ![Something under the water](Screenshots/s_under.png) |
| ![They were facing the other way](Screenshots/r_watching.png) | ![The porch](Screenshots/p_porch.png) |

## Two ways to play

Choose on the small board in front of you at the start, by laying a palm on a brass disc. The game remembers your choice. You can also hold **Y** for about a second at any time to switch.

| | |
|---|---|
| **Original** (default) | No warning. You listen for its wading, breath and clicks. |
| **Easier** | The creature rattles its bones as it comes near: three quick shakes, which you also feel in the controllers, stronger on the side it is on. |

![The board at the start](Screenshots/o_board.png)

In the easier mode:

1. **First rattle:** it is near. Shut the lantern.
2. **Faster rattling:** it is close. Stand still and be quiet.
3. **One long breath out:** it has gone. Carry on.

It hears, feels and moves exactly the same in both modes. In the last chase there is no rattle, because then you should run.

It works the same way in both levels. It has not been tried on a headset yet.

## Controls

| Touch controller | Action |
|---|---|
| Left stick | Wade. A light push is quiet. |
| Right stick | Snap turn |
| Grip at your chest, either hand | Take the lantern. Let go anywhere and it returns to your chest, on the side of the hand that held it. |
| Other hand's grip at the handle | Pass the lantern to that hand |
| Trigger, holding the lantern or near it | Sleeve: open, slit, shut |
| Other hand's grip on the sleeve knob | Slide the sleeve by hand. Slow is quieter. |
| Hold trigger at a drowned lantern | Relight it, about 2 seconds |
| Grip at left hip | Take a pebble. Swing and let go to throw. |
| Grip at right hip | Sounding line. Trigger pays out, X or A reels in. |
| Both grips on the wheel | Turn it |
| Let go of the lantern at a brass hook | Hang it there |
| Grip a bell rope, hand over hand | Haul it. Slow is quieter. |
| Palm on a brass mark | Log it. You wake there if you die. |
| B | Crouch, or crouch for real |
| Hold Y | Switch between original and easier |

Your left forearm gauge shows depth. The cork shivers when you are loud and swings before a surge.

## Screenshots

| | |
|---|---|
| ![The first look, through the bars](Screenshots/b_reveal.png) | ![The gallery by lantern light](Screenshots/c_gallery.png) |
| ![The sluice wheel](Screenshots/h_valve.png) | ![Rain through the storm drain](Screenshots/g_surge.png) |

## Open it in Unity

Made with Unity 6.3 (6000.3.31f1) with Android Build Support, URP and OpenXR.

Clone it to a short path such as `C:\Dev\Stillwater`. Unity's Android build fails when folder paths get very long.

**Without a headset:** open `Assets/Scenes/BoneCisterns` or `Assets/Scenes/DrownedNave`, press Play and click the Game view. WASD wade, Shift faster, Ctrl slower, C crouch, Q lantern in or out of hand, R sleeve, Space raise hands, F throw, G sounding line, E hold for wheel, ropes and marks, M (hold) original or easier mode.

**Rebuild:** use the **Stillwater** menu: it configures the project, builds each level's scene and builds the APK. **Stillwater > Test** has automated playthroughs. Building a scene replaces it, so save hand edits under another name first.

**Models, textures and sounds** are generated by the scripts in `Tools/gen`, with no third-party assets. Run them with Blender 5.2: `blender -b -P Tools/gen/gen_level.py` (also `gen_props`, `gen_text`, `gen_tex`, `gen_nave`, `gen_nave_props`, `gen_nave_text`, and `gen_audio -- water water2 hard creature amb warn nave`).

[DESIGN.md](DESIGN.md) explains the rules, the beats of both levels and the tuning values. It contains spoilers.

## License

[MIT](LICENSE). The APK also contains the Unity runtime and Unity packages, which stay under Unity's own terms.
