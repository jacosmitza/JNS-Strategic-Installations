// Author: Jaco Smit & Google Gemini
// Date: 2026-12-17

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using HarmonyLib;

namespace JNS.AirfieldOps
{
    /// <summary>
    /// Optional, hotkey-toggleable in-game map layer that loads JNS Strategic Installations
    /// campaigns/*.ini city/installation markers into SeaPower's MissionManager.OnMapPoints
    /// with strict priority ordering and name + spatial deduplication.
    /// </summary>
    internal static class StrategicMapLayer
    {
        private static readonly BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

        private const double ExactCoordDedupKm = 0.5;
        private const double SimilarNameDedupKm = 2.0;

        // Priority order: tactical -> dedicated countries -> regions -> oceans -> legacy baselines.
        private static readonly string[] PriorityFiles =
        {
            "USCommandCenters.ini",
            "USAInstallations.ini",
            "ChinaInstallations.ini",
            "RussiaInstallations.ini",
            "NorthEuropeInstallations.ini",
            "EUAreasInstallations.ini",
            "NorthAfricaInstallations.ini",
            "WestSaharanAfricaInstallations.ini",
            "CentralSouthernAfricaInstallations.ini",
            "SouthAmericaInstallations.ini",
            "CentralNorthAmericaInstallations.ini",
            "AtlanticOceanInstallations.ini",
            "IndianOceanInstallations.ini",
            "PacificOceanInstallations.ini",
            "ArcticOceanInstallations.ini",
            "SouthernOceanInstallations.ini",
            "AlliedPersianGulfBases.ini",
            "PersianGulfCities.ini",
            "IndianOceanCities.ini",
            "MediterraneanCities.ini"
        };

        private static readonly HashSet<string> SkipDefinitionFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "GlobalAirports_JNS.ini",
            "GlobalPorts_JNS.ini",
            "PersianGulfAirports.ini",
            "PersianGulfSeaPorts.ini"
        };

        private struct MarkerEntry
        {
            public string Label;
            public string NormName;
            public double Lat;
            public double Lon;
        }

        private static PropertyInfo _mmInstanceProp;
        private static PropertyInfo _mmOnMapPointsProp;
        private static Type _onMapPointType;
        private static PropertyInfo _ompLabelProp;
        private static PropertyInfo _ompPositionProp;
        private static PropertyInfo _ompVisibleProp;
        private static Type _geoPosType;
        private static FieldInfo _gpLatField;
        private static FieldInfo _gpLonField;

        private static readonly List<object> _injectedPoints = new List<object>();
        private static bool _isInjected;
        private static bool _isVisible;
        private static bool _inMission;
        private static string _campaignsDir;

        public static int Apply(Harmony harmony, FileLogger log, string modRootDir)
        {
            _campaignsDir = string.IsNullOrEmpty(modRootDir) ? null : Path.Combine(modRootDir, "campaigns");
            _isVisible = Plugin.MapLayerDefaultVisible.Value;

            int patched = 0;
            Type mmType = AccessTools.TypeByName("SeaPower.MissionManager");
            _onMapPointType = AccessTools.TypeByName("SeapowerUI.OnMapPointViewModel");
            _geoPosType = AccessTools.TypeByName("SeaPower.GeoPosition");

            if (mmType == null || _onMapPointType == null || _geoPosType == null)
            {
                log.Warn("StrategicMapLayer: Required SeaPower map types not found; map layer disabled.");
                return 0;
            }

            _mmInstanceProp = mmType.GetProperty("Instance", AnyStatic);
            if (_mmInstanceProp == null)
            {
                _mmInstanceProp = mmType.GetProperty("instance", AnyStatic);
            }
            _mmOnMapPointsProp = mmType.GetProperty("OnMapPoints", AnyInstance);

            _ompLabelProp = _onMapPointType.GetProperty("Label", AnyInstance);
            _ompPositionProp = _onMapPointType.GetProperty("Position", AnyInstance);
            _ompVisibleProp = _onMapPointType.GetProperty("Visible", AnyInstance);

            _gpLatField = _geoPosType.GetField("_latitude", AnyInstance);
            _gpLonField = _geoPosType.GetField("_longitude", AnyInstance);

            MethodInfo onStart = AccessTools.Method(mmType, "OnStart");
            if (onStart != null)
            {
                harmony.Patch(onStart, postfix: new HarmonyMethod(typeof(StrategicMapLayer), "MissionManager_OnStart_Postfix"));
                patched++;
            }

            MethodInfo doUnload = AccessTools.Method(mmType, "DoUnload");
            if (doUnload != null)
            {
                harmony.Patch(doUnload, prefix: new HarmonyMethod(typeof(StrategicMapLayer), "MissionManager_DoUnload_Prefix"));
                patched++;
            }

            return patched;
        }

        public static void MissionManager_OnStart_Postfix()
        {
            try
            {
                ClearTracked();
                _inMission = true;
                _isVisible = Plugin.MapLayerDefaultVisible.Value;

                if (Plugin.MapLayerEnabled.Value && _isVisible)
                {
                    InjectIfNeeded(true);
                }
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Error("StrategicMapLayer OnStart error", ex);
            }
        }

        public static void MissionManager_DoUnload_Prefix()
        {
            ClearTracked();
            AircraftSpawnerUI.Close();
            _inMission = false;
        }

        public static void Toggle()
        {
            if (!Plugin.MapLayerEnabled.Value)
            {
                return;
            }

            try
            {
                IList onMapPoints = GetOnMapPoints();
                if (onMapPoints == null)
                {
                    return;
                }

                if (!_isInjected)
                {
                    _isVisible = true;
                    InjectIfNeeded(true);
                    return;
                }

                _isVisible = !_isVisible;
                int updated = 0;
                for (int i = 0; i < _injectedPoints.Count; i++)
                {
                    object pt = _injectedPoints[i];
                    if (pt != null && _ompVisibleProp != null)
                    {
                        _ompVisibleProp.SetValue(pt, _isVisible, null);
                        updated++;
                    }
                }
                Plugin.FileLog.Info(string.Format("StrategicMapLayer toggled: Visible={0} ({1} markers).", _isVisible, updated));
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Error("StrategicMapLayer Toggle error", ex);
            }
        }

        public static void ClearTracked()
        {
            _injectedPoints.Clear();
            _isInjected = false;
        }

        public static bool IsInMission
        {
            get { return _inMission; }
        }

        public static bool IsVisible
        {
            get { return _isVisible; }
        }

        private static IList GetOnMapPoints()
        {
            if (_mmInstanceProp == null || _mmOnMapPointsProp == null)
            {
                return null;
            }
            object mm = _mmInstanceProp.GetValue(null, null);
            if (mm == null)
            {
                return null;
            }
            return _mmOnMapPointsProp.GetValue(mm, null) as IList;
        }

        private static void InjectIfNeeded(bool visible)
        {
            if (_isInjected || string.IsNullOrEmpty(_campaignsDir) || !Directory.Exists(_campaignsDir))
            {
                return;
            }

            IList onMapPoints = GetOnMapPoints();
            if (onMapPoints == null)
            {
                return;
            }

            HashSet<string> excluded = ParseExcludedFiles(Plugin.MapLayerExcludedFiles.Value);

            // Seed deduplication sets from markers already loaded by vanilla / mission Use Background Data.
            HashSet<string> seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<MarkerEntry> seenCoords = new List<MarkerEntry>();
            SeedExistingMarkers(onMapPoints, seenNames, seenCoords);
            int preExisting = seenCoords.Count;

            int added = 0;
            int skippedDup = 0;

            foreach (string fileName in PriorityFiles)
            {
                if (SkipDefinitionFiles.Contains(fileName) || excluded.Contains(fileName))
                {
                    continue;
                }

                string fullPath = Path.Combine(_campaignsDir, fileName);
                if (!File.Exists(fullPath))
                {
                    continue;
                }

                List<MarkerEntry> entries = ReadIniMarkers(fullPath);
                for (int i = 0; i < entries.Count; i++)
                {
                    MarkerEntry e = entries[i];
                    if (IsDuplicate(e, seenNames, seenCoords))
                    {
                        skippedDup++;
                        continue;
                    }

                    object pt = CreateOnMapPoint(e.Label, e.Lat, e.Lon, visible);
                    if (pt != null)
                    {
                        onMapPoints.Add(pt);
                        _injectedPoints.Add(pt);
                        seenNames.Add(e.NormName);
                        seenCoords.Add(e);
                        added++;
                    }
                }
            }

            _isInjected = true;
            _isVisible = visible;
            Plugin.FileLog.Info(string.Format(
                "StrategicMapLayer injected {0} markers (visible={1}, skipped {2} duplicates, {3} pre-existing markers preserved).",
                added, visible, skippedDup, preExisting));
        }

        private static void SeedExistingMarkers(IList onMapPoints, HashSet<string> seenNames, List<MarkerEntry> seenCoords)
        {
            foreach (object obj in onMapPoints)
            {
                if (obj == null)
                {
                    continue;
                }
                string label = _ompLabelProp != null ? (_ompLabelProp.GetValue(obj, null) as string) : null;
                object pos = _ompPositionProp != null ? _ompPositionProp.GetValue(obj, null) : null;
                double lat = 0.0;
                double lon = 0.0;
                bool hasPos = false;
                if (pos != null && _gpLatField != null && _gpLonField != null)
                {
                    object lo = _gpLatField.GetValue(pos);
                    object no = _gpLonField.GetValue(pos);
                    if (lo is double && no is double)
                    {
                        lat = (double)lo;
                        lon = (double)no;
                        hasPos = true;
                    }
                }

                string norm = NormaliseName(label);
                if (!string.IsNullOrEmpty(norm))
                {
                    seenNames.Add(norm);
                }
                if (hasPos)
                {
                    seenCoords.Add(new MarkerEntry { Label = label ?? string.Empty, NormName = norm, Lat = lat, Lon = lon });
                }
            }
        }

        private static bool IsDuplicate(MarkerEntry candidate, HashSet<string> seenNames, List<MarkerEntry> seenCoords)
        {
            if (string.IsNullOrEmpty(candidate.NormName) || seenNames.Contains(candidate.NormName))
            {
                return true;
            }

            // Fast bounding pre-check (~0.02 deg ~ 2.2 km latitude) before Haversine.
            for (int i = 0; i < seenCoords.Count; i++)
            {
                MarkerEntry other = seenCoords[i];
                double dLat = Math.Abs(candidate.Lat - other.Lat);
                if (dLat > 0.025)
                {
                    continue;
                }
                double dLon = Math.Abs(candidate.Lon - other.Lon);
                if (dLon > 0.05)
                {
                    continue;
                }

                double distKm = HaversineKm(candidate.Lat, candidate.Lon, other.Lat, other.Lon);
                if (distKm <= ExactCoordDedupKm)
                {
                    return true;
                }
                if (distKm <= SimilarNameDedupKm && !string.IsNullOrEmpty(other.NormName) &&
                    (candidate.NormName.Contains(other.NormName) || other.NormName.Contains(candidate.NormName)))
                {
                    return true;
                }
            }

            return false;
        }

        private static object CreateOnMapPoint(string label, double lat, double lon, bool visible)
        {
            if (_onMapPointType == null || _geoPosType == null)
            {
                return null;
            }

            object gp = Activator.CreateInstance(_geoPosType);
            if (_gpLatField != null)
            {
                _gpLatField.SetValue(gp, lat);
            }
            if (_gpLonField != null)
            {
                _gpLonField.SetValue(gp, lon);
            }

            object pt = Activator.CreateInstance(_onMapPointType);
            if (_ompLabelProp != null)
            {
                _ompLabelProp.SetValue(pt, label, null);
            }
            if (_ompPositionProp != null)
            {
                _ompPositionProp.SetValue(pt, gp, null);
            }
            if (_ompVisibleProp != null)
            {
                _ompVisibleProp.SetValue(pt, visible, null);
            }
            return pt;
        }

        private static List<MarkerEntry> ReadIniMarkers(string path)
        {
            List<MarkerEntry> list = new List<MarkerEntry>();
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            string currentSection = null;
            double? lat = null;
            double? lon = null;

            for (int i = 0; i < lines.Length; i++)
            {
                string s = lines[i].Trim();
                if (s.Length == 0 || s[0] == ';' || s[0] == '#')
                {
                    continue;
                }

                if (s[0] == '[')
                {
                    FlushSection(list, currentSection, lat, lon);
                    int close = s.IndexOf(']');
                    currentSection = close > 1 ? s.Substring(1, close - 1).Trim() : null;
                    lat = null;
                    lon = null;
                    continue;
                }

                if (currentSection != null && s.StartsWith("Location=", StringComparison.OrdinalIgnoreCase))
                {
                    string val = s.Substring("Location=".Length);
                    int semi = val.IndexOf(';');
                    if (semi >= 0)
                    {
                        val = val.Substring(0, semi);
                    }
                    string[] parts = val.Split(',');
                    double parsedLat;
                    double parsedLon;
                    if (parts.Length >= 2 &&
                        double.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out parsedLat) &&
                        double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out parsedLon) &&
                        parsedLat >= -90.0 && parsedLat <= 90.0 &&
                        parsedLon >= -180.0 && parsedLon <= 180.0)
                    {
                        lat = parsedLat;
                        lon = parsedLon;
                    }
                }
            }

            FlushSection(list, currentSection, lat, lon);
            return list;
        }

        private static void FlushSection(List<MarkerEntry> list, string section, double? lat, double? lon)
        {
            if (string.IsNullOrEmpty(section) || !lat.HasValue || !lon.HasValue)
            {
                return;
            }
            string norm = NormaliseName(section);
            if (string.IsNullOrEmpty(norm))
            {
                return;
            }
            list.Add(new MarkerEntry
            {
                Label = section,
                NormName = norm,
                Lat = lat.Value,
                Lon = lon.Value
            });
        }

        private static string NormaliseName(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            string decomposed = raw.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder(decomposed.Length);
            bool prevSpace = true;
            for (int i = 0; i < decomposed.Length; i++)
            {
                char c = decomposed[i];
                UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(c);
                if (cat == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }
                if (char.IsLetterOrDigit(c))
                {
                    sb.Append(char.ToLowerInvariant(c));
                    prevSpace = false;
                }
                else if (!prevSpace)
                {
                    sb.Append(' ');
                    prevSpace = true;
                }
            }

            return sb.ToString().Trim();
        }

        private static HashSet<string> ParseExcludedFiles(string csv)
        {
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(csv))
            {
                return set;
            }
            string[] parts = csv.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string t = parts[i].Trim();
                if (t.Length > 0)
                {
                    set.Add(t);
                }
            }
            return set;
        }

        private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
        {
            const double r = 6371.0;
            double dLat = (lat2 - lat1) * (Math.PI / 180.0);
            double dLon = (lon2 - lon1) * (Math.PI / 180.0);
            double a = Math.Sin(dLat * 0.5) * Math.Sin(dLat * 0.5) +
                       Math.Cos(lat1 * (Math.PI / 180.0)) * Math.Cos(lat2 * (Math.PI / 180.0)) *
                       Math.Sin(dLon * 0.5) * Math.Sin(dLon * 0.5);
            return 2.0 * r * Math.Asin(Math.Min(1.0, Math.Sqrt(a)));
        }
    }
}
