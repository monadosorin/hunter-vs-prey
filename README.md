# Hunter vs Prey

College project for *AI for Game Development*: a first-person 2 Hunters vs 4 Prey game in Unity 6 (URP).
Bots use a **Behaviour Tree + Fuzzy Logic** brain, or a **Supervised Learning** brain trained on our own gameplay.

## Open the project

1. Install **Unity 6000.3.10f1** (Unity Hub → Installs).
2. Clone this repo, then Unity Hub → **Add project from disk** → pick the cloned folder.
3. The first open takes a few minutes (Unity rebuilds its `Library/` cache).
4. Open `Assets/HunterVsPrey/Scenes/Arena.unity` and press Play.

If the map ever looks wrong, rebuild it: menu **Hunter vs Prey → Build Arena Scene**.

## How to win

- **Prey:** each Prey fills their bucket with **3 balls** of their colour, then **carries it to the Gate** (it stands
  closed on the outer wall from the start; find it, or listen to your teammates). Once all 4 buckets are at the Gate
  it opens, and every Prey still in the arena has to get out through it. A caught Prey drops their bucket: a teammate
  whose own bucket is full (or already delivered) has to pick it up, finish it and bring it.
- **Hunters:** catch every Prey, or stop them getting out before the 5 minutes are up. A Gate camped by a Hunter for
  30 s moves somewhere else (the buckets already in it go with it).

## Controls

WASD move · Shift run · Space jump · Ctrl/C slide (hold to crouch) · Esc frees the mouse

- **Hunter:** LMB tag · Q team X-Ray (cooldown 20 s × 4 / Prey alive: 20 s with 4 Prey, 80 s with 1) · a paintball stuns for 2 s, then slows to half speed for 1.5 s
- **Prey:** LMB paintball · RMB show a teammate their ball (not your own; indicator for 10 s, 20 s cooldown) · a ball nobody has
  collected 60 s after it appeared is revealed to every Prey until it's collected (your own becomes an on-screen
  waypoint; `MatchManager → Ball Reveal After` in the Inspector, 0 = off)
- **When you're out:** R restart · M main menu · T fast-forward (editor only)
- **Debug (editor):** K instant death · P save a stuck spot · B show AI thoughts

## Bot profiles (how human the bots are)

Every bot (Hunters and Prey, BT and SL) plays with one **bot profile**, picked in the main menu under **Bot profile**:

- **Robot**: the original bots (110° view, 40 m, instant reactions, perfect aim and timing, X-Ray shows them every
  Prey live). Keep it for comparison.
- **Human** (default): sees like a player (as wide as the screen, 70 m), a little slower to notice things off to the
  side, far away or standing still; turns ease in and overshoot; paintballs miss more at range and under-lead; Hunters
  pause before swinging, sometimes swing too early or at a flashing Prey; callouts are slower, vaguer and sometimes
  skipped; a short hesitation when changing plans (but never before running away). **X-Ray is read like a player
  reads the markers:** one Prey at a time (~1 s each, nearest the crosshair first), each a snapshot of where it was,
  and markers pinned to the screen edge only roughly, so a 3 s X-Ray gives 2–3 Prey, not all of them live.
- **Easy**: like Human, but sloppier.

With every profile, bots recognise something they saw in the last 5 s straight away when it reappears.

**Prey chase memory (BT brain):** a Prey that sees a Hunter coming at it remembers it after it drops out of sight. A
fuzzy system, *Still chasing me?* (time since seen, how close it was, whether the Prey turned a corner since), decides
how sure it is. While sure, it assumes the Hunter is following its path and keeps running: it breaks line of sight,
turns off its line (the Hunter will search straight ahead), and doesn't stop to look back. Once it's unsure, it peeks.
Press **B** or spectate a Prey to see `still chasing 0.80`.

**Shown balls and callouts:** when someone shows a ball (RMB), every Prey bot learns where it is and remembers it.
When a bot teammate spots *your* ball or the Gate, you get it as a feed line (`Green: your ball is in the Market!`) and
a marker for 8 s, the way bots hear each other's callouts.

**Tuning:** the profiles are assets in `Assets/HunterVsPrey/Resources/BotProfiles`. Press Play, then **Hunter vs Prey →
Bot Profiles → Select Active Profile** (or click the asset), press Esc to free the mouse and change values in the
Inspector: bots use them straight away, and the change is kept after Play stops. Hover a field for what it does.

To try your own values without clashing with the others, duplicate a profile (Ctrl+D) and rename it, e.g.
`BotProfile_Human_Sorin`; it appears in the menu. **Bot Profiles → Reset Robot, Human and Easy to Defaults** puts the
starting values back. Spectating a bot shows which profile it plays with.

## Supervised learning

Turn on **Record my gameplay** in the menu and play: recordings go to `SL/data`.
Training: see [`SL/README.md`](SL/README.md) (`cd SL`, then `uv run train.py`).
Commit your new `SL/data/*.csv` files so everyone trains on the combined data.

## Code

- `Assets/HunterVsPrey/Scripts/AI`: behaviour tree, fuzzy logic, Hunter / Prey bots, SL (`AI/SL`), bot profiles (`AI/Humanize`)
- `Assets/HunterVsPrey/Scripts/Match`: match rules, HUD, camera
- `Assets/HunterVsPrey/Editor/ArenaBuilder.cs`: generates the map
- `SL/train.py`: trains the SL models
