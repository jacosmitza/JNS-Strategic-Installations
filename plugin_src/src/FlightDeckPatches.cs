// Author: Jaco Smit & Google Gemini
// Date: 2026-12-17

using System;
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace JNS.AirfieldOps
{
    /// <summary>
    /// Harmony patches targeting Sea Power's FlightDeck and takeoff state machines
    /// (verified against Seapower-Scripts.dll v0.9.x) to eliminate the hardcoded
    /// 5.0-second runway brake hold and launch-delay stalls on land airbases.
    /// </summary>
    internal static class FlightDeckPatches
    {
        private static readonly BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private static Type _landUnitType;
        private static PropertyInfo _missionElapsedProp;

        private static FieldInfo _baseObjectField;
        private static FieldInfo _objectIniNameField;
        private static FieldInfo _fdLaunchDelayField;
        private static FieldInfo _fdLastLaunchTimeField;
        private static FieldInfo _fdTaxiSpeedModField;
        private static FieldInfo _fdLaunchPointsField;

        private static FieldInfo _lpHasCatapultField;
        private static FieldInfo _lpTakeoffTimeField;

        private static FieldInfo _taxiTaskField;
        private static FieldInfo _taskFlightDeckField;
        private static FieldInfo _taskStartTimeField;

        private static FieldInfo _ptoLaunchPointField;
        private static FieldInfo _ptoSetTakeOffStartTimeField;

        private static FieldInfo _stolTaskField;
        private static FieldInfo _vtolTaskField;
        private static FieldInfo _vtolStartTimeField;
        private static FieldInfo _vtolIgnoreLaunchDelayField;

        private static readonly ConditionalWeakTable<object, object> _flightDeckByObject = new ConditionalWeakTable<object, object>();

        public static object TryGetFlightDeck(object obj)
        {
            if (obj == null)
            {
                return null;
            }
            object fd;
            return _flightDeckByObject.TryGetValue(obj, out fd) ? fd : null;
        }

        public static int Apply(Harmony harmony, FileLogger log)
        {
            int patched = 0;

            Type gameTimeType = AccessTools.TypeByName("SeaPower.GameTime");
            Type baseSystemType = AccessTools.TypeByName("SeaPower.BaseSystem");
            Type objectBaseType = AccessTools.TypeByName("SeaPower.ObjectBase");
            Type flightDeckType = AccessTools.TypeByName("SeaPower.FlightDeck");
            Type launchPointType = AccessTools.TypeByName("SeaPower.LaunchPoint");
            Type taxiType = AccessTools.TypeByName("SeaPower.Taxi");
            Type taskType = AccessTools.TypeByName("SeaPower.FlightDeckTask");
            Type planeTakeOffType = AccessTools.TypeByName("SeaPower.PlaneTakeOff");
            Type stolTakeOffType = AccessTools.TypeByName("SeaPower.STOLTakeOff");
            Type vtolTakeOffType = AccessTools.TypeByName("SeaPower.VTOLTakeOff");

            _landUnitType = AccessTools.TypeByName("SeaPower.LandUnit");

            if (gameTimeType == null || flightDeckType == null || planeTakeOffType == null)
            {
                log.Warn("Core SeaPower FlightDeck types were not found; skipping Harmony patches.");
                return 0;
            }

            _missionElapsedProp = gameTimeType.GetProperty("missionElapsedTime", AnyStatic);
            _baseObjectField = baseSystemType != null ? baseSystemType.GetField("_baseObject", AnyInstance) : null;
            _objectIniNameField = objectBaseType != null ? objectBaseType.GetField("_objectIniName", AnyInstance) : null;

            _fdLaunchDelayField = flightDeckType.GetField("_launchDelay", AnyInstance);
            _fdLastLaunchTimeField = flightDeckType.GetField("_lastLaunchTime", AnyInstance);
            _fdTaxiSpeedModField = flightDeckType.GetField("_taxiSpeedModifier", AnyInstance);
            _fdLaunchPointsField = flightDeckType.GetField("_launchPoints", AnyInstance);

            _lpHasCatapultField = launchPointType != null ? launchPointType.GetField("_hasCatapult", AnyInstance) : null;
            _lpTakeoffTimeField = launchPointType != null ? launchPointType.GetField("_takeoffTime", AnyInstance) : null;

            _taxiTaskField = taxiType != null ? taxiType.GetField("_flightDeckTask", AnyInstance) : null;
            _taskFlightDeckField = taskType != null ? taskType.GetField("_flightDeck", AnyInstance) : null;
            _taskStartTimeField = taskType != null ? taskType.GetField("_startTime", AnyInstance) : null;

            _ptoLaunchPointField = planeTakeOffType.GetField("_launchPoint", AnyInstance);
            _ptoSetTakeOffStartTimeField = planeTakeOffType.GetField("_setTakeOffStartTime", AnyInstance);

            _stolTaskField = stolTakeOffType != null ? stolTakeOffType.GetField("_flightDeckTask", AnyInstance) : null;
            _vtolTaskField = vtolTakeOffType != null ? vtolTakeOffType.GetField("_flightDeckTask", AnyInstance) : null;
            _vtolStartTimeField = vtolTakeOffType != null ? vtolTakeOffType.GetField("_startTime", AnyInstance) : null;
            _vtolIgnoreLaunchDelayField = vtolTakeOffType != null ? vtolTakeOffType.GetField("_ignoreLaunchDelay", AnyInstance) : null;

            MethodInfo fdLoad = AccessTools.Method(flightDeckType, "LoadFromInI");
            if (fdLoad != null)
            {
                harmony.Patch(fdLoad, postfix: new HarmonyMethod(typeof(FlightDeckPatches), "FlightDeck_LoadFromInI_Postfix"));
                patched++;
            }

            MethodInfo ptoEnter = AccessTools.Method(planeTakeOffType, "onEnter");
            if (ptoEnter != null)
            {
                harmony.Patch(ptoEnter, postfix: new HarmonyMethod(typeof(FlightDeckPatches), "PlaneTakeOff_onEnter_Postfix"));
                patched++;
            }

            MethodInfo ptoUpdate = AccessTools.Method(planeTakeOffType, "onFixedUpdate");
            if (ptoUpdate != null)
            {
                harmony.Patch(ptoUpdate, prefix: new HarmonyMethod(typeof(FlightDeckPatches), "PlaneTakeOff_onFixedUpdate_Prefix"));
                patched++;
            }

            if (stolTakeOffType != null)
            {
                MethodInfo stolEnter = AccessTools.Method(stolTakeOffType, "onEnter");
                if (stolEnter != null)
                {
                    harmony.Patch(stolEnter, postfix: new HarmonyMethod(typeof(FlightDeckPatches), "STOLTakeOff_onEnter_Postfix"));
                    patched++;
                }
            }

            if (vtolTakeOffType != null)
            {
                MethodInfo vtolEnter = AccessTools.Method(vtolTakeOffType, "onEnter");
                if (vtolEnter != null)
                {
                    harmony.Patch(vtolEnter, postfix: new HarmonyMethod(typeof(FlightDeckPatches), "VTOLTakeOff_onEnter_Postfix"));
                    patched++;
                }
            }

            return patched;
        }

        private static double GetMissionTime()
        {
            if (_missionElapsedProp == null)
            {
                return 0.0;
            }
            object val = _missionElapsedProp.GetValue(null, null);
            return val is double ? (double)val : 0.0;
        }

        private static bool ShouldAffectFlightDeck(object flightDeck)
        {
            if (!Plugin.Enabled.Value || flightDeck == null || _baseObjectField == null)
            {
                return false;
            }

            object baseObj = _baseObjectField.GetValue(flightDeck);
            if (baseObj == null)
            {
                return false;
            }

            bool isLand = _landUnitType != null && _landUnitType.IsInstanceOfType(baseObj);
            if (!isLand && !Plugin.ApplyToCarriers.Value)
            {
                return false;
            }

            if (isLand && Plugin.OnlyJnsAirfields.Value && _objectIniNameField != null)
            {
                string iniName = _objectIniNameField.GetValue(baseObj) as string;
                if (string.IsNullOrEmpty(iniName) ||
                    !iniName.StartsWith("jns_", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsCatapultLaunch(object launchPoint)
        {
            if (launchPoint == null || _lpHasCatapultField == null)
            {
                return false;
            }
            object val = _lpHasCatapultField.GetValue(launchPoint);
            return val is bool && (bool)val;
        }

        private static void ClearLaunchTimers(object flightDeck, object task, double now)
        {
            if (_taskStartTimeField != null && task != null)
            {
                _taskStartTimeField.SetValue(task, now - 600.0);
            }

            float minInterval = Math.Max(0f, Plugin.MinLaunchIntervalSeconds.Value);
            if (_fdLaunchDelayField != null && flightDeck != null)
            {
                _fdLaunchDelayField.SetValue(flightDeck, minInterval);
            }

            if (minInterval <= 0.001f && _fdLastLaunchTimeField != null && flightDeck != null)
            {
                _fdLastLaunchTimeField.SetValue(flightDeck, now - 600.0);
            }
        }

        public static void FlightDeck_LoadFromInI_Postfix(object __instance)
        {
            try
            {
                if (__instance != null && _baseObjectField != null)
                {
                    object owner = _baseObjectField.GetValue(__instance);
                    if (owner != null)
                    {
                        _flightDeckByObject.Remove(owner);
                        _flightDeckByObject.Add(owner, __instance);
                    }
                }

                if (!ShouldAffectFlightDeck(__instance))
                {
                    return;
                }

                float minInterval = Math.Max(0f, Plugin.MinLaunchIntervalSeconds.Value);
                if (_fdLaunchDelayField != null)
                {
                    _fdLaunchDelayField.SetValue(__instance, minInterval);
                }

                float taxiMult = Plugin.TaxiSpeedMultiplier.Value;
                if (_fdTaxiSpeedModField != null && taxiMult > 0.1f && Math.Abs(taxiMult - 1.0f) > 0.01f)
                {
                    object cur = _fdTaxiSpeedModField.GetValue(__instance);
                    float curVal = cur is float && (float)cur > 0.01f ? (float)cur : 1.0f;
                    _fdTaxiSpeedModField.SetValue(__instance, curVal * taxiMult);
                }

                if (Plugin.SkipRunwayHoldDelay.Value && _fdLaunchPointsField != null && _lpTakeoffTimeField != null)
                {
                    IEnumerable points = _fdLaunchPointsField.GetValue(__instance) as IEnumerable;
                    if (points != null)
                    {
                        foreach (object lp in points)
                        {
                            if (lp != null && !IsCatapultLaunch(lp))
                            {
                                _lpTakeoffTimeField.SetValue(lp, 0f);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Error("Error in FlightDeck_LoadFromInI_Postfix", ex);
            }
        }

        public static void PlaneTakeOff_onEnter_Postfix(object __instance)
        {
            try
            {
                if (!Plugin.SkipRunwayHoldDelay.Value || __instance == null || _taxiTaskField == null || _taskFlightDeckField == null)
                {
                    return;
                }

                object task = _taxiTaskField.GetValue(__instance);
                object fd = task != null ? _taskFlightDeckField.GetValue(task) : null;
                if (!ShouldAffectFlightDeck(fd))
                {
                    return;
                }

                object lp = _ptoLaunchPointField != null ? _ptoLaunchPointField.GetValue(__instance) : null;
                if (IsCatapultLaunch(lp))
                {
                    return;
                }

                double now = GetMissionTime();
                ClearLaunchTimers(fd, task, now);

                // Bypass the hardcoded 5.0-second post-SetTakeoffPower brake hold in PlaneTakeOff.onFixedUpdate.
                if (_ptoSetTakeOffStartTimeField != null)
                {
                    _ptoSetTakeOffStartTimeField.SetValue(__instance, now >= 5.001 ? now - 10.0 : -10.0);
                }
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Error("Error in PlaneTakeOff_onEnter_Postfix", ex);
            }
        }

        public static void PlaneTakeOff_onFixedUpdate_Prefix(object __instance)
        {
            try
            {
                if (!Plugin.SkipRunwayHoldDelay.Value || __instance == null || _taxiTaskField == null || _taskFlightDeckField == null)
                {
                    return;
                }

                object task = _taxiTaskField.GetValue(__instance);
                object fd = task != null ? _taskFlightDeckField.GetValue(task) : null;
                if (!ShouldAffectFlightDeck(fd))
                {
                    return;
                }

                object lp = _ptoLaunchPointField != null ? _ptoLaunchPointField.GetValue(__instance) : null;
                if (IsCatapultLaunch(lp))
                {
                    return;
                }

                double now = GetMissionTime();
                if (_ptoSetTakeOffStartTimeField != null)
                {
                    object curObj = _ptoSetTakeOffStartTimeField.GetValue(__instance);
                    double cur = curObj is double ? (double)curObj : 0.0;
                    if (cur == 0.0 || (now - cur) < 5.0)
                    {
                        _ptoSetTakeOffStartTimeField.SetValue(__instance, now >= 5.001 ? now - 10.0 : -10.0);
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Error("Error in PlaneTakeOff_onFixedUpdate_Prefix", ex);
            }
        }

        public static void STOLTakeOff_onEnter_Postfix(object __instance)
        {
            try
            {
                if (!Plugin.SkipRunwayHoldDelay.Value || __instance == null || _stolTaskField == null || _taskFlightDeckField == null)
                {
                    return;
                }

                object task = _stolTaskField.GetValue(__instance);
                object fd = task != null ? _taskFlightDeckField.GetValue(task) : null;
                if (!ShouldAffectFlightDeck(fd))
                {
                    return;
                }

                ClearLaunchTimers(fd, task, GetMissionTime());
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Error("Error in STOLTakeOff_onEnter_Postfix", ex);
            }
        }

        public static void VTOLTakeOff_onEnter_Postfix(object __instance)
        {
            try
            {
                if (!Plugin.SkipRunwayHoldDelay.Value || __instance == null || _vtolTaskField == null || _taskFlightDeckField == null)
                {
                    return;
                }

                object task = _vtolTaskField.GetValue(__instance);
                object fd = task != null ? _taskFlightDeckField.GetValue(task) : null;
                if (!ShouldAffectFlightDeck(fd))
                {
                    return;
                }

                double now = GetMissionTime();
                ClearLaunchTimers(fd, task, now);

                if (_vtolIgnoreLaunchDelayField != null)
                {
                    _vtolIgnoreLaunchDelayField.SetValue(__instance, true);
                }
                if (_vtolStartTimeField != null)
                {
                    _vtolStartTimeField.SetValue(__instance, now - 600.0);
                }
            }
            catch (Exception ex)
            {
                Plugin.FileLog.Error("Error in VTOLTakeOff_onEnter_Postfix", ex);
            }
        }
    }
}
