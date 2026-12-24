// Author: Jaco Smit & Google Gemini
// Date: 2026-12-17

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace JNS.AirfieldOps
{
    /// <summary>
    /// Compact IMGUI popup for adding aircraft/helicopters directly into a selected
    /// airfield or carrier's FlightDeck via FlightDeck.AddVehicle(...), even when
    /// spawned mid-mission through the Debug menu.
    /// </summary>
    internal static class AircraftSpawnerUI
    {
        private static readonly BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static bool _isOpen;
        private static bool _showAbout;
        private static Rect _windowRect = new Rect(60f, 90f, 380f, 430f);
        private static Vector2 _scrollPos = Vector2.zero;

        private static object _targetObject;
        private static object _targetFlightDeck;
        private static string _targetName = string.Empty;

        private static string _searchFilter = string.Empty;
        private static string _selectedAircraft = "usaf_f-15c";
        private static string _squadronName = "Default";
        private static int _count = 4;
        private static string _statusMessage = string.Empty;

        private static List<string> _aircraftCatalog;
        private static MethodInfo _addVehicle5;
        private static PropertyInfo _maxOnBoardProp;
        private static PropertyInfo _curOnBoardProp;
        private static bool _reflectionReady;

        public static bool IsOpen
        {
            get { return _isOpen; }
        }

        public static void Open(object targetObject, object flightDeck, string displayName)
        {
            EnsureReflection();
            EnsureCatalog();

            _targetObject = targetObject;
            _targetFlightDeck = flightDeck;
            _targetName = string.IsNullOrEmpty(displayName) ? "Airbase" : displayName;
            _statusMessage = string.Empty;
            _isOpen = true;
        }

        public static void Close()
        {
            _isOpen = false;
            _targetObject = null;
            _targetFlightDeck = null;
        }

        private static void EnsureReflection()
        {
            if (_reflectionReady)
            {
                return;
            }
            _reflectionReady = true;

            Type fdType = AccessTools.TypeByName("SeaPower.FlightDeck");
            if (fdType == null)
            {
                return;
            }

            _maxOnBoardProp = fdType.GetProperty("MaxAircraftOnBoard", AnyInstance);
            _curOnBoardProp = fdType.GetProperty("AircraftCurrentlyOnBoard", AnyInstance);

            foreach (MethodInfo m in fdType.GetMethods(AnyInstance))
            {
                if (m.Name == "AddVehicle")
                {
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 5 &&
                        ps[0].ParameterType == typeof(string) &&
                        ps[1].ParameterType == typeof(string) &&
                        ps[2].ParameterType == typeof(int) &&
                        ps[3].ParameterType == typeof(bool) &&
                        ps[4].ParameterType == typeof(bool))
                    {
                        _addVehicle5 = m;
                        break;
                    }
                }
            }
        }

        private static void EnsureCatalog()
        {
            if (_aircraftCatalog != null)
            {
                return;
            }

            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string streamingAssets = Application.streamingAssetsPath;
                if (!string.IsNullOrEmpty(streamingAssets) && Directory.Exists(streamingAssets))
                {
                    string origAir = Path.Combine(Path.Combine(streamingAssets, "original"), "aircraft");
                    ScanAircraftDir(origAir, names);

                    foreach (string dir in Directory.GetDirectories(streamingAssets))
                    {
                        string subAir = Path.Combine(dir, "aircraft");
                        if (!string.Equals(subAir, origAir, StringComparison.OrdinalIgnoreCase))
                        {
                            ScanAircraftDir(subAir, names);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Warn("Aircraft catalog scan incomplete: " + ex.Message);
            }

            _aircraftCatalog = new List<string>(names);
            _aircraftCatalog.Sort(StringComparer.OrdinalIgnoreCase);
        }

        private static void ScanAircraftDir(string dir, HashSet<string> names)
        {
            if (!Directory.Exists(dir))
            {
                return;
            }
            foreach (string file in Directory.GetFiles(dir, "*.ini"))
            {
                string fn = Path.GetFileNameWithoutExtension(file);
                if (!string.IsNullOrEmpty(fn) &&
                    !fn.EndsWith("_variants", StringComparison.OrdinalIgnoreCase) &&
                    !fn.StartsWith("_", StringComparison.Ordinal))
                {
                    names.Add(fn);
                }
            }
        }

        private static void GetCapacity(out int cur, out int max)
        {
            cur = 0;
            max = 0;
            if (_targetFlightDeck == null)
            {
                return;
            }
            if (_curOnBoardProp != null)
            {
                object v = _curOnBoardProp.GetValue(_targetFlightDeck, null);
                if (v is int) cur = (int)v;
            }
            if (_maxOnBoardProp != null)
            {
                object v = _maxOnBoardProp.GetValue(_targetFlightDeck, null);
                if (v is int) max = (int)v;
            }
        }

        private static void AddSelectedAircraft()
        {
            if (_targetFlightDeck == null || _addVehicle5 == null)
            {
                _statusMessage = "Error: FlightDeck.AddVehicle unavailable.";
                return;
            }

            string ac = (_selectedAircraft ?? string.Empty).Trim();
            string sq = string.IsNullOrEmpty(_squadronName) ? "Default" : _squadronName.Trim();
            if (ac.Length == 0)
            {
                _statusMessage = "Enter or pick an aircraft INI name.";
                return;
            }

            try
            {
                object res = _addVehicle5.Invoke(_targetFlightDeck, new object[] { ac, sq, _count, false, true });
                bool ok = res is bool && (bool)res;
                _statusMessage = ok
                    ? string.Format("Added {0}x {1} ({2}).", _count, ac, sq)
                    : string.Format("Could not add {0} (check hangar/size/name).", ac);
                Plugin.FileLog.Info(string.Format("AddVehicle({0}, {1}, {2}) on {3} -> {4}", ac, sq, _count, _targetName, ok));
            }
            catch (Exception ex)
            {
                _statusMessage = "Error: " + (ex.InnerException != null ? ex.InnerException.Message : ex.Message);
                Plugin.FileLog.Error("AddVehicle failed", ex);
            }
        }

        public static void Draw()
        {
            if (!_isOpen)
            {
                return;
            }

            _windowRect = GUI.Window(948271, _windowRect, DrawWindow, "JNS Airfield Ops — " + _targetName);
        }

        private static void DrawWindow(int id)
        {
            int cur;
            int max;
            GetCapacity(out cur, out max);

            GUILayout.BeginVertical();

            GUILayout.Label(string.Format("Hangar: {0} / {1} aircraft", cur, max));

            GUILayout.BeginHorizontal();
            GUILayout.Label("Filter:", GUILayout.Width(50f));
            _searchFilter = GUILayout.TextField(_searchFilter ?? string.Empty);
            GUILayout.EndHorizontal();

            // Filtered aircraft list
            _scrollPos = GUILayout.BeginScrollView(_scrollPos, GUILayout.Height(150f));
            if (_aircraftCatalog != null)
            {
                string filter = (_searchFilter ?? string.Empty).Trim();
                int shown = 0;
                for (int i = 0; i < _aircraftCatalog.Count; i++)
                {
                    string item = _aircraftCatalog[i];
                    if (filter.Length > 0 && item.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                    if (GUILayout.Button(item, GUILayout.Height(22f)))
                    {
                        _selectedAircraft = item;
                    }
                    shown++;
                    if (shown >= 80)
                    {
                        break;
                    }
                }
            }
            GUILayout.EndScrollView();

            GUILayout.BeginHorizontal();
            GUILayout.Label("INI:", GUILayout.Width(50f));
            _selectedAircraft = GUILayout.TextField(_selectedAircraft ?? string.Empty);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Sqdn:", GUILayout.Width(50f));
            _squadronName = GUILayout.TextField(_squadronName ?? "Default");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Qty:", GUILayout.Width(50f));
            int[] presets = { 1, 2, 4, 8, 12 };
            for (int i = 0; i < presets.Length; i++)
            {
                int p = presets[i];
                if (GUILayout.Button(_count == p ? "[" + p + "]" : p.ToString(), GUILayout.Width(42f)))
                {
                    _count = p;
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            if (GUILayout.Button("Add Aircraft to Airbase", GUILayout.Height(28f)))
            {
                AddSelectedAircraft();
            }

            if (GUILayout.Button("Flatten & Redraw Terrain", GUILayout.Height(24f)))
            {
                ContextMenuPatches.FlattenTerrainFor(_targetObject, _targetName);
                _statusMessage = "Terrain flatten triggered.";
            }

            if (!string.IsNullOrEmpty(_statusMessage))
            {
                GUILayout.Label(_statusMessage);
            }

            GUILayout.FlexibleSpace();
            if (_showAbout)
            {
                GUILayout.Label("100% local-first: zero telemetry or external data uploads. Written with the assistance of Artificial Intelligence (Google Gemini). Support: https://ko-fi.com/mrdiealotza");
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(_showAbout ? "Hide About" : "About / Privacy", GUILayout.Width(110f)))
            {
                _showAbout = !_showAbout;
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Close", GUILayout.Width(70f)))
            {
                Close();
            }
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
        }
    }
}
