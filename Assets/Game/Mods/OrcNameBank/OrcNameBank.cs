using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using DaggerfallWorkshop;
using DaggerfallWorkshop.Game;
using DaggerfallWorkshop.Game.Entity;
using DaggerfallWorkshop.Game.Utility;
using DaggerfallWorkshop.Game.Utility.ModSupport;

namespace OrcNameBank
{
    /// <summary>
    /// Adds an orc name bank. Any NPC whose name bank is Monster1 (NPCFR "NameBank": 8)
    /// gets an orc name. Banks 9 and 10 are left alone.
    /// Name = First + " gro-Clan" (male) / " gra-Clan" (female), or First + " the Title".
    /// Uses DFRandom, so a given NPC keeps the same name every time (DFU seeds it per NPC).
    /// </summary>
    public class OrcNameBankMain : MonoBehaviour
    {
        static Mod mod;

        public static string[] Male, Female, Clans, Titles;

        // Optional setting: also give orc names to everyone using the region's default name bank inside Orsinium.
        public const int OrsiniumRegionIndex = 26;
        public static bool OrsiniumOrcs = false;

        [Invoke(StateManager.StateTypes.Start, 0)]
        public static void Init(InitParams initParams)
        {
            mod = initParams.Mod;
            Male = Load("OrcMale");
            Female = Load("OrcFemale");
            Clans = Load("OrcClans");
            Titles = Load("OrcTitles");
            Debug.LogFormat("[OrcNameBank] Loaded {0} male, {1} female, {2} clan, {3} title entries.",
                Male.Length, Female.Length, Clans.Length, Titles.Length);

            try
            {
                if (mod.HasSettings)
                    OrsiniumOrcs = mod.GetSettings().GetBool("Orsinium", "OrcNamesForOrsiniumCommoners");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[OrcNameBank] Could not read settings, option left off: " + ex.Message);
            }
            Debug.Log("[OrcNameBank] Orsinium commoners option: " + OrsiniumOrcs);

            HarmonyLoader.ApplyPatches();
            mod.IsReady = true;
        }

        static string[] Load(string name)
        {
            TextAsset ta = mod.GetAsset<TextAsset>(name + ".txt");
            if (ta == null) ta = mod.GetAsset<TextAsset>(name);
            if (ta == null)
            {
                Debug.LogError("[OrcNameBank] Missing asset " + name);
                return new string[0];
            }
            var list = new List<string>();
            foreach (string line in ta.text.Split('\n'))
            {
                string t = line.Trim();
                if (t.Length > 0) list.Add(t);
            }
            return list.ToArray();
        }

        static string Pick(string[] a)
        {
            return a[(int)(DFRandom.rand() % (uint)a.Length)];
        }

        public static string MakeName(Genders gender)
        {
            string[] first = (gender == Genders.Female) ? Female : Male;
            string name = Pick(first);
            if (Clans.Length > 0 && (Titles.Length == 0 || DFRandom.rand() % 100 < 75))
                name += (gender == Genders.Female ? " gra-" : " gro-") + Pick(Clans);
            else if (Titles.Length > 0)
                name += " " + Pick(Titles);
            return name;
        }
    }

    public static class NamePatches
    {
        // Harmony prefix for NameHelper.FullName(BankTypes type, Genders gender). Returning false skips the original.
        public static bool FullName_Prefix(NameHelper.BankTypes type, Genders gender, ref string __result)
        {
            bool orcBank = type == NameHelper.BankTypes.Monster1;
            if (!orcBank && OrcNameBankMain.OrsiniumOrcs)
            {
                // Mobile villagers and unmodified static NPCs in Orsinium use the region's default bank.
                var gps = GameManager.Instance.PlayerGPS;
                int region = gps.CurrentRegionIndex;
                orcBank = region == OrcNameBankMain.OrsiniumRegionIndex
                    && region < DaggerfallConnect.Arena2.MapsFile.RegionRaces.Length
                    && (int)type == DaggerfallConnect.Arena2.MapsFile.RegionRaces[region];
            }
            if (!orcBank)
                return true;
            if (OrcNameBankMain.Male == null || OrcNameBankMain.Male.Length == 0 || OrcNameBankMain.Female.Length == 0)
                return true;
            __result = OrcNameBankMain.MakeName(gender);
            return false;
        }
    }

    // Manual Harmony loader (same approach as DynamicPortraits): needs StreamingAssets/Mods/0Harmony.dll
    public static class HarmonyLoader
    {
        const string HarmonyAssemblyPath = "Mods/0Harmony.dll";
        const string HarmonyPatchId = "com.masterroshihehe.orcnamebank";

        public static void ApplyPatches()
        {
            try
            {
                string fullPath = Path.Combine(Application.streamingAssetsPath, HarmonyAssemblyPath);
                if (!File.Exists(fullPath))
                {
                    Debug.LogError("[OrcNameBank] Could not find Harmony DLL at " + fullPath);
                    return;
                }

                Assembly harmonyAssembly = Assembly.LoadFrom(fullPath);
                Type harmonyType = harmonyAssembly.GetType("HarmonyLib.Harmony");
                Type harmonyMethodType = harmonyAssembly.GetType("HarmonyLib.HarmonyMethod");
                if (harmonyType == null || harmonyMethodType == null) { Debug.LogError("[OrcNameBank] Harmony types not found."); return; }

                object harmony = harmonyType.GetConstructor(new[] { typeof(string) }).Invoke(new object[] { HarmonyPatchId });

                MethodInfo patchMethod = null;
                bool fiveParams = false;
                foreach (var m in harmonyType.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    if (m.Name != "Patch") continue;
                    var p = m.GetParameters();
                    if ((p.Length == 4 || p.Length == 5) && p[0].ParameterType == typeof(MethodBase) && p[1].ParameterType.Name == "HarmonyMethod")
                    {
                        patchMethod = m;
                        fiveParams = p.Length == 5;
                        break;
                    }
                }
                if (patchMethod == null) { Debug.LogError("[OrcNameBank] Harmony Patch method not found."); return; }

                MethodInfo original = typeof(NameHelper).GetMethod("FullName", BindingFlags.Instance | BindingFlags.Public,
                    null, new[] { typeof(NameHelper.BankTypes), typeof(Genders) }, null);
                MethodInfo prefix = typeof(NamePatches).GetMethod("FullName_Prefix", BindingFlags.Static | BindingFlags.Public);
                if (original == null || prefix == null) { Debug.LogError("[OrcNameBank] Patch target not found."); return; }

                object prefixObj = harmonyMethodType.GetConstructor(new[] { typeof(MethodInfo) }).Invoke(new object[] { prefix });
                object[] args = fiveParams
                    ? new object[] { original, prefixObj, null, null, null }
                    : new object[] { original, prefixObj, null, null };
                patchMethod.Invoke(harmony, args);

                Debug.Log("[OrcNameBank] Harmony patch applied (NameHelper.FullName).");
            }
            catch (Exception ex)
            {
                Debug.LogError("[OrcNameBank] Error applying patch: " + ex);
            }
        }
    }
}
