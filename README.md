# AH-90 Imp

The AH-90 Imp is an attack variant of the UH-90 Ibis for Nuclear Option, available as its own helicopter at rank 3.

The first version uses the Ibis model as it is. Changes to the model and the pylons are planned for later versions.

## Changes from the UH-90 Ibis

| | **AH-90 Imp** | UH-90 Ibis |
|---|---|---|
| **Rank / price** | **3 / $40m** | 1 / $29.5m |
| **Empty weight** | **8100 kg (the built-in jammer)** | 7300 kg |
| **IR flares** | **x72** | x64 |
| **Radar ECM** | **yes, as on the SAH-46 Chicane** | no |
| **Capacitor** | **400kJ** | 250kJ |
| **Laser designator** | **4 targets** | 2 targets |
| **Optical sensor** | **magnification 2, so it spots targets a third further out (up to 10 km)** | magnification 1.5 |
| **Door guns** | **none, and no gunner seats in the cabin** | 12.7mm or 40mm grenade launcher |
| **Slingload hook** | **none** | yes |
| **Fuselage pylons** | **the Ibis options without the ECM pod, plus AGM_heavyx2, Rocket2_4Podx3, RocketPod1_triple, AShM1_single, AShM2_double, IRMS1_triple, AAM3_double, AGM_heavy_single (AGM-68), AShM2_single (AGM-99), AAM3_single (IRM-S2), AAM1_single (MMR-S3) and AGM1_triple (AGM-48 x3). Also Eyeball Mk.II x3, the AGM-48 x3 rack with three Eyeballs on it. It has the weight, price, radar signature and drag of the AGM-48 x3** | |
| **Chin turret** | **12.7mm rotary machine gun as on the VL-49 Tarantula, 2000 rounds, with an AI gunner. First in the loadout menu. It turns up to 100° to either side and never towards the helicopter, aims up to 15° straight ahead (0° at the sides) and down to 35°** | none |
| **Weapon Bay** | **the large cargo bay, renamed. It takes only a 24-round AGM-48 rotary launcher: the UH-90's launcher at twice the length, across the front and rear bays, with a hatch on both sides instead of the side doors. Launches alternate right, left, right, starting on the right** | "Cargo Bay"; the 12-round launcher fits the front bay and uses only the left door |
| **Icon** | **the UH-90's with two pylon stubs, in the hangar and on the map** | |
| **Default loadout** | **chin turret, IRM-S1 x3 on the left fuselage pylon, AGR-18 Lynchpin x21 on the right, 24-round launcher in the Weapon Bay** | ECM pod, AT-145 x4, door guns, 12-round launcher, UGV, hook |

Every hangar that offers the UH-90 also offers the AH-90. A mission that restricts the UH-90 restricts the AH-90 too.

The UH-90 itself is left unchanged. The mod builds the AH-90 as a copy when the game starts and checks the UH-90 against it every time; the BepInEx log then says "Vanilla check passed".

## Installation

Install it through NOMM, the Nuclear Option Mod Manager. Without NOMM, download the zip from the [releases](https://github.com/GeraldHofbauerWeb/NO-AH90/releases) page and put `NOAH90.dll` into `Nuclear Option/BepInEx/plugins/`. Both ways need BepInEx 5.

## Multiplayer

Every player in a session needs the same version of this mod and the same other aircraft and weapon mods. The mod adds its tag to the game version (for example `0.34.6_NO-AH90-v0.1.0`), so the lobby list only shows lobbies with exactly the same mods, and joining any other lobby fails with "Incorrect version". A dedicated server needs the mod as well, in the same version as the players.

## If something is wrong

Turn on `DebugDump` for NO-AH90 in the game's config menu (F1), or set `DebugDump = true` in `BepInEx/config/xyz.geraldhofbauer.noah90.cfg`. Restart the game and attach `BepInEx/LogOutput.log` to an issue.

## Building

`scripts/make-refs.sh` creates reference assemblies from your installed game in `lib/refs/`. They are not in the repository because they come from the game's own code. `scripts/build.sh` then builds the plugin and runs the tests in a .NET SDK container.

## Credits

Seb designed the AH-90 and its values.

## License

MIT, see [LICENSE](LICENSE).
