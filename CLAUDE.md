# Manual Combat (Meitou code mod)

Full background is in `ManualCombat-handover.txt` (the original claude.ai handover). This file has the parts every session needs.
**Also read `Manual Combat\NEXT-SESSION.txt`**: where things stand, what is uncommitted, open items, how he likes to work, and the test scripts (now in `Manual Combat\ManualCombat\tools\test\`).
**Keep NEXT-SESSION.txt current (his standing rule, 2026-11-22):** after every big change (a new build he gets, a design decision, a finding, a commit, a new open item or test tool), update its STATE / OPEN / WORK sections in the same turn, so nothing is lost when the context runs out.

## Project
- Mount & Blade style melee for **MeitouClient**, the open-source C#/.NET reimplementation of Kenshi (github.com/VlcekM/MeitouClient). It adds directional attacks aimed by mouse flick, hold-to-block, parries, feints, combos, clashing, chambering, hyper armor and manual crossbows.
- Works together with PZA's "WASD & Controller Support" mod (github.com/PZA-Mods/PZAMeitouWASDController). Manual combat is active only while PZA's WASD is on.
- License: GPLv3. Current version: **0.9.49**.
- Source: `Manual Combat\ManualCombat\` (src\*.cs, ManualCombat.csproj, meitou.json, build.bat/build.ps1, README.md).
- Meitou reference source (read-only, outside this repo): `C:\KenshiRef\MeitouClient` (git checkout at the commit of the installed Meitou build).

## The user (Leviathanu): how to work with him
- He has no coding knowledge. Claude writes ALL code; he tests in-game and gives feedback.
- Use plain words and compact replies, and keep feature lists short.
- He makes the design decisions. Ask him about real design choices. Otherwise pick a sensible default and say what you picked.
- Editing this project folder is fine. **Don't write into his Meitou install folders (C:\Kenshi_Meitou\...) unless he asks.** build.bat installing into Kenshi\mods\ManualCombat is expected.

## Standing rules
- Everything the mod changes applies **only to the hand-fought character** (first selected) and **only while manual combat (\\ key) and PZA's WASD are both on**. With either off, plain Kenshi/Meitou behaviour takes over for everyone. Every new feature must check `ManualCombatSystem.Controls` (the bound character), which is released when either goes off.
- `meitou.json` gameVersion must be `">=0.22.2"` with **no upper cap** (never `"<0.23.0"`).
- Use only current Meitou information (no more than a week old). **Always read the Meitou source that matches his installed version** before using or reflecting into any Meitou API.
- **Version bump on every build** he gets: meitou.json `"version"`, ManualCombat.csproj `<Version>`, and the README `(vX.Y.Z)`.
- Before handing over a build:
  - check brace and paren balance;
  - check every reflected name and signature against the Meitou source for his version;
  - don't create duplicate static field names (this has broken the build twice);
  - don't use C# collection expressions in ternaries (`cond ? [] : x`);
  - don't use `is var (a,b)` on nullable tuples;
  - key action labels (AddKeyAction) are at most 48 characters on one line, or Meitou refuses to load the whole mod (0.9.13's first build).
- After every build, start the game once and check log.txt for `manualcombat: ready`; "not loaded: failed to start" means the mod is off.
- All world changes go through SimCommands, and ALL mod state is hashed (IStateHashed), for determinism and future multiplayer.

## His PC
- Meitou install: `C:\Kenshi_Meitou`. Current version: `versions\0.61.0\` (commit 960605b013d0eb23a34f702bcb08d5429fe79cd6, since 2026-12-31; mod-check PASS with 0.9.48; before: 0.59.2 cf63cf3 with 0.9.47, 0.56.0 626096c with 0.9.46, 0.49.1 e38ef65 with 0.9.45, 0.46.2 installed but never started, 0.43.2 abe0941 (0.9.44 loaded there, 2026-12-21 to 23), 0.29.0 541e0e6 with 0.9.44, 0.28.0 ce08d16; before: 0.27.1-nightly 6187b29; also installed 0.26.2, 0.26.3-nightly.20261205.2/.20261206 (5e45899, PASS with 0.9.41); before: 0.25.1-nightly ed549bc; 0.24.5 477e9c4 also installed; before: 0.24.3 d79fe27, 0.23.0 50673ec). Saves are now in `C:\Kenshi_Meitou\save` (launcher DataInInstallFolder; run mod-check from C:\Kenshi_Meitou). He made a new mctest there on 2026-12-02 (contents not checked yet; the old one is gone). The build's commit is stamped in MeitouClient.dll ("<version>+<sha>"); C:\KenshiRef\MeitouClient is checked out at it. He runs the Vulkan renderer.
- .NET SDK 11.0.100 (10.0.100 also installed).
- Game log: `C:\Kenshi_Meitou\versions\0.61.0\log.txt` (next to the game exe; follows the version). Mod lines start with `mod       manualcombat:`, and a session starts at the last `manualcombat: ready`.
- Kenshi: `C:\Steam Games\steamapps\common\Kenshi`. The mod installs to `Kenshi\mods\ManualCombat`.
- Workshop mods: `C:\Steam Games\steamapps\workshop\content\233860`. He runs a large mod list that includes the animation mods Great Anims Mod (2725549481), GROUNDED2 (3289699139) and More Combat Animation (1691422256). With his full list, every weapon swings from all four directions.
- Launcher config: `%LOCALAPPDATA%\Meitou\launcher.json` (InstallFolder, KenshiPath). Saves: `C:\Kenshi_Meitou\save\` since 2026-12-02 (DataInInstallFolder; was %LOCALAPPDATA%\Meitou\save). The test save is `mctest`.
- Test scripts: `C:\Kenshi_Meitou\test\` (start-test-game.bat, check-channel.bat). Control dir: `C:\Kenshi_Meitou\ctl\`. `meitou-tools.exe` (probe, mod-check) is in the version folder.
- `kenshi-workshop-pipeline\` (beside this file) is a separate SteamCMD upload tool. It is not part of the mod repo.

## Building
- Run `Manual Combat\ManualCombat\build.bat`, which calls build.ps1. The script finds the .NET SDK, reads launcher.json and finds `versions\*<wantVersion>*\MeitouClient.dll`. **When he moves to a newer Meitou, update `$wantVersion` in build.ps1.**
- It builds net11.0 (falling back to net10.0), stages `out\ManualCombat` (dll, meitou.json, empty ManualCombat.mod) and installs to Kenshi\mods\ManualCombat. Use `-NoInstall` to skip the install.
- It references MeitouClient, Meitou.Simulation, Meitou.Core, Meitou.Data and 0Harmony with Private=false.

## Architecture (src/)
- **ManualCombatMod.cs**: Initialize (settings, key actions, AddSystem after StandardParts.Combat, AddCombatMove, Harmony), Notify, Log, and rate-limited LogException.
- **ManualCombatSystem.cs**: ITickSystem + IStateHashed + ICombatHitFilter. SimCommands are handled in Inputs. Writes happen in Schedule, which runs after combat's Schedule and writes CombatSystem._write. Handles combos, clash and crush-through, chamber (HitLanding), hyper armor poise, crossbow, held guard, feints and leaving fights.
- **CombatPatches.cs**: reflection-by-name into Meitou internals. The mod turns itself off if anything is missing. It patches:
  - attacks and defence: StartAttack, TechniqueChooser.ChooseAttack, ChooseDefence, StartDefence, ApplyBlocked (parry to Stagger);
  - initiative and slots: HasInitiative, MayJoin/HasSlot;
  - movement, blocking and combo timing: CombatSteering.Velocity, ReactionEnds, PlayRate;
  - crossbow: Aim/Reload/ImmediateThreat/ChooseMode, ApplyFire/LineOfFire;
  - hyper armor: Stagger.
- **InputWatch.cs**: mouse flick aim; PlayerInterface MouseDown/MouseUp prefixes (LMB = Select, RMB = Command, only in fights and not over the HUD); Resolve postfix (priority First, before PZA); auto-bind of the selected character; PZA check via `PZA.WASDControl.Meitou.Driver.On`; Alt handling; pause flag.
- **FightHold.cs**: CommandQueue.TakeDue postfix. It drops MoveOrder/StopCommand that name ONLY the manual character while it fights, because a Kenshi move order ends a fight.
- **Hud.cs**: DrawInterface prefix/postfix (arrows, crossbow reticle, fight hint, message line) and the red outline on the locked target.
- **Targets.cs**: enemy picking (crosshair cone of 35°, reach). **Commands.cs**: SimCommand records. **ManualCombatSettings.cs**: all settings. **TestChannel.cs**: file-driven test input.

Kenshi facts:
- Blow direction tags are DEFENDER-relative: 1 overhead, 2 left, 3 right, 4 thrust. The mod mirrors L/R.
- The loser of an initiative roll yields 0.5 s, starting when the winner's block ends.
- HasSlot gives a target only 1 attack slot while it swings.
- Hit stagger is CombatSystem.Stagger.

## Current behaviour (0.9.0)
- **Controls**:
  - LMB attack, RMB hold block, flick aim (gold arrow).
  - M4 dodge, M5 switch target, U leave fight, \\ (backslash) toggles manual combat (N before 0.9.49, O before 0.9.44), Shift+X swaps crossbow/melee (X before 0.9.44).
  - WASD footwork. Alt+RMB is the game's plain right click.
- **Parry**: block within 0.3 s of the hit. The attacker staggers, and the riposte is x1.35 speed within 1.5 s.
- **Feints**: cancel only in the first 50% of the wind-up, then a 0.2 s recovery lock and 0.3 s lockout.
- **Combos**: after a hit, attack from a different side 0.05–0.25 s later. The swing is cut and the next one is +10% speed. Max 2 swings, then 0.8 s rest.
- **Clash**:
  - Both swings come from the same side and land within 0.12 s; only you and one enemy.
  - Crush-through power is Str + skill + 2×weight (cap 40).
  - Chance is (s−w)/(s+w)×1.5 (max 90%).
- **Chamber**: attack within the chamber window before an incoming blow lands, from the same direction, aimed as a block against that blow would be (0.9.9: was the mirrored attack side, wrong for left/right), and the weapon must really swing that way.
- **Hyper armor**:
  - Only while swinging. Poise = floor(Toughness/40 × scale).
  - A light hit costs 1 poise and a heavy hit 2. Poise refills after 5 s without a hit.
  - 0.5 s grace after any stagger.
- **Enemy pacing**: a lost roll's yield is capped at 0.5 s, and an enemy that keeps losing Kenshi's initiative roll swings anyway after the Longest enemy wait (default 2.5 s, his choice; added 0.9.9). How many swing at you at once is **Meitou's attack slots** setting (his decision; the mod's own cap was removed in 0.9.9).
- **Chamber safety (0.9.12)**: a landed chamber means no stagger until the chambering swing ends (ChamberSafeUntil, StaggerPrefix) and the same enemy swing's later blows are cancelled. Chamber window default stays 0.2 s; his own 0.5 was removed from his settings file at his request.
- **Crossbow aim (0.9.14)**: the bolt flies from the barrel to the point under the crosshair: the first living body (upright cylinder: race footprint radius, 18 units x scale) or the ground (TerrainHeight sampled every 2 units) along the camera ray (CombatPatches.CrosshairHit). Before, it aimed at the fight target's distance, so close up the barrel-camera offset (parallax) threw it off.
- **Animals (0.9.17, his choice)**: never taken on (ManualCombatSystem.IsAnimal via CharacterFacts.Animal on ManualControl): plain Kenshi fighting, "Manual combat: not for animals". Zagan in mctest is armed (not a fist test); whether he is an animal was not confirmed.
- **Fists (0.9.16, his design)**: fists can't block (Kenshi: Fighter.CanBlock false), so held right click dodges. Kenshi's dodge roll (Martial Arts EffectiveDefence vs attack skill) with the beaten chance scaled like blocks (BlockHolds / KenshiBlockChance). A perfect dodge (pressed within the Martial Arts parry window) always works and gives a riposte (his choice 2026-11-21: not an instant cut, the full attack animation, faster): the next swing within 1.5 s plays at the Riposte speed (PerfectDodge sets _riposteUntil). No parry and no chamber with fists. The dodge key (Mouse 4) gives the same perfect dodge for everyone (0.9.19, his request): pressed within the parry window before a blow lands and its dodge avoiding it (at 0.1–0.98 of the clip), "Perfect dodge!" and the riposte; not from a press made while paused. Letting go of right click lowers only a block, never a dodge under way (0.9.18 fix: before, a quick tap's release cancelled the dodge and the blow landed).
- **Windows by skill (0.9.15, his design; replaces the fixed 0.9.13 parry 0.2 / chamber 0.3)**: parry window from Defence, chamber window from Attack (Martial Arts for both with fists), effective skill as the stats panel shows it: under 10 none, 10–29 0.2 s, 30–49 0.3 s, 50–79 0.4 s, 80+ 0.5 s (ManualCombatSystem.SkillWindow, worked out each tick). The Parry window and Chamber window settings were removed.
- **Crossbow reload (0.9.13, his design)**: held and standing still, in and out of fights (no automatic reload any more). Hold left click on an empty crossbow in a fight, Mouse 4 (the dodge key) out of fights, or the unbound reload key. Let go or step (W A S D) and it stops: progress of a third or more is kept at a third, less is lost (ManualCombatSystem.ReloadControl; in fights Meitou's Reload counts only while ReloadGoes). A two-step reload bar under the crosshair (notch at a third) replaced "1:1"; out of fights it shows while reloading or with a kept part.
- **Crossbow HUD and zoom (0.9.12)**: "1:1"/"0:1" under the reticle (replaced by the reload bar in 0.9.13). Zoom while steadying in PZA's shoulder and first-person views (Zoom.cs, SandboxScenario.FollowCamera postfix Priority.Last, keeps PZA's ViewLens.s_ours in step by reflection; setting Zoom when steadied, default 0.5). Spread default 1.25 (his "slightly more"). Walking with the crossbow: the whole-body aim/reload clip is left out while the keys push (AnimationSystem.TechniqueOf postfix), so the fight walk plays; an upper-body aim over walking legs would need Meitou's clip layering changed (possible later).
- **Crossbow footwork and reload (0.9.9)**: W A S D step the character with the crossbow out (Meitou steers no crossbowman; PursuitSystem.Steer postfix + Velocity prefix); no key = stand. Out of fights an empty crossbow reloads by itself on the fight state's own ReloadLeft timer (his choice: automatic), no animation.
- **Pause**: presses made while paused can't parry, chamber or combo (the test channel is exempt).
- **Crossbow** (needs PZA's 3rd-person shoulder view, Z: in the Normal view the screen centre sits on your own character):
  - Reticle with a spread ring; LMB fires along the crosshair ray, with a deterministic roll.
  - LMB on empty reloads. Holding RMB steadies to 35% over 1 s.
  - No zoom yet.
- If the weapon lacks the aimed direction, it swings another side and shows "No Attack For That Direction".
- Log details setting: default OFF (it caused stutters).

## Decided 2026-11-20: block chance
- A held block in the right direction is NOT guaranteed. Kenshi's own block roll (Defence vs the attacker's Attack) still decides, so players can't beat huge stat gaps, but it is more generous than base Kenshi. Default: the chance of a block being beaten is Kenshi's × 0.5 (a setting).
- A **parry** (block pressed within the parry window before the hit) **always blocks**. Whether it always fully staggers the attacker is a later choice.
- 0.9.0 gave held blocks a fixed 100% (ChooseDefence prefix); replaced in 0.9.4 (ManualCombatSystem.BlockHolds).
- **Chambering** works against attackers in front or at the side, not from too far behind: up to 120° off the character's heading (ManualCombatSystem.ChamberArcDegrees, 0.9.6).
- **Blocking is always directional**: no setting (the user: "an integral part of the mod"). Removed the Directional blocking option in 0.9.4.
- Test runs must start Meitou with the working directory `C:\Kenshi_Meitou` (as the launcher does; it was %LOCALAPPDATA%\Meitou before 2026-12-02): Meitou reads `meitou.user.json` from the working directory, so starting in the version folder uses an almost empty settings file there instead of his.

## Rejected: don't re-propose
- U as Passive stance, and a "disengaged" mode (abusable). The chosen fix is Alt+right click.
- Filtering katana multi-hit moves, or refusing to swing when a direction is missing.
- Combos ×3 or chaining on any swing; hyper armor at any time with big pools; "enemies never wait".
- Melee-to-melee weapon swap: deferred (there is no simple inventory command).

## Settled investigations
- Hub Ninja Guards staring after you attack a Drifter: NOT the mod. It is a Meitou bug and he reported it.
- Odd idle pose after a fight (left arm forward): unconfirmed. Suspects are the held-block reaction or the crossbow pose surviving the fight. Needs a log with Log details on.

## Testing
- **Since 0.4x: use `tools\test\fight.py`** (0.9.45). Meitou replaced `--control-dir` with a network port (`--control-port`), so the .ps1 scripts
  that use the agent channel (c.ps1 and all that call it) no longer work; the mod's own channel (ctl\mc.cmd) is unchanged. `fight.py start` runs
  offscreen (`--headless`, pictures work; `--no-gpu` loads quicker, no pictures), no window needed; then `fight.py attack idle block chamber away
  into held walk whiff hold combo crossbow picture letgo animal slip`, a batch under a minute each, and `fight.py quit`. 30 ticks a second. slip strips the inventory.
- Older builds (before 0.4x) had `--control-dir` but NOT `--headless`: the window had to stay visible, a load took about 4–5 min.
- `C:\Kenshi_Meitou\test\start-test-game.bat` starts `MeitouClient.exe --windowed --load %LOCALAPPDATA%\Meitou\save\mctest (old path: use C:\Kenshi_Meitou\save\mctest or tools\test\start.ps1) --control-dir C:\Kenshi_Meitou\ctl`. It also sets KENSHI_PATH and MANUALCOMBAT_TEST_DIR.
- **Agent channel**:
  - Write `<id> <command>` to `ctl\cmd` atomically (temp file + rename), then read JSON lines from `ctl\out` (skip "event" lines).
  - Commands: state, observe --brief, select, spawn-at x z [record] --aggro, order attack, pause, step n, resume, heal, kill, tp, screenshot, quit.
  - The guide is Meitou's docs/agent-playtest.md.
- **Mod test channel**:
  - Write lines to `ctl\mc.cmd`: `aim <overhead|left|right|thrust>`, `attack [dir]`, `block on [dir]` / `block off`, `dodge`, `target`, `swap`, `reload`, `leave`, `report`.
  - Results go to `ctl\mc.out`.
  - Presses count as live while paused, so pause + step can time parries exactly.
- `meitou-tools mod-check <save>` runs code mods headless and compares state hashes (the determinism check).
- The mctest save: Su (c:0.0, all skills 100) and Zagan (c:1.0). WASD comes on by itself (PZA's "On at start" is ticked). The first spot was near a Shek town and its guards joined fights (they knocked out test bandits), so he is moving it somewhere secluded.
- The test channel can't press keys or move PZA's view. To use PZA's panel, click its "+" beside "WASD ON" (2538,153 at 2560x1351); Shoulder camera is at (1277,532) and the close button at (1612,291). `camera set` has no effect in PZA's shoulder view, so crossbow aiming there needs a human.
- Give items with the record ID (names with spaces get split). Give the crossbow before the bolts: bolts fill the free space one per square.
- Scripts (session scratchpad, may be gone): c.ps1 (agent channel), mc.ps1 (mod channel), start.ps1, timed.ps1 (press N ticks before a blow lands: block/attack/other/dodge).

## PZA collaboration
PZA plans an API in his WASD mod and will patch Manual Combat to use it. It will replace the Driver.On reflection, FightHold, Resolve priority, Alt handling and the camera/crosshair reads. **When his patched version comes back, it becomes the base: read his API and build on it.** Controller support is his.

## 0.9.20 (2026-11-22, his choices; all tested through the test channel)
- **Hold to ready**: left click held (ManualAttack Held, ManualAttackRelease on MouseUp) stops the swing at Ready point (0.7 of the way to blow 1) by moving AttackStart/AttackEnd on each tick; release strikes (the chamber is timed from the release); block while readied always feints. Enemies block readied swings with Kenshi's roll and animation (verified: 6/6 "Blocked" against a maxed bandit).
- **Cut the recovery**: after the last blow + RecoveryLock, block/dodge/step/attack ends the follow-through (AttackTech -1, CancelTick); ReadyTick = now + Kenshi's post-swing pause by outcome.
- **Blocking turns you** (TurnToBlocked): a held guard meets a blow from behind with the front guard for the swing's own side (FrontSide, only if it lands a tick later or more), sets ReactedSlot so Meitou's DefenceAim/LookAt turn the character, and retargets to that attacker (Retarget "blocked"; from ChooseDefence via BlockingFrom).
- **Animals**: wind-up slowed by Rescale in Schedule one tick after the swing starts (AttackStart == now-1, target the character, Fighter.IsAnimal or CharacterFacts.Animal: data-driven, so modded creatures count), back to full speed after the first blow, on a retarget, or on release. Bigger, still see-through red arrow (AnimalWarning).
- **PlayRate is inlined by the JIT**: the PlayRate postfix never fired, so ripostes/combos were never faster before 0.9.20. Speed changes now go through ManualCombatSystem.Rescale (keeps the clip's progress); the postfix stays and marks RateApplied so nothing doubles. Don't rely on patching small Meitou methods.
- **Slow motion (optional, PZA's SlowMo, SlowMo.cs)**: SlowMoApi found by name (Hold/Release on the host thread, from InputWatch's Resolve postfix). A short moment on parry and on perfect dodge (0.3x, 0.4 s real), the riposte swing at 0.5x until its blow + 0.2 s. All toggles/speeds/lengths are settings, shown only when SlowMo is loaded (SlowMo.Installed).

## 0.9.21 (2026-11-22, his requests; tested through the test channel, screenshot checked)
- **Faster held wind-up** (HeldWindup 1.6): a held swing is Rescaled at its start, undone on release (_fastWindupSeq).
- **Switch sides while holding**: a flick while left click is held sends ManualAttackAim; the held swing is cut and a swing of the new side starts at once (no feint lockout), jumped half way to the ready point. A switched riposte stays a riposte.
- **Walk while holding** (UpperBody.cs): upper-body copies of every whole-body humanoid technique (279 with his mods: animation mods' attacks included, nothing named) are appended to the world's AnimationLibrary list in place from an AnimationSystem constructor prefix (the library is built BEFORE code mods start, so a library-constructor patch is too late). AnimationMask.Find prefix gives "<name> [upper]" the original's mask plus the below-waist bones, no root motion. TechniqueOf postfix shows the copy while ManualCombatSystem.UpperSwing (held swing, NextBlow 1, W A S D pushing); Steer/Velocity patches let the footwork run during it at ReadiedWalkSpeed (0.5). Release = the whole-body swing from the same progress. Game tables sized by the library count read with bounds checks (audio, splashes); per-character Plays is sized on first animation.
- Test channel: `attack hold [dir]`, `reaim <dir>`, `release`, `move <forward|back|left|right|off>`. Agent `camera focus c:0.0` + `camera set --zoom 40 --pitch 12` + `screenshot <path>` shows the pose.

## 0.9.22 (2026-11-22, bug fixes from his play test)
- **Attacking while walking with WASD lost the fight**: Meitou queues the player's attack order (the fight starts a few ticks later), and PZA's steering MoveOrder/StopCommand in that gap replaced it, so the attacked squad (which had already reacted) was left with nobody to fight. FightHold now also holds those single-character commands from the tick an AttackOrder naming the character is taken until its fight shows (at most 2 s). Reproduced and verified on the starving bandit mob near -45570,-2665 (it is in mctest too; teleport ONTO the group, a teleport elsewhere there can leave Su under the ground).
- **Leaving (U) while chased**: the leave window now lasts while W A S D keep pushing (plus 1 s), so PZA's run orders keep going through; an attack or block ends it. Standing still with enemies on you, Kenshi fights back as usual.
- Known, not fixed: wind-ups that drop into a low stance look off over walking legs (the upper body keeps the crouch, the legs stand).

## 0.9.23 (2026-11-22)
- **Pointer hidden in fights** (HidePointerInFights, default on): PZA's views pin Meitou's own pointer at the centre (their crosshair spot), so its action icon sat on the crosshair. A prefix on Meitou.Game.Ui.PointerView.DrawPointer/DrawPointerBeside skips it while in a fight, manual combat active and PZA's mouse look on (PZA.WASDControl.Meitou.Look.On, by reflection). Alt, windows and menus end PZA's mouse look, so the pointer shows then. Agent screenshots never include the pointer: check it by hand. Hardware mouse (Windows cursor) is not covered (he has it off).

## 0.9.24 (2026-11-22, his requests; built, NOT yet tested in game: a test run was stopped)
- **Chamber from a held swing**: letting go of a held attack always resets the chamber timing (_attackPressTick = release), so switching to the blow's side while held and letting go in the window chambers; a swing frozen at the ready point (not let go) never chambers.
- **Readied swing vs enemy AI**: a readied swing counts as a coming blow only for HeldGuardTime (0.4 s, his design: a well-timed side switch catches them guarding the wrong side). After it, enemies guarding against it drop the guard (DefendReadyTick pushed so they do not re-block at once) and HasInitiative lets them swing (HeldReady). Before this a held swing kept every enemy blocking forever.
- **Stagger during a held swing**: already worked (verified in a run: poise 1/2, 0/2, then "staggered"); Su has 2 poise (Toughness 100), refilled after 5 s without a hit.
- **Crossbow walking**: upper-body copies now include the RANGED category records (aim, shot, the crossbows' reload records; 286 copies). In fights: aiming/firing walks at CrossbowWalkSpeed 0.35, reloading at ReloadWalkSpeed 0.1 (his numbers: reload ~10%, aim slower than a held attack). Reload while walking (setting) in and out of fights. Out of fights the reload clip now plays (TechniqueOfPostfix, OutOfFightReload progress; upper-body copy while walking) - check how it looks with the crossbow on the back.

## 0.9.25 (2026-11-22, his design; tested through the test channel)
- **Enemies vs a held attack** (his rules: small window, not abusable, AI still attacks through spam-switching): HeldGuardTime 0.3 s counted from when the hold started (a side switch does not restart it). After it, an enemy guarding against the held attack, or kept waiting by the end of such a guard (each switch makes Kenshi end the guard and start the after-block wait), is let off once per 0.3 s (_guardSince/_guardFreed per slot) to take its turn; HasInitiative allows it (HeldReady); an enemy already swinging keeps its swing (DefendReadyTick pushed: Kenshi would abort it, a held swing waits near its blow). One that cannot attack guards again at once: no free hit. Verified: spam-switching every 6 ticks, the maxed bandit still started 3 swings in 4 s.
- **Switch + release in one moment** still switches (_releasedNow); chamber 2/2 by switching to the blow's side and letting go 6-8 ticks before it lands, 0/2 when kept holding.
- **Crossbow**: walking while aiming 7.1 u/s, while reloading 1.4 u/s with the reload going on (4% -> 17%); out of fights the reload clip plays and the crossbow shows in hand (World.FillIdentity postfix setting the snapshot's WeaponDrawn/RangedDrawn; FillIdentity is a World member, not a WorldPublish class).
- Reload walking speed raised to 0.2 in 0.9.26 (his choice): at 0.1 the leg clips (tied to the real speed) played so slowly it looked like standing.
- Released held swings are left to Kenshi: in tests vs a maxed bandit, blocked when it guarded, hit when it was mid-swing itself (a trade), missed when out of reach.
- **Enemy block rolls vs a held attack** (his rule: blocks follow their stats): an enemy's first defence decision per (swing, held/let go) stands (ChooseDefence postfix, FirstDefence/DefenceKey, per-slot _defenceSeq/_defenceOk); a lost roll is not re-rolled while the same swing is held. A side switch (new swing) or the release gets a fresh roll. Built and determinism-checked, not tested in game (test runs were stopped).

## 0.9.27 (2026-11-22, from his feedback file; tested through the test channel except the bolts)
- **Crossbow walking**: the upper-body copies now clear DisablesMovement (the aim/reload records hold a character still) and IsAction for non-techniques (Publish counted an action that is no technique as whole-body, taking the legs' weight): out of fights Su walks while reloading (59 units in 2 s, reload going, crossbow in hand); in fights the legs should now walk under the aim/reload (check by eye).
- **No clash or crush-through from a held swing** (Clash skips the held swing): verified, 4 enemy swings into a held overhead, no clash.
- **Side switch transition**: the new side winds up from its start at its own speed (no half-way jump, no held speed-up); a release within Switch time (0.1 s) of a switch (or with one in the same moment) waits for it (_releaseDeferred, LetGo). Verified: 3 ticks.
- **Incoming arrows**: one red arrow per side a swing comes from (_incomingSides, every enemy swing whose blow is pending), the soonest largest; the stronger look for all (StrongIncomingArrows replaces the animal-only AnimalWarning). Rear blows still have no arrow.
- **Aimed bolts** (AimedBolts): Kenshi picks a bolt's part at random by hit weights (MedicalState.ChoosePart, direction 6). BoltHit prefix computes where the bolt's line enters the victim's body cylinder (BodyHeight 18 x ScaleK, race footprint radius): head >= 0.82 of the height, chest/stomach, arms out to the side, legs below 0.48 (left/right by the side struck); the ChoosePart postfix takes that part (thread-static, once). Not tested in game (he tests aiming by hand); left/right handedness unverified.
- **FPS**: all timing windows are in simulation ticks (presses carry the tick they were made on), so they are game time, not frames; only the input sampling (once a frame) gets coarser at very low FPS.
- A 25 s freeze at "the view warmed up" in two launches was a fluke (the next launch: 7 s).

## 0.9.28-0.9.29 (2026-11-22, his play tests: the switch snap was too fast, then the unwind looked wrong)
- **Switch morph (0.9.29)**: the unwind (0.9.28) is gone. A switch cuts the held swing and starts the new side half way to its ready point at its own speed; for SwitchBlend (0.3 s, Meitou fades techniques in 0.2 s) the hand-fought character's technique layers cross-fade at 1/SwitchBlend (ManualCombatSystem.Morphing / _morphUntil; TechniqueOf postfix marks the character on a thread-static, AnimationSystem.BlendStep postfix sets the rate; the log says "side switch: the swing morph blend is in use" the first time it applies, so a JIT-inlined BlendStep would show as that line never appearing). A release within Switch time (0.1 s) of a switch waits.
- **Crossbow targets what you aim at (0.9.29, CrossbowAutoTarget)**: with the crossbow out in a fight InputWatch sends ManualAimLook (camera forward) every 6 control ticks while it turns, once a second while still; the enemy nearest the crosshair (Targets.Pick, 35 deg cone) becomes the target (at most every 10 ticks), so the character turns to it.
- Both built and determinism-checked; he tests the look by hand.
- **One morph at a time (0.9.30, his design)**: a switch made while a morph plays waits (_switchPending) until SwitchBlend has passed since the last switch, then goes to the side aimed last; aiming back at the swing's current side (_lastSwingAim) needs no switch. SwitchBlend default 0.2 s is both the morph length and the gap. A release waits for a pending switch, then Switch time.

## 0.9.31 (2026-11-22, optimisation)
- **Benchmark** (Meitou --play-bench on mctest, segments settle,idle,orbit,fight, hidden window; scratchpad bench.ps1, -NoMod uses a mods.cfg copy without ManualCombat.mod written WITHOUT a BOM): 0.9.30 vs mod off identical within noise (4.0 ms median, ~230-240 fps every segment; ManualCombatSystem not among the costly systems). His "feels slower" is not the mod.
- Per-tick reflection replaced: Eff, Trained, Guarding, IndoorsMod, Fits, MeleeDrawn, MovesCategory are AccessTools.MethodDelegate direct calls; MostAdvanced/BlowSide no longer reflected (CombatPatches.MostAdvanced scans the read slots the same way: target, ReactionScanRadius, progress to the next blow, lower slot wins a tie). Hud caches the frame-size fields. The dead PlayRate postfix (JIT-inlined, never ran) and RateApplied are gone. Blocks/parries re-tested 4/4 after the change.

## 0.9.32 (2026-11-22, his choice: tuning settings into an Advanced group)
- 42 tuning settings moved to the end of ManualCombatSettings with SubGroup "Advanced" (Meitou gathers a sub-group at its first member and opens it the first time it is shown); property names unchanged, so saved values carry over. About 37 stay in the main list (on/off features, look, block beaten chance, longest enemy wait, auto-block, slow motion toggles, debug).

## 0.9.33 (2026-11-29, Meitou 0.24.3 support)
- Meitou 0.24 reads combat stats as the exe does (commit a55375c): CombatSystem.Trained is gone (the mod turned itself off: "Missing: CombatSystem.Trained"). KenshiBlockChance now reads Melee Defence raw (as ChooseDefence does) and, for fists, the dodge chance from CombatSystem.DodgeRating(cold, guard: true) (the Dodge stat, no longer Martial Arts). RangedFormulas.SkillBlend lost its DexterityMult argument (out-of-fight reload time).
- Build, install, mod-check PASS on 0.24.3; all 24 patches apply as on 0.23.0; 285 upper-body copies.

## 0.9.34 (2026-11-29, his feedback: "No attack for that direction" left/down with Long Cleaver, Mk II hacker, katanas)
- Cause: Kenshi techniques have skill ranges (min/max skill, compared with the RAW weapon skill in Meitou 0.24). With his mod list, below Katanas 15 there is no technique tagged right (= the player's LEFT, the mod mirrors L/R) and below 10 no thrust; hackers need 20 (left) and 25 (thrust). Not a bug.
- His choice: **nearest attack**. ChooseAttackPrefix: when nothing of the aimed side fits the skill, NearestSkill finds the skill edge of that side's nearest technique (same weapon category, posture, enabled, chance > 0) and the pick is made as if the skill were there. Kenshi's normal pick otherwise.
- Checked offline (scratchpad techdump tool: loads his merged data, runs TechniqueChooser.ChooseAttack): katana and cleaver get an attack on all four sides at skill 0 to 30. mod-check PASS on 0.24.3.

## 0.9.36 (2026-12-02, martial arts feedback from a player + his requests; built, mod-check PASS, he tests by hand)
- **Firmer attack direction** (his request: small movements must not change it): FlickPixels default 4 -> 12; slow movement adds up only to
  3x the sensitivity (was 2x, fading faster: 0.4); a side must be 1.6x the other axis (was 1.3x). He had no saved FlickPixels.
- **Fast "phasing" dodges**: not the mod. MCA Battle Fury.mod sets "Dodge back" anim speed mult 1.5 (others 1.03-1.15); with its root motion
  the backstep takes ~0.75 s. New Advanced setting "Fastest dodge speed" (DodgeSpeedCap, default 1.15): the hand-fought character's dodges
  are stretched to at most that (CombatPatches.CappedDodgeTicks: the dodge key's ClipTicks and the StartDefence postfix for Kenshi's own
  dodges). Late dodges still join their clip at most 10% in (HitOutcomes.DodgeFrom), a small pop, unchanged.
- **Planned next (his go, ideas agreed)**: directional dodges (aim a dodge with the flick: left/right/back; a dodge moving INTO the blow
  fails; no dodge for that side -> the back dodge) and a slip counter for fists (strike into an incoming blow from the opposite side:
  a quick sidestep, the first ~0.25 s of a side dodge, blended into the counter-attack; the attacker staggers).
  FINDINGS: dodges carry NO direction tag (all "attack direction 1" = 1; Kenshi picks dodges ignoring the blow side). His list's dodges:
  Dodge back, Fast dodge, Roll dodge (base, Great Anims), GROUNDED_Dodge Left 1/2, Right 1/2. Direction must come from each clip's root
  motion (AnimationLengths.ForPerson(appearance).Root(clip, t), the same data Meitou moves the character by; CombatSystem._lengths),
  measured for the character when it is bound (his rule: before any fight, never "after using each dodge once"). Offline only base
  clips have root data ("Dodge back": (-3.7, -16.6) over 1.13 s); check the modded clips' root data in game first.

## 0.9.37 (2026-12-02, his go; tested through the test channel, not by hand yet)
- **Directional dodges** (DodgeWays.cs): each dodge sorted by its clip's root motion (AnimationLengths via CombatSystem._lengths, ForPerson),
  measured when the character is bound (log "dodges: ..."; his rule: before any fight). With his list: GROUNDED Dodge Left 1/2 = left (+X),
  Right 1/2 = right (-X), Dodge back / Roll / Fast dodge = back. LeftSign +1 verified. The aim picks the way (dodge key: ManualDodge now
  carries AimNow; fists' held right click: BlockDir); no dodge that way -> back -> any. A dodge INTO the blow fails (DodgeWays.Into: left
  into a blow from the left, right into the right, back from a thrust): ApplyBlow prefix (optional patch: missing -> rule off, mod runs)
  drops the reaction so the blow lands; such a dodge is never a perfect dodge. Test: dodgedir.ps1 -Way into|away: into 2/2 hit, away 2/2
  dodged (perfect).
- **Slip counter** (fists, setting "Slip counter (fists)", Combos and counters): a left/right punch pressed within the slip window
  (Martial Arts, the chamber window rule) before an enemy blow lands, from the other side than the blow, attacker in the chamber arc: a
  sidestep that way (the dodge moving that way; ReactStart pulled in so it counts at the landing) for at least 0.25 s or until the blow has
  landed, the attacker staggers once (ApplyBlow prefix -> CombatPatches.StaggerAttacker, "Slip!"), StartAttackPrefix holds the punch until
  SlipStepUntil, then the step is cut and the punch morphs in (_morphUntil). Test: timed.ps1 -Mode mirrored: 3/3 slips (8, 5, 11 ticks
  before), the punch followed each; same-side control: no slip, hit taken.

## 0.9.38 (2026-12-02, his request: dodges aimed with W A S D, not the flick; built, mod-check PASS, he tests by hand)
- Dodge key (Mouse 4): ManualDodge carries the movement key held (InputWatch.s_keyDir): A left, D right, S / W / none back.
- Fists' held right click: the movement key held when the swing comes (ManualMove.Keys -> ManualCombatSystem.DodgeKeys, hashed).
- The slip counter's sidestep still follows the punch's aim (the other side than the blow). Test channel: "move a|d|s|w" sets the keys,
  "dodge <dir>" passes the direction as a key.

## 0.9.39 (2026-12-02, his rules for dodges; tested through the test channel)
- **The dodge key's dodge can fail on stats, as a held block** (fists and weapons alike): Kenshi's dodge chance (CombatPatches.
  KenshiDodgeChance: DodgeRating = the Dodge stat slowed by load and legs, vs the attacker's attack skill, cap 95), beaten chance scaled by
  Block beaten chance (0.5). A perfect dodge always works. Rolled in the ApplyBlow prefix (ManualCombatSystem.DodgeHolds, one answer per
  blow, hashed); fists' held right click keeps its ChooseDefence roll; a slip's sidestep never rolls. Test: vs a maxed attacker (dodge
  chance 0%, beaten 50%): holds, holds, holds, BEATEN (the blow landed).
- **Perfect-dodge window of the dodge key**: full (the parry window, Martial Arts) with fists, half with a weapon (DodgePerfectTicks).
- **Weapon dodge cooldown**: after a dodge-key dodge with a weapon ends, the next waits 1.5 s at Dodge 0 down to 0.5 s at Dodge 100
  (DodgeCooldown, linear); fists chain freely. Test: a press 16 ticks early was refused ("not yet") and the blow landed.
- Not chosen: a quick counter after any fist dodge (his pick was 2 and 4 plus the stats roll for everyone).

## 0.9.40 (2026-12-02, his feedback; tested through the test channel)
- **Fists: right click is a dodge press, not held** (his rule): with a fighter that cannot block, ManualBlock's press starts the dodge-key
  dodge (aimed with the movement key held, DodgeKeys); holding does nothing more (_fistDodgeDown, one per press). The dodge rolls and
  has the perfect window as the dodge key's. Verified: A + right click -> left dodge, held 2 s -> one dodge only; D -> right dodge.
  (The HUD may still show the blue guard arrow while it is held: check by eye.)
- **Spam clicks no longer mess up swings** (his report): a press during a swing already let go re-armed hold-to-ready on THAT swing
  (_heldSwingSeq still its seq), freezing it at the ready point again and striking from there. A press now clears _heldSwingSeq unless the
  button is still held, so it only asks for the next swing. Verified: 8 quick clicks -> no "readied swing strikes", each swing ran out.
- Answered: side dodges avoid overhead blows (only left into a left blow, right into a right one, back from a thrust fail).

## 0.9.41 (2026-12-02, his rule: no queued attacks; tested through the test channel)
- A press while the character's own swing is still going is REFUSED (AttackSeq/AttackUntil cleared, "attack refused ... no queued
  attacks"), unless it is a combo (another side within the combo timing after the swing hit) or the swing's last blow has struck and the
  lock after it is over (RecoveryCuttable: it cuts the recovery). Before or after a swing a press still gets the short attack buffer.
  Verified: 10 presses at 5-tick intervals -> refused mid-swing, the one after the last blow cut the recovery and swung; a right press
  every tick after a left swing hit -> "combo: cut into a right swing 1 ticks after the hit".
- Fists' right-click dodge works any time in a fight, as the dodge key (out of fights right click stays the game's command: his OK).

## 0.9.42 (2026-12-07, Meitou 0.27.1-nightly.20261207 support check)
- No code change: rebuilt against 0.27.1 (build.ps1 $wantVersion "0.27.1"; KenshiRef at 6187b29). Every reflected name exists; hooked
  signatures unchanged except ApplyBlocked lost its unused "live" parameter (our postfix binds world/a/d/ac/now by name: fine). Meitou
  now uses StrictMathF (exact cross-machine trig) in combat facing; the mod's own sim maths still uses MathF (fine on one PC; switch to
  StrictMathF before multiplayer). mod-check PASS on 0.26.3-nightly.20261206 (0.9.41) and 0.27.1 (0.9.42), ApplyBlow patch applied.

## 0.9.43 (2026-12-13, Meitou 0.28.0 support; he was told it was incompatible)
- **Refused on 0.28.0**: "MissingFieldException: PlayerInterface.Session" -> "not loaded: built for another version". 0.28 made
  PlayerInterface.Session a ClientSession PROPERTY (multiplayer prep; a WorldSession in a game of your own, also PlayerInterface.LocalSession).
  InputWatch.SessionOf reads the old WorldSession field or the new property (cast to WorldSession): pause flag, camera forward, selection.
- **TechniqueOf returned (technique, progress, play rate) since a 0.27 nightly**: the mod's check wanted the 2-tuple, so walking while
  holding a swing, crossbow walking poses and the side-switch morph blend were silently OFF on 0.27.x. Both shapes are patched now
  (TechniqueOfPostfix / TechniqueOfPostfix3 -> TechniqueOfChange; the play rate is kept for an upper-body copy of the same clip, 1 else).
- **Target outline** was off since a 0.27 nightly: DrawKey moved from GameHost to GameHost.Characters (CharacterFeed). Hud looks in both.
- build.ps1 $wantVersion "0.28.0"; KenshiRef at ce08d16. mod-check PASS on 0.28.0: every patch applies ("patched GameLoop.Outline",
  "patched AnimationSystem.TechniqueOf", BlendStep, 282 upper-body copies). NOT yet checked in a real game start: WASD footwork and the pause
  flag go through SessionOf (only the real player interface runs it). VERIFIED in a real start on his new mctest (2026-12-13; character
  Soto c:0.0): active, bound, dodges sorted; in a fight "move left" stepped ~26 units (camera forward via SessionOf works), attack swings.
- Lesson: "ready" in the log does not mean every optional patch applied; read the "unavailable" lines too after a Meitou update.

## 0.9.44 (2026-12-14, Meitou 0.29.0; his report: "0.29 broke the mod, O may be Meitou's now")
- **Default keys lost to Meitou 0.29**: a mod's default key that a game action holds is left out at start (log "key action: manualcombat:
  ... left out"). 0.29 binds O to TogglePlayers (multiplayer Players window, works only on a server) and X to AttackMove. So the toggle (O)
  and the crossbow swap (X) had NO key. His choices: toggle -> **N**, swap -> **Shift+X** (a chord, Binding.Of(Key.X).With(Shift); chords
  exist since Meitou 0.23, InputWatch.SwapDefault falls back to plain X on older ones). Texts (ready line, settings hints, HUD hint, README)
  updated. Players with a saved key keep it. NOTE: Meitou has NO Caps Lock / keypad * / keypad / keys (Keys.cs enum); digits 1-0 are its
  member selection. Free single keys in 0.29 defaults: G (Radiant Quests' journal), N (now ours), U (ours), Z (PZA's shoulder view), Keypad9.
  To find key clashes after an update, a REAL start is needed: mod-check does not lay out key bindings.
- Everything else unchanged on 0.29.0: all 25 patches apply, hooked signatures same as 0.28.0, mod-check PASS, real start: footwork and
  attacks work. build.ps1 $wantVersion "0.29.0"; KenshiRef at 541e0e6.
- Multiplayer (his question): not supported. Meitou MP = a server world + replica clients (docs/replication.md); the mod binds ONE
  hand-fought character for the whole world, its HUD reads the local world (absent on a replica), SessionOf is null on a replica, and its
  own sim maths still uses MathF (Meitou moved to StrictMathF). The SimCommand + hashed-state groundwork is there; making MP work is a
  project of its own (one bound character per seat, HUD from snapshots, server testing; PZA's planned API affects input).

## 0.9.45 (2026-12-25, Meitou 0.49.1; his report: "the mod is broken on the new version")
- **Turned itself off**: CombatSystem.DodgeRating gained a third argument (`trained`; the dodge roll passes false). Both shapes are bound.
- **Turn-taking rewritten in Meitou (0.44-0.49)**, new file TurnRules.cs (named members only used when CombatSlot.AskTick exists, so older
  versions still load): a fighter asks its target before it swings (Asks), one told to defend asks nobody for 0.5 s (AskTick), waits circling
  (CirclesIn, which asks every tick) and walks in once it has won (Approaching). For the hand-fought character:
  - Asks postfix: a press is granted out of reach (Swing even out of reach) and into a coming blow (chambers): Meitou refuses both now.
  - CirclesIn prefix: never asks while the player presses nothing (it always won, which would keep the enemy defending for good).
  - Schedule clears AskTick/CircleState while a press waits; StartAttack postfix clears Approaching.
  - Held swings: past the enemy guard time FacesBlow and Incoming leave the held swing out, and an enemy let off its guard goes straight to its
    ask, so enemies ask, walk in and swing (test: 2-3 swings in 5 s held). FacesBlow is INLINED by the JIT (a postfix on it never ran in Asks):
    its callers are transpiled to call TurnRules.Faces instead (log: "4 FacesBlow calls redirected").
  - WaitOver (longest enemy wait) only when the enemy really swings, not when it wins an ask from circling.
- **Upper-body copies were silently without their mask** (since some version before 0.43.2; "patched" in the log all the same): the rigs call
  the newer AnimationMask.Find(db, name, recordId); that one is patched now, the copy's id stripped of the suffix.
- Lesson: compare hooked method BODIES and callers too after a big jump (Meitou source, git show of both tags), not only names and log lines.
- Tested in a real start: attacks, enemy turns, blocks and parries, chambers, dodges, combos, slips, crossbow, walking held swing, arrows and outline.

## 0.9.46 (2026-12-28, Meitou 0.56.0; a player's report: "broken on the new version")
- **Turned itself off**: PursuitSystem.Steer lost its `holding` parameter (Meitou reworked the Hold order in fights, 0.54). The patch no longer
  reads it (it never mattered: Steer returns before the Hold test with the crossbow out or mid-swing).
- **Hold order**: Steer now returns true WITHOUT steering (Stand) for a holder whose target is over 40 away or behind a blocked line, which froze
  W A S D there; SteerPostfix sets steer.Active when the keys push (test: `fight.py hold`, 11.4 units in 20 ticks at 56-74 away).
- Read v0.49.1..v0.56.0 for everything hooked: turn-taking, StartAttack, ChooseDefence, Asks, BlendStep, TechniqueOf, AnimationMask.Find unchanged. Attack All
  is now a queued order; no default key takes N or Shift+X (new default: console on Insert / Ctrl+`).
- Tested in a real start: every fight.py scenario, no exceptions, nothing "unavailable" or "left out".

## 0.9.47 (2026-12-29, Meitou 0.59.2; his report: "not up to date")
- **Turned itself off**: CombatSystem.Ticks became ExactTicks (a float). New file Clips.cs holds everything about it; older versions keep the old path.
- **Exact clip lengths**: CombatSlot.AttackExactTicks / ReactExactTicks override AttackTicks / ReactTicks when > 0. Read lengths ONLY through
  Clips.Attack / Clips.React and set them ONLY through Clips.SetAttack / SetReact, or speed changes (riposte, combo, held wind-up, animals, dodge cap) are
  silently ignored.
- **Lingering blocks** (CombatSlot.HeldBlockTech: an ended block still stops blows of its side until the fighter acts): Meitou's rule for everyone else;
  Clips.ForgetBlock drops it each tick for the hand-fought character, and for an enemy let off its guard against a held swing.
- **AbortsSwing no longer looks at DefendReadyTick** (how the mod kept the player's swing going, chambers above all): its calls are redirected to
  Clips.Aborts, which never gives up the player's own swing.
- A block turns to its attacker before the side is worked out (ChooseDefence's faceYaw, Next[d].Yaw in ApplyBlow): BlowSide / ApplyBlowPrefix follow it.
- Tested in a real start: every fight.py scenario (new: `letgo`, `animal`; run slip LAST, it strips the weapon), no exceptions. mod-check PASS on 0.59.2,
  0.56.0 and 0.49.1.
- The Picked / TaskSlot change expected here came in 0.60: handled in 0.9.48 (Focus.cs).

## 0.9.48 (2026-12-31, Meitou 0.61.0; Workshop reports: "I have my weapon on my character but they are only using fists", "I can only block")
- **What was ruled out**: the swing choice. With a melee weapon in hand the mod never picks a punch (169k picks offline, 3 mod lists).
- **Causes found** (new file Arms.cs):
  - Ours: Meitou draws at a fight's start and in StartAttack; the mod only lets StartAttack run for a press, so a weapon put on in the fight stayed
    away (bare-hand stance, blocks too) until the first attack. Arms.Draw now draws it each tick of a melee fight.
  - PZA's WASD mod has a weapon pick (AUTO / HIP WEAPON / FISTS: right-click your character, the controller's Orders dial, his Control tab);
    FISTS = fists with a weapon worn. Not saved: a loaded game is on AUTO. The best fit for the reports; no player has confirmed it.
  - Kenshi's BLOCK order: the character starts no attack at all, only blocks. Only a crossbow and no melee weapon: fists in melee.
  - These (and a lost arm) are now said on screen at the first attack (Arms.WhyFists once a fight, BlockOrder at each press).
- **N clash (fixed in 0.9.49)**: PZA's first-person key is N by default, as our on/off key; PZA reads keys directly, so one press does both, and his
  mod SAVES our "off" (ManualCombatLink). Likely behind "left click never attacks". PZA ignores N with Shift held, so Shift+N would do.
- **Meitou 0.61 support** (Focus.cs; found by reading, all of it tested in the game):
  - SwingEnd waits for DefendReadyTick, which the mod keeps running through the player's swing: a swing would never end. The mod ends it itself at
    AttackEnd (Focus.SwingWaits). The same push on enemies during a held attack is gone since 0.59 (Clips.TimerIgnored), it did nothing for them there.
  - Picked fights return to TaskSlot and end with it (0.60): Retarget sets TaskSlot; the mod's own lock is given up when its target goes down, so the
    fight goes on with the next enemy; TurnOnYielder is patched and Focus.Keep undoes the game's turns away from the lock.
- After a knockdown the first attack waits for Kenshi's stand-up clip (about 2 s): normal.
- fight.py: new `drawn fists click lock swings`; `click` presses the real mouse buttons; `pza("weapon fists")` drives PZA's own test hook
  (PZA_WASD_TEST_DIR). The report shows the weapon in hand, technique, last message, timers and the lock.
- Tested in a real start on 0.61.0: every scenario. mod-check PASS on 0.61.0, 0.59.2 and 0.56.0. The Brutality mod does not load on 0.61.0 (not ours).

## 0.9.49 (2026-12-31, his choice: the on/off key is the backslash)
- N -> **\\** (Key.Backslash). Free single keys on 0.61.0 with his whole mod list (Settings > Controls > Overview shows them green): \\ ' / Num / Num 9;
  Z shows free but is PZA's shoulder view (his keys are not registered with Meitou, so the overview never shows them). No letters are left.
- A player whose manual combat PZA's mod saved as OFF still starts with it off after updating: one press of \\ turns it on again.

## Open / next
- Tested 2026-11-20/21 through the test channel: blocks, parries, combos, clash and crush-through, chamber, hyper armor, dodge, crossbow (swap, reload, shot, steadying). He liked scenario tests and fuzzing via the test channel.
- After testing: one commit that makes the tested settings the mod's defaults, so it plays well out of the box. His tuned values so far: Chamber window 0.5, Stagger grace 0.5, Hint height 44 (that last one was lost with the stray test settings file).
- Later: crossbow zoom, melee weapon swap, a handoff note for PZA, and a Steam Workshop page. Check whether Meitou code mods can ship as Workshop mods.

## 0.9.35 (2026-12-02, a player's request)
- **On at start** setting (top of the list, default on): manual combat starts on or off with the game, kept between games like PZA's own On at start (InputWatch.Register sets Enabled from it; Meitou sets saved values before AddSettings returns). O still toggles any time, in or out of fights.
- build.ps1 $wantVersion = "0.25.1"; built against 0.25.1-nightly.20261201, mod-check PASS there (save quicksave). 0.9.34 also started fine on 0.24.4, 0.24.5 and 0.25.1 (their logs).
