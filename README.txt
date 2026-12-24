JNS Strategic Installations
===========================

Author: _JNS
Game: Sea Power: Naval Combat in the Missile Age (Steam App ID: 1286220)
Target Game Version: v0.9.x

Steam Workshop & GitHub
-----------------------
GitHub Repository (Open Source): https://github.com/jacosmitza/JNS-Strategic-Installations
Steam Workshop URL: https://steamcommunity.com/sharedfiles/filedetails/?id=3846319396
Workshop ID: 3846319396
Subscribed Folder: Steam\steamapps\workshop\content\1286220\3846319396

Overview
--------
JNS Strategic Installations is a global strategic map and airbase expansion pack for Sea Power.
It provides:
- 3,100+ verified military bases, US strategic/theater command centers, major airbases, naval
  ports, civilian airports, seaports, and global cities organized cleanly by tactical, country,
  regional, and oceanic files.
- 969 custom companion airport definitions (GlobalAirports_JNS.ini) and 600 custom companion
  port definitions (GlobalPorts_JNS.ini).
- 8 empty, generic jns_<name> airbase & airport templates (5 to 200 aircraft capacity) ready for
  Mission Editor placement across 13 major factions + Neutral (Unknown), engineered for immediate
  zero-delay runway takeoffs.

Usage (Scenario Editor & Campaigns)
-----------------------------------
1. Enable JNS Strategic Installations in the Sea Power Mod Manager and place it above other
   campaign location packs if you want JNS installations to take priority.
2. Note: Background data (the 3,100+ strategic installations, cities, ports, and airbases)
   must be loaded via the Scenario Editor — enable 'Use Background Data' and select/load the
   desired campaign INI files to populate the map.
3. Place any of the 8 empty generic 'JNS ...' Airbase templates from the Land Units -> Airbase
   menu (available under Neutral/Unknown and 13 major factions) in the Scenario Editor and
   populate [AirGroup] freely.
4. In Campaign scenarios, reference any of the tactical, country, regional, or ocean campaign
   INI files along with GlobalAirports_JNS.ini and GlobalPorts_JNS.ini.

Included Campaign Files (campaigns/)
------------------------------------
- AlliedPersianGulfBases.ini (40)
- IndianOceanCities.ini (26)
- MediterraneanCities.ini (48)
- PersianGulfAirports.ini (13)
- PersianGulfCities.ini (33)
- PersianGulfSeaPorts.ini (12)
- USCommandCenters.ini (36)
- USAInstallations.ini (232)
- ChinaInstallations.ini (611)
- RussiaInstallations.ini (152)
- NorthEuropeInstallations.ini (153)
- EUAreasInstallations.ini (322)
- NorthAfricaInstallations.ini (99)
- WestSaharanAfricaInstallations.ini (163)
- CentralSouthernAfricaInstallations.ini (298)
- SouthAmericaInstallations.ini (176)
- CentralNorthAmericaInstallations.ini (127)
- AtlanticOceanInstallations.ini (63)
- IndianOceanInstallations.ini (369)
- PacificOceanInstallations.ini (314)
- ArcticOceanInstallations.ini (26)
- SouthernOceanInstallations.ini (27)
- GlobalAirports_JNS.ini (969)
- GlobalPorts_JNS.ini (600)

Generic Airbase & Airport Templates (land_units/ + language_en/land_units_names.ini)
------------------------------------------------------------------------------------
All 8 templates spawn with an empty [AirGroup], Unlimited flight deck ammo, 13 major faction
variants (US, Soviet, UK, China, France, Germany, Japan, Israel, India, Australia, Canada, Italy,
Spain) + Unknown/Neutral default, and immediate zero-delay runway takeoff tuning (LaunchDelay=0,
TakeOffTime=0, HoldPosition removed, ForwardsTaxiVelocity=22 / SlowTaxiVelocity=10, and
LandingWhileLaunching=True on multi-runway tiers):
- jns_highway_strip     : JNS Highway Strip (5) - 5 small jets/helos, single austere strip
- jns_austere_airfield  : JNS Austere Airfield (12) - 12 small jets/helos, single strip
- jns_regional_airfield : JNS Regional Airfield (24) - 24 small/medium aircraft
- jns_tactical_airbase  : JNS Tactical Airbase (48) - 48 mixed tactical aircraft
- jns_regional_airport  : JNS Regional Airport (64) - 64 mixed civil/military, multi-runway
- jns_major_airbase     : JNS Major Airbase (96) - 96 mixed/heavy aircraft, multi-lane
- jns_intl_airport_dual : JNS International Airport - Dual (140) - 140 heavy/commercial, 17 LPs
- jns_mega_hub_airport  : JNS International Mega Hub (200) - 200 heavy/commercial, multi-runway

References & Future Code-Mod Support
------------------------------------
- R.A.T.S. Sea Power Keel (code-mod loader, v0.9.0, supersedes Anchor Chain):
  GitHub: https://github.com/SEARATS/RatsSeaPowerKeel
  Steam Workshop: https://steamcommunity.com/sharedfiles/filedetails/?id=3835527459
  (Do not redistribute Keel files; subscribe via Steam Workshop.)

Bundled Optional Code Plugin (JNS.AirfieldOps.dll)
--------------------------------------------------
JNS.AirfieldOps.dll (v1.0.0) is included directly in the mod root folder:
- With BepInEx 5.4.23.2 + R.A.T.S. Sea Power Keel (Workshop ID 3835527459) enabled:
  Keel loads JNS.AirfieldOps.dll automatically to bypass Sea Power's hardcoded 5.0-second
  post-power-up runway brake hold, engine warm-up wait, and launch delays on land airbases
  for true immediate roll-and-go takeoffs (preserving runway clearance and carrier catapults).
  Settings are generated after first launch in BepInEx\config\com.jns.airfieldops.cfg
  (Enabled, ContextMenuEnabled, OnlyJnsAirfields, ApplyToCarriers, SkipRunwayHoldDelay,
  MinLaunchIntervalSeconds, TaxiSpeedMultiplier, plus [MapLayer] Enabled, DefaultVisible,
  ToggleKey, ExcludedFiles). Right-click any airfield (3D view or 2D tactical map) and open
  "JNS: Airfield Ops" to Add Aircraft... (even on Debug-spawned airfields), Flatten & Redraw
  Terrain, or Show/Hide Strategic Map Layer (optional fallback hotkey is unbound by default; set ToggleKey in
  com.jns.airfieldops.cfg if desired). The map layer is lazy-loaded on first toggle by default and automatically
  deduplicated against vanilla/mission markers and across all 20 installation files. Local
  size-capped logs (256 KB) write to BepInEx\JNS.AirfieldOps.log.
- Without BepInEx / Keel (vanilla):
  Sea Power ignores the DLL cleanly; all 3,100+ strategic installations and 8 jns_* airfields
  still work normally using the INI-level LaunchDelay=0 and TakeOffTime=0 tuning.
- Source code & build script (Workshop code-mod policy compliance): Full matching C# source
  code and build.ps1 are published publicly in plugin_src/ at
  https://github.com/jacosmitza/JNS-Strategic-Installations/tree/main/plugin_src (per Triassic
  Games Steam News 732561499267008087).

Version History
---------------
v1.0.1 (2026-12-17)
- Added native right-click "JNS: Airfield Ops" context menu on airfields (3D view and 2D
  tactical map): Add Aircraft..., Flatten & Redraw Terrain, and Show/Hide Strategic Map Layer.
- Added in-mission Aircraft Spawner popup (FlightDeck.AddVehicle) with live hangar counter,
  searchable aircraft/helicopter list, squadron field, and quantity presets (1/2/4/8/12).
- Added runtime Flatten & Redraw Terrain trigger (AutoFlattener + TerrainManager.redrawTerrain)
  for Debug-spawned airfields.
- Added explicit AutoFlatten=True and MaskVegetation=True to all 8 land_units/jns_*.ini files.
- Removed default map-layer hotkey (unbound by default) to avoid F9 Quick Load and AMD Adrenalin conflicts.
- Added ContextMenuEnabled (true) to BepInEx\config\com.jns.airfieldops.cfg.

v1.0.0 (2026-12-17)
- Expanded campaigns/ from 9 baseline files to 24 validated INI files (3,100+ locations),
  plus GlobalAirports_JNS.ini (969 airports) and GlobalPorts_JNS.ini (600 ports).
- Incorporated and removed legacy Custom_Airports_Bases_JNS.ini, Custom_Ports_JNS.ini, and
  Custom_Cities_JNS.ini with normalised Nation names and zero duplicates.
- Added 8 empty generic jns_<name> airbase & airport templates (5 to 200 aircraft) across
  Unknown (Neutral) + 13 major factions with Unlimited ammo and zero-delay INI takeoff tuning.
- Fixed swapped donor models between jns_highway_strip (5) and jns_austere_airfield (12).
- Bundled optional JNS.AirfieldOps.dll (loaded via R.A.T.S. Sea Power Keel 3835527459) to
  bypass the hardcoded 5-second runway brake hold and add the deduplicated Strategic Map Layer.
- Published GitHub repository: https://github.com/jacosmitza/JNS-Strategic-Installations

v0.1.0 (2026-11-26)
- Initial Steam Workshop release (ID: 3846319396) with 9 baseline campaigns/*.ini files,
  _info.ini, thumbnail.jpg, and README.txt.
