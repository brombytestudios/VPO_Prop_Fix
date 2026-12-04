// VPO Prop Fix: verhindert die NullReferenceException in ValheimPerformanceOptimizations (VPO 2.3.0)
// VPOBatchedPrefab.FallbackToUnityRendering, die beim Bau der PoV-Schatzkarten-Requisiten auftritt.
//
// Ursache:
// - VPO haengt an Vanilla-Prefabs die Komponente VPOBatchedPrefab mit zwei oeffentlichen, also mitkopierten Listen:
//   instances (IndirectInstance-MonoBehaviours) und toggledRenderers (MeshRenderer).
// - Path of Valheiman baut Requisiten aus Kopien solcher Prefabs (PassiveTree.Encounters.PropSet.Place/Walk,
//   Decor.Strip). Dabei entfernt PoV per DestroyImmediate MonoBehaviours, Renderer und LODGroups. Die Listen der
//   mitkopierten VPOBatchedPrefab zeigen danach auf zerstoerte Objekte.
// - Beim SetActive(true) laeuft VPOBatchedPrefab.Awake -> Track -> UpdateRenderingPath -> FallbackToUnityRendering.
//   Die Schleife ueber die Listen bricht am ersten zerstoerten Eintrag mit der NullReferenceException ab.
//   pathApplied/fallback sind dann schon gesetzt, die restlichen Renderer werden nie wieder eingeschaltet.
//
// Fix: Ein Prefix auf FallbackToUnityRendering und ResumeIndirectRendering entfernt zerstoerte Eintraege aus beiden
// Listen, bevor VPO sie durchlaeuft. Er greift nur, wenn VPO den Weg tatsaechlich wechselt (dieselbe Bedingung wie
// VPOs eigene Frueh-Rueckkehr), und kopiert die Liste nur, wenn wirklich ein Eintrag fehlt. VPO selbst bleibt
// unveraendert.
// Nur fuer Spieler (der Server zeichnet nichts). Ohne VPO tut das Plugin nichts.
// Gebaut mit csc (.NET Framework 4, C# 5): Tools\VpoPropFix\Build-VpoPropFix.ps1
using System;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace Senfdeckel.VpoPropFix
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(VpoGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public class VpoPropFixPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "senfdeckel.vpopropfix";
        public const string PluginName = "VPO Prop Fix";
        public const string PluginVersion = "1.0.0";
        const string VpoGuid = "dev.ontrigger.vpo";
        const string BatchedType = "ValheimPerformanceOptimizations.Patches.IndirectRendering.VPOBatchedPrefab";

        static ManualLogSource log;
        static FieldInfo fInstances, fToggled, fPathApplied, fFallback;
        static int cleaned;
        static bool warned;

        void Awake()
        {
            log = Logger;
            Type t = AccessTools.TypeByName(BatchedType);
            if (t == null)
            {
                Logger.LogInfo("VPO ist nicht geladen, nichts zu tun.");
                return;
            }
            fInstances = AccessTools.Field(t, "instances");
            fToggled = AccessTools.Field(t, "toggledRenderers");
            fPathApplied = AccessTools.Field(t, "pathApplied");
            fFallback = AccessTools.Field(t, "fallback");
            MethodInfo mFallback = AccessTools.Method(t, "FallbackToUnityRendering");
            MethodInfo mResume = AccessTools.Method(t, "ResumeIndirectRendering");
            string missing = "";
            if (!IsObjectArray(fInstances)) missing += " instances";
            if (!IsObjectArray(fToggled)) missing += " toggledRenderers";
            if (fPathApplied == null || fPathApplied.FieldType != typeof(bool)) missing += " pathApplied";
            if (fFallback == null || fFallback.FieldType != typeof(bool)) missing += " fallback";
            if (mFallback == null) missing += " FallbackToUnityRendering";
            if (mResume == null) missing += " ResumeIndirectRendering";
            if (missing.Length > 0)
            {
                Logger.LogWarning("VPO hat sich geaendert, es fehlt:" + missing + ". Fix nicht aktiv.");
                return;
            }
            var harmony = new Harmony(PluginGuid);
            harmony.Patch(mFallback, new HarmonyMethod(typeof(VpoPropFixPlugin), "FallbackPrefix"));
            harmony.Patch(mResume, new HarmonyMethod(typeof(VpoPropFixPlugin), "ResumePrefix"));
            Logger.LogInfo("Aktiv: VPO ueberspringt zerstoerte Renderer in Requisiten (Fallback und Resume abgesichert).");
        }

        static bool IsObjectArray(FieldInfo f)
        {
            return f != null && f.FieldType.IsArray && typeof(UnityEngine.Object).IsAssignableFrom(f.FieldType.GetElementType());
        }

        // VPO kehrt in FallbackToUnityRendering sofort zurueck, wenn pathApplied && fallback.
        static void FallbackPrefix(object __instance)
        {
            if (Applied(__instance, true)) return;
            CleanBoth(__instance);
        }

        // VPO kehrt in ResumeIndirectRendering sofort zurueck, wenn pathApplied && !fallback.
        static void ResumePrefix(object __instance)
        {
            if (Applied(__instance, false)) return;
            CleanBoth(__instance);
        }

        static bool Applied(object inst, bool wantFallback)
        {
            try { return (bool)fPathApplied.GetValue(inst) && (bool)fFallback.GetValue(inst) == wantFallback; }
            catch (Exception) { return false; }
        }

        static void CleanBoth(object inst)
        {
            try
            {
                int removed = Clean(inst, fInstances) + Clean(inst, fToggled);
                if (removed > 0)
                {
                    cleaned++;
                    if (cleaned <= 5)
                    {
                        var c = inst as UnityEngine.Component;
                        log.LogInfo("VPO-Batch " + (c != null ? c.name : "?") + ": " + removed +
                                    " zerstoerte Eintraege entfernt (Fall " + cleaned + (cleaned == 5 ? ", weitere ohne Meldung)." : ")."));
                    }
                }
            }
            catch (Exception e)
            {
                if (!warned)
                {
                    warned = true;
                    log.LogWarning("Fehler beim Aufraeumen eines VPO-Batches: " + e.GetType().Name + ": " + e.Message);
                }
            }
        }

        // Gibt die Zahl der entfernten Eintraege zurueck. Eine fehlende Liste wird durch eine leere ersetzt.
        static int Clean(object inst, FieldInfo f)
        {
            Array a = f.GetValue(inst) as Array;
            Type et = f.FieldType.GetElementType();
            if (a == null)
            {
                f.SetValue(inst, Array.CreateInstance(et, 0));
                return 0;
            }
            int alive = 0;
            for (int i = 0; i < a.Length; i++)
            {
                UnityEngine.Object o = a.GetValue(i) as UnityEngine.Object;
                if (o != null) alive++;
            }
            if (alive == a.Length) return 0;
            Array b = Array.CreateInstance(et, alive);
            int k = 0;
            for (int i = 0; i < a.Length; i++)
            {
                UnityEngine.Object o = a.GetValue(i) as UnityEngine.Object;
                if (o != null) b.SetValue(o, k++);
            }
            f.SetValue(inst, b);
            return a.Length - alive;
        }
    }
}
