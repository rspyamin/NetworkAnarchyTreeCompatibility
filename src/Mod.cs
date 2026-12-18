using System;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.Plugins;
using CitiesHarmony.API;
using HarmonyLib;
using ICities;
using UnityEngine;

namespace NetworkAnarchyTreeCompatibility
{
    public sealed class Mod : IUserMod
    {
        private const string HarmonyId = "local.networkanarchy.treecompatibility";
        private static Harmony harmony;
        private static bool enabled;

        public string Name { get { return "Network Anarchy Tree Compatibility 1.0"; } }
        public string Description { get { return "Preserves road-overlapped trees using Tree Control's visibility checks."; } }

        public void OnEnabled()
        {
            enabled = true;
            HarmonyHelper.DoOnHarmonyReady(delegate
            {
                if (!enabled || harmony != null) return;
                try
                {
                    TreeChecks.Bind();
                    harmony = new Harmony(HarmonyId);
                    harmony.PatchAll(typeof(Mod).Assembly);
                    Debug.Log("[NA Tree Compatibility] Applied for Network Anarchy 3.2.6 / Tree Control 1.0.1.");
                }
                catch (Exception error)
                {
                    if (harmony != null) harmony.UnpatchAll(HarmonyId);
                    harmony = null;
                    Debug.LogError("[NA Tree Compatibility] Not applied: " + error);
                }
            });
        }

        public void OnDisabled()
        {
            enabled = false;
            if (harmony != null) harmony.UnpatchAll(HarmonyId);
            harmony = null;
        }
    }

    internal static class TreeChecks
    {
        [ThreadStatic] internal static int Depth;
        internal delegate bool Overlap(uint id, ref TreeInstance tree, bool networks, bool buildings);
        internal static Func<bool> Anarchy;
        internal static Func<uint, bool> IndividualAnarchy;
        internal static Action<uint, bool> SetIndividualAnarchy;
        internal static Overlap NetworkOverlap;
        internal static MethodInfo NetworkPrefix;
        internal static MethodInfo BuildingPrefix;
        internal static MethodInfo ForceOverlap;
        internal static FieldInfo TerrainReady;

        internal static Assembly RequireAssembly(string name, int major, int minor, int build)
        {
            foreach (PluginManager.PluginInfo plugin in PluginManager.instance.GetPluginsInfo())
            {
                if (!plugin.isEnabled) continue;
                foreach (Assembly assembly in plugin.GetAssemblies())
                {
                    AssemblyName identity = assembly.GetName();
                    if (identity.Name != name) continue;
                    Version v = identity.Version;
                    if (v.Major != major || v.Minor != minor || v.Build != build)
                        throw new NotSupportedException(name + " version " + v);
                    return assembly;
                }
            }
            throw new NotSupportedException(name + " must be enabled and loaded.");
        }

        internal static void Bind()
        {
            Assembly na = RequireAssembly("NetworkAnarchy", 3, 2, 6);
            Assembly tc = RequireAssembly("TreeControl", 1, 0, 1);
            NetworkPrefix = AccessTools.Method(na.GetType("NetworkAnarchy.Patches.NM_OverlapQuad", true), "Prefix");
            BuildingPrefix = AccessTools.Method(na.GetType("NetworkAnarchy.Patches.BM_OverlapQuad", true), "Prefix");
            Type manager = tc.GetType("TreeControl.Patches.TreeManagerPatches", true);
            Type instance = tc.GetType("TreeControl.Patches.TreeInstancePatches", true);
            TerrainReady = AccessTools.Field(instance, "s_terrainReady");
            if (TerrainReady == null || TerrainReady.FieldType != typeof(bool)) throw new NotSupportedException("Unexpected Tree Control readiness field.");
            Anarchy = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), AccessTools.PropertyGetter(manager, "AnarchyEnabled"));
            IndividualAnarchy = (Func<uint, bool>)Delegate.CreateDelegate(typeof(Func<uint, bool>), AccessTools.Method(instance, "GetAnarchyFlag"));
            SetIndividualAnarchy = (Action<uint, bool>)Delegate.CreateDelegate(typeof(Action<uint, bool>), AccessTools.Method(instance, "SetAnarchyFlag"));
            MethodInfo overlap = AccessTools.Method(instance, "CheckOverlap", new Type[] { typeof(uint), typeof(TreeInstance).MakeByRefType(), typeof(bool), typeof(bool) });
            NetworkOverlap = (Overlap)Delegate.CreateDelegate(typeof(Overlap), overlap);
            ForceOverlap = overlap;
            ValidatePrefix(NetworkPrefix);
            ValidatePrefix(BuildingPrefix);
        }

        private static void ValidatePrefix(MethodInfo method)
        {
            if (method == null || !method.IsStatic || method.ReturnType != typeof(bool) ||
                method.GetParameters().Length != 1 || method.GetParameters()[0].ParameterType != typeof(bool).MakeByRefType())
                throw new NotSupportedException("Unexpected Network Anarchy collision prefix signature.");
        }
    }

    // Tree Control's CalculateTree prefix otherwise skips trees with saved anarchy flags.
    // Only revoke a flag when the road tool is active, global tree anarchy is off,
    // and Tree Control confirms an actual network overlap. Building-only and Move It
    // updates retain their individual flags.
    [HarmonyPatch(typeof(TreeInstance), "CalculateTree")]
    internal static class CalculateTreeScope
    {
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        private static void Prefix(ref TreeInstance __instance, uint treeID, out int __state)
        {
            __state = TreeChecks.Depth;
            TreeChecks.Depth = __state + 1;
            if ((__instance.m_flags & (ushort)(TreeInstance.Flags.Created | TreeInstance.Flags.Deleted)) != (ushort)TreeInstance.Flags.Created) return;
            if (TreeChecks.Anarchy() || !(Singleton<ToolController>.instance.CurrentTool is NetTool)) return;
            if (!(bool)TreeChecks.TerrainReady.GetValue(null)) return;
            if (!CollisionPolicy.RecheckTree(false, true, TreeChecks.IndividualAnarchy(treeID))) return;
            if (TreeChecks.NetworkOverlap(treeID, ref __instance, true, false))
                TreeChecks.SetIndividualAnarchy(treeID, false);
        }

        [HarmonyFinalizer]
        private static void Finalizer(int __state) { TreeChecks.Depth = __state; }
    }

    // Terrain updates can invoke the game's CheckOverlap without CalculateTree.
    [HarmonyPatch(typeof(TreeInstance), "AfterTerrainUpdated")]
    internal static class TerrainTreeScope
    {
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        private static void Prefix(out int __state) { __state = TreeChecks.Depth; TreeChecks.Depth = __state + 1; }
        [HarmonyFinalizer]
        private static void Finalizer(int __state) { TreeChecks.Depth = __state; }
    }

    // Tree Control's load-time Hide/Unhide/Delete actions use this separate query.
    // Preserve its chosen action, but supply real geometry even with NA collision off.
    [HarmonyPatch]
    internal static class LoadingTreeScope
    {
        private static MethodBase TargetMethod() { return TreeChecks.ForceOverlap; }
        [HarmonyPrefix, HarmonyPriority(Priority.First)]
        private static void Prefix(out int __state) { __state = TreeChecks.Depth; TreeChecks.Depth = __state + 1; }
        [HarmonyFinalizer]
        private static void Finalizer(int __state) { TreeChecks.Depth = __state; }
    }

    // Patching NA's tiny prefix methods leaves the game's overlap method and all
    // other mods' patches in place. Outside a tree update NA behaves identically.
    [HarmonyPatch]
    internal static class NetworkCollision
    {
        private static MethodBase TargetMethod() { return TreeChecks.NetworkPrefix; }
        [HarmonyPrefix]
        private static bool Prefix(ref bool __result)
        {
            if (!CollisionPolicy.RunOverlap(false, TreeChecks.Depth)) return true;
            __result = true;
            return false;
        }
    }

    [HarmonyPatch]
    internal static class BuildingCollision
    {
        private static MethodBase TargetMethod() { return TreeChecks.BuildingPrefix; }
        [HarmonyPrefix]
        private static bool Prefix(ref bool __result)
        {
            if (!CollisionPolicy.RunOverlap(false, TreeChecks.Depth)) return true;
            __result = true;
            return false;
        }
    }
}
