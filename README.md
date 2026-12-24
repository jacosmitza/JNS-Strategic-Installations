# JNS Strategic Installations

A global strategic map and airbase expansion pack for **Sea Power: Naval Combat in the Missile Age** (Steam App ID `1286220`, target version `v0.9.x`).

- **Author:** Jaco Smit (`_JNS` / `@jacosmitza`)
- **GitHub Repository (Open Source):** [https://github.com/jacosmitza/JNS-Strategic-Installations](https://github.com/jacosmitza/JNS-Strategic-Installations)
- **Steam Workshop:** [JNS Strategic Installations (ID: 3846319396)](https://steamcommunity.com/sharedfiles/filedetails/?id=3846319396)
- **Subscribed Folder:** `Steam\steamapps\workshop\content\1286220\3846319396`

---

## Overview

- **3,100+ verified strategic locations** across **24 validated campaign INI files** (`campaigns/`): US strategic and theatre command centres, military airbases, naval ports, civilian airports, seaports, and global cities organised cleanly by tactical, country, regional, and oceanic files.
- **1,569 custom companion definitions:** `GlobalAirports_JNS.ini` (969 airports) and `GlobalPorts_JNS.ini` (600 ports), with zero duplicate section headers or exact coordinate overlaps.
- **8 empty generic `jns_<name>` airbase & airport templates** (`land_units/` + `language_en/land_units_names.ini`) scaling from a **5-jet highway strip** to a **200-aircraft multi-runway mega-hub**, available under Neutral (`Unknown`) plus 13 major factions with `Unlimited` flight deck ammunition and zero-delay INI takeoff tuning.
- **Optional bundled code plugin (`JNS.AirfieldOps.dll`, v1.0.0):** Automatically loaded by **R.A.T.S. Sea Power Keel** (`3835527459`) when installed, bypassing Sea Power's hardcoded `5.0`-second post-power-up runway brake hold, engine warm-up wait, and launch delays on land airbases, plus adding a **native right-click `JNS: Airfield Ops` context menu** on airfields (**Add Aircraft...**, **Flatten & Redraw Terrain**, and **Show/Hide Strategic Map Layer**, with optional configurable fallback hotkey (disabled by default)). Cleanly ignored by vanilla Sea Power when BepInEx/Keel is not installed.

---

## How to Use

1. Enable **JNS Strategic Installations** in the Sea Power **Mod Manager** (place it above other campaign location packs if you want JNS installations to take priority).
2. **Loading Background Data (Scenario Editor):** Background data (the 3,100+ strategic installations, cities, ports, and airbases) must be loaded via the **Scenario Editor** — enable **Use Background Data** and select the desired `campaigns/*.ini` files to populate the map.
3. **Placing Generic Airfields:** In the Scenario Editor, place any of the 8 empty **JNS ...** templates from **Land Units → Airbase** (available under Neutral/`Unknown` and 13 major factions) and populate `[AirGroup]` freely.
4. **Optional Right-Click Airfield Ops & Immediate Takeoffs (with Keel):** With **BepInEx 5.4.23.2** and **R.A.T.S. Sea Power Keel** (`3835527459`) enabled, `JNS.AirfieldOps.dll` loads automatically. **Right-click any airfield** (in the 3D view or on the 2D tactical map) and open **`JNS: Airfield Ops`** to **Add Aircraft...** (even on Debug-spawned airfields), **Flatten & Redraw Terrain**, or **Show/Hide Strategic Map Layer** (optional fallback hotkey can be bound in `BepInEx\config\com.jns.airfieldops.cfg`; disabled by default).

---

## Included Campaign Files (`campaigns/`)

| Category | File | Entries |
| :--- | :--- | :---: |
| **Tactical** | `USCommandCenters.ini` | 36 |
| **Major Nations & Sub-Region** | `USAInstallations.ini` | 232 |
| | `ChinaInstallations.ini` | 611 |
| | `RussiaInstallations.ini` | 152 |
| | `NorthEuropeInstallations.ini` | 153 |
| **Regional Theatres** | `EUAreasInstallations.ini` | 322 |
| | `NorthAfricaInstallations.ini` | 99 |
| | `WestSaharanAfricaInstallations.ini` | 163 |
| | `CentralSouthernAfricaInstallations.ini` | 298 |
| | `SouthAmericaInstallations.ini` | 176 |
| | `CentralNorthAmericaInstallations.ini` | 127 |
| **Separate Oceans** | `AtlanticOceanInstallations.ini` | 63 |
| | `IndianOceanInstallations.ini` | 369 |
| | `PacificOceanInstallations.ini` | 314 |
| | `ArcticOceanInstallations.ini` | 26 |
| | `SouthernOceanInstallations.ini` | 27 |
| **Regional Baselines** | `AlliedPersianGulfBases.ini` | 40 |
| | `PersianGulfCities.ini` | 33 |
| | `PersianGulfAirports.ini` | 13 |
| | `PersianGulfSeaPorts.ini` | 12 |
| | `IndianOceanCities.ini` | 26 |
| | `MediterraneanCities.ini` | 48 |
| **Companion Definitions** | `GlobalAirports_JNS.ini` | 969 |
| | `GlobalPorts_JNS.ini` | 600 |

---

## 8 Empty Generic Airbase & Airport Templates (`land_units/`)

All 8 templates spawn with an empty `[AirGroup]`, `Unlimited` flight deck ammunition, 13 major faction variants (`US`, `Soviet`, `UK`, `China`, `France`, `Germany`, `Japan`, `Israel`, `India`, `Australia`, `Canada`, `Italy`, `Spain`) plus `Unknown` (Neutral), and `LaunchDelay=0`, `TakeOffTime=0`, removed `HoldPosition` pauses, faster taxi speeds (`ForwardsTaxiVelocity=22`, `SlowTaxiVelocity=10`), and `LandingWhileLaunching=True` on multi-runway tiers.

| Tier | Template ID | Display Name | Capacity | Ground Crew | Aircraft Size | Multi-Runway |
| :---: | :--- | :--- | :---: | :---: | :--- | :---: |
| 1 | `jns_highway_strip` | JNS Highway Strip (5) | 5 | 4 | Small jets & helos | No |
| 2 | `jns_austere_airfield` | JNS Austere Airfield (12) | 12 | 8 | Small jets & helos | No |
| 3 | `jns_regional_airfield` | JNS Regional Airfield (24) | 24 | 16 | Small & medium | No |
| 4 | `jns_tactical_airbase` | JNS Tactical Airbase (48) | 48 | 28 | Mixed tactical | No |
| 5 | `jns_regional_airport` | JNS Regional Airport (64) | 64 | 40 | Mixed civil/military | Yes |
| 6 | `jns_major_airbase` | JNS Major Airbase (96) | 96 | 56 | Mixed & heavy | Yes |
| 7 | `jns_intl_airport_dual` | JNS International Airport - Dual (140) | 140 | 76 | Heavy / commercial (17 LPs) | Yes |
| 8 | `jns_mega_hub_airport` | JNS International Mega Hub (200) | 200 | 100 | Heavy / commercial | Yes |

---

## Bundled Optional Plugin (`JNS.AirfieldOps.dll`)

- **Requires (optional):** [BepInEx 5.4.23.2](https://github.com/BepInEx/BepInEx/releases) (`win_x64`) + [R.A.T.S. Sea Power Keel](https://github.com/SEARATS/RatsSeaPowerKeel) ([Steam Workshop ID: 3835527459](https://steamcommunity.com/sharedfiles/filedetails/?id=3835527459)). *(Keel files are not redistributed; subscribe via Steam Workshop.)*
- **Vanilla compatibility:** Without BepInEx/Keel, Sea Power ignores the DLL cleanly and all INI installations and 8 airbase templates remain fully usable.
- **Configuration (`BepInEx\config\com.jns.airfieldops.cfg`, generated on first launch):**
  - `[General]` `Enabled` (`true`), `ContextMenuEnabled` (`true`), `OnlyJnsAirfields` (`false`), `ApplyToCarriers` (`false` — catapult shots are never bypassed)
  - `[Takeoff]` `SkipRunwayHoldDelay` (`true`), `MinLaunchIntervalSeconds` (`0.0`)
  - `[Taxi]` `TaxiSpeedMultiplier` (`1.5`)
  - `[MapLayer]` `Enabled` (`true`), `DefaultVisible` (`false`), `ToggleKey` (`None` — unbound by default to avoid game/GPU conflicts; bind any key if desired), `ExcludedFiles` (`""`)
- **Deduplication:** Seeds normalised names and coordinates from all markers already loaded by vanilla Sea Power and the mission's `Use Background Data`, skipping exact name matches, markers within `0.5 km`, and overlapping names within `2.0 km`.
- **Logging:** Writes local, sanitised, size-capped diagnostics (`256 KB` max + 1 `.old` backup) to `BepInEx\JNS.AirfieldOps.log`.
- **Source & Build (Workshop Code-Mod Policy Compliance):** In compliance with Triassic Games' Steam Workshop code-mod open-source policy ([Steam News `732561499267008087`](https://store.steampowered.com/news/app/1286220/view/732561499267008087)), the complete, matching C# source code and build script for `JNS.AirfieldOps.dll` are publicly available in [`plugin_src/`](https://github.com/jacosmitza/JNS-Strategic-Installations/tree/main/plugin_src) (`plugin_src/build.ps1` compiles `plugin_src/src/*.cs` directly to the exact `JNS.AirfieldOps.dll` shipped in the mod).

---

## Version History

### `v1.0.1` — 2026-12-17
- Added native **right-click `JNS: Airfield Ops` context menu** on airfields (both 3D view / unit panel and 2D tactical map) with **Add Aircraft...**, **Flatten & Redraw Terrain**, and **Show / Hide Strategic Map Layer**.
- Added compact in-mission **Aircraft Spawner** popup (`FlightDeck.AddVehicle`) with live hangar counter, searchable aircraft/helicopter catalogue, squadron name, and quantity presets (`1 / 2 / 4 / 8 / 12`) — works on Debug-spawned airfields.
- Added runtime **Flatten & Redraw Terrain** trigger (`AutoFlattener.SetObject` + `DM.FlattenAndRedrawTerrain`) for Debug-spawned airfields.
- Added explicit `AutoFlatten=True` and `MaskVegetation=True` under `[General]` on all 8 `land_units/jns_*.ini` templates.
- Removed default map-layer fallback hotkey (`None` by default) to avoid game (`F9` Quick Load) and AMD Adrenalin (`Ctrl+Shift+J`) conflicts; use the right-click menu or set a custom key in `com.jns.airfieldops.cfg`.
- Added `ContextMenuEnabled` (`true`) to `BepInEx\config\com.jns.airfieldops.cfg`.
- Rebuilt `JNS.AirfieldOps.dll` (`40,448 bytes`, zero warnings) and published matching browsable C# source (`plugin_src/src/*.cs` and `plugin_src/build.ps1`) to GitHub for full Triassic Games Workshop code-mod policy compliance.

### `v1.0.0` — 2026-12-17
- Expanded `campaigns/` from 9 baseline files to **24 validated INI files** covering **3,100+ strategic locations** worldwide (`USCommandCenters.ini`, dedicated country files for USA, China, Russia, and North Europe, regional theatres, and 5 separate ocean files).
- Added companion definition files: `GlobalAirports_JNS.ini` (969 airports) and `GlobalPorts_JNS.ini` (600 ports).
- Incorporated and cleaned up legacy `Custom_Airports_Bases_JNS.ini`, `Custom_Ports_JNS.ini`, and `Custom_Cities_JNS.ini` into the regional/ocean files with normalised `Nation` names; removed the 3 redundant files.
- Added **8 empty generic `jns_<name>` airbase & airport templates** (`land_units/` + `language_en/land_units_names.ini`) scaling from 5 small jets to 200 aircraft across `Unknown` (Neutral) + 13 major factions, with `Unlimited` ammo and zero-delay INI takeoff tuning (`LaunchDelay=0`, `TakeOffTime=0`, `HoldPosition` removed, increased taxi speeds, `LandingWhileLaunching=True` on multi-runway tiers).
- Fixed swapped donor models between `jns_highway_strip` (5) and `jns_austere_airfield` (12).
- Bundled optional **`JNS.AirfieldOps.dll`** (loaded automatically by R.A.T.S. Sea Power Keel `3835527459`; safely ignored by vanilla Sea Power) to bypass Sea Power's hardcoded `5.0`-second post-power-up runway brake hold, engine warm-up wait, and launch delays, plus added the lazy-loaded, 3-layer deduplicated Strategic Map Layer (`MissionManager.OnMapPoints`).
- Published repository at `https://github.com/jacosmitza/JNS-Strategic-Installations`.

### `v0.1.0` — 2026-11-26 *(Initial Workshop WIP)*
- Initial Steam Workshop release (`ID: 3846319396`) with 9 baseline `campaigns/*.ini` files, `_info.ini` (`ApproximateVersion=0.9.0`), `thumbnail.jpg`, and `README.txt`.

---

## Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

- **Committers & Reviewers:** `@jacosmitza` (Jaco Smit)
- **Approvers:** `@jacosmitza` (Jaco Smit)
- **Privacy Policy:** This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.
