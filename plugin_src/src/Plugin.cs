// Author: Jaco Smit & Google Gemini
// Date: 2026-12-17

using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace JNS.AirfieldOps
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.jns.airfieldops";
        public const string PluginName = "JNS Airfield Ops";
        public const string PluginVersion = "1.0.0";

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> ContextMenuEnabled;
        internal static ConfigEntry<bool> OnlyJnsAirfields;
        internal static ConfigEntry<bool> ApplyToCarriers;
        internal static ConfigEntry<bool> SkipRunwayHoldDelay;
        internal static ConfigEntry<float> MinLaunchIntervalSeconds;
        internal static ConfigEntry<float> TaxiSpeedMultiplier;
        internal static ConfigEntry<bool> MapLayerEnabled;
        internal static ConfigEntry<bool> MapLayerDefaultVisible;
        internal static ConfigEntry<KeyboardShortcut> MapLayerToggleKey;
        internal static ConfigEntry<string> MapLayerExcludedFiles;
        internal static FileLogger FileLog;

        private Harmony _harmony;

        private void Awake()
        {
            FileLog = new FileLogger(Paths.BepInExRootPath, "JNS.AirfieldOps.log");

            try
            {
                Enabled = Config.Bind("General", "Enabled", true,
                    "Master toggle for JNS Airfield Ops takeoff and taxi adjustments.");
                ContextMenuEnabled = Config.Bind("General", "ContextMenuEnabled", true,
                    "Adds the 'JNS: Airfield Ops' right-click submenu (Add Aircraft, Flatten Terrain, Toggle Map Layer) on matching airbases.");
                OnlyJnsAirfields = Config.Bind("General", "OnlyJnsAirfields", false,
                    "When true, only applies to land airbases whose INI name starts with 'jns_'. When false, applies to all land airbases.");
                ApplyToCarriers = Config.Bind("General", "ApplyToCarriers", false,
                    "When true, also applies non-catapult timing overrides to aircraft carriers. Catapult shots are never bypassed.");
                SkipRunwayHoldDelay = Config.Bind("Takeoff", "SkipRunwayHoldDelay", true,
                    "Bypasses the hardcoded 5-second post-power-up brake hold, launch-point TakeOffTime, and engine warm-up wait on non-catapult runway launches.");
                MinLaunchIntervalSeconds = Config.Bind("Takeoff", "MinLaunchIntervalSeconds", 0.0f,
                    new ConfigDescription("Minimum seconds between consecutive launches on matching airfields (0 = immediate roll-and-go).", new AcceptableValueRange<float>(0f, 30f)));
                TaxiSpeedMultiplier = Config.Bind("Taxi", "TaxiSpeedMultiplier", 1.5f,
                    new ConfigDescription("Multiplier applied to FlightDeck taxi speed on matching airfields (1.0 = stock).", new AcceptableValueRange<float>(0.5f, 4.0f)));
                MapLayerEnabled = Config.Bind("MapLayer", "Enabled", true,
                    "Enables the optional JNS Strategic Installations map layer (auto-deduplicated against vanilla and mission background data).");
                MapLayerDefaultVisible = Config.Bind("MapLayer", "DefaultVisible", false,
                    "When true, injects and displays the JNS map layer automatically when a mission starts. When false, markers are lazy-loaded on first toggle.");
                MapLayerToggleKey = Config.Bind("MapLayer", "ToggleKey", KeyboardShortcut.Empty,
                    "Optional keyboard shortcut to toggle the JNS Strategic Installations map layer (use the right-click 'JNS: Airfield Ops' menu by default, or bind any unbound key such as Alt+J here).");
                MapLayerExcludedFiles = Config.Bind("MapLayer", "ExcludedFiles", "",
                    "Optional comma-separated list of campaigns/*.ini filenames to exclude from the map layer (e.g. ChinaInstallations.ini,RussiaInstallations.ini).");

                string modRoot = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
                _harmony = new Harmony(PluginGuid);
                int fdCount = FlightDeckPatches.Apply(_harmony, FileLog);
                int mapCount = StrategicMapLayer.Apply(_harmony, FileLog, modRoot);
                int ctxCount = ContextMenuPatches.Apply(_harmony, FileLog);

                string msg = string.Format("{0} v{1} initialised ({2} FlightDeck + {3} MapLayer + {4} ContextMenu patches active).", PluginName, PluginVersion, fdCount, mapCount, ctxCount);
                Logger.LogInfo(msg);
                FileLog.Info(msg);
            }
            catch (Exception ex)
            {
                Logger.LogError("Failed to initialise " + PluginName + ": " + ex.Message);
                FileLog.Error("Failed to initialise " + PluginName, ex);
            }
        }

        private void Update()
        {
            if (MapLayerEnabled != null && MapLayerEnabled.Value &&
                StrategicMapLayer.IsInMission &&
                MapLayerToggleKey != null && MapLayerToggleKey.Value.MainKey != KeyCode.None &&
                MapLayerToggleKey.Value.IsDown())
            {
                StrategicMapLayer.Toggle();
            }
        }

        private void OnGUI()
        {
            if (AircraftSpawnerUI.IsOpen)
            {
                AircraftSpawnerUI.Draw();
            }
        }

        private void OnDestroy()
        {
            try
            {
                if (_harmony != null)
                {
                    _harmony.UnpatchSelf();
                    _harmony = null;
                }
            }
            catch (Exception ex)
            {
                if (FileLog != null)
                {
                    FileLog.Error("Error during OnDestroy", ex);
                }
            }
        }
    }
}
