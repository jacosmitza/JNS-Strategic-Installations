// Author: Jaco Smit & Google Gemini
// Date: 2026-12-17

using System;
using System.Collections;
using System.Reflection;
using System.Windows.Input;
using HarmonyLib;

namespace JNS.AirfieldOps
{
    /// <summary>
    /// Minimal ICommand implementation for Sea Power's native ContextMenuItem.
    /// </summary>
    internal sealed class ActionCommand : ICommand
    {
        private readonly Action _execute;

        public ActionCommand(Action execute)
        {
            _execute = execute;
        }

        public event EventHandler CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object parameter)
        {
            return _execute != null;
        }

        public void Execute(object parameter)
        {
            if (_execute != null)
            {
                _execute();
            }
        }
    }

    /// <summary>
    /// Injects a "JNS Airfield Ops" submenu into Sea Power's native right-click context menu
    /// on both 3D/unit panels (ObjectBaseViewModel) and 2D tactical map icons (MapUnitViewModel).
    /// </summary>
    internal static class ContextMenuPatches
    {
        private static readonly BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static Type _landUnitType;
        private static Type _contextMenuItemType;
        private static ConstructorInfo _cmiCtor11;
        private static PropertyInfo _cmiLabelProp;
        private static PropertyInfo _cmiToolTipProp;
        private static PropertyInfo _cmiItemsProp;
        private static PropertyInfo _cmiCommandProp;

        private static FieldInfo _obvmObjectBaseField;
        private static PropertyInfo _obvmFlightDeckProp;
        private static FieldInfo _fdvmFlightDeckField;
        private static FieldInfo _muvmDisplayedObjectField;
        private static FieldInfo _luAutoFlattenField;
        private static FieldInfo _luMaskVegetationField;
        private static FieldInfo _objectIniNameField;
        private static FieldInfo _objectSectionNameField;

        private static MethodInfo _afSetObjectMethod;
        private static MethodInfo _dmFlattenMethod;

        public static int Apply(Harmony harmony, FileLogger log)
        {
            int patched = 0;

            _landUnitType = AccessTools.TypeByName("SeaPower.LandUnit");
            _contextMenuItemType = AccessTools.TypeByName("SeapowerUI.ViewModels.ContextMenuItem");
            Type obvmType = AccessTools.TypeByName("SeapowerUI.ViewModels.ObjectBaseViewModel");
            Type fdvmType = AccessTools.TypeByName("SeapowerUI.ViewModels.FlightDeckViewModel");
            Type muvmType = AccessTools.TypeByName("SeapowerUI.MapUnitViewModel");
            Type obType = AccessTools.TypeByName("SeaPower.ObjectBase");
            Type afType = AccessTools.TypeByName("SeaPower.AutoFlattener");
            Type dmType = AccessTools.TypeByName("SeaPower.DM");

            if (_contextMenuItemType == null)
            {
                log.Warn("ContextMenuPatches: ContextMenuItem type not found; context menu disabled.");
                return 0;
            }

            foreach (ConstructorInfo c in _contextMenuItemType.GetConstructors(AnyInstance))
            {
                if (c.GetParameters().Length == 11)
                {
                    _cmiCtor11 = c;
                    break;
                }
            }
            _cmiLabelProp = _contextMenuItemType.GetProperty("Label", AnyInstance);
            _cmiToolTipProp = _contextMenuItemType.GetProperty("ToolTip", AnyInstance);
            _cmiItemsProp = _contextMenuItemType.GetProperty("Items", AnyInstance);
            _cmiCommandProp = _contextMenuItemType.GetProperty("Command", AnyInstance);

            if (obvmType != null)
            {
                _obvmObjectBaseField = obvmType.GetField("_objectBase", AnyInstance);
                _obvmFlightDeckProp = obvmType.GetProperty("ObjectFlightDeck", AnyInstance);
            }
            if (fdvmType != null)
            {
                _fdvmFlightDeckField = fdvmType.GetField("_flightDeck", AnyInstance);
            }
            if (muvmType != null)
            {
                _muvmDisplayedObjectField = muvmType.GetField("_displayedObject", AnyInstance);
            }
            if (_landUnitType != null)
            {
                _luAutoFlattenField = _landUnitType.GetField("_performAutoFlatten", AnyInstance);
                _luMaskVegetationField = _landUnitType.GetField("_maskVegetation", AnyInstance);
            }
            if (obType != null)
            {
                _objectIniNameField = obType.GetField("_objectIniName", AnyInstance);
                _objectSectionNameField = obType.GetField("_sectionName", AnyInstance);
            }
            if (afType != null)
            {
                _afSetObjectMethod = afType.GetMethod("SetObject", AnyStatic);
            }
            if (dmType != null)
            {
                _dmFlattenMethod = dmType.GetMethod("FlattenAndRedrawTerrain", AnyStatic);
            }

            if (obvmType != null)
            {
                MethodInfo m = AccessTools.Method(obvmType, "GetContextMenuItems");
                if (m != null)
                {
                    harmony.Patch(m, postfix: new HarmonyMethod(typeof(ContextMenuPatches), "ObjectBaseVM_GetContextMenuItems_Postfix"));
                    patched++;
                }
            }

            if (muvmType != null)
            {
                MethodInfo m = AccessTools.Method(muvmType, "GetContextMenuItems");
                if (m != null)
                {
                    harmony.Patch(m, postfix: new HarmonyMethod(typeof(ContextMenuPatches), "MapUnitVM_GetContextMenuItems_Postfix"));
                    patched++;
                }
            }

            return patched;
        }

        public static void ObjectBaseVM_GetContextMenuItems_Postfix(object __instance, object __result)
        {
            try
            {
                if (__instance == null || __result == null || _obvmObjectBaseField == null)
                {
                    return;
                }

                object obj = _obvmObjectBaseField.GetValue(__instance);
                object fd = null;
                if (_obvmFlightDeckProp != null && _fdvmFlightDeckField != null)
                {
                    object fdvm = _obvmFlightDeckProp.GetValue(__instance, null);
                    if (fdvm != null)
                    {
                        fd = _fdvmFlightDeckField.GetValue(fdvm);
                    }
                }
                if (fd == null)
                {
                    fd = FlightDeckPatches.TryGetFlightDeck(obj);
                }

                AppendJnsItems(__result, obj, fd);
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Error("ObjectBaseVM_GetContextMenuItems_Postfix error", ex);
            }
        }

        public static void MapUnitVM_GetContextMenuItems_Postfix(object __instance, object __result)
        {
            try
            {
                if (__instance == null || __result == null || _muvmDisplayedObjectField == null)
                {
                    return;
                }

                object obj = _muvmDisplayedObjectField.GetValue(__instance);
                object fd = FlightDeckPatches.TryGetFlightDeck(obj);
                AppendJnsItems(__result, obj, fd);
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Error("MapUnitVM_GetContextMenuItems_Postfix error", ex);
            }
        }

        private static bool ShouldShowForObject(object obj, object fd)
        {
            if (obj == null || fd == null || !Plugin.ContextMenuEnabled.Value)
            {
                return false;
            }

            bool isLand = _landUnitType != null && _landUnitType.IsInstanceOfType(obj);
            if (!isLand && !Plugin.ApplyToCarriers.Value)
            {
                return false;
            }

            if (isLand && Plugin.OnlyJnsAirfields.Value && _objectIniNameField != null)
            {
                string ini = _objectIniNameField.GetValue(obj) as string;
                if (string.IsNullOrEmpty(ini) || !ini.StartsWith("jns_", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        private static string GetDisplayLabel(object obj)
        {
            if (obj == null)
            {
                return "Airbase";
            }
            if (_objectSectionNameField != null)
            {
                string sec = _objectSectionNameField.GetValue(obj) as string;
                if (!string.IsNullOrEmpty(sec))
                {
                    return sec;
                }
            }
            if (_objectIniNameField != null)
            {
                string ini = _objectIniNameField.GetValue(obj) as string;
                if (!string.IsNullOrEmpty(ini))
                {
                    return ini;
                }
            }
            return "Airbase";
        }

        private static void AppendJnsItems(object resultCollection, object obj, object fd)
        {
            if (!ShouldShowForObject(obj, fd))
            {
                return;
            }

            IList list = resultCollection as IList;
            if (list == null)
            {
                return;
            }

            // Avoid duplicating if GetContextMenuItems is called on a cached collection.
            for (int i = 0; i < list.Count; i++)
            {
                object existing = list[i];
                if (existing != null && _cmiLabelProp != null)
                {
                    string lbl = _cmiLabelProp.GetValue(existing, null) as string;
                    if (lbl != null && lbl.StartsWith("JNS:", StringComparison.Ordinal))
                    {
                        return;
                    }
                }
            }

            string baseName = GetDisplayLabel(obj);
            bool isLand = _landUnitType != null && _landUnitType.IsInstanceOfType(obj);

            // Build child collection matching resultCollection's TrulyObservableCollection<ContextMenuItem> type.
            IList subItems = Activator.CreateInstance(resultCollection.GetType()) as IList;

            object addItem = CreateMenuItem(
                "Add Aircraft...",
                "Open JNS Flight Deck Spawner for " + baseName,
                null,
                new ActionCommand(delegate { AircraftSpawnerUI.Open(obj, fd, baseName); }));

            object flattenItem = isLand
                ? CreateMenuItem(
                    "Flatten & Redraw Terrain",
                    "Flatten terrain and mask vegetation under " + baseName,
                    null,
                    new ActionCommand(delegate { FlattenTerrainFor(obj, baseName); }))
                : null;

            string mapLabel = StrategicMapLayer.IsVisible
                ? "Hide Strategic Map Layer"
                : "Show Strategic Map Layer";
            object mapItem = CreateMenuItem(
                mapLabel,
                "Toggle JNS Strategic Installations markers on the map",
                null,
                new ActionCommand(delegate { StrategicMapLayer.Toggle(); }));

            if (subItems != null)
            {
                if (addItem != null) subItems.Add(addItem);
                if (flattenItem != null) subItems.Add(flattenItem);
                if (mapItem != null) subItems.Add(mapItem);

                object parent = CreateMenuItem("JNS: Airfield Ops", "JNS Strategic Installations tools", subItems, null);
                if (parent != null)
                {
                    list.Add(parent);
                    return;
                }
            }

            // Fallback: append flat items if submenu creation fails.
            if (addItem != null) list.Add(addItem);
            if (flattenItem != null) list.Add(flattenItem);
            if (mapItem != null) list.Add(mapItem);
        }

        private static object CreateMenuItem(string label, string toolTip, object subItems, ICommand command)
        {
            if (_cmiCtor11 != null)
            {
                return _cmiCtor11.Invoke(new object[]
                {
                    label, toolTip, subItems, command, null, null, null, null, null, null, null
                });
            }

            object item = Activator.CreateInstance(_contextMenuItemType);
            if (_cmiLabelProp != null) _cmiLabelProp.SetValue(item, label, null);
            if (_cmiToolTipProp != null) _cmiToolTipProp.SetValue(item, toolTip, null);
            if (_cmiItemsProp != null && subItems != null) _cmiItemsProp.SetValue(item, subItems, null);
            if (_cmiCommandProp != null && command != null) _cmiCommandProp.SetValue(item, command, null);
            return item;
        }

        public static void FlattenTerrainFor(object obj, string baseName)
        {
            try
            {
                if (obj == null)
                {
                    return;
                }
                if (_luAutoFlattenField != null && _landUnitType != null && _landUnitType.IsInstanceOfType(obj))
                {
                    _luAutoFlattenField.SetValue(obj, true);
                }
                if (_luMaskVegetationField != null && _landUnitType != null && _landUnitType.IsInstanceOfType(obj))
                {
                    _luMaskVegetationField.SetValue(obj, true);
                }

                if (_afSetObjectMethod != null && _dmFlattenMethod != null)
                {
                    _afSetObjectMethod.Invoke(null, new object[] { obj });
                    _dmFlattenMethod.Invoke(null, null);
                    Plugin.FileLog.Info("FlattenTerrainFor completed for: " + baseName);
                }
                else
                {
                    Plugin.FileLog.Warn("AutoFlattener.SetObject or DM.FlattenAndRedrawTerrain not resolved.");
                }
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Error("FlattenTerrainFor error for " + baseName, ex);
            }
        }
    }
}
