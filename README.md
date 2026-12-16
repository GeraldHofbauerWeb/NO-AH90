# AH-90

The AH-90 Imp is a dedicated attack helicopter variant of the UH-90 Ibis available as a new rank 3 aircraft.

![The AH-90 over the sea, firing missiles](docs/images/ah90-main.jpg)

## AH-90 loadout highlights

- dual version of the AGM-48 rotary launcher, holding 24 missiles
- access to the full family of Lynchpin and Kingpin laser guided rocket pods
- anti-ship missiles to support naval operations

The AH-90 has integrated Radar ECM and firepower on par with the Chicane while still retaining some of the UH-90's flexibility, offering infantry and supply transport capabilities. The Ibis remains relevant for large transport and sling loading tasks.

<p>
<img src="docs/images/ah90-hangar.jpg" width="59%" alt="The AH-90 in the hangar with Eyeball Mk.II x3, AGR-24 Kingpin x12 and the 24-round AGM-48 launcher in the Weapon Bay">
<img src="docs/images/ah90-naval.jpg" width="39%" alt="The AH-90 low over a stormy sea next to a burning warship">
</p>

## Compared with the UH-90 and the Chicane

| | **AH-90 Imp** | UH-90 Ibis | SAH-46 Chicane |
|---|---|---|---|
| **Price** | **$40.0m**<br>**Rank 3** | $29.5m<br>Rank 1 | $31.0m<br>Rank 1 |
| **Empty weight** | **8100kg** | 7300kg | 7550kg |
| **Max weight** | **15500kg** | 15500kg | 10500kg |
| **RCS** | **0.03** | 0.03 | 0.02 |
| **Optical** | **10km/5.4NM**<br>**Magnification ×2** | 10km/5.4NM<br>Magnification ×1.5 | 10km/5.4NM<br>Magnification ×1.5 |
| **Radar ECM** | **yes-400kJ** | no-requires external pod | yes-400kJ |
| **Laser Designator** | **4 targets** | 2 targets | 4 targets |
| **IR Flares** | **x72** | x64 | x72 |
| **Infantry Transport** | **yes** | yes | no |
| **Slingload hook** | **no** | yes | no |


A mission that restricts the UH-90 restricts the AH-90 too.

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

Seb designed the AH-90 and its values, tested it in game and wrote the description.

## License

MIT, see [LICENSE](LICENSE).
