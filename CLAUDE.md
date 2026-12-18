# NO-AH90: notes for Claude sessions

This repo is the AH-90 Imp mod for Nuclear Option. It is a BepInEx plugin that clones the UH-90 Ibis at game start into
a separate attack helicopter (jsonKey `AH90`, prefab hash `0x41483930`, ASCII "AH90") with Seb's countermeasure, laser
and weapon changes. The vanilla Ibis stays untouched. Public name: "AH-90 Imp". GitHub: `GeraldHofbauerWeb/NO-AH90`
(MIT). It was started on 2026-12-06 as a copy of NO-RevokerECR (the EA-12) and follows the same structure and rules;
the shared code is copied on purpose (Gerry, 2026-12-06), a shared library can come later.

## People and commits

- Seb (Windows) specified the helicopter and tests it in game. Gerry owns the repo and approves releases.
- **Commits carry no Claude attribution** (Gerry, 2026-12-06, same rule as NO-RevokerECR): no `Co-Authored-By: Claude …`
  and no `Claude-Session:` line. Every commit ends with `Co-Authored-By: Seb <seb.762.51@gmail.com>` instead. This
  overrides the default attribution reminder. The same applies to PR bodies and release notes.
- In anything public (README, commits, release texts, code comments), write "Seb", never "Sebi".
- Commit subjects use `type: …` prefixes (`feat:`, `fix:`, `docs:`, `chore:`), messages in German as in NO-RevokerECR.
  Code comments are English like the code they were copied from.
- If the mod gets a NOMNOM entry, `isAiAssisted` is a disclosure field and is `True`.

## Layout

| Path | What it is |
|---|---|
| `src/Core/` | No game or Unity dependency, so it is unit-tested: `Ah90Spec` (all AH-90 values, Seb's spec), `WeaponTable` (removed set, fuselage additions, the mod's own racks as `SwappedMount`, `MountMath` for RCS/drag/cost, `SetIndex` for renumbering), `ChinTurret`, `RotaryLauncher`, `FlareSplit`, `VersionTag` |
| `src/Game/` | Game-dependent code: `Registry` (the hooks), `Builder` (the clone), `Loadouts` (0.35 loadout lists), `RotaryLauncherBuilder` (Weapon Bay launcher), `SwappedMountBuilder` (own racks, from the EA-12), `LauncherDoors`, `VanillaCheck`, `Inspector` (debug dump), `VersionTagPatch`, `Reflect` |
| `src/Plugin.cs` | Entry point. Applies the patches and logs the hooked methods at start ("Hooks: …") |
| `tests/` | xUnit tests for `src/Core`, plus the source guard `PluginHasNoProcessFilter` |
| `scripts/` | Build, packaging and local install (see below) |
| `lib/refs/`, `build/`, `dist/` | Generated, not in git |

How the changes are made (all verified in the decompiled game code, 0.34.6):

- **ECM:** the Chicane's `RadarJammer` ("Radar ECM") is copied onto the clone's root with `Reflect.CopySerialized`, then
  its `aircraft` field is pointed at the clone. It is a plain component; its Awake registers it with the
  countermeasures and adds its 100 kJ to the capacitor. The capacitor (`PowerSupply.maxCharge`) is set to 400 minus the
  jammers' capacitance, and `maxPower` comes from the Chicane (60; the HUD power bar is drawn power over maxPower).
  Since game 0.35 the jammer's 100 kJ go to `PowerSupply.extraCapacitance` (full = maxCharge + extra, still 400) and
  its `extraGenPower` to the charge rate; a spawn in the air starts at maxCharge (300), not at 400.
- **Empty weight (0.11.3, 0.12.0):** +800 kg on the root part's `UnitPart.mass` (7300 → 8100 kg; 500 in 0.11.x), as on
  the EA-12; physics, the encyclopedia and the hangar all sum the part masses.
- **Optical sensor (0.12.0):** the root `TargetDetector`'s `magnification` 1.5 → 2 (detection range = target visibility x
  magnification, capped at `visualRange` 10 km).
- **Icon (E4, 0.12.0, `IconPainter`, `IconStubs`):** `UnitDefinition.mapIcon` is the hangar button and the map icon. The
  UH-90's (128 px, DXT1, no alpha: black is the background) is copied through a `RenderTexture` + `ReadPixels`, two
  stubs are painted beside the fuselage, and the new sprite goes to the AH-90 only. Skipped without graphics (server).
  No game art in the repo. Shape C1v4 (0.13.1; C1 with rows 30 to 37/39 in 0.12.2, C2 with 40.5 in 0.12.1), picked by
  Seb from review pictures: 11 px out, rows 28 to 37 at the tip and 39 at the fuselage (swept rear), outer front corner
  radius 4, 2 px into the fuselage so its soft outline shows no seam; painted as max(icon, grey x coverage). C1v4 is C1
  2 px longer at the rear and then 2 px forward; C1v2 (+3 px at the rear) left 2 px to the front rotor blade, C1v3 (+3,
  3 px forward) started in row 27, where the fuselage beside it is 198 instead of 206. The real pylon projects to
  columns 47.7-53, rows 32.5-42 (0.12.0 had the stubs at the middle by mistake: the pylons sit at z 2.0-3.1, not 0).
  Review pictures are made offline: a Python copy of `IconStubs` painted onto the UH-90 icon
  (`NO-Commander/data/mapassets/icons/mapIcon_utilityHelo1.png`) matches the game's debug PNG to 1/255.
- **Gunner seats (E5, 0.12.0):** the door gunners' double seat with its posts is the last sub-mesh of `fuselage_F`
  (material `utilityHelo1_attachments`); the AH-90's renderer gets only the first three materials, so Unity skips it.
- **Not done (E6, Seb: dropped for now):** opaque gunner windows. The window covers' pane is its own sub-mesh
  (`UtilityHelo1_glass`; slot 1 on L, 2 on R). Hull paint does not fit (the pane's UVs span most of the texture, and
  liveries only reach a renderer's first material); `Matte_black` (as on the launcher panel) or a flat grey would.
- **Removed sets:** "Door guns" (0.1.0) and "Slingload Hook" (0.2.0) are removed from `WeaponManager.hardpointSets`, one
  after the other. Loadouts and `precludingHardpointSets` refer to sets by position, so they are renumbered (`SetIndex`).
  Their hardpoints get `Hardpoint.ShowPylon(false)` once, because the game only hides pylon models when it applies a
  loadout to a set. A change to the set list changes the network loadout layout: always bump the version with it.
- **Fuselage pylons:** `WeaponTable.FuselageOptions` takes the Ibis's options, drops `FuselageRemovals` (the ECM pod,
  0.2.0) and appends `FuselageAdditions`. The default loadout has `FuselageDefaults` on the fuselage pylons (0.10.0:
  IRM-S1 x3 left, AGR-18 Lynchpin x21 right; before that AGM-48 x4 on both); AI loadouts get `EcmPodReplacement`
  (0.11.0: Lynchpin x21) where the Ibis's carry the ECM pod. AGM-48 x4 (`AGM1_quad`) left the additions in 0.11.0. Keys are jsonKeys, not asset names
  (`AGM_heavy_double` is `AGM_heavyx2`); check new ones against the game log or the NO-Companion export. 0.13.0 added
  IRM-S2 x1 (`AAM3_single`), MMR-S3 x1 (`AAM1_single`) and AGM-48 x3 (`AGM1_triple`); the menu shows 21 entries (the
  EA-12's wing pylons show 24 without scrolling). `FuselageAdditions` holds only the game's own mounts, because
  `VanillaCheck` reads every key in it before the build: a mod key would be "missing" before and present after, a false
  failure. The mod's own racks come from `WeaponTable.SwappedMounts` and are appended after the additions.
- **Own racks (0.13.0, `SwappedMount`, `SwappedMountBuilder`):** the EA-12's runtime racks, copied: a game rack whose
  rounds are replaced by another missile, each new round with the replaced round's position, rotation and rail settings.
  Mass is the rack's `emptyMass` plus the missile's `massPerRound` per round; RCS and drag are the rack's empty values
  plus what one round adds on `RoundValuesKey`; the price needs nothing of its own, since the game adds the rack's
  `emptyCost` and the missile's `costPerRound` per round (`WeaponChecker.GetLoadoutFullValue`). Naming as on the EA-12:
  `AH90_` + the missile's family from its game key + the count. The one rack so far is Eyeball Mk.II x3
  (`AH90_AGM_scanner1_triple`) on the AGM-48 x3 rack (`AGM1_triple`), with that rack's own per-round values: Eyeball and
  AGM-48 have the same numbers, and their double racks are alike in every value (RCS, drag, mass, cost, round
  positions), so it carries the AGM-48 x3's 150 kg, RCS 0.012 (empty 0.002), drag 0.18 (empty 0.01) and cost 0.29
  (game files, 0.34.6). The Eyeball model shares the AGM-48's origin and is 5 cm shorter at the nose, so no offset. The
  own mounts are built before the weapons step and resolved there from `BuildResult.Mounts`, since `Registry` adds them
  to the encyclopedia only after the build; they go after the turret and the launcher in the network index.
- **Chin turret (0.3.0 to 0.9.1, named like the Chicane's):** a new set "Chin Turret", inserted first in the menu
  (other sets and their exclusions move up by one), with one `Hardpoint` built in code on a new empty GameObject under
  the `nose` part. `ChinTurret.Placement` picks the position: `Tuned` (0.9.1: z = 5.14, 0.324 m into the hull; the top
  encloses a tiny ring below the cabin floor, hardly visible; 0.16 m ground clearance),
  `UnderCockpitPart` (0.7.0: z = 5.24, 0.238 m into the
  hull, top 1 cm below a small cockpit part at z 5.145-5.194 / y -2.024, about 0.09 m ground clearance, clear of the
  nose gear hatch), `AheadOfGearWell` (0.6.0: z = 4.94, 0.45 m; sensor clear but clipped into the opening gear hatch)
  or `Alternate` (0.4.0's z = 5.60, 0.25 m; covers the sensor face of the bulge under the cockpit at z 5.60; Seb wants
  it kept for a possible revert). All arrays of the hardpoint are set (`pylonOptions` via reflection, `ShowPylon` walks it),
  `HardpointIndex = -1` (only the HUD pylon display uses it). The option `AH90_12.7mmRotaryTurret` is a copy of the
  VL-49's `12.7mmRotaryTurret` with its own prefab copy in storage: name "12.7mm Rotary Machine Gun", 2000 rounds
  (Gun.magazineCapacity; the mount's mass is what the gun really adds, 90 + 2000 x 0.12 kg), RCS 0.05,
  `traverseRange` 90 plus an exclusion `FiringCone` around straight back (target choice skips it, aim stops at it),
  `minElevation` -35 (VL-49 -45; 0.11.0). 0.12.0: traverse 100, rear exclusion 80, and the VL-49's own firing cone
  (90° around an axis 5° forward of straight down, which is the real upward limit) tilted to 15° forward with
  `maxElevation` 15: +15° ahead, 0° at the sides (`ChinTurret.UpwardLimit`). Barrel and bullet clearance were checked
  against the hull meshes offline. Mount and gun share one copy of the VL-49's `WeaponInfo` with the
  Chicane chin gun's `weaponIcon` (menu 0.11.1, HUD 0.11.2; the menu reads `mount.info`, the HUD the station's, which is
  `gun.info`). Bullets carry `gun.info` and `Unit.RegisterHit` finds the station by `WeaponInfo`, so mount, gun and
  station must share the same copy.
  `Hardpoint.SpawnMount` hooks the turret into the helicopter's weapons and its EOTS, so the AI gunner works as on the
  VL-49. With the gear down it behaves like the VL-49's: 0.4.0/0.5.0 had `GearSafety` (worked: no shots) and a
  component calling `Turret.SetStowed` from `Aircraft.onSetGear`, which stowed once but did not hold (the turret went
  back to its target and took manual input; the decompiled code shows no reason), so Seb chose vanilla in 0.6.0.

- **Weapon Bay and the 24-round launcher (0.10.0, `RotaryLauncher`, `RotaryLauncherBuilder`):** the Ibis's "Cargo Bay"
  (the large one, excludes front and rear) is renamed "Weapon Bay" ("Mission Bay" with the cargo kept in 0.10.x) and
  since 0.11.0 offers only empty and `AH90_AGM1_rotaryLauncherx24`. The AI loadouts that carried pallets there
  ("Vehicle Rearming", "Naval Rearming") get `StandardLoadout.disabled`, which `GetRandomStandardLoadout` skips. Since
  0.14.0 (game 0.35) this also goes by content (`RotaryLauncher.AiLoadoutOff`): any AI loadout with cargo in the large
  bay is switched off, which in 0.35 adds the new "Repair" (dozer); "Vehicle Rearming" and "UGV Mixed" are already off
  in the game. 0.35's new "Troops" is switched off by name (Seb, 2026-12-18), so "Gunship" is the only AI loadout left. In 0.35 the bays carry the generic `UnitCargo` mount (a cargo mount with its units) instead of pallets. The mount is a copy of the UH-90's `AGM1_rotaryLauncher_UtilityHelo1` with its own prefab in storage. That
  launcher is one static drum mesh (1.78 m, chute box upper left), 12 `MountedMissile`s stacked 1 cm apart in the chute
  (they slide out left) and one `BayDoor` hatch; nothing turns. The copy moves it by the front bay's offset (0, -0.003,
  0.650), adds a second drum 1.78 m behind (4 % narrower so its chute ends inside the rear hull wall), a mirrored drum
  per section 0.5 % smaller around the drum axis (only its chute shows, on the right), a mirrored hatch and 12 mirrored
  missiles sliding right. The meshes are not readable at runtime, so whole copies are the only way. Launch order comes
  from `Weapon.priority` (`WeaponStation.SortWeapons`): right 100, 102, ..., left 101, 103, ...; the pylon racks'
  AGM-48 have 0, so they share the station and go first. The AH-90 gets `fuselage_R/AGMPanel_R` (mirrored
  `AGMPanel_L`, in `fuselage_R`'s damage/livery renderers). The `LauncherDoors` component on the launcher swaps both
  sliding doors for the panels while the launcher is fitted, on `WeaponManager.OnWeaponsLoaded` (and in `Start`).
  Two traps from 0.10.0: a `pylonOptions` entry on the Weapon Bay hardpoint never shows, because the game applies sets
  in order and the empty front bay after it calls `ShowPylon(false)`, which hides `AGMPanel_L` and switches its plug
  `slidingDoor_L` back on (both bays own the same renderers; the Ibis works only because its front bay comes last).
  And parts must be found through `Aircraft.partLookup`, not the hierarchy: `SetComplexPhysics` (hangar preview, the
  player's own aircraft) gives every part its own rigidbody and detaches it (`AeroPart.CreateRB`). The mirrored hatch
  is in the mount's `ColorableMount.skinnableRenderers`. Default loadout and the AI "Gunship" get the launcher, front
  and rear bay empty; 0.35's new AI "Troops" (UH-90 launcher in front, troops in the rear bay) would become a second
  Gunship without its troops that way, so it is switched off (Seb). The UH-90's 12-round launcher stays in "Cargo Bay (Front)" (Seb).
- **Loadouts (game 0.35, mod 0.14.0, `Loadouts`):** a `Loadout` is `Loadout.mounts`, one `Loadout.Mount` per set.
  `Mount` is a read-only struct (empty, a weapon mount, or a cargo mount with its units; `default` is `Mount.Empty`), made
  with `Loadout.Mount.FromWeaponMountSafe`. `mounts` is built once from the serialized data and then always returns the
  same list, so the builder never edits one: every change is a new `Loadout` (`Loadouts.Change`/`New`). The hangar
  default is `AircraftParameters.DefaultPlayerLoadout` (0.34.6: `loadouts[1]`; the empty `loadouts[0]`, which the game
  never read, is gone). `HardpointSet.weaponMount` is now `HardpointSet.mount`. The per-set helpers (`SetIndex.Without`,
  `ChinTurret.Inserted`, `RotaryLauncher.WithLongLauncher`/`WithDefaultBays`/`WithoutUnoffered`) are generic, and the
  tests run them with such a struct too.

The plugin hooks exactly four methods: `Application.version` (getter), `Encyclopedia.AfterLoad`, `Hangar.Awake` and
`FactionHQ.OnMissionLoad`. Every hook catches its own exceptions and reports them once through `Plugin.Fail`, so a
problem in the mod never breaks the game's code path. Adding a hook needs a good reason.

Prefab data (hardpoint sets, loadouts, countermeasures, capacitor) can be read offline from the game files with UnityPy
(`resources.assets`, Unity 2022.3.62f2 up to game 0.34.6, Unity 6000.3.28f1 since 0.35, with a typetree generator loaded
from `Managed/`), so values do not need a game start.

## Build and install

All scripts run from anywhere and use a .NET 8 SDK container when no local `dotnet` exists. The game path defaults to
`/mnt/games/SteamLibrary/steamapps/common/Nuclear Option` (override with `GAME=`).

1. `scripts/make-refs.sh`: makes `lib/refs/` from the installed game. Needed before the first build and after every
   game update. Never commit `lib/refs/`.
2. `scripts/build.sh`: builds, runs the tests and packs `dist/NO-AH90-<version>.zip` (just the DLL at the root, the
   layout NOMM expects). It wipes `dist/` first.
3. `scripts/bundle-nomm.sh`: packs `dist/NO-AH90-<version>-NOMM.zip` (folder with DLL and `meta.json`, plus a German
   `LIESMICH.txt`) for testers. Deliberately no `.nommpack`: importing one disables every mod not in the pack.
4. `scripts/install-local.sh`: installs into Gerry's game the way NOMM would, wherever NOMM keeps it (also
   `BepInEx/disabledPlugins/`), so it never switches the mod on by itself.

The version lives only in `src/NOAH90.csproj` (`<Version>`).

## Checking a change in game

- `DebugDump = true` in the BepInEx config writes the sensors, countermeasures, capacitor, laser, part masses and
  weapon options of the UH-90, the Chicane and the finished AH-90 to the BepInEx log. It also writes the painted icon to
  `BepInEx/NO-AH90-icon.png`.
- `VanillaCheck` snapshots the Ibis, the Chicane and the added mounts before the build and compares them afterwards.
  The log must say "Vanilla check passed".
- Verify any claim about game mechanics in the decompiled game code before passing it to Seb or Gerry.
- The Chicane racks on the Ibis fuselage pylons were made for the Chicane's stub wings; how they sit needs a look in
  the hangar.

## Multiplayer and the dedicated server

- The mod appends `_NO-AH90-v<version>` to the game version. Every player and the server need the same build, and the
  same other mods (with NO-RevokerECR: `0.35_NO-AH90-v…_NO-RevokerECR-v…`; NO-AH90 loads first, also in the network index).
- There is no `[BepInProcess]` filter, on purpose (the EA-12's 1.0.1 fix). A test guards against it coming back.
- The io-main server gets the mod only with Gerry's OK and with 0 players. NO-Commander's `install.sh` only knows the
  EA-12 bundle so far; copy the NOMM folder into the instance's `BepInEx/plugins/` the same way (uid 1000, `.new` + `mv`).

## Releases

Releases are outward-facing and need Gerry's explicit OK.

1. Bump `<Version>`, run `scripts/build.sh` (and `scripts/bundle-nomm.sh` if testers need a bundle).
2. Commit (Seb trailer), tag `vX.Y.Z`, push.
3. Create a GitHub release with exactly one asset: `dist/NO-AH90-X.Y.Z.zip`.
4. A NOMNOM listing does not exist yet; adding one is a PR to KopterBuzz/NOMNOM (ask Gerry first).

## CI

`.github/workflows/test.yml` runs `dotnet test` on `ubuntu-latest` and reports to pipepush (project `no-ah90`). It stays
on GitHub-hosted runners because a public repo must not run fork PRs on a self-hosted machine.
